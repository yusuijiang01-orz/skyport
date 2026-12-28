"""Build three independent, static, single-material GLBs from Mio.blend."""
import bpy, bmesh, json, struct, math
from pathlib import Path
from mathutils import Vector
root=Path(__file__).resolve().parent
bpy.ops.wm.open_mainfile(filepath=str(root/'Mio.blend'),use_scripts=False)
sc=bpy.context.scene
bpy.context.preferences.filepaths.save_version=0
source=bpy.data.collections['Sculpt']
targets={
    'Neck':140,'continuous':4500,'gaze':1380,'lids':1500,'crown':7600,
    'shorts':360,'Forearm':740,'Hand':470,'Thigh':920,'boots':1340,
    'Foot':810,'fly':100,'harness':1210,'satchel':340,'light':860}
material=bpy.data.materials.new('Mio | mobile')
material.use_nodes=True
tree=material.node_tree
tree.nodes.get('Principled BSDF').inputs['Roughness'].default_value=.79
attr=tree.nodes.new('ShaderNodeVertexColor')
attr.layer_name='Color'
attr.location=(-420,200)
tree.links.new(attr.outputs[0],tree.nodes.get('Principled BSDF').inputs['Base Color'])
def knit(mesh,arm,level):
    # Rebuild the cloth using the original garment section boundaries.
    n,steps,spans=(176,7,10) if arm else (376,8,17)
    cols=([20,14,10] if arm else [32,24,16])[level]
    pts=[]
    faces=[]
    ids=[]
    for i in range(spans+1):
        for j in range(cols):
            k=i*steps*n+round(j*n/cols)
            pts.append(sum((mesh.vertices[i*steps*n+(k+d)%n].co for d in (-1,0,1)),Vector())/3)
            if i:
                a=(i-1)*cols+j
                b=(i-1)*cols+(j+1)%cols
                faces.append((a,b,b+cols,a+cols))
                ids.append(mesh.polygons[(i-1)*steps*n].material_index)
    faces.extend([tuple(reversed(range(cols))),tuple(range(spans*cols,(spans+1)*cols))])
    out=bpy.data.meshes.new('Wool')
    out.from_pydata(pts,[],faces)
    for m in mesh.materials: out.materials.append(m)
    out.polygons.foreach_set('material_index',ids+[0,0])
    out.polygons.foreach_set('use_smooth',[True]*len(faces))
    out.update()
    return out

def prune(mesh,name,level):
    bm=bmesh.new()
    bm.from_mesh(mesh)
    remove=[]
    for v in bm.verts:
        if v.tag: continue
        group=[v]
        v.tag=True
        for a in group:
            for e in a.link_edges:
                b=e.other_vert(a)
                if not b.tag:
                    b.tag=True
                    group.append(b)
        mat=mesh.materials[v.link_faces[0].material_index].name
        # The sculpt uses one medium lock and seven fine highlights per strand.
        if (('crown' in name and mat in ('Pearl silver','Ash silver') and len(group)%5==0 and len(group)%12!=0)
            or ('boots' in name and mat in ('Edge stain','Stacked leather'))
            or ('lids' in name and mat=='Brown black' and len(group)<50)
            or (level and mat=='Edge stain')
            or (mat=='Rib')):
            remove.extend(group)
    if remove: bmesh.ops.delete(bm,geom=remove,context='VERTS')
    bm.to_mesh(mesh)
    bm.free()

def reduce_mesh(src,level):
    name=src.name
    cloth=name.startswith(('UpperArm','Chest'))
    if cloth:
        arm=name.startswith('UpperArm')
        panels=knit(src.data,arm,level)
    mesh=src.data.copy()
    if name not in ('Head | continuous facial planes','Head | gaze'):
        if cloth:
            count=176*71 if arm else 376*137
            bm=bmesh.new()
            bm.from_mesh(mesh)
            bmesh.ops.delete(bm,geom=list(bm.verts)[:count],context='VERTS')
            bm.to_mesh(mesh)
            bm.free()
        prune(mesh,name,level)
    if not mesh.vertices: return [panels] if cloth else []
    budget=(340 if arm else 160) if cloth else next(v for k,v in targets.items() if k in name)
    budget*= [1,.51,.245][level]
    if level==2 and name.startswith(('Thigh','Shin','Foot')): budget*=1.35
    obj=bpy.data.objects.new('reduction',mesh)
    sc.collection.objects.link(obj)
    mod=obj.modifiers.new('Per-part target','DECIMATE')
    mod.ratio=min(1,budget/len(mesh.loop_triangles))
    mod.use_collapse_triangulate=True
    deps=bpy.context.evaluated_depsgraph_get()
    result=bpy.data.meshes.new_from_object(obj.evaluated_get(deps))
    bpy.data.objects.remove(obj,do_unlink=True)
    bpy.data.meshes.remove(mesh)
    return [result,panels] if cloth else [result]

