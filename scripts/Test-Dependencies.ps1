param([string]$EvidenceDirectory = 'evidence/ci/dependencies')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$folder = [IO.Path]::GetFullPath((Join-Path $root $EvidenceDirectory))
[IO.Directory]::CreateDirectory($folder) | Out-Null
Push-Location $root
try {
    $npmOutput = & npm audit --json --prefix frontend
    $npmExit = $LASTEXITCODE
    $npmOutput | Set-Content (Join-Path $folder 'npm-audit.json') -Encoding utf8
    $npmResult = ($npmOutput -join "`n") | ConvertFrom-Json
    if ($npmExit -gt 1 -or $npmResult.error -or !$npmResult.metadata) { throw 'npm audit did not complete' }
    $dotnetOutput = & dotnet list backend/MassageProject.Api.csproj package --vulnerable --include-transitive --format json
    if ($LASTEXITCODE) { throw 'NuGet audit did not complete' }
    $dotnetOutput | Set-Content (Join-Path $folder 'nuget-audit.json') -Encoding utf8
    $dotnetResult = ($dotnetOutput -join "`n") | ConvertFrom-Json
    if (!$dotnetResult.projects) { throw 'Missing NuGet audit projects' }
    $blocked = @($dotnetResult.projects | ForEach-Object { $_.frameworks } |
        ForEach-Object { @($_.topLevelPackages) + @($_.transitivePackages) } |
        ForEach-Object { $_.vulnerabilities } | Where-Object { $_ -and $_.severity -in @('High','Critical') })
    if ($npmResult.metadata.vulnerabilities.high -gt 0 -or $npmResult.metadata.vulnerabilities.critical -gt 0 -or $blocked.Count) {
        throw 'Dependency gate failed: HIGH/CRITICAL vulnerabilities remain.'
    }
    Write-Output 'PASS npm and NuGet dependency gate'
}
finally { Pop-Location }
