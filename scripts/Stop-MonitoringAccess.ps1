$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
. (Join-Path $root 'tooling/LabTools.ps1')
foreach ($service in 'prometheus','grafana') {
    $record = Join-Path $root ".local/forward-$service.json"
    if (!(Test-Path $record)) { continue }
    $previous = Get-Content $record -Raw | ConvertFrom-Json
    $process = Get-Process -Id $previous.processId -ErrorAction SilentlyContinue
    if ($process) {
        if ($process.Path -ne (Get-LabTool kubectl) -or $process.StartTime.ToUniversalTime().Ticks -ne ([datetime]$previous.startedUtc).ToUniversalTime().Ticks) { throw 'Port-forward process ownership differs; no process was stopped.' }
        Stop-Process -Id $process.Id
    }
    Remove-Item -LiteralPath $record
    Write-Output "Stopped local $service access; monitoring in Kubernetes is still running."
}
