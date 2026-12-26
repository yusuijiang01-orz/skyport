"""Check the exact authorized, actually re-imported NPC assets are bundled.
This is integrity verification, not a substitute for Unity's FBX importer."""
from pathlib import Path
import json,hashlib
root=Path(__file__).resolve().parents[2]/'SkyportUnity/Assets/Resources/CapitalNPCs'
m=json.loads((root/'Manifest.json').read_text())
assert m['schema']==1 and m['license']=='CC0-1.0' and len(m['assets'])==2
for x in m['assets']:
 p=root/x['file'];data=p.read_bytes()
 assert data.startswith(b'Kaydara FBX Binary') and len(data)==x['bytes'] and hashlib.sha256(data).hexdigest()==x['sha256']
 assert x['triangles']<=12000 and x['bones']==65 and x['maxTexture']<=512 and x['clips']==['Idle','Walk','Talk']
 print('PASS identity',x['file'],len(data),x['triangles'])
assert 'CC0' in (root/'License.txt').read_text()
