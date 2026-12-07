param([string]$EvidenceDirectory = 'evidence/day01')
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot
$testRun = [Guid]::NewGuid().ToString('N')
$containerId = $null
$previousConnection = $env:EXPIRY_TEST_MONGO
$testExit = 1
Push-Location $repo
try {
    $containerId = (& docker run --detach --rm --label "massage.expiry.test=$testRun" --publish '127.0.0.1::27017' mongo:8.0 --bind_ip_all).Trim()
    if ($LASTEXITCODE -ne 0 -or $containerId -notmatch '^[a-f0-9]{64}$') { throw 'Cannot start disposable test MongoDB.' }
    $ready = $false
    for ($attempt = 0; $attempt -lt 40; $attempt++) {
        & docker exec $containerId mongosh --quiet --eval 'quit(db.adminCommand({ping:1}).ok === 1 ? 0 : 1)' *> $null
        if ($LASTEXITCODE -eq 0) { $ready = $true; break }
        Start-Sleep -Seconds 1
    }
    if (!$ready) { throw 'Test MongoDB did not become ready.' }
    $binding = (& docker port $containerId '27017/tcp').Trim()
    if ($binding -notmatch '^127\.0\.0\.1:(\d+)$') { throw 'Unexpected test MongoDB port binding.' }
    $env:EXPIRY_TEST_MONGO = "mongodb://127.0.0.1:$($Matches[1])/?serverSelectionTimeoutMS=5000"
    $testOutput = & dotnet run --project tests/MassageProject.ExpiryTests/MassageProject.ExpiryTests.csproj -c Release 2>&1
    $testExit = $LASTEXITCODE
    $testOutput | ForEach-Object { Write-Output $_ }
    if ($EvidenceDirectory) {
        $folder = [System.IO.Path]::GetFullPath((Join-Path $repo $EvidenceDirectory))
        [System.IO.Directory]::CreateDirectory($folder) | Out-Null
        $utf8 = [System.Text.UTF8Encoding]::new($false)
        [System.IO.File]::WriteAllText((Join-Path $folder 'appointment-expiry.log'), (($testOutput | ForEach-Object { "$_" }) -join "`n") + "`n", $utf8)
        $files = @('backend/Program.cs','backend/Models/Appointment.cs','backend/Services/AppointmentService.cs',
            'backend/Services/AppointmentExpiryProcessor.cs','backend/Services/AppointmentExpiryWorker.cs',
            'backend/Settings/AppointmentExpirySettings.cs','tests/MassageProject.ExpiryTests/Program.cs',
            'tests/MassageProject.ExpiryTests/MassageProject.ExpiryTests.csproj','scripts/Test-AppointmentExpiry.ps1')
        $hashes = [ordered]@{}
        foreach ($file in $files) { $hashes[$file] = (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash.ToLowerInvariant() }
        $result = [ordered]@{
            timeUtc = [DateTime]::UtcNow.ToString('o')
            command = 'pwsh -File scripts/Test-AppointmentExpiry.ps1'
            passed = ($testExit -eq 0)
            dotnetSdk = (& dotnet --version).Trim()
            mongoImage = (& docker image inspect mongo:8.0 --format '{{index .RepoDigests 0}}').Trim()
            sourceHashes = $hashes
        }
        [System.IO.File]::WriteAllText((Join-Path $folder 'appointment-expiry.json'), ($result | ConvertTo-Json -Depth 5) + "`n", $utf8)
    }
}
finally {
    $env:EXPIRY_TEST_MONGO = $previousConnection
    if ($containerId -match '^[a-f0-9]{64}$') {
        $actualOwner = (& docker inspect --format '{{index .Config.Labels "massage.expiry.test"}}' $containerId).Trim()
        if ($LASTEXITCODE -eq 0 -and $actualOwner -eq $testRun) {
            & docker rm --force --volumes $containerId | Out-Null
        }
    }
    Pop-Location
}
if ($testExit -ne 0) { throw "Appointment expiry checks failed (exit $testExit)." }
