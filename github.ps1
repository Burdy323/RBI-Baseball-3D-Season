<#
Puts the source, the data files and the program on GitHub, with a tag such as "v24". publish.ps1 calls it after every release; the Mac version is built from there.
Only what is named in $files and $folders is sent. Cartridge files, custom ROMs, saves, settings and the publishing key never are. Other files on GitHub (for example .github) stay as they are.

  powershell -ExecutionPolicy Bypass -File github.ps1              sends the version that is in src\App\Release.cs (also when it did not work the first time)
  powershell -ExecutionPolicy Bypass -File github.ps1 -Try         only shows what would be sent
#>
[CmdletBinding(PositionalBinding = $false)]
param([string]$Notes = '', [switch]$Try, [string]$Repo = 'https://github.com/Burdy323/RBI-Baseball-3D-Season.git')
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version 2; $here = $PSScriptRoot; $plain = New-Object Text.UTF8Encoding($false)
$files = 'RBI Season.exe', 'README.md', 'README.txt', 'build.ps1', 'publish.ps1', 'github.ps1', 'Publish Update.cmd'
$folders = 'src', 'data', 'logos', 'tools', 'relay', 'downloads'
$never = '\.(nes|ns7|key|ini|pyc)$'

$git = Get-Command git.exe -ErrorAction SilentlyContinue | Select-Object -First 1
if ($git) { $git = $git.Source } else { $git = Join-Path $env:ProgramFiles 'Git\cmd\git.exe' }
if (-not (Test-Path -LiteralPath $git)) { Write-Host 'Git is not installed (https://git-scm.com).' -ForegroundColor Yellow; exit 1 }
$copy = Join-Path ([IO.Path]::GetTempPath()) ('rbi-github-' + [Guid]::NewGuid().ToString('N'))
# autocrlf off: the files must arrive byte for byte, the online check number is made from them
function Invoke-Git { & $git -c core.autocrlf=false -c core.safecrlf=false -c core.longpaths=true -C $copy @args; if ($LASTEXITCODE -ne 0) { throw "git $($args[0]) did not work" } }
$code = 1
try {
    $number = [int][regex]::Match([IO.File]::ReadAllText((Join-Path $here 'src\App\Release.cs')), 'Number = (\d+)').Groups[1].Value; $tag = "v$number"
    & $git -c core.autocrlf=false clone --quiet --depth 1 $Repo $copy; if ($LASTEXITCODE -ne 0) { throw 'GitHub cannot be reached' }
    foreach ($d in $folders) {
        $to = Join-Path $copy $d; $from = Join-Path $here $d; if (-not (Test-Path -LiteralPath $from)) { continue }
        if (Test-Path -LiteralPath $to) { Remove-Item -LiteralPath $to -Recurse -Force }       # in the temporary copy only: files that are gone here also go there
        foreach ($f in Get-ChildItem -LiteralPath $from -Recurse -File) { if ($f.Name -match $never) { continue }; $t = Join-Path $to $f.FullName.Substring($from.Length + 1); [void](New-Item -ItemType Directory -Force -Path (Split-Path -Parent $t)); Copy-Item -LiteralPath $f.FullName -Destination $t }
    }
    foreach ($f in $files) { $p = Join-Path $here $f; if (Test-Path -LiteralPath $p) { Copy-Item -LiteralPath $p -Destination (Join-Path $copy $f) -Force } }
    $a = Join-Path $copy '.gitattributes'; if (-not (Test-Path -LiteralPath $a)) { [IO.File]::WriteAllText($a, "# Never change line ends: the online check number is made from the bytes of the data files.`n* -text`n", $plain) }
    Invoke-Git add -A
    $bad = @(Invoke-Git diff --cached --name-only --diff-filter=AM | Where-Object { $_.Trim('"') -match $never }); if ($bad.Count) { throw "these files must not go to GitHub: $($bad -join ', ')" }
    $changed = @(Invoke-Git diff --cached --name-status)
    if ($Try) { Invoke-Git diff --cached --stat; Write-Host "$($changed.Count) files would be sent as $tag. Nothing has been sent."; $code = 0 }
    else {
        if ($changed.Count) {
            $m = Join-Path $copy '.git\message.txt'; [IO.File]::WriteAllText($m, ("Version $number`n`n" + (($Notes -split '\|' | ForEach-Object { $_.Trim() }) -join "`n") + "`n"), $plain)
            Invoke-Git -c user.name=Burdy323 -c user.email=15302964+Burdy323@users.noreply.github.com commit --quiet -F $m
        }
        # the tag of a version that is already there is never moved
        if (@(Invoke-Git ls-remote --tags origin "refs/tags/$tag").Count) { if ($changed.Count) { Invoke-Git push --quiet origin HEAD:main } }
        else { Invoke-Git tag $tag; Invoke-Git push --quiet --atomic origin HEAD:main "refs/tags/$tag" }
        Write-Host "Version $number is on GitHub." -ForegroundColor Green; $code = 0
    }
} catch { Write-Host "Not sent to GitHub: $($_.Exception.Message)" -ForegroundColor Yellow }
finally { if (Test-Path -LiteralPath $copy) { Remove-Item -LiteralPath $copy -Recurse -Force -ErrorAction SilentlyContinue } }
exit $code
