param([string]$EvidenceDirectory = 'evidence/day01')
# Requires PowerShell 7, Git and Docker Compose 2.24.4+.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$project = 'massage-check-' + [guid]::NewGuid().ToString('N')
$snapshot = Join-Path ([IO.Path]::GetTempPath()) $project
$evidence = [ordered]@{ project = $project; startedUtc = [datetime]::UtcNow.ToString('o') }
function Compose {
    & docker compose -p $project -f docker-compose.yml -f compose.check.yml @args
    if ($LASTEXITCODE) { throw "Compose failed: $args" }
}
function Endpoint($service, $port) {
    'http://' + (Compose port $service $port).Trim()
}
function AwaitStatus($url, $expected) {
    $deadline = [datetime]::UtcNow.AddSeconds(120)
    do {
        try {
            $result = Invoke-WebRequest $url -SkipHttpErrorCheck -TimeoutSec 6
            if ($result.StatusCode -eq $expected) { return [int]$result.StatusCode }
        } catch { }
        Start-Sleep 1
    } while ([datetime]::UtcNow -lt $deadline)
    throw "Timeout waiting for HTTP $expected at $url"
}
function PostJson($path,$body,$headers = @{}) {
    Invoke-RestMethod "$web/api/$path" -Method Post -ContentType application/json -Headers $headers -Body ($body | ConvertTo-Json)
}
function Login($email,$password) {
    $login = PostJson 'auth/login' @{email=$email; password=$password}
    @{Authorization="Bearer $($login.token)"}
}

# Copy only repository build inputs (including current uncommitted sources), excluding local build output.
New-Item $snapshot -ItemType Directory | Out-Null
Push-Location $root
try {
    $files = git ls-files --cached --others --exclude-standard -- backend frontend database docker-compose.yml compose.check.yml
    if ($LASTEXITCODE -ne 0 -or !$files) { throw 'Cannot enumerate clean build inputs' }
    foreach ($file in $files) {
        if (!(Test-Path -LiteralPath $file -PathType Leaf)) { continue }
        $dest = Join-Path $snapshot $file
        [IO.Directory]::CreateDirectory((Split-Path $dest)) | Out-Null
        Copy-Item -LiteralPath $file -Destination $dest
    }
} finally { Pop-Location }

& (Join-Path $root 'scripts/Initialize-LocalSecrets.ps1') -Directory (Join-Path $snapshot '.secrets')

Push-Location $snapshot
try {
    $cfg = (Compose config --format json) -join "`n" | ConvertFrom-Json
    foreach ($svc in $cfg.services.PSObject.Properties.Value) {
        if ($svc.container_name) { throw 'Test isolation requires generated container names' }
    }
    if ($cfg.volumes.mongo_data.name -ne "${project}_mongo_data") { throw 'Unexpected test volume' }
    $existing = docker volume ls --format '{{.Name}}'
    if ($LASTEXITCODE -or $existing -contains $cfg.volumes.mongo_data.name) { throw 'Fresh volume required' }
    $owned = $true
    Compose up -d --build
    $api = Endpoint backend 5000
    $web = Endpoint frontend 80
    $evidence.frontend = AwaitStatus $web 200
    $evidence.readyBefore = AwaitStatus "$api/readyz" 200
    $proxyReady = Invoke-RestMethod "$web/readyz"
    if ($proxyReady.status -ne 'ready') { throw 'Frontend readiness must proxy the API JSON, not serve SPA HTML' }
    $evidence.frontendReadiness = $proxyReady.status
    $masseur = Login 'masszor@example.com' 'Masszor123!'
    $guest = Login 'customer@example.com' 'Customer123!'
    $types = Invoke-RestMethod "$web/api/massage-types/mine" -Headers $masseur
    $type = $types | Select-Object -First 1
    $start = [datetime]::UtcNow.Date.AddDays(10).AddHours(10)
    $slot = PostJson availability @{startTime=$start.ToString('o'); endTime=$start.AddHours(3).ToString('o')} $masseur
    $booking = PostJson appointments @{startTime=$start.ToString('o'); masseurId=$slot.masseurId; massageTypeId=$type.id} $guest
    if (!$booking.id -or $booking.status -ne 'pending') { throw 'Booking was not created' }
    $evidence.bookingBefore = $booking.id
    $evidence.containerBefore = Compose ps -q database
    Compose stop database
    $evidence.liveDuringOutage = AwaitStatus "$api/healthz" 200
    $evidence.readyDuringOutage = AwaitStatus "$api/readyz" 503
    Compose start database
    $evidence.readyAfterRecovery = AwaitStatus "$api/readyz" 200
    Compose down
    Compose up -d --build
    $web = Endpoint frontend 80
    $evidence.readyAfterRebuild = AwaitStatus "$(Endpoint backend 5000)/readyz" 200
    $guest = Login 'customer@example.com' 'Customer123!'
    $after = Invoke-RestMethod "$web/api/appointments/$($booking.id)" -Headers $guest
    foreach ($field in 'id','customerId','masseurId','massageTypeId','startTime','endTime','status') {
        if ($after.$field -ne $booking.$field) { throw "Booking mismatch: $field" }
    }
    $evidence.bookingAfter = $after.id
    $evidence.containerAfter = Compose ps -q database
    if ($evidence.containerBefore -eq $evidence.containerAfter) { throw 'Database container was not recreated' }
    $evidence.volume = $cfg.volumes.mongo_data.name
    $evidence.passed = $true
    $folder = Join-Path $root $EvidenceDirectory
    [IO.Directory]::CreateDirectory($folder) | Out-Null
    $evidence | ConvertTo-Json | Set-Content (Join-Path $folder 'compose-recovery.json') -Encoding utf8
    Write-Output 'PASS clean startup, authenticated booking, outage, recovery and booking persistence'
} finally {
    try { if ($owned) { Compose down -v --rmi local } }
    finally {
        Pop-Location
        $expected = [IO.Path]::GetFullPath((Join-Path ([IO.Path]::GetTempPath()) $project))
        if ((Resolve-Path -LiteralPath $snapshot).Path -eq $expected -and $project -match '^massage-check-[0-9a-f]{32}$') {
            Remove-Item -LiteralPath $expected -Recurse -Force
        }
    }
}
