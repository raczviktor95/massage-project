param([string]$Directory,[string]$EvidenceDirectory='evidence/ci/secrets')
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
. (Join-Path $root 'tooling/Gitleaks.ps1')
$scanner=Initialize-Gitleaks
$config=Join-Path $root '.gitleaks.toml'
$private=Join-Path $root ('.local/secret-check-' + [guid]::NewGuid().ToString('N'))
$control=Join-Path $private 'control'
$controlEvidence=Join-Path $control 'evidence/day99'
[IO.Directory]::CreateDirectory($controlEvidence) | Out-Null
# Unissued random value, never a real credential. Ensures the exception does not skip evidence files.
@{api_key=[Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(32)).ToLowerInvariant()} | ConvertTo-Json | Set-Content (Join-Path $controlEvidence 'source-hashes.json')
& git -C $control init -q
if($LASTEXITCODE){throw 'Cannot initialize secret scanner control'}
& git -C $control add --all
if($LASTEXITCODE){throw 'Cannot index secret scanner control'}
& $scanner dir $control --config $config --redact=100 --no-banner --report-format json --report-path (Join-Path $private 'control.json') *> (Join-Path $private 'control.txt')
if($LASTEXITCODE -ne 1){throw 'Secret detector positive control failed'}
$arguments=if($Directory){@('dir',[IO.Path]::GetFullPath($Directory))}else{@('git',$root,'--log-opts=--all')}
& $scanner @arguments --config $config --redact=100 --no-banner --report-format json --report-path (Join-Path $private 'report.json') *> (Join-Path $private 'console.txt')
$exitCode=$LASTEXITCODE
if($exitCode -gt 1){throw "Secret scanner did not complete; see $private"}
$findings=@(Get-Content (Join-Path $private 'report.json') -Raw | ConvertFrom-Json)
$output=Join-Path $root $EvidenceDirectory
[IO.Directory]::CreateDirectory($output) | Out-Null
$name=if($Directory){'files'}else{'history'}
@{checkedUtc=[datetime]::UtcNow.ToString('o');tool='Gitleaks';version='8.30.1';scope=$name;positiveControlDetected=$true;findings=$findings.Count;locations=@($findings | Select-Object RuleID,File,StartLine,Commit);passed=($exitCode -eq 0)} | ConvertTo-Json -Depth 6 | Set-Content (Join-Path $output "secret-$name-summary.json")
if($exitCode -or $findings.Count){throw "Secret scan blocked by $($findings.Count) findings; inspect the local redacted report in $private"}
Write-Output "PASS $name secret scan and synthetic positive control"
