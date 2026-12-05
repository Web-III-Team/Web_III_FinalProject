#requires -Version 7.0
[CmdletBinding()]
param([switch]$Initialize)
$ErrorActionPreference='Stop'
if (-not $Initialize) { throw 'Explicit -Initialize is required. This provisions only the milestone Azure server.' }
$taskRoot=Split-Path $PSScriptRoot -Parent
$taskArtifacts=Join-Path $taskRoot '.artifacts'
New-Item -ItemType Directory -Path $taskArtifacts -Force | Out-Null
$taskClientImage='webiii-m5-sql-client:checkpoint'
docker build -t $taskClientImage (Join-Path $taskRoot 'tools/Cloud.DatabaseSetup') *> (Join-Path $taskArtifacts 'cloud-sql-client-build.txt')
if($LASTEXITCODE -ne 0){throw 'Building the trusted local SQL client failed before any database changes.'}
$taskSecretFile=if($IsWindows){Join-Path $env:APPDATA 'Microsoft/UserSecrets/club-events-milestone-5-apphost/secrets.json'}else{
    Join-Path ([Environment]::GetFolderPath('UserProfile')) '.microsoft/usersecrets/club-events-milestone-5-apphost/secrets.json'
}
$taskSettings=Get-Content -Raw -LiteralPath $taskSecretFile|ConvertFrom-Json -AsHashtable
$taskAdmin=[System.Data.Common.DbConnectionStringBuilder]::new()
$taskAdmin.set_ConnectionString($taskSettings['ConnectionStrings:Milestone5Admin'])
if($taskAdmin['Host'] -ne 'pg-webiii-m5-dylan.postgres.database.azure.com' -or
   $taskAdmin['Database'] -ne 'postgres' -or $taskAdmin['Username'] -ne 'm5_deployer' -or
   $taskAdmin['SSL Mode'] -ne 'VerifyFull') { throw 'Unexpected provisioning destination or TLS configuration.' }
