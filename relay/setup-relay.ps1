<#
Puts the relay for R.B.I. BASEBALL SEASON (worker.js, beside this file) on your own Cloudflare account. README.md tells how to get the token it asks for.
Run it again whenever worker.js has changed: rooms and seasons stay as they are.

  powershell -ExecutionPolicy Bypass -File setup-relay.ps1

-Name     name of the relay, the first part of its address (rbi-relay)
-Out      file that gets the finished address, one line (..\data\relay.txt); behind it the key, if there is one
-Account  account ID, only if the script cannot find it by itself
-Key      only games that know this word may use the relay; leave it out and everybody who has the address may. A later run without -Key keeps the word.
-Api      another address of Cloudflare's API, for tests
#>
param([string]$Name = 'rbi-relay', [string]$Out = '', [string]$Account = '', [string]$Key = '', [string]$Api = 'https://api.cloudflare.com/client/v4')
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version 2
$here = Split-Path -Parent $MyInvocation.MyCommand.Path; if (-not $Out) { $Out = Join-Path (Split-Path -Parent $here) 'data\relay.txt' }

function Stop-Here([string[]]$Lines) { Write-Host ''; foreach ($l in $Lines) { Write-Host $l -ForegroundColor Yellow }; Write-Host ''; exit 1 }
function Get-Field($Thing, [string]$Field) { if ($null -ne $Thing -and $Thing -is [psobject] -and $Thing.PSObject.Properties[$Field]) { $Thing.$Field } }

# One question to Cloudflare. Gives back Status, Result and Errors ("10000 Authentication error"); never shows or keeps the token.
function Invoke-Cloudflare([string]$Method, [string]$Path, $Content) {
    $q = New-Object System.Net.Http.HttpRequestMessage((New-Object System.Net.Http.HttpMethod($Method)), "$Api$Path")
    $q.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', (New-Object System.Net.NetworkCredential('', $script:token)).Password)
    if ($null -ne $Content) { $q.Content = $Content }
    try { $a = $script:web.SendAsync($q).GetAwaiter().GetResult(); $text = $a.Content.ReadAsStringAsync().GetAwaiter().GetResult() }
    catch { $e = $_.Exception; while ($e.InnerException) { $e = $e.InnerException }; Stop-Here "Cloudflare cannot be reached: $($e.Message)", 'Is this PC on the internet? Does a firewall or a proxy stand in between? Nothing has been changed by this step; just start the script again.' }
    finally { $q.Headers.Authorization = $null }
    $j = $null; try { $j = $text | ConvertFrom-Json } catch { }
    $errors = @(); foreach ($e in @(Get-Field $j 'errors')) { if ($null -ne $e) { $errors += "$(Get-Field $e 'code') $(Get-Field $e 'message')" } }
    New-Object psobject -Property @{ Status = [int]$a.StatusCode; Good = ($a.IsSuccessStatusCode -and (Get-Field $j 'success') -eq $true); Result = (Get-Field $j 'result'); Errors = $errors }
}
function Assert-Good($Answer, [string]$What) {
    if ($Answer.Good) { return }; $said = @(); if ($Answer.Errors.Count) { $said = @('Cloudflare says: ' + ($Answer.Errors -join '; ')) } else { $said = @("Cloudflare answered with status $($Answer.Status).") }
    if ($Answer.Status -eq 401 -or $Answer.Status -eq 403 -or ($Answer.Errors -join ' ') -match '^(10000|9109|6003|6111|9106) ') {
        Stop-Here (@("$What did not work: the token is wrong or lacks a right.") + $said + @('The token needs exactly these two rights, both under ACCOUNT:', '   Workers Scripts    Edit', '   Account Settings   Read', 'Make a new one as README.md describes, copy it completely, and start the script again.'))
    }
    if ($Answer.Status -eq 429) { Stop-Here (@("$What did not work: Cloudflare asks us to wait a little (too many questions). Try again in five minutes.") + $said) }
    if ($Answer.Status -ge 500) { Stop-Here (@("$What did not work: Cloudflare has a problem at the moment. Try again later.") + $said) }
    Stop-Here (@("$What did not work.") + $said)
}

