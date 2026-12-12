$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
. (Join-Path $root 'tooling/LabTools.ps1')
Assert-LabOwner
$services = @{prometheus=19090;grafana=13000}
$processes = @()
foreach ($service in $services.Keys) {
    $port = $services[$service]
    $target = if ($service -eq 'prometheus') { 9090 } else { 3000 }
    $record = Join-Path $root ".local/forward-$service.json"
    $forwardArguments = "--kubeconfig `"$script:LabConfig`" --context kind-$script:LabCluster -n monitoring port-forward service/$service ${port}:$target --address 127.0.0.1"
    if (Test-Path $record) {
        $previous = Get-Content $record -Raw | ConvertFrom-Json
        $existing = Get-Process -Id $previous.processId -ErrorAction SilentlyContinue
        if ($existing -and $existing.Path -eq (Get-LabTool kubectl) -and $existing.StartTime.ToUniversalTime().Ticks -eq ([datetime]$previous.startedUtc).ToUniversalTime().Ticks) {
            Write-Output "Already forwarding $service at http://localhost:$port"
            continue
        }
    }
    $options = @{FilePath=(Get-LabTool kubectl);ArgumentList=$forwardArguments;PassThru=$true;RedirectStandardOutput=(Join-Path $root ".local/forward-$service.out.txt");RedirectStandardError=(Join-Path $root ".local/forward-$service.err.txt")}
    if ($IsWindows) { $options.WindowStyle = 'Hidden' }
    $process = Start-Process @options
    @{processId=$process.Id;startedUtc=$process.StartTime.ToUniversalTime().ToString('o');service=$service;port=$port} | ConvertTo-Json | Set-Content $record
    $processes += $process
    Write-Output "$service available at http://localhost:$port"
}
Start-Sleep 2
foreach ($process in $processes) { if ($process.HasExited) { throw 'Port forward exited. Check .local/forward-*.err.txt for a port conflict.' } }
