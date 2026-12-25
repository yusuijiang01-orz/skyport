"""Blender 4.x -> SKB1 native rigid-skin mesh, lossless geometry/UV/weights.
Run blender -b <source.blend> --python tools/boss-rig/export_rig.py -- <output-dir> <beast|dwarf|crawler>.
Studio meshes/lights are excluded; all armature-bound triangle geometry is included.
"""
import bpy, sys, struct, pathlib, math, json
from mathutils import Vector
from collections import defaultdict
out, kind = sys.argv[sys.argv.index("--")+1:]
out=pathlib.Path(out);out.mkdir(parents=True,exist_ok=True)
arm=next(o for o in bpy.data.objects if o.type=="ARMATURE")
bones=list(arm.data.bones);ids={b.name:i for i,b in enumerate(bones)}
# Reflection to Unity: +Y up, -Z faces forward. Reverse winding.
def xyz(v): return (float(v.x),float(v.z),float(v.y))
objs=[o for o in bpy.data.objects if o.type=="MESH" and any(m.type=="ARMATURE" and m.object==arm for m in o.modifiers)]
assert len(objs)=={"beast":21,"dwarf":5,"crawler":85}[kind]
world=[o.matrix_world@v.co for o in objs for v in o.data.vertices]
lo=[min(x[i] for x in world) for i in range(3)];hi=[max(x[i] for x in world) for i in range(3)]
# The final boss is ~3.9 m long, elite is ~2.15 m high.
scale=(3.9/(hi[1]-lo[1])) if kind=="beast" else (2.15/(hi[2]-lo[2])) if kind=="dwarf" else (1.36/(hi[0]-lo[0]))
origin=Vector((0,0,lo[2]))
def point(v):return xyz((v-origin)*scale)
def color(c):return tuple(float(x) for x in c[:3])
def srgb(c):return tuple(12.92*x if x<.0031308 else 1.055*x**(1/2.4)-.055 for x in c)
matlist=[];materials={};by_mat=defaultdict(list);verts=[];lookup={}
def material(m):
 if m.name in materials:return materials[m.name]
 bs=next(n for n in m.node_tree.nodes if n.type=="BSDF_PRINCIPLED")
 base=color(bs.inputs["Base Color"].default_value)
 emit=tuple(c*min(2.,bs.inputs["Emission Strength"].default_value)*.60 for c in color(bs.inputs["Emission Color"].default_value))
 tex=""
 link=bs.inputs["Base Color"].links
 if link:
  n=link[0].from_node
  if n.type=="TEX_IMAGE": image=n.image;base=(1.,1.,1.)
  elif n.type=="MIX_RGB":
   texnodes=[l.from_node for sock in n.inputs for l in sock.links if l.from_node.type=="TEX_IMAGE"]
   image=texnodes[0].image if texnodes else None
   # Blender's source multiply color is retained.
   for sock in n.inputs[1:]:
    if not sock.is_linked:base=color(sock.default_value);break
  else: image=None
  if image:
   tex=kind+"-"+pathlib.Path(image.name).stem
   p=out/(tex+".png")
   if image.packed_file:
    p.write_bytes(image.packed_file.data)
   else:
    image.save_render(str(p))
   assert p.read_bytes()[:8]==b'\x89PNG\r\n\x1a\n'
 i=len(matlist);materials[m.name]=i;matlist.append((m.name,tex,srgb(base),emit));return i
triangles=0
for o in objs:
 d=o.data;d.calc_loop_triangles();normalmat=o.matrix_world.to_3x3().inverted().transposed()
 uv=d.uv_layers.active.data if d.uv_layers.active else None
 weights=[]
 for v in d.vertices:
  pairs=[(g.weight,ids[o.vertex_groups[g.group].name]) for g in v.groups if o.vertex_groups[g.group].name in ids and g.weight>1e-5]
  assert len(pairs)==1 and abs(pairs[0][0]-1)<.001,(o.name,v.index,pairs)
  weights.append(pairs[0][1])
 for t in d.loop_triangles:
  mat=material(d.materials[t.material_index]);triangles+=1
  for li in (t.loops[0],t.loops[2],t.loops[1]):
   vi=d.loops[li].vertex_index
   n=normalmat@d.corner_normals[li].vector
   key=point(o.matrix_world@d.vertices[vi].co)+xyz(n.normalized())+(tuple(uv[li].uv) if uv else (0.,0.))+(weights[vi],)
   if key not in lookup: lookup[key]=len(verts);verts.append(key)
   by_mat[mat].append(lookup[key])
assert triangles=={"beast":18302,"dwarf":17972,"crawler":8486}[kind]
def string(f,s):
 b=s.encode("utf8"); f.write(struct.pack("<H",len(b)));f.write(b)
with (out/(kind+".bytes")).open("wb") as f:
 f.write(struct.pack("<4s4i",b"SKB1",len(bones),len(matlist),len(verts),triangles))
 for i,b in enumerate(bones):
  parent=ids[b.parent.name] if b.parent else -1
  assert parent<i
  string(f,b.name);f.write(struct.pack("<i3f",parent,*point(arm.matrix_world@b.head_local)))
 for name,tex,base,emit in matlist:
  string(f,name);string(f,tex);f.write(struct.pack("<6f",*base,*emit))
 for v in verts:f.write(struct.pack("<8fH",*v))
 for i in range(len(matlist)):
  ind=by_mat[i];f.write(struct.pack("<i",len(ind)));f.write(struct.pack("<"+"I"*len(ind),*ind))
print('SKB1',kind,'bones',len(bones),'materials',len(matlist),'vertices',len(verts),'triangles',triangles,'extent',[(hi[i]-lo[i])*scale for i in range(3)])
