"""Reload saved modular collection assets; verify one assembled mesh can be baked.
Usage: blender -b Art/Town/ModularHarbor/Harbor_Modules.blend -t 6 --python tools/harbor-modules/export_assembly.py -- /tmp/provisioner.bytes
The result is a native SKF1 authoring candidate, intentionally not in Resources.
"""
import bpy,sys,pathlib,json,struct
from mathutils import Vector
out=pathlib.Path(sys.argv[sys.argv.index("--")+1]);assert out.suffix==".bytes"
p=pathlib.Path(bpy.data.filepath).with_suffix(".json")
manifest=json.loads(p.read_text());modules=manifest["modules"]
for key,m in modules.items():
    c=bpy.data.collections[m["collection"]]
    assert c.asset_data and c.use_fake_user and len(c.objects)==m["objects"]
    assert (c.instance_offset-Vector(m["original_anchor"])).length<1e-6
sc=bpy.data.scenes["03 · Assembled harbor provisioner"];bpy.context.window.scene=sc
bpy.context.view_layer.update();deps=bpy.context.evaluated_depsgraph_get()
verts=[];indices=[];lookup={};seen=0
for inst in deps.object_instances:
    if not inst.is_instance or inst.object.type!="MESH":continue
    ob=inst.object;mat=inst.matrix_world.copy();normal=mat.to_3x3().inverted().transposed()
    mesh=ob.to_mesh();mesh.calc_loop_triangles();seen+=1
    for tri in mesh.loop_triangles:
        rgb=tuple(int(x) for x in mesh.materials[tri.material_index]["game_rgb"])
        for i in (tri.loops[0],tri.loops[2],tri.loops[1]):
            pos=mat@mesh.vertices[mesh.loops[i].vertex_index].co
            n=(normal@mesh.corner_normals[i].vector).normalized()
            key=(pos.x,pos.z,pos.y,n.x,n.z,n.y,*rgb,255)
            if key not in lookup:lookup[key]=len(verts);verts.append(key)
            indices.append(lookup[key])
    ob.to_mesh_clear()
names=manifest["assemblies"]["Provisioner assembled from shared modules"]
assert seen==sum(modules[r["module"]]["objects"] for r in names)
assert len(indices)//3==sum(modules[r["module"]]["triangles"] for r in names)
assert len(verts)<65535 and len(indices)//3<30000
bounds=[[min(v[i] for v in verts),max(v[i] for v in verts)] for i in range(3)]
assert min(bounds[1])>=-.005 and max(bounds[1])<6 and max(map(abs,bounds[0]))<3.5
with out.open("wb") as f:
    f.write(struct.pack("<4sII",b"SKF1",len(verts),len(indices)))
    for v in verts:f.write(struct.pack("<6f4B",*v))
    f.write(struct.pack("<"+"I"*len(indices),*indices))
raw=out.read_bytes();assert len(raw)==12+len(verts)*28+len(indices)*4
print("MODULAR_NATIVE_BAKE",json.dumps({"objects":seen,"vertices":len(verts),"triangles":len(indices)//3,"bounds_unity_m":bounds,"bytes":len(raw)}),flush=True)
