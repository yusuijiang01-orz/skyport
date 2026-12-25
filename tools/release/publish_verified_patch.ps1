param(
 [Parameter(Mandatory=$true)][ValidatePattern('^[a-zA-Z0-9_-]{1,48}$')][string]$Tag,
 [Parameter(Mandatory=$true)][ValidatePattern('^[0-9a-f]{12}$')][string]$ExpectedPrior
)
$ErrorActionPreference='Stop'
$stage=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..\..')).Path
$root=Split-Path -Parent $stage
$site=Join-Path $root '站点'
$source=Join-Path $stage 'MobileRelease\MioWeb'
$live=Join-Path $site 'MioWeb'
$rollback=Join-Path $root ("发布备份\"+$Tag)
$pending=Join-Path $site ("MioWeb."+$Tag+"-pending")
$resultPath=Join-Path $stage ("LocalPreviewQA\ProductionSmoke-"+$Tag+"\result.json")
$qa=Get-Content -LiteralPath $resultPath -Raw -Encoding UTF8 | ConvertFrom-Json
if(-not $qa.passed -or $qa.expectedProductionRevision -notmatch '^[0-9a-f]{12}$'){throw 'Release QA invalid'}
$expected=$qa.expectedProductionRevision
$htmlPlan=$qa.mobileHtml
$htmlLive=Join-Path $site 'mobile.html'
$htmlCandidate=Join-Path $stage 'server\mobile.html'
$htmlPending=Join-Path $site ('mobile.html.'+$Tag+'.pending')
$htmlOld=Join-Path $rollback 'mobile.html.previous'
if($null -ne $htmlPlan){
 if($htmlPlan.old -notmatch '^[0-9a-f]{64}$' -or $htmlPlan.new -notmatch '^[0-9a-f]{64}$' -or $htmlPlan.old -eq $htmlPlan.new){throw 'Invalid HTML plan'}
 if((Get-FileHash -LiteralPath $htmlLive).Hash.ToLower() -ne $htmlPlan.old -or (Get-FileHash -LiteralPath $htmlCandidate).Hash.ToLower() -ne $htmlPlan.new -or (Test-Path -LiteralPath $htmlPending)){throw 'HTML changed after QA'}
}
if(Test-Path -LiteralPath $rollback){throw 'Rollback folder already exists'}
if(Test-Path -LiteralPath $pending){throw 'Pending folder already exists'}
$resolvedSite=(Resolve-Path -LiteralPath $site).Path
$resolvedLive=(Resolve-Path -LiteralPath $live).Path
$resolvedSource=(Resolve-Path -LiteralPath $source).Path
$resolvedBackupRoot=(Resolve-Path -LiteralPath (Join-Path $root '发布备份')).Path
if($resolvedLive -ne (Join-Path $resolvedSite 'MioWeb') -or $resolvedSource -ne (Join-Path $stage 'MobileRelease\MioWeb') -or $rollback -ne (Join-Path $resolvedBackupRoot $Tag)){throw 'Unsafe release paths'}
$files=@('MioWeb.loader.js','MioWeb.framework.js','MioWeb.data','MioWeb.wasm')
foreach($f in $files){
 $actual=(Get-FileHash -LiteralPath (Join-Path $source "Build\$f") -Algorithm SHA256).Hash.ToLower()
 if($actual -ne $qa.artifacts.$f){throw "Candidate changed after QA: $f"}
}
$before=(Invoke-WebRequest -Uri 'http://127.0.0.1:18779/' -Method Head -TimeoutSec 10 -UseBasicParsing).Headers['X-Skyport']
if($before -ne $ExpectedPrior){throw "Unexpected pre-release version: $before"}
New-Item -ItemType Directory -Path $rollback | Out-Null
$beforeHashes=@{}
foreach($f in $files){$beforeHashes[$f]=(Get-FileHash -LiteralPath (Join-Path $live "Build\$f")).Hash}
@{revision=$before;hashes=$beforeHashes;time=(Get-Date).ToString('o')} | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $rollback 'pre-release.json') -Encoding UTF8
$patch=Join-Path $rollback ("skyport-"+$before+"-"+$expected+".patch.zip")
$patchTool=Join-Path $stage 'tools\release\webgl_patch.py'
& python $patchTool create $live $source $before $expected $patch
if($LASTEXITCODE -ne 0){throw 'Patch packaging failed'}
& python $patchTool apply $live $patch $pending
if($LASTEXITCODE -ne 0){throw 'Patch staging failed'}
# Byte-exact patch reconstruction is checked by tool across ALL static files.

