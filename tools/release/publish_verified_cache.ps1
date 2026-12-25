param([Parameter(Mandatory=$true)][ValidatePattern('^[a-zA-Z0-9_-]{1,48}$')][string]$Tag,[Parameter(Mandatory=$true)][ValidatePattern('^[0-9a-f]{12}$')][string]$ExpectedPrior)
$ErrorActionPreference='Stop'
$stage=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..\..')).Path;$root=Split-Path -Parent $stage
$site=(Resolve-Path -LiteralPath (Join-Path $root '站点')).Path
$backupRoot=(Resolve-Path -LiteralPath (Join-Path $root '发布备份')).Path;$backup=Join-Path $backupRoot $Tag
if($site -ne (Join-Path $root '站点') -or (Test-Path -LiteralPath $backup)){throw 'Unsafe or used cache release path'}
$check=& python (Join-Path $PSScriptRoot 'prepare_cache_release.py') $Tag;if($LASTEXITCODE -ne 0){throw 'Static cache QA mismatch'}
$plan=$check | ConvertFrom-Json
if($plan.expectedPrior -ne $ExpectedPrior){throw 'Local source revision differs from expected current release'}
$currently=(Invoke-WebRequest -Uri 'http://127.0.0.1:18779/' -Method Head -TimeoutSec 15 -UseBasicParsing).Headers['X-Skyport'];if($currently -ne $ExpectedPrior){throw 'Running revision differs'}
$owner=(Get-NetTCPConnection -LocalPort 18779 -State Listen | Select-Object -First 1 -ExpandProperty OwningProcess);$proc=Get-CimInstance Win32_Process -Filter "ProcessId=$owner"
if($proc.Name -ne 'node.exe' -or $proc.CommandLine -notmatch 'mobile\.mjs'){throw 'Unexpected service on production port'}
$names=@('mobile.mjs','mobile.html');New-Item -ItemType Directory -Path $backup | Out-Null
$check | Set-Content -LiteralPath (Join-Path $backup 'cache-plan.json') -Encoding UTF8
function Restart-Site([string]$label){
 $p=Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoProfile','-ExecutionPolicy','Bypass','-File',('"'+(Join-Path $root '发布.ps1')+'"'),'-SkipBuild') -RedirectStandardOutput (Join-Path $backup ($label+'.stdout.txt')) -RedirectStandardError (Join-Path $backup ($label+'.stderr.txt')) -WindowStyle Hidden -Wait -PassThru
 if($p.ExitCode -ne 0){throw "Site restart failed $($p.ExitCode)"}
}
function Assert-RawAssets {
 foreach($f in $plan.rawAssets.PSObject.Properties){if((Get-FileHash -LiteralPath (Join-Path $site ('MioWeb\Build\'+$f.Name))).Hash.ToLower() -ne $f.Value){throw "Static game asset unexpectedly changed $($f.Name)"}}
}
try{
 foreach($n in $names){
  $live=Join-Path $site $n;$candidate=Join-Path $stage ('server\'+$n);$pending=Join-Path $site ($n+'.'+$Tag+'.pending');$old=Join-Path $backup ($n+'.previous')
  if((Get-FileHash -LiteralPath $live).Hash.ToLower() -ne $plan.oldSources.$n -or (Get-FileHash -LiteralPath $candidate).Hash.ToLower() -ne $plan.newSources.$n -or (Test-Path -LiteralPath $pending)){throw "File changed before deployment $n"}
  Copy-Item -LiteralPath $candidate -Destination $pending
  [System.IO.File]::Replace($pending,$live,$old)
 }
 Assert-RawAssets
 Restart-Site 'release'
 foreach($base in @('http://127.0.0.1:18779/','https://zero.lovenom.eu.org/')){
  $page=Invoke-WebRequest -Uri $base -TimeoutSec 30 -UseBasicParsing;if($page.StatusCode -ne 200 -or $page.Headers['X-Skyport'] -ne $plan.expectedNew){throw "New page mismatch at $base"}
  foreach($f in $plan.servedHashes.PSObject.Properties){
   if($page.Content -notmatch [regex]::Escape($f.Value)){throw "Page hash missing $($f.Name)"}
   $h=Invoke-WebRequest -Uri ($base+'Build/MioWeb.'+$f.Name+'?h='+$f.Value) -Method Head -TimeoutSec 30 -UseBasicParsing
   if($h.StatusCode -ne 200 -or $h.Headers['X-Skyport-Content'] -ne $f.Value -or $h.Headers['Cache-Control'] -notmatch 'immutable'){throw "Content cache mismatch at $base $($f.Name)"}
  }
 }
 Assert-RawAssets
 @{passed=$true;prior=$ExpectedPrior;revision=$plan.expectedNew;rawAssetsUnchanged=$true;verifiedPublicAndLocal=$true;utc=(Get-Date).ToUniversalTime().ToString('o')} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $backup 'cache-publish-result.json') -Encoding UTF8
 Write-Output "VERIFIED_CACHE_PUBLISH_PASS $($plan.expectedNew)"
}catch{
 $err=$_.ToString();Write-Warning "Restoring previous static wrapper: $err"
 foreach($n in $names){$old=Join-Path $backup ($n+'.previous');if(Test-Path -LiteralPath $old){Copy-Item -LiteralPath $old -Destination (Join-Path $site $n) -Force}}
 Assert-RawAssets;Restart-Site 'rollback';$rev=(Invoke-WebRequest -Uri 'https://zero.lovenom.eu.org/' -Method Head -TimeoutSec 30 -UseBasicParsing).Headers['X-Skyport'];if($rev -ne $ExpectedPrior){throw 'Rollback verification failed'}
 throw $err
}
