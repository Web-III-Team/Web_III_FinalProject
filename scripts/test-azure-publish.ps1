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
    # Every API is called from a browser client, so all seven have external HTTPS ingress.
    $taskPublicApis = @('registration', 'attendance', 'profile', 'venues', 'feedback', 'clubs', 'events')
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
    # Each API allows only its own client's origin, supplied as a deploy-time parameter.
    $taskOrigins = @{registration=@('Client__AllowedOrigins__0','client_origin');attendance=@('Client__AllowedOrigins__0','client_origin');profile=@('Cors__AllowedOrigins__0','client_origin');venues=@('Cors__AllowedOrigins__0','venues_client_origin');feedback=@('Cors__AllowedOrigins__0','feedback_client_origin');clubs=@('Cors__AllowedOrigins__0','clubs_client_origin');events=@('Cors__AllowedOrigins__0','clubs_client_origin')}
    foreach ($taskService in $taskOrigins.Keys) {
        $taskBicep = Get-Content -Raw (Join-Path $taskOutput "$taskService/$taskService.bicep")
        $taskSetting, $taskParameter = $taskOrigins[$taskService]
        Assert-Artifact ($taskBicep -match "name: '$taskSetting'\s+value: $taskParameter") "$taskService CORS origin from $taskParameter"
    }
    # All four browser clients: public HTTPS, scale to zero, Node server, public settings only.
    $taskClients = @{
        'client'          = @('VITE_REGISTRATION_API_URL','VITE_ATTENDANCE_API_URL','VITE_PROFILE_API_URL')
        'venues-client'   = @('VITE_VENUES_API_URL')
        'feedback-client' = @('VITE_FEEDBACK_API_URL')
        'clubs-client'    = @('VITE_CLUBS_API_URL','VITE_EVENTS_API_URL')
    }
    foreach ($taskName in $taskClients.Keys) {
        $taskClient = Get-Content -Raw (Join-Path $taskOutput "$taskName/$taskName.bicep")
        Assert-Artifact ($taskClient -match 'external: true') "$taskName public ingress"
        Assert-Artifact ($taskClient -match 'allowInsecure: false') "$taskName HTTPS ingress"
        Assert-Artifact ($taskClient -match 'minReplicas: 0' -and $taskClient -match 'maxReplicas: 1') "$taskName bounded idle scaling"
        Assert-Artifact ($taskClient -notmatch 'service_role|service-role|ConnectionStrings__|Supabase__ServiceRoleKey') "$taskName has no server credential injection"
        Assert-Artifact ($taskClient -match "name: 'VITE_SUPABASE_URL'") "$taskName Supabase URL"
        foreach ($taskKey in $taskClients[$taskName]) {
            Assert-Artifact ($taskClient -match "name: '$taskKey'\s+value: 'https://") "$taskName $taskKey runtime HTTPS URL"
        }
        $taskDockerfile = Get-Content -Raw (Join-Path $taskOutput "$taskName.Dockerfile")
        Assert-Artifact ($taskDockerfile -match 'ENTRYPOINT \["node","dist/server.mjs"\]' -and $taskDockerfile -match 'USER node') "$taskName production entrypoint and unprivileged user"
    }
    foreach ($taskName in @('venues-client','feedback-client','clubs-client')) {
        $taskClient = Get-Content -Raw (Join-Path $taskOutput "$taskName/$taskName.bicep")
        Assert-Artifact ($taskClient -match "name: 'VITE_SUPABASE_ANON_KEY'\s+value: supabase_publishable_key") "$taskName publishable key from its parameter"
    }
    # No secret or account value is written into any generated file; all arrive as parameters.
    $taskAll = Get-ChildItem -Recurse -File $taskOutput | ForEach-Object { Get-Content -Raw $_.FullName }
    $taskJoined = $taskAll -join "`n"
    Assert-Artifact ($taskJoined -notmatch 'sb_secret_[A-Za-z0-9_-]{8,}|sb_publishable_[A-Za-z0-9_-]{8,}|eyJhbGciOi[A-Za-z0-9_-]{10,}|Password=[^;''"\s]{3,}|/subscriptions/[0-9a-fA-F]{8}-') 'no secret or subscription value in generated output'
    $taskProfile = Get-Content -Raw (Join-Path $taskOutput 'profile/profile.bicep')
    Assert-Artifact ($taskProfile -match 'maxReplicas: 1') 'profile single-instance upload limit'
    $taskEnvironment = Get-Content -Raw (Join-Path $taskOutput 'aca-env/aca-env.bicep')
    Assert-Artifact ($taskEnvironment -match "existing = \{\s+name: 'acaenv-m5-standard'") 'existing Standard environment is referenced'
    Assert-Artifact ($taskEnvironment -notmatch 'dotNetComponents') 'unsupported managed dashboard is omitted'
    $taskStandard = Get-Content -Raw (Join-Path $taskRoot 'infra/azure/standard-environment.bicep')
    Assert-Artifact ($taskStandard -match "environmentMode: 'WorkloadProfiles'" -and $taskStandard -match "workloadProfileType: 'Consumption'") 'explicit Standard consumption environment'
    [pscustomobject]@{passed=$taskChecks.Count;failed=0;liveAzureChecks=0;checks=$taskChecks} | ConvertTo-Json -Depth 4
} finally { Pop-Location }
