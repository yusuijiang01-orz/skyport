from pathlib import Path
import bpy, sys, json, struct
from math import isfinite
root=Path(__file__).resolve().parent
for name in ['Mio','Quartz']:
    bpy.ops.wm.open_mainfile(filepath=str(root/(name+'.blend')),use_scripts=False)
    objs=list(bpy.data.collections['Sculpt'].objects)
    count=sum(len(o.data.loop_triangles) for o in objs)
    print(name,len(objs),count,flush=True)
    for o in objs:
        assert o.type=='MESH' and not o.data.validate(),o.name
        assert all(isfinite(f) for v in o.data.vertices for f in v.co)
    glb=root/(name+'.glb')
    with glb.open('rb') as f:
        hdr=f.read(20)
        assert hdr[:4]==b'glTF'
        data=json.loads(f.read(struct.unpack_from('<I',hdr,12)[0]))
    color=sum('COLOR_0' in p['attributes'] for m in data['meshes'] for p in m['primitives'])
    print('vertex color primitives',color,flush=True)
    if name=='Mio': assert color>=2
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(glb))
    imported=[o for o in bpy.context.scene.objects if o.type=='MESH']
    assert len(objs)==len(imported)
    assert count==sum(len(o.data.loop_triangles) for o in imported)
    print(name,'round trip OK',flush=True)
