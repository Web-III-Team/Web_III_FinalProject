#requires -Version 7.0
param([string]$Shell='pwsh')
$ErrorActionPreference = 'Stop'
if (-not $IsWindows) { throw 'This isolated APPDATA test harness currently requires Windows.' }
$taskTemp = Join-Path ([IO.Path]::GetTempPath()) ('webiii-settings-' + [Guid]::NewGuid().ToString('N'))
$taskDirectories = @($taskTemp, (Join-Path $taskTemp 'Microsoft'), (Join-Path $taskTemp 'Microsoft/UserSecrets'),
    (Join-Path $taskTemp 'Microsoft/UserSecrets/club-events-milestone-5-apphost'))
$taskFixture = Join-Path $taskDirectories[-1] 'secrets.json'
$taskOriginalAppData = $env:APPDATA
$taskValid = @{
    'Parameters:auth-authority'='https://identity.example.test/auth/v1'
    'Parameters:auth-audience'='authenticated'
    'Parameters:supabase-url'='https://identity.example.test'
    'Parameters:supabase-publishable-key'='sb_publishable_fictional'
    'Parameters:oauth-client-id'='fictional-client'
    'Parameters:supabase-service-role-key'='fictional-secret-must-not-print'
    'Parameters:client-origin'='https://client.example.test'
    'Parameters:venues-client-origin'='https://venues-client.example.test'
    'Parameters:feedback-client-origin'='https://feedback-client.example.test'
    'Parameters:clubs-client-origin'='https://clubs-client.example.test'
}
foreach ($taskService in @('clubs','events','registration','attendance','venues','feedback','profile')) {
    $taskValid["ConnectionStrings:$taskService-connection"]="Host=db.example.test;Database=$taskService;Username=fictional;Password=fictional-secret-must-not-print;SSL Mode=VerifyFull"
}
$taskPassed=0
function Assert-Readiness([hashtable]$Settings, [bool]$Expected, [string]$Name, [switch]$StorageKeyOnly) {
    $Settings | ConvertTo-Json | Set-Content -LiteralPath $taskFixture
    $taskArguments = @('-NoProfile','-File',(Join-Path $PSScriptRoot 'configure-azure-secrets.ps1'),'-CheckOnly')
    if ($StorageKeyOnly) { $taskArguments += '-StorageKeyOnly' }
    $taskText = & $Shell @taskArguments
    $taskExit = $LASTEXITCODE
    $taskResult = ($taskText -join "`n") | ConvertFrom-Json
    if ($taskResult.ready -ne $Expected -or ($Expected -and $taskExit -ne 0) -or (-not $Expected -and $taskExit -eq 0)) {
        throw "Readiness test failed: $Name; setting names: $($taskResult.missingOrInvalidSettingNames -join ', ')"
    }
    if (($taskText -join "`n") -match 'fictional-secret-must-not-print') { throw 'Readiness output exposed a value.' }
    $taskExpectedScope = if ($StorageKeyOnly) { 'storage-key-only' } else { 'full-deployment' }
    if ($taskResult.scope -ne $taskExpectedScope) { throw 'Readiness scope is incorrectly labelled.' }
    $script:taskPassed++
}
try {
    foreach ($taskDirectory in $taskDirectories) { New-Item -ItemType Directory -Path $taskDirectory -Force | Out-Null }
    $env:APPDATA=$taskTemp
    Assert-Readiness @{} $false 'missing settings'
    Assert-Readiness $taskValid $true 'valid configuration syntax'
    foreach ($taskTls in @('Require','Disable','Prefer')) {
        $taskCase=$taskValid.Clone()
        $taskCase['ConnectionStrings:profile-connection']="Host=db.example.test;Database=profile;SSL Mode=$taskTls"
        Assert-Readiness $taskCase $false "reject TLS $taskTls"
    }
    $taskCase=$taskValid.Clone(); $taskCase['ConnectionStrings:profile-connection']='not a connection string'
    Assert-Readiness $taskCase $false 'malformed connection'
    $taskCase=$taskValid.Clone(); $taskCase['ConnectionStrings:profile-connection']='Host=db.example.test;SSL Mode=VerifyFull;Trust Server Certificate=true'
    Assert-Readiness $taskCase $false 'certificate bypass'
    $taskCase=$taskValid.Clone(); $taskCase['Parameters:client-origin']='http://localhost:5175'
    Assert-Readiness $taskCase $false 'insecure production origin'
    $taskCase=$taskValid.Clone(); $taskCase['Parameters:client-origin']='https://client.example.test/'
    Assert-Readiness $taskCase $false 'stored trailing slash requires normalization before deployment'
    foreach ($taskOrigin in @('venues-client-origin','feedback-client-origin','clubs-client-origin')) {
        $taskCase=$taskValid.Clone(); $taskCase.Remove("Parameters:$taskOrigin")
        Assert-Readiness $taskCase $false "missing $taskOrigin"
        $taskCase=$taskValid.Clone(); $taskCase["Parameters:$taskOrigin"]='http://localhost:5176'
        Assert-Readiness $taskCase $false "insecure $taskOrigin"
        $taskCase=$taskValid.Clone(); $taskCase["Parameters:$taskOrigin"]="https://$taskOrigin.example.test/"
        Assert-Readiness $taskCase $false "stored trailing slash on $taskOrigin requires normalization"
        $taskCase=$taskValid.Clone(); $taskCase["Parameters:$taskOrigin"]="https://$taskOrigin.example.test/path"
        Assert-Readiness $taskCase $false "$taskOrigin with a path"
    }
    $taskCase=$taskValid.Clone(); $taskCase.Remove('Parameters:supabase-service-role-key')
    Assert-Readiness $taskCase $false 'missing private storage key'
    Assert-Readiness @{} $false 'missing storage key in scoped check' -StorageKeyOnly
    Assert-Readiness @{'Parameters:supabase-service-role-key'='fictional-secret-must-not-print'} $true 'storage-only readiness is explicitly scoped' -StorageKeyOnly
    [pscustomobject]@{shell=$Shell;passed=$taskPassed;failed=0;liveDatabaseChecks=0;realSecretsRead=0} | ConvertTo-Json
} finally {
    $env:APPDATA=$taskOriginalAppData
    # Known individual fixtures only; remove empty directories without recursion.
    if (Test-Path -LiteralPath $taskFixture) { Remove-Item -LiteralPath $taskFixture }
    for ($taskIndex=$taskDirectories.Count-1; $taskIndex -ge 0; $taskIndex--) {
        if (Test-Path -LiteralPath $taskDirectories[$taskIndex]) { [IO.Directory]::Delete($taskDirectories[$taskIndex]) }
    }
}
