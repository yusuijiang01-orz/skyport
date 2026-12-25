param([Parameter(Mandatory=$true)][ValidatePattern('^[a-zA-Z0-9_-]{1,48}$')][string]$Tag,[Parameter(Mandatory=$true)][ValidatePattern('^[0-9a-f]{12}$')][string]$ExpectedPrior,[ValidatePattern('^[a-zA-Z0-9_-]{1,48}$')][string]$QaTag=$Tag)
$ErrorActionPreference='Stop'
$stage=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..\..')).Path;$root=Split-Path -Parent $stage
$site=(Resolve-Path -LiteralPath (Join-Path $root '站点')).Path
$backupRoot=(Resolve-Path -LiteralPath (Join-Path $root '发布备份')).Path;$backup=Join-Path $backupRoot $Tag
if($site -ne (Join-Path $root '站点') -or (Test-Path -LiteralPath $backup)){throw 'Unsafe/used preview release path'}
$plan=Get-Content -LiteralPath (Join-Path $stage ('LocalPreviewQA\TestPreview-'+$QaTag+'\result.json')) -Raw -Encoding UTF8 | ConvertFrom-Json
if(!$plan.passed -or !$plan.mobile_viewport -or $plan.verified_denials -ne 8 -or $plan.expectedPrior -ne $ExpectedPrior){throw 'Preview QA not validated'}
$currently=(Invoke-WebRequest -Uri 'http://127.0.0.1:18779/' -Method Head -TimeoutSec 15 -UseBasicParsing).Headers['X-Skyport'];if($currently -ne $ExpectedPrior){throw 'Running revision differs'}
$owner=(Get-NetTCPConnection -LocalPort 18779 -State Listen | Select-Object -First 1 -ExpandProperty OwningProcess);$proc=Get-CimInstance Win32_Process -Filter "ProcessId=$owner"
if($proc.Name -ne 'node.exe' -or $proc.CommandLine -notmatch 'mobile\.mjs'){throw 'Unexpected production service'}
$module=Join-Path $site 'test-preview.mjs';$wrapper=Join-Path $site 'mobile.mjs';$public=Join-Path $site 'test-preview';if(Test-Path -LiteralPath $module){throw 'Preview module already exists; inspect rather than overwrite'}
if(Test-Path -LiteralPath $public){
 if((Resolve-Path -LiteralPath $public).Path -ne $public -or (Test-Path -LiteralPath (Join-Path $public 'public-enabled.json'))){throw 'Existing preview folder not a disabled staging folder'}
 foreach($entry in Get-ChildItem -LiteralPath $public -Force){if($entry.Name -ne 'latest.json' -and $entry.Name -ne $plan.game_only_manifest.run){throw 'Unexpected existing preview staging content'}}
}
if((Get-FileHash -LiteralPath $wrapper).Hash.ToLower() -ne $plan.oldSources.'mobile.mjs'){throw 'Existing wrapper changed'}
foreach($n in @('mobile.mjs','test-preview.mjs')){if((Get-FileHash -LiteralPath (Join-Path $stage ('server\'+$n))).Hash.ToLower() -ne $plan.newSources.$n){throw 'QA source mismatch'}}
function Assert-RawAssets {foreach($f in $plan.rawAssets.PSObject.Properties){if((Get-FileHash -LiteralPath (Join-Path $site ('MioWeb\Build\'+$f.Name))).Hash.ToLower() -ne $f.Value){throw "Game asset changed unexpectedly: $($f.Name)"}}}
Assert-RawAssets;New-Item -ItemType Directory -Path $backup | Out-Null;Copy-Item -LiteralPath $wrapper -Destination (Join-Path $backup 'mobile.mjs.previous');$plan | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $backup 'preview-plan.json') -Encoding UTF8
function Restart-Site([string]$label){
 $p=Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoProfile','-ExecutionPolicy','Bypass','-File',('"'+(Join-Path $root '发布.ps1')+'"'),'-SkipBuild') -RedirectStandardOutput (Join-Path $backup ($label+'.stdout.txt')) -RedirectStandardError (Join-Path $backup ($label+'.stderr.txt')) -WindowStyle Hidden -Wait -PassThru
 if($p.ExitCode -ne 0){throw "Site restart failed $($p.ExitCode)"}
}
$installed=$false
try{
 if(!(Test-Path -LiteralPath $public)){New-Item -ItemType Directory -Path $public | Out-Null}
 '{"game_frames_only":true,"version":1}' | Set-Content -LiteralPath (Join-Path $public 'public-enabled.json') -Encoding ASCII
 & python (Join-Path $stage 'tools\playtest\publish_test_preview.py');if($LASTEXITCODE -ne 0){throw 'Could not publish sanitized frames'}
 # Stage both source files, atomically replace the old wrapper, and add ONLY the test route module.
 $pending=Join-Path $site ('mobile.mjs.'+$Tag+'.pending');Copy-Item -LiteralPath (Join-Path $stage 'server\mobile.mjs') -Destination $pending
 $modulePending=Join-Path $site ('test-preview.mjs.'+$Tag+'.pending');Copy-Item -LiteralPath (Join-Path $stage 'server\test-preview.mjs') -Destination $modulePending
 [System.IO.File]::Move($modulePending,$module);[System.IO.File]::Replace($pending,$wrapper,(Join-Path $backup 'mobile.mjs.swap-old'));$installed=$true
 Assert-RawAssets;Restart-Site 'release'
 foreach($base in @('http://127.0.0.1:18779/','https://zero.lovenom.eu.org/')){
  $pageHome=Invoke-WebRequest -Uri $base -TimeoutSec 30 -UseBasicParsing;if($pageHome.StatusCode -ne 200 -or $pageHome.Headers['X-Skyport'] -ne $plan.expectedNew){throw "New homepage mismatch at $base"}
  foreach($asset in $plan.servedHashes.PSObject.Properties){$h=Invoke-WebRequest -Uri ($base+'Build/MioWeb.'+$asset.Name+'?h='+$asset.Value) -Method Head -TimeoutSec 30 -UseBasicParsing;if($h.Headers['X-Skyport-Content'] -ne $asset.Value -or $h.Headers['Cache-Control'] -notmatch 'immutable'){throw 'Core content hash/cache changed'}}
  $page=Invoke-WebRequest -Uri ($base+'test') -TimeoutSec 30 -UseBasicParsing;if($page.StatusCode -ne 200 -or $page.Content -notmatch 'test/latest.json' -or $page.Headers['Cache-Control'] -notmatch 'no-store'){throw 'Public viewer unavailable'}
  $j=Invoke-WebRequest -Uri ($base+'test/latest.json') -TimeoutSec 30 -UseBasicParsing;$manifest=$j.Content|ConvertFrom-Json;if($manifest.run -notmatch '^run-\d{8}-\d{6}$' -or $manifest.frames.Count -lt 1){throw 'Invalid public manifest'}
  foreach($frame in $manifest.frames){if($frame.url -notmatch '^/test/frame/run-\d{8}-\d{6}/[a-z0-9-]{1,48}\.png$'){throw 'Unexpected public file'};$h=Invoke-WebRequest -Uri ($base.TrimEnd('/')+$frame.url) -Method Head -TimeoutSec 30 -UseBasicParsing;if($h.StatusCode -ne 200 -or $h.Headers['Content-Type'] -notmatch 'image/png'){throw 'Public screenshot unavailable'}}
  foreach($denied in @('test/desktop-live.png','test/editor.log','test/public-enabled.json')){try{Invoke-WebRequest -Uri ($base+$denied) -Method Head -TimeoutSec 20 -UseBasicParsing -ErrorAction Stop | Out-Null;throw 'Private file unexpectedly accessible'}catch{if($_.Exception.Response.StatusCode.value__ -ne 404){throw}}}
 }
 Assert-RawAssets
 @{passed=$true;prior=$ExpectedPrior;revision=$plan.expectedNew;url='https://zero.lovenom.eu.org/test';frames=$manifest.frames.Count;gameAssetsUnchanged=$true;desktopDenied=$true;verifiedPublicAndLocal=$true;utc=(Get-Date).ToUniversalTime().ToString('o')} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $backup 'preview-publish-result.json') -Encoding UTF8
 Write-Output "VERIFIED_PUBLIC_TEST_PREVIEW_PASS $($plan.expectedNew)"
}catch{
 $err=$_.ToString();Write-Warning "Restoring previous wrapper: $err"
 Copy-Item -LiteralPath (Join-Path $backup 'mobile.mjs.previous') -Destination $wrapper -Force
 if(Test-Path -LiteralPath $module){Move-Item -LiteralPath $module -Destination (Join-Path $backup 'test-preview.mjs.rejected')}
 # Retain screenshots for diagnosis; disable publication marker on rollback.
 $marker=Join-Path $public 'public-enabled.json';if(Test-Path -LiteralPath $marker){Move-Item -LiteralPath $marker -Destination (Join-Path $backup 'public-enabled.rejected.json')}
 Assert-RawAssets;if($installed){Restart-Site 'rollback';$rev=(Invoke-WebRequest -Uri 'https://zero.lovenom.eu.org/' -Method Head -TimeoutSec 30 -UseBasicParsing).Headers['X-Skyport'];if($rev -ne $ExpectedPrior){throw 'Rollback verification failed'}}
 throw $err
}