# ---- before anybody is asked
if ($Name -cnotmatch '^[a-z0-9][a-z0-9-]{0,50}$') { Stop-Here 'The name may only have small letters, digits and dashes.' }
if ($Key -and $Key -cnotmatch '^[A-Za-z0-9_-]{1,64}$') { Stop-Here 'The key may only have letters, digits and dashes, 64 at most.' }
$file = Join-Path $here 'worker.js'; if (-not (Test-Path -LiteralPath $file)) { Stop-Here "worker.js is not beside this script ($here)." }
$Api = $Api.TrimEnd('/'); if ($Api -notmatch '^https://' -and $Api -notmatch '^http://127\.0\.0\.1:\d+(/|$)') { Stop-Here 'The token is only sent over a safe connection (https).' }
Add-Type -AssemblyName System.Net.Http; [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
$web = New-Object System.Net.Http.HttpClient; $web.Timeout = [TimeSpan]::FromSeconds(60)

Write-Host ''; Write-Host 'R.B.I. BASEBALL SEASON - setting up the relay on your Cloudflare account'; Write-Host ''
Write-Host 'Paste the API token (it stays invisible, is used for this run only and is not kept anywhere).'
$token = Read-Host 'Token' -AsSecureString; if ($null -eq $token -or $token.Length -lt 20) { Stop-Here 'That was no token. It is a long line of letters and digits; Cloudflare shows it only once, when it is made.' }

# ---- which account
if ($Account) { if ($Account -notmatch '^[0-9a-fA-F]{32}$') { Stop-Here 'An account ID has 32 characters (0-9 and a-f).' } }
else {
    $a = Invoke-Cloudflare 'GET' '/accounts?per_page=50' $null; Assert-Good $a 'Asking for your account'; $all = @($a.Result | Where-Object { $null -ne $_ })
    if ($all.Count -eq 0) { Stop-Here 'This token does not belong to any account.', 'It needs the right "Account Settings: Read" as well, and under account resources your account must be chosen (README.md).', 'Or start the script with  -Account  and the account ID from the Cloudflare page "Workers & Pages".' }
    $n = 0; if ($all.Count -gt 1) {
        Write-Host ''; Write-Host 'This token is good for several accounts:'; for ($i = 0; $i -lt $all.Count; $i++) { Write-Host ("  {0}  {1}" -f ($i + 1), $all[$i].name) }
        $t = Read-Host 'Which one (number)'; if (-not [int]::TryParse($t, [ref]$n) -or $n -lt 1 -or $n -gt $all.Count) { Stop-Here 'That was none of the numbers. Nothing has been changed.' }; $n--
    }
    $Account = $all[$n].id; Write-Host "Account: $($all[$n].name)"
}

# ---- its workers.dev name
$a = Invoke-Cloudflare 'GET' "/accounts/$Account/workers/subdomain" $null; $sub = Get-Field $a.Result 'subdomain'
if (-not $sub -and ($a.Good -or $a.Status -eq 404 -or ($a.Errors -join ' ') -match '^10007 ')) {
    Stop-Here 'Your account has no workers.dev name yet (the last part of all addresses, such as SMITH in rbi-relay.smith.workers.dev).', 'Open https://dash.cloudflare.com , click "Workers & Pages" on the left and choose the name there once ("Your subdomain").', 'Then start this script again.'
}
Assert-Good $a 'Asking for your workers.dev name'

# ---- is there one already
$a = Invoke-Cloudflare 'GET' "/accounts/$Account/workers/scripts" $null; Assert-Good $a 'Looking for an older relay'; $old = @($a.Result | Where-Object { $null -ne $_ -and (Get-Field $_ 'id') -ceq $Name }); $tag = ''
if ($old.Count) { $tag = [string](Get-Field $old[0] 'migration_tag'); if ($tag -cne 'v1') { Stop-Here "Your account already has something else with the name $Name. Nothing has been changed.", 'Start the script with another name, for example  -Name rbi-relay-2' } }

# ---- upload
$meta = @{ main_module = 'worker.js'; compatibility_date = '2026-04-07'; bindings = @(@{ type = 'durable_object_namespace'; name = 'ROOMS'; class_name = 'Room' }); observability = @{ enabled = $false }; keep_bindings = @('secret_text') }
$pub = Join-Path $here 'publish-key.txt'; if (Test-Path -LiteralPath $pub) { $meta.bindings += @{ type = 'plain_text'; name = 'PUBLISH_KEY'; text = [IO.File]::ReadAllText($pub).Trim() } }          # the public half of the key that signs updates (publish.ps1): not a secret
if ($Key) { $meta.bindings += @{ type = 'secret_text'; name = 'RELAY_KEY'; text = $Key } }
if (-not $old.Count) { $meta.migrations = @{ new_tag = 'v1'; new_sqlite_classes = @('Room') } }          # the tables' home is made once, with the first upload; an update leaves it alone
$form = New-Object System.Net.Http.MultipartFormDataContent
$p = New-Object System.Net.Http.StringContent(($meta | ConvertTo-Json -Depth 6 -Compress), [Text.Encoding]::UTF8, 'application/json'); $form.Add($p, 'metadata')
$p = New-Object System.Net.Http.ByteArrayContent(, [IO.File]::ReadAllBytes($file)); $p.Headers.ContentType = [System.Net.Http.Headers.MediaTypeHeaderValue]::Parse('application/javascript+module'); $form.Add($p, 'worker.js', 'worker.js')
Write-Host $(if ($old.Count) { "Updating $Name ..." } else { "Uploading $Name ..." }); $a = Invoke-Cloudflare 'PUT' "/accounts/$Account/workers/scripts/$Name" $form; Assert-Good $a 'The upload'
$p = New-Object System.Net.Http.StringContent('{"enabled":true,"previews_enabled":false}', [Text.Encoding]::UTF8, 'application/json'); $a = Invoke-Cloudflare 'POST' "/accounts/$Account/workers/scripts/$Name/subdomain" $p; Assert-Good $a 'Switching on the address'

# ---- the address
$site = "$Name.$sub.workers.dev"; $address = "wss://$site"; $saved = $true; $line = $address; if ($Key) { $line = "$address $Key" }
else { try { foreach ($l in [IO.File]::ReadAllLines([IO.Path]::GetFullPath($Out))) { if ($l -match ('^\s*wss://' + [regex]::Escape($Name) + '\.[^\s/]+\.workers\.dev[ \t]+(\S+)')) { $line = "$address $($Matches[1])"; break } } } catch { } }          # the relay keeps its key when it is updated, so the file must keep it as well, also when the workers.dev name has changed
try { $dir = Split-Path -Parent ([IO.Path]::GetFullPath($Out)); if (-not (Test-Path -LiteralPath $dir)) { New-Item -ItemType Directory -Path $dir | Out-Null }; [IO.File]::WriteAllText([IO.Path]::GetFullPath($Out), "$line`r`n", (New-Object Text.ASCIIEncoding)) } catch { $saved = $false }
if ($Api -match '^https://api\.cloudflare\.com/') {
    Write-Host 'Waiting until it answers (a new address needs a moment) ...'; $runs = $false
    for ($i = 0; $i -lt 24 -and -not $runs; $i++) { try { $runs = $web.GetStringAsync("https://$site/").GetAwaiter().GetResult().StartsWith('R.B.I.') } catch { }; if (-not $runs) { Start-Sleep -Seconds 5 } }
    if (-not $runs) { Write-Host "It does not answer yet. That can take some minutes with a new address: open https://$site/ in a browser later, it should say that it is running." -ForegroundColor Yellow }
}
Write-Host ''; Write-Host 'Done. The address of your relay:' -ForegroundColor Green; Write-Host "   $address"
if ($saved) { Write-Host "It is also in $([IO.Path]::GetFullPath($Out))" } else { Write-Host "It could not be written to $Out - please type it into the game (MULTIPLAYER, CONNECTION)." -ForegroundColor Yellow }
if ($line -ne $address) { Write-Host 'Only games that know your key can use it: give your friends the file relay.txt, the key stands behind the address.' }
Write-Host 'You can delete the token at Cloudflare now if you like; the relay does not need it.'; Write-Host ''; exit 0
