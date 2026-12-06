#requires -Version 7.0
# Local-only disposable PostgreSQL verification. Build the solution first; no cloud resources or hosted credentials are used.
$ErrorActionPreference='Stop'
$env:PATH='C:/Program Files/Docker/Docker/resources/bin;'+$env:PATH
$taskRoot=Split-Path $PSScriptRoot -Parent
$taskArtifacts=Join-Path $taskRoot '.artifacts'
New-Item -ItemType Directory -Path $taskArtifacts -Force | Out-Null
$taskTls=Join-Path $taskArtifacts ('postgres-tls-'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $taskTls | Out-Null
$taskHash=[Security.Cryptography.HashAlgorithmName]::SHA256
$taskPadding=[Security.Cryptography.RSASignaturePadding]::Pkcs1
$taskRootKey=[Security.Cryptography.RSA]::Create(2048)
$taskRootRequest=[Security.Cryptography.X509Certificates.CertificateRequest]::new('CN=WebIII isolated test CA',$taskRootKey,$taskHash,$taskPadding)
$taskRootRequest.CertificateExtensions.Add([Security.Cryptography.X509Certificates.X509BasicConstraintsExtension]::new($true,$false,0,$true))
$taskRootRequest.CertificateExtensions.Add([Security.Cryptography.X509Certificates.X509KeyUsageExtension]::new([Security.Cryptography.X509Certificates.X509KeyUsageFlags]::KeyCertSign,$true))
$taskCa=$taskRootRequest.CreateSelfSigned([DateTimeOffset]::UtcNow.AddHours(-1),[DateTimeOffset]::UtcNow.AddDays(2))
$taskKey=[Security.Cryptography.RSA]::Create(2048)
$taskRequest=[Security.Cryptography.X509Certificates.CertificateRequest]::new('CN=localhost',$taskKey,$taskHash,$taskPadding)
$taskSan=[Security.Cryptography.X509Certificates.SubjectAlternativeNameBuilder]::new()
$taskSan.AddDnsName('localhost');$taskSan.AddIpAddress([Net.IPAddress]::Loopback)
$taskRequest.CertificateExtensions.Add($taskSan.Build())
$taskRequest.CertificateExtensions.Add([Security.Cryptography.X509Certificates.X509BasicConstraintsExtension]::new($false,$false,0,$true))
$taskOids=[Security.Cryptography.OidCollection]::new();$null=$taskOids.Add([Security.Cryptography.Oid]::new('1.3.6.1.5.5.7.3.1'))
$taskRequest.CertificateExtensions.Add([Security.Cryptography.X509Certificates.X509EnhancedKeyUsageExtension]::new($taskOids,$true))
$taskLeaf=$taskRequest.Create($taskCa,[DateTimeOffset]::UtcNow.AddMinutes(-30),[DateTimeOffset]::UtcNow.AddDays(1),[Security.Cryptography.RandomNumberGenerator]::GetBytes(16))
$taskCa.ExportCertificatePem() | Set-Content (Join-Path $taskTls 'ca.crt')
$taskLeaf.ExportCertificatePem() | Set-Content (Join-Path $taskTls 'server.crt')
$taskKey.ExportPkcs8PrivateKeyPem() | Set-Content (Join-Path $taskTls 'server.key')
$taskPassword=[Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(24))
$taskReaderPassword=[Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(24))
$env:POSTGRES_PASSWORD=$taskPassword
$taskContainer=$null
try {
    $taskContainer= docker run -d --rm --label webiii.task=isolated-m5-tests -p 127.0.0.1::5432 --env POSTGRES_PASSWORD --mount "type=bind,source=$taskTls,target=/certs,readonly" --entrypoint bash postgres:17 -c 'cp /certs/server.crt /tmp/server.crt; cp /certs/server.key /tmp/server.key; chown postgres:postgres /tmp/server.crt /tmp/server.key; chmod 600 /tmp/server.key; exec docker-entrypoint.sh postgres -c ssl=on -c ssl_cert_file=/tmp/server.crt -c ssl_key_file=/tmp/server.key'
    if ($LASTEXITCODE -ne 0 -or $taskContainer -notmatch '^[0-9a-f]{64}$') { throw 'Isolated PostgreSQL startup failed.' }
    $taskReady=$false
    for($taskAttempt=0;$taskAttempt -lt 30;$taskAttempt++) {
        docker exec $taskContainer pg_isready -U postgres *> $null
        if ($LASTEXITCODE -eq 0) {$taskReady=$true;break}
        Start-Sleep -Seconds 1
    }
    if (-not $taskReady) { throw 'Isolated PostgreSQL did not become ready.' }
    $taskSql=@"
CREATE DATABASE clubs_test_codex;
CREATE DATABASE events_test_codex;
CREATE DATABASE feedback_test_codex;
CREATE ROLE feedback_reader NOLOGIN;
CREATE ROLE feedback_test_reader LOGIN PASSWORD '$taskReaderPassword' NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS;
GRANT feedback_reader TO feedback_test_reader;
"@
    $taskSql | docker exec -i $taskContainer psql -U postgres -v ON_ERROR_STOP=1 *> $null
    if ($LASTEXITCODE -ne 0) {throw 'Isolated database/reader setup failed.'}
    $taskPort=(docker port $taskContainer 5432/tcp).Split(':')[-1]
    $taskCommon="Host=127.0.0.1;Port=$taskPort;SSL Mode=VerifyFull;Root Certificate=$(Join-Path $taskTls 'ca.crt')"
    $env:CLUBS_TEST_CONNECTION="$taskCommon;Database=clubs_test_codex;Username=postgres;Password=$taskPassword"
    $env:EVENTS_TEST_CONNECTION="$taskCommon;Database=events_test_codex;Username=postgres;Password=$taskPassword"
    $env:FEEDBACK_TEST_ADMIN_CONNECTION="$taskCommon;Database=feedback_test_codex;Username=postgres;Password=$taskPassword"
    $env:FEEDBACK_TEST_READER_CONNECTION="$taskCommon;Database=feedback_test_codex;Username=feedback_test_reader;Password=$taskReaderPassword"
    Push-Location $taskRoot
    try {
        dotnet test ClubEvents.slnx --no-build --nologo *> .artifacts/postgres-full-tests.txt
        $taskExit=$LASTEXITCODE
        $taskTotals=@{passed=0;failed=0;skipped=0}
        Get-Content .artifacts/postgres-full-tests.txt | ForEach-Object {
            if ($_ -match 'Failed:\s+(\d+), Passed:\s+(\d+), Skipped:\s+(\d+)') {
                $taskTotals.failed += [int]$Matches[1];$taskTotals.passed += [int]$Matches[2];$taskTotals.skipped += [int]$Matches[3]
            }
        }
        $taskTotals | ConvertTo-Json | Tee-Object .artifacts/postgres-test-totals.json
        if ($taskExit -ne 0) {throw 'Database-enabled suite failed; inspect the private local test log.'}
    } finally {Pop-Location}
} finally {
    foreach($taskEnv in @('POSTGRES_PASSWORD','CLUBS_TEST_CONNECTION','EVENTS_TEST_CONNECTION','FEEDBACK_TEST_ADMIN_CONNECTION','FEEDBACK_TEST_READER_CONNECTION')) {Remove-Item -LiteralPath "Env:$taskEnv" -ErrorAction SilentlyContinue}
    if ($taskContainer -match '^[0-9a-f]{64}$') {
        $taskLabel=docker inspect --format '{{index .Config.Labels "webiii.task"}}' $taskContainer
        if ($taskLabel -eq 'isolated-m5-tests') {docker rm -f $taskContainer *> $null}
    }
    foreach($taskFile in @('ca.crt','server.crt','server.key')) {Remove-Item -LiteralPath (Join-Path $taskTls $taskFile) -ErrorAction SilentlyContinue}
    [IO.Directory]::Delete($taskTls)
    $taskLeaf.Dispose();$taskCa.Dispose();$taskRootKey.Dispose();$taskKey.Dispose()
}
