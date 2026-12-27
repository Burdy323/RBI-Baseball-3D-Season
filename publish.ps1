<#
Sends the game as it stands in this folder to your friends: builds "RBI Season.exe" with the next release number, signs the list of files and puts them on your relay.
Every copy of the game that knows the relay fetches what is new by itself. Your cartridge file, saves, settings and relay.txt are never sent.

  powershell -ExecutionPolicy Bypass -File publish.ps1                      asks what is new, then publishes
  powershell -ExecutionPolicy Bypass -File publish.ps1 -Notes "Text"        the same without the question ("|" between lines)
  powershell -ExecutionPolicy Bypass -File publish.ps1 -KeyOnly             only makes the publishing key (before the relay is set up for updates)

-KeyFile   the secret half of the key. It belongs to your Windows account and is no use on another PC. If it is lost, make a new one with -NewKey; every friend then needs the program by hand once more.
#>
[CmdletBinding(PositionalBinding = $false)]
param([string]$Notes, [switch]$KeyOnly, [switch]$NewKey, [string]$KeyFile = (Join-Path $env:USERPROFILE 'RBI Baseball publishing key\publish.key'))
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version 2; $here = $PSScriptRoot; $plain = New-Object Text.UTF8Encoding($false)
Add-Type -AssemblyName System.Security; Add-Type -AssemblyName System.Net.Http; [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
function Stop-Here([string[]]$Lines) { Write-Host ''; foreach ($l in $Lines) { Write-Host $l -ForegroundColor Yellow }; Write-Host ''; exit 1 }
function Get-Sha([byte[]]$b) { $h = [Security.Cryptography.SHA256]::Create(); try { [BitConverter]::ToString($h.ComputeHash($b)).Replace('-', '').ToLowerInvariant() } finally { $h.Dispose() } }

# ---- the key
$keyCode = Join-Path $here 'src\App\UpdateKey.cs'; $keyRelay = Join-Path $here 'relay\publish-key.txt'; $code = [IO.File]::ReadAllText($keyCode); $known = [regex]::Match($code, 'Modulus = "([^"]*)"').Groups[1].Value
$rsa = New-Object Security.Cryptography.RSACryptoServiceProvider(2048); $rsa.PersistKeyInCsp = $false
if ((Test-Path -LiteralPath $KeyFile) -and -not $NewKey) {
    try { $rsa.ImportCspBlob([Security.Cryptography.ProtectedData]::Unprotect([IO.File]::ReadAllBytes($KeyFile), $null, 'CurrentUser')) } catch { Stop-Here "The key in $KeyFile cannot be opened. It only works for the Windows account that made it." }
} else {
    if ($known -and -not $NewKey) { Stop-Here "The publishing key is missing: $KeyFile", 'Without it your friends'' programs will not take an update from you. If it is really lost, start this script with -NewKey,', 'set up the relay again (relay\setup-relay.ps1) and send every friend the new program by hand once.' }
    if (Test-Path -LiteralPath $KeyFile) { Move-Item -LiteralPath $KeyFile -Destination ($KeyFile + '.' + (Get-Date -Format 'yyyyMMddHHmmss')) }
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $KeyFile) | Out-Null; [IO.File]::WriteAllBytes($KeyFile, [Security.Cryptography.ProtectedData]::Protect($rsa.ExportCspBlob($true), $null, 'CurrentUser')); Write-Host "Made the publishing key: $KeyFile"
}
$public = [Convert]::ToBase64String($rsa.ExportParameters($false).Modulus)
if ($known -and $known -cne $public -and -not $NewKey) { Stop-Here 'The key in the program (src\App\UpdateKey.cs) belongs to another key file. Nothing has been changed.' }
if ($known -cne $public) { [IO.File]::WriteAllText($keyCode, [regex]::Replace($code, 'Modulus = "[^"]*"', "Modulus = `"$public`""), $plain) }
[IO.File]::WriteAllText($keyRelay, $public, $plain)
if ($KeyOnly) { Write-Host 'The key is ready. Now run relay\setup-relay.ps1 once, so that the relay knows it.'; exit 0 }

# ---- what the relay has now
$f = Join-Path $here 'data\relay.txt'; if (-not (Test-Path -LiteralPath $f)) { Stop-Here 'There is no data\relay.txt: set up the relay first (relay\README.md).' }
$p = @(([IO.File]::ReadAllLines($f) | Where-Object { $_.Trim() -and $_.Trim()[0] -ne '#' } | Select-Object -First 1).Trim() -split '\s+'); $site = $p[0].TrimEnd('/') -replace '^ws', 'http'
$web = New-Object Net.Http.HttpClient; $web.Timeout = [TimeSpan]::FromMinutes(15); if ($p.Count -gt 1) { $web.DefaultRequestHeaders.Add('X-Relay-Key', $p[1]) }
function Send-Relay([string]$Method, [string]$Path, $Body) {
    $q = New-Object Net.Http.HttpRequestMessage((New-Object Net.Http.HttpMethod($Method)), "$site$Path"); if ($null -ne $Body) { $q.Content = New-Object Net.Http.ByteArrayContent(, [byte[]]$Body) }
    try { $a = $web.SendAsync($q).GetAwaiter().GetResult(); $t = $a.Content.ReadAsStringAsync().GetAwaiter().GetResult().Trim() } catch { $e = $_.Exception; while ($e.InnerException) { $e = $e.InnerException }; Stop-Here "The relay cannot be reached: $($e.Message)", 'Your friends still have the old version. Start the script again later.' }
    New-Object psobject -Property @{ Status = [int]$a.StatusCode; Text = $t }
}
$a = Send-Relay 'GET' '/update' $null; $live = 0
if ($a.Status -eq 200) { $live = [int][regex]::Match($a.Text, '(?m)^number (\d+)').Groups[1].Value } elseif ($a.Text -ne 'NOTHING PUBLISHED YET') { Stop-Here "The relay does not know about updates yet ($($a.Status) $($a.Text)).", 'Run relay\setup-relay.ps1 once more, it brings the relay up to date. Rooms and seasons stay.' }

# ---- the program with the next number
$exe = Join-Path $here 'RBI Season.exe'; $numFile = Join-Path $here 'src\App\Release.cs'; $old = [IO.File]::ReadAllText($numFile); $mine = [int][regex]::Match($old, 'Number = (\d+)').Groups[1].Value; $number = [Math]::Max($mine, $live) + 1
if (Test-Path -LiteralPath $exe) { try { [IO.File]::Open($exe, 'Open', 'ReadWrite', 'None').Dispose() } catch { Stop-Here 'Close the game first: the program is about to be built anew.' } }
if (-not $PSBoundParameters.ContainsKey('Notes')) { $Notes = Read-Host "Version $number. What is new, for your friends (or just press Enter)" }
[IO.File]::WriteAllText($numFile, ($old -replace 'Number = \d+', "Number = $number"), $plain); $new = Join-Path $here 'RBI Season.new.exe'; $good = $false
try { & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $here 'build.ps1') -Out $new | Out-Host; $good = $LASTEXITCODE -eq 0 -and (Test-Path -LiteralPath $new); if ($good) { Copy-Item -LiteralPath $new -Destination $exe -Force } }
finally { if (Test-Path -LiteralPath $new) { Remove-Item -LiteralPath $new }; if (-not $good) { [IO.File]::WriteAllText($numFile, $old, $plain) } }
if (-not $good) { Stop-Here 'The program could not be built. Nothing has been published.' }

# ---- the list: the program, README, data (not relay.txt) and logos
$list = @(@{ Path = 'RBI Season.exe'; File = $exe }, @{ Path = 'README.txt'; File = (Join-Path $here 'README.txt') })
foreach ($g in @(@('data', '\.(txt|dat)$'), @('logos', '\.png$'))) { if (Test-Path -LiteralPath (Join-Path $here $g[0])) { foreach ($x in Get-ChildItem -LiteralPath (Join-Path $here $g[0]) -File | Sort-Object Name) { if ($x.Name -match $g[1] -and $x.Name -ne 'relay.txt' -and $x.Name -match '^[A-Za-z0-9_-][A-Za-z0-9_.-]*$') { $list += @{ Path = "$($g[0])/$($x.Name)"; File = $x.FullName } } } } }
$lines = @('RBI-UPDATE 1', "number $number", "date $(Get-Date -Format 'yyyy-MM-dd')"); $by = @{}
foreach ($n in $Notes -split '\|') { $n = ($n -replace '[^\x20-\x7E]', ' ').Trim(); if ($n) { $lines += "note $n" } }
foreach ($x in $list) { $b = [IO.File]::ReadAllBytes($x.File); $h = Get-Sha $b; $by[$h] = $x; $lines += "file $h $($b.Length) $($x.Path)" }
$body = $plain.GetBytes($lines -join "`n"); $sign = [Convert]::ToBase64String($rsa.SignData($body, 'SHA256')); $raw = $plain.GetBytes("$sign`n") + $body

# ---- sending: the relay says which files it does not have; only when all are there does it show the new list
$a = Send-Relay 'PUT' '/update' $raw; if ($a.Status -ne 200) { Stop-Here "The relay did not take the list: $($a.Status) $($a.Text)", 'Your friends still have the old version.' }
foreach ($h in @($a.Text -split "`n" | Where-Object { $_ })) {
    $x = $by[$h]; $b = [IO.File]::ReadAllBytes($x.File); Write-Host ('Sending {0} ({1:N1} MB) ...' -f $x.Path, ($b.Length / 1MB)); $a = Send-Relay 'PUT' "/update/$h" $b; if ($a.Status -ne 200) { Stop-Here "The relay did not take $($x.Path): $($a.Status) $($a.Text)", 'Your friends still have the old version.' }
}
$a = Send-Relay 'POST' '/update/finish' $null; if ($a.Status -ne 200) { Stop-Here "The relay could not finish: $($a.Status) $($a.Text)", 'Your friends still have the old version.' }
Write-Host ''; Write-Host "Version $number is published. Your friends' programs fetch it the next time they are at the title page." -ForegroundColor Green

# ---- GitHub: source and data, for the Mac version. The release above counts even if this does not work
& (Join-Path $here 'github.ps1') -Notes $Notes
if ($LASTEXITCODE -ne 0) { Write-Host 'Your friends have the new version, but GitHub does not. To try again:  powershell -ExecutionPolicy Bypass -File github.ps1' -ForegroundColor Yellow }
Write-Host ''; exit 0
