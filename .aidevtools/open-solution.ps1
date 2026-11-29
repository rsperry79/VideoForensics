# Starts Visual Studio on a solution. Runs elevated through the Script Helper broker, so it checks its own hash first:
# the pin in <repo>\.aidevtools\open-solution.sha256 must match <repo>\.aidevtools\open-solution.ps1, or it refuses to run.
# The repo is the folder that holds the solution.
param([Parameter(Mandatory)][string]$Solution)

$repo = Split-Path -Parent (Resolve-Path -LiteralPath $Solution).Path
$self = Join-Path $repo '.aidevtools\open-solution.ps1'
$pinFile = Join-Path $repo '.aidevtools\open-solution.sha256'
if (-not (Test-Path -LiteralPath $pinFile)) { Write-Error 'No pin file for open-solution.ps1.'; exit 1 }
$actual = (Get-FileHash -Algorithm SHA256 -LiteralPath $self).Hash
if ((Get-Content -LiteralPath $pinFile -Raw).Trim() -ne $actual) { Write-Error "open-solution.ps1 hash $actual does not match its pin."; exit 1 }

$candidates = @(
    'C:\Program Files\Microsoft Visual Studio\18\Community\Common7\IDE\devenv.exe',
    'C:\Program Files\Microsoft Visual Studio\18\Insiders\Common7\IDE\devenv.exe'
)
$devenv = $candidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $devenv) { Write-Error 'devenv not found'; exit 1 }
Start-Process -FilePath $devenv -ArgumentList "`"$Solution`""
