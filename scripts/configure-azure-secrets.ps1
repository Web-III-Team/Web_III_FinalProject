#requires -Version 5.1
[CmdletBinding()]
param([switch]$CheckOnly, [switch]$StorageKeyOnly)
$ErrorActionPreference = 'Stop'
$taskRoot = Split-Path $PSScriptRoot -Parent
$taskProject = Join-Path $taskRoot 'src/AppHost/AppHost.csproj'
$taskSecretFile = if ([Environment]::OSVersion.Platform -eq [PlatformID]::Win32NT) {
    Join-Path $env:APPDATA 'Microsoft/UserSecrets/club-events-milestone-5-apphost/secrets.json'
} else {
    Join-Path ([Environment]::GetFolderPath('UserProfile')) '.microsoft/usersecrets/club-events-milestone-5-apphost/secrets.json'
}
$taskSettings = @{}
if (Test-Path -LiteralPath $taskSecretFile) {
    $taskStored = Get-Content -Raw -LiteralPath $taskSecretFile | ConvertFrom-Json
    foreach ($taskProperty in $taskStored.PSObject.Properties) {
        $taskSettings[$taskProperty.Name] = $taskProperty.Value
    }
}
$taskRequired = @('Parameters:auth-authority','Parameters:auth-audience','Parameters:supabase-url',
    'Parameters:supabase-publishable-key','Parameters:oauth-client-id','Parameters:supabase-service-role-key',
    'Parameters:client-origin','Parameters:venues-client-origin','Parameters:feedback-client-origin',
    'Parameters:clubs-client-origin') + @('clubs','events','registration','attendance','venues','feedback','profile').ForEach({"ConnectionStrings:$_-connection"})
# Every browser origin the AppHost publishes with. Each must be an exact HTTPS origin.
$taskOrigins = @('Parameters:client-origin','Parameters:venues-client-origin','Parameters:feedback-client-origin',
    'Parameters:clubs-client-origin')
$taskScope = 'full-deployment'
if ($StorageKeyOnly) {
    $taskRequired = @('Parameters:supabase-service-role-key')
    $taskScope = 'storage-key-only'
}

function Test-Setting([string]$Name, [string]$Value) {
    if ([string]::IsNullOrWhiteSpace($Value)) { return $false }
    if ($Name.StartsWith('ConnectionStrings:')) {
        try {
            $taskConnection = [System.Data.Common.DbConnectionStringBuilder]::new()
            # Explicit accessor avoids PowerShell's dictionary adapter treating
            # ConnectionString as a literal connection-string keyword.
            $taskConnection.set_ConnectionString($Value)
            $taskTls = $null
            foreach ($taskKey in $taskConnection.get_Keys()) {
                $taskNormalized = ($taskKey -replace '\s','').ToLowerInvariant()
                if ($taskNormalized -eq 'sslmode') { $taskTls = [string]$taskConnection[$taskKey] }
                if ($taskNormalized -eq 'trustservercertificate' -and [string]$taskConnection[$taskKey] -match '^(true|yes|1)$') { return $false }
            }
            return $taskTls -eq 'VerifyFull'
        } catch { return $false }
    }
    if ($Name -in (@('Parameters:auth-authority','Parameters:supabase-url') + $taskOrigins)) {
        $taskUri = $null
        if (-not [Uri]::TryCreate($Value, [UriKind]::Absolute, [ref]$taskUri)) { return $false }
        return $taskUri.Scheme -eq 'https' -and -not $taskUri.UserInfo -and -not $taskUri.Query -and -not $taskUri.Fragment `
            -and ($Name -notin $taskOrigins -or ($taskUri.AbsolutePath -eq '/' -and $Value -eq $taskUri.GetLeftPart([UriPartial]::Authority)))
    }
    if ($Name -eq 'Parameters:supabase-publishable-key') { return $Value.StartsWith('sb_publishable_') }
    return $true
}

# Setup repairs previously stored origins too; check-only never mutates settings.
if (-not $CheckOnly) {
    foreach ($taskOrigin in $taskOrigins) {
        if ($taskSettings[$taskOrigin]) { $taskSettings[$taskOrigin] = $taskSettings[$taskOrigin].TrimEnd('/') }
    }
}
$taskMissing = @($taskRequired | Where-Object { -not (Test-Setting $_ $taskSettings[$_]) })
if ($CheckOnly) {
    # Names only. No connection strings, tokens, IDs, passwords or values logged.
    [pscustomobject]@{scope=$taskScope;ready=($taskMissing.Count -eq 0);missingOrInvalidSettingNames=$taskMissing;databaseHandshake='not executed'} | ConvertTo-Json
    if ($taskMissing.Count) { exit 1 }
    exit 0
}

foreach ($taskName in $taskMissing) {
    Write-Host "Configure $taskName (database connections require SSL Mode=VerifyFull)."
    $taskSecureValue = Read-Host 'Value (hidden)' -AsSecureString
    $taskValue = [System.Net.NetworkCredential]::new('', $taskSecureValue).Password
    if ($taskName -in $taskOrigins) { $taskValue = $taskValue.TrimEnd('/') }
    if (-not (Test-Setting $taskName $taskValue)) { throw "Invalid value for $taskName. No new settings saved." }
    $taskSettings[$taskName] = $taskValue
    $taskValue = $null
    $taskSecureValue.Dispose()
}
# stdin avoids credentials in command arguments/history. User-secrets live outside
# source control; this tool never echoes values or writes a repository secrets file.
$taskSettings | ConvertTo-Json | dotnet user-secrets set --project $taskProject | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Saving AppHost user-secrets failed.' }
Write-Host 'AppHost settings saved outside source control. Live TLS/database/storage checks are still required.'
