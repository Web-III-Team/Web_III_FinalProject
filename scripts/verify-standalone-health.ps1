param([int]$BasePort = 55100)
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot -Parent
$evidenceRoot = Join-Path $repoRoot 'docs/evidence/milestone-5/service-defaults/standalone'
New-Item -ItemType Directory -Path $evidenceRoot -Force | Out-Null
$priorEnvironment = $env:ASPNETCORE_ENVIRONMENT
$priorDotnetEnvironment = $env:DOTNET_ENVIRONMENT
$results = @()
try {
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:DOTNET_ENVIRONMENT = 'Development'
    $index = 0
    foreach ($service in @('Clubs', 'Events', 'Registration', 'Attendance', 'Venues', 'Feedback', 'Profile')) {
        $index++
        $port = $BasePort + $index
        $projectPath = Join-Path $repoRoot "src/$service.Api/$service.Api.csproj"
        $outLog = Join-Path $evidenceRoot "$service.stdout.log"
        $errLog = Join-Path $evidenceRoot "$service.stderr.log"
        $process = Start-Process -FilePath 'dotnet' -ArgumentList @('run', '--project', $projectPath, '--no-build', '--no-launch-profile', '--urls', "http://localhost:$port") -WorkingDirectory $repoRoot -WindowStyle Hidden -PassThru -RedirectStandardOutput $outLog -RedirectStandardError $errLog
        try {
            $ready = $false
            for ($attempt = 0; $attempt -lt 160; $attempt++) {
                try { $null = Invoke-WebRequest "http://localhost:$port/health" -TimeoutSec 2; $ready = $true; break }
                catch { $lastStartupError = $_.Exception.Message; if ($process.HasExited) { break }; Start-Sleep -Milliseconds 250 }
            }
            if (-not $ready) { throw "$service did not start; inspect its captured logs. Last probe: $lastStartupError" }
            foreach ($path in @('/health', '/alive')) {
                $response = Invoke-WebRequest "http://localhost:$port$path" -TimeoutSec 5
                $body = $response.Content | ConvertFrom-Json
                if ($response.StatusCode -ne 200 -or $body.status -ne 'ok' -or $body.service -ne $service) { throw "$service $path returned an unexpected response" }
                Write-Output "$service $path passed"
                $results += [pscustomobject]@{ service = $service; path = $path; status = $response.StatusCode; body = $body; mode = 'standalone Development; host self-check only' }
            }
        }
        finally {
            # Stop only children of this exact dotnet run process and the process we created.
            Get-CimInstance Win32_Process -Filter "ParentProcessId = $($process.Id)" | ForEach-Object { Stop-Process -Id $_.ProcessId -ErrorAction SilentlyContinue }
            Stop-Process -Id $process.Id -ErrorAction SilentlyContinue
        }
    }
    $results | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $evidenceRoot 'results.json')
    Write-Output "$($results.Count) standalone probe checks passed. No database/provider readiness is implied."
}
finally {
    $env:ASPNETCORE_ENVIRONMENT = $priorEnvironment
    $env:DOTNET_ENVIRONMENT = $priorDotnetEnvironment
}