foreach($f in $files){if((Get-FileHash -LiteralPath (Join-Path $pending "Build\$f")).Hash.ToLower() -ne $qa.artifacts.$f){throw "Staging copy mismatch: $f"}}
$old=Join-Path $rollback 'MioWeb.previous'
$published=$false
try{
 Move-Item -LiteralPath $resolvedLive -Destination $old
 $resolvedPending=(Resolve-Path -LiteralPath $pending).Path
 if($resolvedPending -ne (Join-Path $resolvedSite ('MioWeb.'+$Tag+'-pending'))){throw 'Unsafe pending path'}
 Move-Item -LiteralPath $resolvedPending -Destination $live
 if($null -ne $htmlPlan){
  Copy-Item -LiteralPath $htmlCandidate -Destination $htmlPending
  if((Get-FileHash -LiteralPath $htmlPending).Hash.ToLower() -ne $htmlPlan.new -or (Get-FileHash -LiteralPath $htmlLive).Hash.ToLower() -ne $htmlPlan.old){throw 'Static HTML staging mismatch'}
  [System.IO.File]::Replace($htmlPending,$htmlLive,$htmlOld)
  Copy-Item -LiteralPath $htmlLive -Destination (Join-Path $rollback 'mobile.html.new')
 }
 $p=Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoProfile','-ExecutionPolicy','Bypass','-File',('"' +(Join-Path $root '发布.ps1')+'"'),'-SkipBuild') -RedirectStandardOutput (Join-Path $rollback 'release.stdout.txt') -RedirectStandardError (Join-Path $rollback 'release.stderr.txt') -WindowStyle Hidden -Wait -PassThru
 if($p.ExitCode -ne 0){throw "Release script exit $($p.ExitCode)"}
 foreach($base in @('http://127.0.0.1:18779/','https://zero.lovenom.eu.org/')){
  $r=Invoke-WebRequest -Uri $base -Method Head -TimeoutSec 30 -UseBasicParsing
  if($r.StatusCode -ne 200 -or $r.Headers['X-Skyport'] -ne $expected){throw "Revision mismatch at $base : $($r.Headers['X-Skyport']) expected $expected"}
  foreach($f in $files){
   $h=Invoke-WebRequest -Uri ($base+'Build/'+$f+'?v='+$expected) -Method Head -TimeoutSec 30 -UseBasicParsing
   if($h.StatusCode -ne 200 -or $h.Headers['X-Skyport'] -ne $expected){throw "Asset header mismatch: $base $f"}
   # Content-addressed hashes may be retained by the CDN from an earlier
   # release; their content hash, not their cached release header, is authoritative.
   $ext=$f.Substring('MioWeb.'.Length);$digest=$qa.servedHashes.$ext
   if($digest -notmatch '^[0-9a-f]{64}$'){throw "Tested content hash missing: $f"}
   $cached=Invoke-WebRequest -Uri ($base+'Build/'+$f+'?h='+$digest) -Method Head -TimeoutSec 30 -UseBasicParsing
   if($cached.StatusCode -ne 200 -or $cached.Headers['X-Skyport-Content'] -ne $digest -or $cached.Headers['Cache-Control'] -notmatch 'immutable'){throw "Content hash cache mismatch: $base $f"}
  }
 }
 $published=$true
 @{before=$before;revision=$expected;publicOk=$true;localOk=$true;source=$resolvedSource;sourceCommit=$qa.sourceCommit;backup=$rollback;patch=$patch;mobileHtml=$htmlPlan;utc=(Get-Date).ToUniversalTime().ToString('o')} | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $rollback 'publish-result.json') -Encoding UTF8
 Write-Output "VERIFIED_PRODUCTION_PUBLISH_PASS $expected"
}catch{
 $errorText=$_.ToString()
 Write-Warning "Reverting release: $errorText"
 if(Test-Path -LiteralPath $htmlOld){
  Copy-Item -LiteralPath $htmlOld -Destination $htmlLive -Force
  if((Get-FileHash -LiteralPath $htmlLive).Hash.ToLower() -ne $htmlPlan.old){throw 'HTML rollback verification failed'}
 }
 if(Test-Path -LiteralPath $old){
   if(Test-Path -LiteralPath $live){$rLive=(Resolve-Path -LiteralPath $live).Path;if($rLive -ne (Join-Path $resolvedSite 'MioWeb')){throw 'Unsafe rollback path'};Move-Item -LiteralPath $rLive -Destination (Join-Path $rollback 'MioWeb.rejected')}
   $rOld=(Resolve-Path -LiteralPath $old).Path;if($rOld -ne (Join-Path $rollback 'MioWeb.previous')){throw 'Unsafe backup path'}
   Move-Item -LiteralPath $rOld -Destination $live
   foreach($f in $files){if((Get-FileHash -LiteralPath (Join-Path $live "Build\$f")).Hash -ne $beforeHashes[$f]){throw "Rollback artifact mismatch $f"}}
   $p=Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoProfile','-ExecutionPolicy','Bypass','-File',('"' +(Join-Path $root '发布.ps1')+'"'),'-SkipBuild') -RedirectStandardOutput (Join-Path $rollback 'rollback.stdout.txt') -RedirectStandardError (Join-Path $rollback 'rollback.stderr.txt') -WindowStyle Hidden -Wait -PassThru
   if($p.ExitCode -ne 0){throw "Rollback restart exit $($p.ExitCode)"}
   $r=Invoke-WebRequest -Uri 'https://zero.lovenom.eu.org/' -Method Head -TimeoutSec 30 -UseBasicParsing
   if($r.Headers['X-Skyport'] -ne $before){throw "Rollback version mismatch"}
   Write-Output "ROLLBACK_VERIFIED $before"
 }
 throw $errorText
}
