#requires -Version 7.0
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$ManifestPath,
    [Parameter(Mandatory)][string]$OutputPath,
    [ValidateRange(1,60)][int]$TimeoutSeconds = 15
)
$ErrorActionPreference = 'Stop'
$expected = [ordered]@{ clubs='Clubs'; events='Events'; registration='Registration'; attendance='Attendance'; venues='Venues'; feedback='Feedback'; profile='Profile' }
function AssertPublicAzureUrl([object]$Value) {
    $uri = $null
    if (-not [Uri]::TryCreate([string]$Value, [UriKind]::Absolute, [ref]$uri) -or
        $uri.Scheme -ne 'https' -or $uri.IsLoopback -or -not $uri.IsDefaultPort -or
        $uri.UserInfo -or $uri.Query -or $uri.Fragment -or $uri.AbsolutePath -ne '/' -or
        $uri.DnsSafeHost -notmatch '^[a-z0-9-]+(?:\.[a-z0-9-]+)*\.azurecontainerapps\.io$') {
        throw 'Each public URL must be a root HTTPS Azure Container Apps URL without credentials, query, fragment or custom port.'
    }
    return $uri.AbsoluteUri.TrimEnd('/')
}
$manifestFull = [IO.Path]::GetFullPath($ManifestPath)
$outputFull = [IO.Path]::GetFullPath($OutputPath)
if ($manifestFull -eq $outputFull) { throw 'Output must not overwrite the input manifest.' }
if (Test-Path -LiteralPath $outputFull) { throw 'Choose a new output file; existing verification evidence is never overwritten.' }
$manifest = Get-Content -LiteralPath $manifestFull -Raw | ConvertFrom-Json
if ($manifest.exampleOnly -eq $true) { throw 'Example manifests are not deployed evidence. Supply an actual deployment manifest.' }
if ([string]$manifest.sourceRevision -notmatch '^[a-fA-F0-9]{40}$') { throw 'Record the exact 40-character deployed source revision.' }
$clientUrl = AssertPublicAzureUrl $manifest.clientUrl
$seen = @{}
$services = @($manifest.services)
if ($services.Count -ne $expected.Count) { throw 'Classify all seven API services in the manifest.' }
# Validate every target before issuing any request.
$targets = foreach ($service in $services) {
    $name = [string]$service.name
    if (-not $expected.Contains($name) -or $seen.ContainsKey($name)) { throw 'Service names must be unique members of the documented seven-service inventory.' }
    $seen[$name] = $true
    if ($service.ingress -notin @('external','internal')) { throw 'Each service must declare external or internal ingress.' }
    if ($service.ingress -eq 'internal') {
        if ($service.baseUrl) { throw 'Internal services must not supply a public URL.' }
        [pscustomobject]@{ name=$name; ingress='internal'; baseUrl=$null }
    } else {
        [pscustomobject]@{ name=$name; ingress='external'; baseUrl=(AssertPublicAzureUrl $service.baseUrl) }
    }
}
$checks = [System.Collections.Generic.List[object]]::new()
function InvokeProbe([string]$Name, [string]$Url, [string]$Path, [bool]$ValidateBody) {
    $status = 0
    $failure = $null
    try {
        # No bearer token, cookie or redirect-following is used for public probes.
        $response = Invoke-WebRequest -Uri "$Url$Path" -MaximumRedirection 0 -SkipHttpErrorCheck -TimeoutSec $TimeoutSeconds -ErrorAction Stop
        $status = [int]$response.StatusCode
        if ($status -ne 200) { $failure = 'unexpected_http_status' }
        elseif ($ValidateBody) {
            $body = $response.Content | ConvertFrom-Json
            if ($body.service -cne $expected[$Name] -or $body.status -cne 'ok') { $failure = 'unexpected_health_body' }
        }
    } catch {
        if ($_.Exception.Response) { $status = [int]$_.Exception.Response.StatusCode }
        $failure = 'request_or_json_failure'
    }
    $checks.Add([pscustomobject]@{ resource=$Name; url="$Url$Path"; outcome=$(if ($failure) {'failed'} else {'passed'}); status=$status; error=$failure })
}
InvokeProbe 'client' $clientUrl '/' $false
foreach ($target in $targets) {
    if ($target.ingress -eq 'internal') {
        $checks.Add([pscustomobject]@{ resource=$target.name; url=$null; outcome='unexecuted'; status=$null; error='internal_ingress_requires_separate_operator_verification' })
    } else {
        InvokeProbe $target.name $target.baseUrl '/health' $true
        InvokeProbe $target.name $target.baseUrl '/alive' $true
    }
}
$summary = [pscustomobject]@{
    capturedAtUtc=[DateTime]::UtcNow.ToString('o'); sourceRevision=$manifest.sourceRevision
    passed=@($checks | Where-Object outcome -eq 'passed').Count
    failed=@($checks | Where-Object outcome -eq 'failed').Count
    skipped=0
    unexecuted=@($checks | Where-Object outcome -eq 'unexecuted').Count
    limits='Public HTTP host-probe smoke only. Not authentication, database readiness, private ingress isolation, image persistence, registry inventory or full deployed journey verification.'
    checks=@($checks)
}
$parent = Split-Path $outputFull -Parent
New-Item -ItemType Directory -Path $parent -Force | Out-Null
$summary | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $outputFull
Write-Output "Public deployment smoke: $($summary.passed) passed, $($summary.failed) failed, 0 skipped, $($summary.unexecuted) internal checks unexecuted."
if ($summary.failed -gt 0) { throw 'Public deployment smoke failed; inspect the sanitized result file.' }
