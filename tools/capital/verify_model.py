"""Reopen the actual .blend and check every authored structure against its
plan envelope (Blender X/Y map to Unity X/Z). This tests asset geometry, not Unity.
"""
import bpy,json,pathlib,math,sys
root=pathlib.Path(__file__).resolve().parents[2]
d=json.loads((root/"Art/Town/Capital/layout.json").read_text());b={s["id"]:s for s in d["structures"]}
bounds={k:[[1e9,-1e9] for _ in range(3)] for k in b};counts={k:0 for k in b}
overhead=[];deps=bpy.context.evaluated_depsgraph_get()
def record(box,v):
 for j in range(3):box[j][0]=min(box[j][0],v[j]);box[j][1]=max(box[j][1],v[j])
for inst in deps.object_instances:
 ob=inst.object
 if ob.type!="MESH":continue
 name=inst.parent.original.name if inst.is_instance and inst.parent else ob.original.name
 key=name.split(" / ")[0]
 if key not in b and not name.startswith("Open main gate"):continue
 me=ob.to_mesh();me.calc_loop_triangles()
 if key in b:
  for v in me.vertices:record(bounds[key],inst.matrix_world@v.co)
  counts[key]+=len(me.loop_triangles)
 else:
  for tri in me.loop_triangles:
   verts=[inst.matrix_world@me.vertices[i].co for i in tri.vertices]
   mn=min(v.z for v in verts);lo=min(v.x for v in verts);hi=max(v.x for v in verts)
   if hi>-5.7 and lo<5.7:overhead.append(mn)
 ob.to_mesh_clear()
assert all(counts.values()),[k for k,n in counts.items() if not n]
excess=[]
# Decorative trim can extend by a maximum of 40cm beyond nominal rectangles.
# The route solver pads footprints with the same 40cm in addition to the actor radius.
for k,s in b.items():
 box=bounds[k]
 for axis,coord,size in [(0,"x","w"),(1,"z","d")]:
  over=max(s[coord]-s[size]/2-box[axis][0],box[axis][1]-(s[coord]+s[size]/2))
  excess.append((round(over,4),k,axis))
assert max(excess)[0]<=.4,sorted(excess,reverse=True)[:8]
assert overhead and min(overhead)>=8-1e-5, min(overhead)
print("CAPITAL_BOUNDS",json.dumps({"structures":len(b),"max_trim_overhang_m":max(excess)[0],"clear_arch_min_height_m":min(overhead),"total_structure_triangles":sum(counts.values())}),flush=True)