def build(level):
    name='Mio-LOD'+str(level)
    verts,faces,colors,parts=[],[],[],[]
    seen=set()
    for src in source.objects:
        start=len(verts)
        for mesh in reduce_mesh(src,level):
            base=len(verts)
            for v in mesh.vertices:
                p=v.co.copy()
                if 'harness' in src.name and p.z>1.032 and p.y>0:
                    p.y*=1.085
                    p.x*=1.035
                verts.append(p)
            tint=mesh.color_attributes.get('Tint')
            for tri in mesh.loop_triangles:
                mat=mesh.materials[tri.material_index]
                face=tuple(base+k for k in tri.vertices)
                key=tuple(sorted(face))
                if key in seen or tri.area<1e-12: continue
                seen.add(key)
                faces.append(face)
                for k in tri.vertices:
                    colors.extend(tint.data[k].color if tint else mat.diffuse_color)
            bpy.data.meshes.remove(mesh)
        parts.append((src.name,start,len(verts)))
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(verts,[],faces)
    assert not mesh.validate()
    mesh.polygons.foreach_set('use_smooth',[True]*len(mesh.polygons))
    mesh.materials.append(material)
    col=mesh.color_attributes.new(name='Color',type='BYTE_COLOR',domain='CORNER')
    col.data.foreach_set('color',colors)
    mesh.update()
    obj=bpy.data.objects.new(name,mesh)
    sc.collection.objects.link(obj)
    for key,start,end in parts:
        if end>start: obj.vertex_groups.new(name=key).add(list(range(start,end)),1,'REPLACE')
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active=obj
    file=root/(name+'.glb')
    bpy.ops.export_scene.gltf(filepath=str(file),use_selection=True,export_animations=False,export_format='GLB')
    with file.open('rb') as f:
        header=f.read(20)
        doc=json.loads(f.read(struct.unpack_from('<I',header,12)[0]))
    assert len(doc['meshes'])==len(doc['materials'])==1
    prim,=doc['meshes'][0]['primitives']
    assert 'COLOR_0' in prim['attributes']
    n=doc['accessors'][prim['attributes']['POSITION']]['count']
    assert doc['accessors'][prim['indices']]['count']==len(faces)*3
    print(name,len(faces),'triangles',n,'export vertices',file.stat().st_size,'bytes',flush=True)
    return obj

lods=[build(i) for i in range(3)]
for obj in list(source.objects): bpy.data.objects.remove(obj,do_unlink=True)
for i,obj in enumerate(lods):
    obj.location.x=(i-1)*.98
bpy.ops.object.select_all(action='DESELECT')
sc.camera.data.ortho_scale=2.94
sc.camera.rotation_euler.x-=.042
sc.camera.location.z+=10.5*math.tan(.042)
sc.render.resolution_x=1620
sc.render.resolution_y=1080
sc.cycles.samples=6
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Mio-LODs.blend'),compress=True)
# Render the exported geometry, not the sculpt.
counts=[len(o.data.polygons) for o in lods]
for obj in lods: bpy.data.objects.remove(obj,do_unlink=True)
for i,count in enumerate(counts):
    bpy.ops.import_scene.gltf(filepath=str(root/f'Mio-LOD{i}.glb'))
    obj=bpy.context.selected_objects[0]
    assert len(obj.data.loop_triangles)==count and obj.data.color_attributes
    obj.location.x=(i-1)*.98
    lods[i]=obj
    print(i,'reimport OK',flush=True)
sc.render.filepath=str(root/'Mio-LODs.png')
bpy.ops.render.render(write_still=True)
for o in lods:
    o.rotation_mode='XYZ'
    o.rotation_euler.z=math.pi
sc.render.filepath=str(root/'Mio-LODs-back.png')
bpy.ops.render.render(write_still=True)
