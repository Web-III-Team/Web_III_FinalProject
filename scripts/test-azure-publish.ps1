#requires -Version 7.0
param()
$ErrorActionPreference = 'Stop'
$taskRoot = Split-Path $PSScriptRoot -Parent
$taskOutput = Join-Path $taskRoot '.artifacts/azure-publish-check'
Push-Location $taskRoot
try {
    dotnet aspire publish --apphost src/AppHost/AppHost.csproj --output-path $taskOutput --non-interactive --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Azure artifact generation failed.' }
    $taskChecks = [Collections.Generic.List[string]]::new()
    function Assert-Artifact([bool]$Condition, [string]$Name) {
        if (-not $Condition) { throw "Generated deployment check failed: $Name" }
        $taskChecks.Add($Name)
    }
    $taskPublicApis = @('registration', 'attendance', 'profile')
    $taskConnections = @{clubs='ClubsDb';events='EventsDb';registration='Registration';attendance='Attendance';venues='VenuesDb';feedback='FeedbackDb';profile='ProfileDb'}
    foreach ($taskService in $taskConnections.Keys) {
        $taskBicep = Get-Content -Raw (Join-Path $taskOutput "$taskService/$taskService.bicep")
        $taskExternal = if ($taskService -in $taskPublicApis) { 'true' } else { 'false' }
        Assert-Artifact ($taskBicep -match "external: $taskExternal") "$taskService intended ingress"
        Assert-Artifact ($taskBicep -match 'allowInsecure: false') "$taskService HTTPS ingress"
        Assert-Artifact ($taskBicep -match "name: 'ConnectionStrings__$($taskConnections[$taskService])'\s+secretRef:") "$taskService secret connection"
        Assert-Artifact ($taskBicep -match "name: 'ASPNETCORE_ENVIRONMENT'\s+value: 'Production'") "$taskService production environment"
        $taskMinimum = if ($taskService -eq 'profile') { 1 } else { 0 }
        Assert-Artifact ($taskBicep -match "minReplicas: $taskMinimum") "$taskService intended idle scaling"
        Assert-Artifact ($taskBicep -match 'maxReplicas: 1') "$taskService classroom replica cap"
        Assert-Artifact ($taskBicep -match "path: '/alive'" -and $taskBicep -match "path: '/health'" -and $taskBicep -match "name: 'Host'\s+value: 'localhost'") "$taskService explicit host-compatible probes"
    }
    foreach ($taskLink in @(@('events','clubs'),@('registration','events'),@('attendance','events'),@('attendance','registration'),@('feedback','attendance'))) {
        $taskBicep = Get-Content -Raw (Join-Path $taskOutput "$($taskLink[0])/$($taskLink[0]).bicep")
        Assert-Artifact ($taskBicep -match "https://.*$($taskLink[1])\.") "$($taskLink[0]) to $($taskLink[1]) HTTPS discovery"
    }
    $taskClient = Get-Content -Raw (Join-Path $taskOutput 'client/client.bicep')
    Assert-Artifact ($taskClient -match 'external: true') 'client public ingress'
    Assert-Artifact ($taskClient -match 'allowInsecure: false') 'client HTTPS ingress'
    Assert-Artifact ($taskClient -match 'minReplicas: 0' -and $taskClient -match 'maxReplicas: 1') 'client bounded idle scaling'
    Assert-Artifact ($taskClient -notmatch 'service_role|service-role|ConnectionStrings__|Supabase__ServiceRoleKey') 'client has no server credential injection'
    foreach ($taskService in $taskPublicApis) {
        Assert-Artifact ($taskClient -match "name: 'VITE_$($taskService.ToUpperInvariant())_API_URL'\s+value: 'https://") "client $taskService runtime HTTPS URL"
    }
    $taskDockerfile = Get-Content -Raw (Join-Path $taskOutput 'client.Dockerfile')
    Assert-Artifact ($taskDockerfile -match 'ENTRYPOINT \["node","dist/server.mjs"\]' -and $taskDockerfile -match 'USER node') 'production client entrypoint and unprivileged user'
    $taskProfile = Get-Content -Raw (Join-Path $taskOutput 'profile/profile.bicep')
    Assert-Artifact ($taskProfile -match 'maxReplicas: 1') 'profile single-instance upload limit'
    $taskEnvironment = Get-Content -Raw (Join-Path $taskOutput 'aca-env/aca-env.bicep')
    Assert-Artifact ($taskEnvironment -match "existing = \{\s+name: 'acaenv-m5-standard'") 'existing Standard environment is referenced'
    Assert-Artifact ($taskEnvironment -notmatch 'dotNetComponents') 'unsupported managed dashboard is omitted'
    $taskStandard = Get-Content -Raw (Join-Path $taskRoot 'infra/azure/standard-environment.bicep')
    Assert-Artifact ($taskStandard -match "environmentMode: 'WorkloadProfiles'" -and $taskStandard -match "workloadProfileType: 'Consumption'") 'explicit Standard consumption environment'
    [pscustomobject]@{passed=$taskChecks.Count;failed=0;liveAzureChecks=0;checks=$taskChecks} | ConvertTo-Json -Depth 4
} finally { Pop-Location }
