param(
    [Parameter(Mandatory)][ValidateSet('backend','frontend','database')][string]$Service,
    [Parameter(Mandatory)][string]$Image,
    [string]$EvidenceDirectory = 'evidence/ci/images'
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$scanner = 'aquasec/trivy:0.77.0@sha256:6c905f47039ccead7e05e9c452b9a880e02d5a410d7eb6b70fa71fd9f7f54a36'
$folder = [IO.Path]::GetFullPath((Join-Path $root $EvidenceDirectory))
[IO.Directory]::CreateDirectory($folder) | Out-Null
Push-Location $root
try {
    $version = $Image.Split(':')[-1]
    $buildArguments = @('build', '--pull', '--tag', $Image,
        '--label', 'org.opencontainers.image.source=https://github.com/raczviktor95/massage-project',
        '--label', "org.opencontainers.image.version=$version")
    if ($Service -eq 'backend') { $buildArguments += @('--build-arg', "APP_RELEASE=$version") }
    $buildArguments += "./$Service"
    & docker @buildArguments
    if ($LASTEXITCODE) { throw 'Image build failed' }
    $identity = & docker image inspect $Image --format '{{json .}}' | ConvertFrom-Json
    $identity | Select-Object Id,RepoTags,Created | ConvertTo-Json -Depth 3 |
        Set-Content (Join-Path $folder "$Service-image.json") -Encoding utf8
    # Scan immutable local identity so the report and SBOM cover the same image.
    foreach ($format in @('json','cyclonedx')) {
        $file = if ($format -eq 'json') { "$Service-vulnerabilities.json" } else { "$Service-sbom.cdx.json" }
        & docker run --rm -v /var/run/docker.sock:/var/run/docker.sock -v "${folder}:/out" $scanner image --cache-dir /out/.trivy-cache --scanners vuln --format $format --output "/out/$file" $identity.Id
        if ($LASTEXITCODE) { throw "Trivy $format failed" }
    }
    if ($Service -eq 'frontend') {
        $sourceBom = & npm sbom --sbom-format cyclonedx --package-lock-only --omit=dev --prefix frontend
        if ($LASTEXITCODE) { throw 'Frontend source SBOM generation failed' }
        $sourceBom | Set-Content (Join-Path $folder 'frontend-source-sbom.cdx.json') -Encoding utf8
        @{ lockfileSha256 = (Get-FileHash frontend/package-lock.json -Algorithm SHA256).Hash.ToLowerInvariant(); imageId = $identity.Id } |
            ConvertTo-Json | Set-Content (Join-Path $folder 'frontend-source-identity.json') -Encoding utf8
    }
    $report = Get-Content (Join-Path $folder "$Service-vulnerabilities.json") -Raw | ConvertFrom-Json
    $sbom = Get-Content (Join-Path $folder "$Service-sbom.cdx.json") -Raw | ConvertFrom-Json
    if ($report.Metadata.ImageID -ne $identity.Id) { throw 'Image identity does not match vulnerability report' }
    if ($sbom.bomFormat -ne 'CycloneDX' -or !$sbom.components) { throw 'Missing SBOM inventory' }
    $blocked = @($report.Results | ForEach-Object { $_.Vulnerabilities } |
        Where-Object { $_ -and $_.Severity -in @('HIGH','CRITICAL') })
    if ($blocked.Count) {
        $blocked | Select-Object VulnerabilityID,PkgName,InstalledVersion,FixedVersion,Severity | Format-Table
        throw "$Service release blocked by $($blocked.Count) HIGH/CRITICAL vulnerabilities."
    }
    Write-Output "PASS $Service image scan and CycloneDX SBOM"
}
finally { Pop-Location }