$taskServices=@('clubs','events','registration','attendance','venues','feedback','profile')
$taskEf=@{clubs='ClubsDb';events='EventsDb';registration='Registration';attendance='Attendance'}
$taskUpdates=@{}
$taskHadCached=@{}
foreach($taskService in $taskServices){
    $taskSettingName="ConnectionStrings:$taskService-connection"
    $taskHadCached[$taskService]=$taskSettings.ContainsKey($taskSettingName)
    if($taskHadCached[$taskService]){
        $taskRuntime=[System.Data.Common.DbConnectionStringBuilder]::new()
        $taskRuntime.set_ConnectionString($taskSettings[$taskSettingName])
        if($taskRuntime['Host'] -ne $taskAdmin['Host'] -or $taskRuntime['Database'] -ne $taskService -or
           $taskRuntime['Username'] -ne "m5_${taskService}_app" -or $taskRuntime['SSL Mode'] -ne 'VerifyFull'){
            throw "Existing $taskService runtime settings need manual reconciliation; no credential rotation attempted."
        }
    }else{
        $taskPassword=[Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
        $taskRuntime=[System.Data.Common.DbConnectionStringBuilder]::new()
        $taskRuntime.set_ConnectionString($taskAdmin.get_ConnectionString())
        $taskRuntime['Database']=$taskService;$taskRuntime['Username']="m5_${taskService}_app";$taskRuntime['Password']=$taskPassword
    }
    $taskUpdates[$taskSettingName]=$taskRuntime.get_ConnectionString()
}

function Invoke-OwnedSql([string]$Database,[string]$Sql,[string]$Service=''){
    if($Database -ne 'postgres' -and $Database -notin $taskServices){throw 'Unexpected database destination.'}
    $env:PGHOST=[string]$taskAdmin['Host'];$env:PGDATABASE=$Database
    $env:PGUSER=[string]$taskAdmin['Username'];$env:PGPASSWORD=[string]$taskAdmin['Password']
    if($Service){
        $taskConnection=[System.Data.Common.DbConnectionStringBuilder]::new()
        $taskConnection.set_ConnectionString($taskUpdates["ConnectionStrings:$Service-connection"])
        $env:PGUSER=[string]$taskConnection['Username'];$env:PGPASSWORD=[string]$taskConnection['Password']
    }
    $env:PGSSLMODE='verify-full';$env:PGSSLROOTCERT='/etc/ssl/certs/ca-certificates.crt';$env:PGCONNECT_TIMEOUT='15'
    try {
        $taskOutput=$Sql | docker run --rm -i --env PGHOST --env PGDATABASE --env PGUSER --env PGPASSWORD --env PGSSLMODE --env PGSSLROOTCERT --env PGCONNECT_TIMEOUT $taskClientImage psql --no-psqlrc --quiet --tuples-only --no-align --set ON_ERROR_STOP=1 2>> (Join-Path $taskArtifacts 'cloud-schema-private.log')
        if($LASTEXITCODE -ne 0){throw "Database operation failed for $Database; inspect the private local diagnostic log. No values logged here."}
        return ($taskOutput -join "`n").Trim()
    } finally {
        # Container certificate paths must never become Windows Npgsql defaults.
        foreach($taskName in @('PGHOST','PGDATABASE','PGUSER','PGPASSWORD','PGSSLMODE','PGSSLROOTCERT','PGCONNECT_TIMEOUT')){
            Remove-Item -LiteralPath "Env:$taskName" -ErrorAction SilentlyContinue
        }
    }
}

Push-Location $taskRoot
try{
    if((Invoke-OwnedSql 'postgres' 'SELECT current_database(), ssl FROM pg_stat_ssl WHERE pid=pg_backend_pid()') -ne 'postgres|t'){
        throw 'Provisioning database identity or TLS verification failed before DDL.'
    }
    foreach($taskService in $taskServices){
        $taskExistingRole=Invoke-OwnedSql 'postgres' "SELECT 1 FROM pg_roles WHERE rolname='m5_${taskService}_app'"
        if($taskExistingRole -eq '1' -and -not $taskHadCached[$taskService]){
            throw "Unrecognized existing $taskService role; runtime settings were not saved."
        }
    }
    # Persist newly generated runtime credentials before creating roles, preserving
    # any concurrently added unrelated AppHost settings. No values go to stdout.
    $taskLatest=Get-Content -Raw -LiteralPath $taskSecretFile|ConvertFrom-Json -AsHashtable
    foreach($taskEntry in $taskUpdates.GetEnumerator()){$taskLatest[$taskEntry.Key]=$taskEntry.Value}
    $taskLatest|ConvertTo-Json|dotnet user-secrets set --project src/AppHost|Out-Null
    if($LASTEXITCODE -ne 0){throw 'Could not securely save runtime settings; no roles created.'}
    foreach($taskService in $taskServices){
        $taskRole="m5_${taskService}_app"
        $taskExists=Invoke-OwnedSql 'postgres' "SELECT 1 FROM pg_database WHERE datname='$taskService'"
        if($taskExists -ne '1'){$null=Invoke-OwnedSql 'postgres' "CREATE DATABASE $taskService"}
        $taskExists=Invoke-OwnedSql 'postgres' "SELECT 1 FROM pg_roles WHERE rolname='$taskRole'"
        if($taskExists -eq '1' -and -not $taskHadCached[$taskService]){throw "Unrecognized existing $taskService role; no password rotation attempted."}
        if($taskExists -ne '1'){
            $taskConnection=[System.Data.Common.DbConnectionStringBuilder]::new();$taskConnection.set_ConnectionString($taskUpdates["ConnectionStrings:$taskService-connection"])
            $taskLiteral=([string]$taskConnection['Password']).Replace("'","''")
            $null=Invoke-OwnedSql 'postgres' "CREATE ROLE $taskRole LOGIN PASSWORD '$taskLiteral' NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS"
        }
        # Service/database/role identifiers come only from the fixed allowlist above.
        $null=Invoke-OwnedSql 'postgres' "REVOKE ALL ON DATABASE $taskService FROM PUBLIC; GRANT CONNECT ON DATABASE $taskService TO $taskRole"
    }
    foreach($taskService in $taskServices){
        if($taskEf.ContainsKey($taskService)){
            $taskApi=(Get-Culture).TextInfo.ToTitleCase($taskService)
            $taskConnection=[System.Data.Common.DbConnectionStringBuilder]::new();$taskConnection.set_ConnectionString($taskAdmin.get_ConnectionString());$taskConnection['Database']=$taskService
            $taskEnvName="ConnectionStrings__$($taskEf[$taskService])"
            Set-Item -LiteralPath "Env:$taskEnvName" -Value $taskConnection.get_ConnectionString()
            try{
                dotnet ef database update --project "src/$taskApi.Data/$taskApi.Data.csproj" --no-build *> (Join-Path $taskArtifacts "$taskService-cloud-migration-private.log")
                if($LASTEXITCODE -ne 0){throw "$taskService migration failed; inspect the private local log."}
            }finally{Remove-Item -LiteralPath "Env:$taskEnvName" -ErrorAction SilentlyContinue}
        }else{
            $null=Invoke-OwnedSql $taskService (Get-Content -Raw (Join-Path $taskRoot "database/azure/$taskService.sql"))
        }
        $taskRole="m5_${taskService}_app"
        $taskGrants=@"
REVOKE ALL ON SCHEMA public FROM PUBLIC;
REVOKE ALL ON SCHEMA $taskService FROM PUBLIC;
GRANT USAGE ON SCHEMA $taskService TO $taskRole;
SELECT format('GRANT SELECT, INSERT, UPDATE, DELETE ON %I.%I TO %I', schemaname, tablename, '$taskRole')
FROM pg_tables WHERE schemaname='$taskService' AND tablename <> '__EFMigrationsHistory'
\gexec
GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA $taskService TO $taskRole;
"@
        $null=Invoke-OwnedSql $taskService $taskGrants
    }
    $taskResults=foreach($taskService in $taskServices){
        $taskCheck=@"
SELECT current_database(),(SELECT ssl FROM pg_stat_ssl WHERE pid=pg_backend_pid()),
 NOT rolsuper AND NOT rolcreatedb AND NOT rolcreaterole AND NOT rolreplication AND NOT rolbypassrls,
 has_schema_privilege(current_user,'$taskService','CREATE'),has_database_privilege(current_user,current_database(),'CREATE')
 FROM pg_roles WHERE rolname=current_user;
SELECT bool_and(NOT has_database_privilege(current_user,datname,'CONNECT')) FROM pg_database
 WHERE datname IN ('clubs','events','registration','attendance','venues','feedback','profile') AND datname<>current_database();
SELECT bool_and(has_table_privilege(current_user,format('%I.%I',schemaname,tablename),'SELECT')
 AND has_table_privilege(current_user,format('%I.%I',schemaname,tablename),'INSERT')
 AND has_table_privilege(current_user,format('%I.%I',schemaname,tablename),'UPDATE')
 AND has_table_privilege(current_user,format('%I.%I',schemaname,tablename),'DELETE'))
 FROM pg_tables WHERE schemaname='$taskService' AND tablename <> '__EFMigrationsHistory';
"@
        $taskActual=(Invoke-OwnedSql $taskService $taskCheck $taskService) -split "`n"
        if($taskActual.Count -ne 3 -or $taskActual[0].Trim() -ne "$taskService|t|t|f|f" -or $taskActual[1].Trim() -ne 't' -or $taskActual[2].Trim() -ne 't'){
            throw "$taskService runtime privilege or TLS verification failed."
        }
        [pscustomobject]@{service=$taskService;verifiedTls=$true;restrictedRole=$true;otherServiceDatabasesDenied=$true;ownedTableAccess=$true}
    }
    $taskResults|ConvertTo-Json|Tee-Object (Join-Path $taskArtifacts 'cloud-database-checks.json')
}finally{
    foreach($taskName in @('PGHOST','PGDATABASE','PGUSER','PGPASSWORD','PGSSLMODE','PGSSLROOTCERT','PGCONNECT_TIMEOUT')){
        Remove-Item -LiteralPath "Env:$taskName" -ErrorAction SilentlyContinue
    }
    Pop-Location
}
