param([string]$Version = ("local-" + [datetime]::UtcNow.ToString('yyyyMMddHHmmss')))
$ErrorActionPreference = 'Stop'
if ($Version -notmatch '^[a-zA-Z0-9][a-zA-Z0-9_.-]{0,80}$') { throw 'Invalid local image version' }
$root = Split-Path $PSScriptRoot
$relative = "evidence/ci/local-release/$Version"
$folder = Join-Path $root $relative
if (Test-Path -LiteralPath $folder) { throw 'Version already exists. Choose a new local version.' }
$sourceHashes = [ordered]@{}
$files = & git -C $root --git-dir=.git --work-tree=. ls-files --cached --others --exclude-standard -- backend frontend database
if ($LASTEXITCODE) { throw 'Cannot identify build source files' }
foreach ($file in ($files | Sort-Object -Unique)) {
    $path = Join-Path $root $file
    if (Test-Path -LiteralPath $path -PathType Leaf) {
        $sourceHashes[$file] = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()
    }
}
$components = [ordered]@{}
$approved = $true
foreach ($service in 'backend','frontend','database') {
    $image = "massage-${service}:$Version"
    $passed = $true
    try {
        & (Join-Path $PSScriptRoot 'Test-ContainerImage.ps1') -Service $service -Image $image -EvidenceDirectory $relative
    } catch {
        $passed = $false
        $approved = $false
        Write-Warning $_.Exception.Message
    }
    $identity = Get-Content (Join-Path $folder "$service-image.json") -Raw | ConvertFrom-Json
    $components[$service] = @{ tag=$image; id=$identity.Id; securityGatePassed=$passed }
}
$manifest = [ordered]@{ version=$Version; createdUtc=[datetime]::UtcNow.ToString('o'); components=$components; sourceHashes=$sourceHashes; approved=$approved }
$manifest | ConvertTo-Json -Depth 5 | Set-Content (Join-Path $folder 'release.json') -Encoding utf8
if (!$approved) { throw 'Local images and reports saved; release remains blocked. See release.json.' }
$lines = @('services:')
foreach ($service in $components.Keys) {
    $lines += "  ${service}:"
    $lines += '    build: !reset null'
    $lines += "    image: $($components[$service].id)"
}
$lines | Set-Content (Join-Path $folder 'compose.images.yml') -Encoding utf8
Write-Output "PASS local release $Version; manifest: $folder/release.json"
