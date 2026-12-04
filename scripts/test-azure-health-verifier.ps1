#requires -Version 7.0
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot -Parent
$verifier = Join-Path $PSScriptRoot 'verify-azure-health.ps1'
$tempRoot = Join-Path ([IO.Path]::GetTempPath()) ('clubevents-deploy-verifier-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $tempRoot | Out-Null
$manifestPath = Join-Path $tempRoot 'manifest.json'
$outputPath = Join-Path $tempRoot 'result.json'
$global:ClubEventsDeploymentMockState = @{ Requests = [System.Collections.Generic.List[string]]::new(); Mode = 'success' }
# This replaces the HTTP boundary for every case. No network calls are made.
function Invoke-WebRequest {
    param($Uri, $MaximumRedirection, [switch]$SkipHttpErrorCheck, $TimeoutSec, $ErrorAction)
    if ($MaximumRedirection -ne 0) { throw 'Verifier must not follow redirects' }
    $global:ClubEventsDeploymentMockState.Requests.Add([string]$Uri)
    if ($global:ClubEventsDeploymentMockState.Mode -eq 'transport') { throw 'synthetic transport failure' }
    $code = switch ($global:ClubEventsDeploymentMockState.Mode) { 'failure' {503} 'redirect' {302} default {200} }
    $name = ([Uri]$Uri).Host.Split('.')[0]
    $service = (Get-Culture).TextInfo.ToTitleCase($name)
    $content = if ($global:ClubEventsDeploymentMockState.Mode -eq 'bad-json') { 'not json' } else { @{service=$(if ($global:ClubEventsDeploymentMockState.Mode -eq 'wrong-service') {'Other'} else {$service});status=$(if ($global:ClubEventsDeploymentMockState.Mode -eq 'unhealthy') {'unhealthy'} else {'ok'})} | ConvertTo-Json -Compress }
    return [pscustomobject]@{ StatusCode=$code; Content=$content }
}
function NewManifest {
    return [ordered]@{ exampleOnly=$false; sourceRevision=('a' * 40); clientUrl='https://client.azurecontainerapps.io'; services=@(
        foreach ($name in @('clubs','events','registration','attendance','venues','feedback','profile')) { [ordered]@{name=$name;ingress='external';baseUrl="https://$name.azurecontainerapps.io"} }
    ) }
}
$cases = [System.Collections.Generic.List[object]]::new()
function Check([string]$Name, [scriptblock]$Action) {
    Remove-Item -LiteralPath $outputPath -Force -ErrorAction SilentlyContinue
    $global:ClubEventsDeploymentMockState.Requests.Clear()
    $global:ClubEventsDeploymentMockState.Mode = 'success'
    $Action.Invoke()
    $cases.Add([pscustomobject]@{case=$Name;result='passed';network='mocked, no live calls'})
}
function WriteManifest($Manifest) { $Manifest | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $manifestPath }
function Assert([bool]$Condition, [string]$Message) { if (-not $Condition) { throw $Message } }
function AssertRejectedBeforeNetwork($Manifest) {
    WriteManifest $Manifest
    $rejected = $false
    try { & $verifier -ManifestPath $manifestPath -OutputPath $outputPath | Out-Null } catch { $rejected = $true }
    Assert $rejected 'Invalid manifest was accepted'
    Assert ($global:ClubEventsDeploymentMockState.Requests.Count -eq 0) 'Network invoked before all targets were validated'
}
try {
    Check 'all external probes pass and are counted' {
        WriteManifest (NewManifest)
        & $verifier -ManifestPath $manifestPath -OutputPath $outputPath | Out-Null
        $r = Get-Content -LiteralPath $outputPath -Raw | ConvertFrom-Json
        Assert ($r.passed -eq 15 -and $r.failed -eq 0 -and $r.unexecuted -eq 0) 'Wrong success totals'
        Assert ($global:ClubEventsDeploymentMockState.Requests.Count -eq 15) 'Wrong request count'
    }
    foreach ($failureMode in @('failure','redirect','transport','bad-json','wrong-service','unhealthy')) {
        $script:failureCase = $failureMode
        Check "reject $failureMode with failed evidence" {
            WriteManifest (NewManifest)
            $global:ClubEventsDeploymentMockState.Mode = $script:failureCase
            $rejected = $false
            try { & $verifier -ManifestPath $manifestPath -OutputPath $outputPath | Out-Null } catch { $rejected = $true }
            $r = Get-Content -LiteralPath $outputPath -Raw | ConvertFrom-Json
            Assert ($rejected -and $r.failed -gt 0) 'Failure was presented as success'
        }
    }
    Check 'internal services are unexecuted, never counted healthy' {
        $m = NewManifest; $m.services[0].ingress = 'internal'; $m.services[0].baseUrl = $null
        WriteManifest $m
        & $verifier -ManifestPath $manifestPath -OutputPath $outputPath | Out-Null
        $r = Get-Content -LiteralPath $outputPath -Raw | ConvertFrom-Json
        Assert ($r.passed -eq 13 -and $r.unexecuted -eq 1 -and $r.failed -eq 0) 'Internal resource miscounted'
    }
    foreach ($invalidUrl in @('http://clubs.azurecontainerapps.io','https://localhost','https://127.0.0.1','https://clubs.azurecontainerapps.io?token=fixture','https://user:fixture@clubs.azurecontainerapps.io','https://clubs.azurecontainerapps.io/#fragment','https://clubs.azurecontainerapps.io:8443','https://other.example')) {
        $script:invalidUrlCase = $invalidUrl
        Check 'unsafe or unsupported URL rejected before network' { $m=NewManifest; $m.services[6].baseUrl=$script:invalidUrlCase; AssertRejectedBeforeNetwork $m }
    }
    Check 'existing evidence is not overwritten' {
        WriteManifest (NewManifest)
        'prior evidence' | Set-Content -LiteralPath $outputPath
        $rejected = $false
        try { & $verifier -ManifestPath $manifestPath -OutputPath $outputPath | Out-Null } catch { $rejected = $true }
        Assert ($rejected -and (Get-Content -LiteralPath $outputPath -Raw).Trim() -eq 'prior evidence') 'Prior evidence overwritten'
        Assert ($global:ClubEventsDeploymentMockState.Requests.Count -eq 0) 'Network called despite existing output'
    }
    Check 'example file cannot become real deployment evidence' { $m=NewManifest; $m.exampleOnly=$true; AssertRejectedBeforeNetwork $m }
    Check 'missing service is rejected' { $m=NewManifest; $m.services=@($m.services[0..5]); AssertRejectedBeforeNetwork $m }
    Check 'duplicate service is rejected' { $m=NewManifest; $m.services[6].name='clubs'; AssertRejectedBeforeNetwork $m }
    Check 'unknown service is rejected' { $m=NewManifest; $m.services[6].name='other'; AssertRejectedBeforeNetwork $m }
    Check 'missing deployment SHA is rejected' { $m=NewManifest; $m.sourceRevision='unknown'; AssertRejectedBeforeNetwork $m }
    Check 'internal resource with public URL is rejected' { $m=NewManifest; $m.services[0].ingress='internal'; AssertRejectedBeforeNetwork $m }
    Check 'unknown ingress is rejected' { $m=NewManifest; $m.services[0].ingress='unknown'; AssertRejectedBeforeNetwork $m }
    Write-Output "$($cases.Count) offline deployment verifier cases passed; 0 live Azure checks executed."
    $evidence = Join-Path $repoRoot 'docs/evidence/milestone-5/deployment-verification'
    New-Item -ItemType Directory -Path $evidence -Force | Out-Null
    [ordered]@{scope='offline mocked script tests, not deployment evidence';passed=$cases.Count;failed=0;skipped=0;liveChecksExecuted=0;cases=$cases.ToArray()} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $evidence 'offline-test-results.json')
}
catch {
    if (Test-Path -LiteralPath $outputPath) { Get-Content -LiteralPath $outputPath -Raw | Write-Output }
    throw
}
finally {
    # Only the two known temporary files are removed, then their empty directory.
    Remove-Item -LiteralPath $manifestPath,$outputPath -Force -ErrorAction SilentlyContinue
    Remove-Item -LiteralPath $tempRoot -ErrorAction SilentlyContinue
    Remove-Variable -Name ClubEventsDeploymentMockState -Scope Global -ErrorAction SilentlyContinue
}
