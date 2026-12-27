# Builds "RBI Season.exe" with the C# compiler that is part of Windows. Nothing needs to be installed.
# Run:  powershell -ExecutionPolicy Bypass -File build.ps1
param([string]$Out = (Join-Path $PSScriptRoot 'RBI Season.exe'))
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { Write-Error 'The .NET Framework 4 compiler was not found.'; exit 1 }
$src = Join-Path $PSScriptRoot 'src'
& $csc /nologo /target:winexe /optimize+ /platform:x64 /unsafe /nowarn:0649 "/out:$Out" "/win32icon:$src\app.ico" /r:System.Drawing.dll /r:System.Windows.Forms.dll "$src\Nes\*.cs" "$src\Game\*.cs" "$src\Net\*.cs" "$src\App\*.cs" "$src\Parks\*.cs"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Write-Host "Built $Out"
