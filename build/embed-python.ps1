# Assemble embedded Python: minimal runtime + wx4 deps, from the dev Python env.
# Output to build\_python\, consumed by publish.ps1 as the release "python\" dir.
# Usage: run from project root:  .\build\embed-python.ps1
$ErrorActionPreference = 'Stop'

$Root = Split-Path -Parent $PSScriptRoot
$OutDir = Join-Path $Root 'build\_python'
$SrcPy = 'C:\Users\Administrator\.workbuddy\binaries\python\versions\3.13.12'

if (-not (Test-Path $SrcPy)) {
    Write-Host "Dev Python not found: $SrcPy" -ForegroundColor Red
    Write-Host "Point this script at a Python root (python.exe / Lib / DLLs / *.dll)." -ForegroundColor Yellow
    exit 1
}

Write-Host "=== 1/3 copy runtime core ===" -ForegroundColor Cyan
if (Test-Path $OutDir) { Remove-Item $OutDir -Recurse -Force }
New-Item -ItemType Directory -Path $OutDir -Force | Out-Null

foreach ($f in @('python.exe', 'python313.dll', 'python3.dll', 'vcruntime140.dll', 'vcruntime140_1.dll', 'LICENSE.txt')) {
    $src = Join-Path $SrcPy $f
    if (Test-Path $src) { Copy-Item $src $OutDir -Force }
}

Copy-Item (Join-Path $SrcPy 'DLLs') $OutDir -Recurse -Force
Copy-Item (Join-Path $SrcPy 'Lib') (Join-Path $OutDir 'Lib') -Recurse -Force

Write-Host "=== 2/3 trim site-packages (psutil + Cryptodome only) ===" -ForegroundColor Cyan
$Sp = Join-Path $OutDir 'Lib\site-packages'
if (Test-Path $Sp) { Remove-Item $Sp -Recurse -Force }
New-Item -ItemType Directory -Path $Sp -Force | Out-Null

$SrcSp = Join-Path $SrcPy 'Lib\site-packages'

if (Test-Path (Join-Path $SrcSp 'psutil')) {
    Copy-Item (Join-Path $SrcSp 'psutil') $Sp -Recurse -Force
}
if (Test-Path (Join-Path $SrcSp 'Cryptodome')) {
    Copy-Item (Join-Path $SrcSp 'Cryptodome') $Sp -Recurse -Force
}

Write-Host "=== 3/3 verify ===" -ForegroundColor Cyan
$PyExe = Join-Path $OutDir 'python.exe'
& $PyExe --version
& $PyExe -c "import psutil, Cryptodome; print('psutil', psutil.__version__); print('Cryptodome OK')"

$size = (Get-ChildItem $OutDir -Recurse | Measure-Object -Property Length -Sum).Sum
Write-Host ''
Write-Host ("Embedded Python ready: {0:N1} MB" -f ($size / 1MB)) -ForegroundColor Green
Write-Host "Output dir: $OutDir"
