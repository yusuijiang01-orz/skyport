import gzip,hashlib,json,re,shutil,sys
from pathlib import Path

patch,source,out=map(Path,sys.argv[1:4])
manifest=json.loads((patch/'manifest.json').read_text())
expected='36e388c790624210dea235949f62876743c240b8'
assert manifest['schema']==1 and manifest['version']==expected
files=manifest['files']
assert set(files)=={'MioWeb.loader.js','MioWeb.framework.js','MioWeb.data','MioWeb.wasm'}
out.mkdir(parents=True,exist_ok=True)
hashes={}
for name,f in files.items():
 assert re.fullmatch(r'[0-9a-f]{64}',f['hash'])
 path=out/'Build'/f['hash']/name
 path.parent.mkdir(parents=True,exist_ok=True)
 sha=hashlib.sha256();size=0
 with path.open('wb') as dest:
  for chunk in f['chunks']:
   assert re.fullmatch(r'[0-9a-f]{64}',chunk['hash'])
   packed=(patch/('b-'+chunk['hash']+'.gz')).read_bytes()
   assert len(packed)==chunk['download']
   b=gzip.decompress(packed)
   assert len(b)==chunk['bytes'] and hashlib.sha256(b).hexdigest()==chunk['hash']
   sha.update(b);size+=len(b);dest.write(b)
 assert sha.hexdigest()==f['hash'] and size==f['bytes']
 hashes[name.removeprefix('MioWeb.')]=f['hash']
for name in ['harbor.png','title-backdrop.jpg','Noto-LICENSE.txt','listings.js','town.json']:
 shutil.copy2(source/name,out/name)
html=(source/'mobile.html').read_text(encoding='utf8')
def replace(a,b):
 global html
 assert a in html, a
 html=html.replace(a,b)
replace('__ASSET_HASHES__',json.dumps(hashes))
replace('__REV__',expected[:12])
replace('const asset=ext=>\'/Build/MioWeb.\'+ext+\'?h=\'+assetHashes[ext]',"const asset=ext=>new URL('./Build/'+assetHashes[ext]+'/MioWeb.'+ext,location.href).href")
start=html.index('const assetCache=url=>')
end=html.index('\n',start)
html=html[:start]+"const assetCache=url=>Object.keys(assetHashes).some(ext=>new URL(url,location.href).href===asset(ext))?'immutable':'no-store'"+html[end:]
replace("fetch('/town.json'","fetch('./town.json'")
replace('url(/','url(./')
replace('href="/','href="./')
replace('src="/','src="./')
replace("el('accountEntry').onclick=()=>show('login')","el('accountEntry').hidden=true")
replace('游客进度保存在本机','云端游客试玩 · 进度保存在本机；暂不支持账号同步')
replace("el('leave').textContent=online?'保存并退出登录':'返回登录'","el('leave').textContent=online?'保存并退出登录':'返回主菜单'")
# This explicitly offline edition never sends or accepts account credentials.
start=html.index('async function api(path,body={})')
end=html.index('\nconst notes=',start)
html=html[:start]+"async function api(){throw Error('游客预览版暂未开放云账号')}"+html[end:]
start=html.index("api('me').then(")
end=html.index('\n',start)
html=html[:start]+html[end:]
html=html.replace('</html>','<style>#accountEntry{display:none!important}</style></html>') if '</html>' in html else html+'<style>#accountEntry{display:none!important}</style>'
(out/'index.html').write_text(html,encoding='utf8')
(out/'.nojekyll').write_text('')
(out/'version.json').write_text(json.dumps({'source':expected,'mode':'guest-local-only','assets':hashes}))
print('Verified and packaged static Unity guest preview',expected)
