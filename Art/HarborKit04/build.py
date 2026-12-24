import bpy,bmesh,math,json,zipfile
from math import sin,cos,pi,sqrt
from mathutils import Vector
from pathlib import Path
out=Path(__file__).resolve().parent
bpy.ops.wm.read_factory_settings(use_empty=True)
# Local Unity metres: x across, y up, z depth. Fit existing eaves and waterline.
wood=0x673f32; dark=0x392839; gold=0xf2b453; cream=0xffe4ae; blue=0x255375; teal=0x148582; red=0xc74c35
parts=[]; mats={}
def start(name,pos):
 global vs,fs,cs,label,offset
 vs=[];fs=[];cs=[];label=name;offset=pos
def solid(rows,colors,cap=None):
 n=len(rows[0]);k=len(vs)
 for row in rows:vs.extend((x,z,y) for x,y,z in row)
 for i,c in enumerate(colors):
  u=k+i*n
  for j in range(n):
   a=u+j;b=u+(j+1)%n
   fs.append((a,b,b+n,a+n));cs.append(c)
 for u in (k,k+n*(len(rows)-1)):
  for j in range(1,n-1,2):
   fs.append((u,u+j,u+j+1,u+j+2));cs.append(cap or colors[0])
def box(x,y,z,w,h,d,c):
 solid([[(x+a*w/2,y+t*h/2,z+b*d/2) for a,b in [(-1,-1),(1,-1),(1,1),(-1,1)]] for t in [-1,1]],[c])
def spin(x,z,prof,colors,n=8,ratio=1):
 solid([[(x+r*cos(i*2*pi/n),y,z+r*ratio*sin(i*2*pi/n)) for i in range(n)] for y,r in prof],colors,colors[-1])
def finish():
 m=bpy.data.meshes.new(label);m.from_pydata(vs,[],fs)
 bm=bmesh.new();bm.from_mesh(m);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
 assert all(e.is_manifold for e in bm.edges)
 bm.to_mesh(m);bm.free();m.update()
 ob=bpy.data.objects.new(label,m);bpy.context.scene.collection.objects.link(ob);ob.location=offset
 uv=m.uv_layers.new();palette=list(dict.fromkeys(cs))
 for c in palette:
  if c not in mats:
   mat=bpy.data.materials.new('%06x'%c);mat.diffuse_color=[((c>>i&255)/255)**2.2 for i in (16,8,0)]+[1];mats[c]=mat
  m.materials.append(mats[c])
 faces=[]
 for f,c in zip(m.polygons,cs):
  assert len(f.vertices)==4 and f.area>1e-8
  f.material_index=palette.index(c)
  for l,t in zip(f.loop_indices,[(0,0),(1,0),(1,1),(0,1)]):uv.data[l].uv=t
  faces.extend(reversed(f.vertices[:]))
 parts.append(dict(key=label,v=[round(t,6) for v in m.vertices for t in (v.co.x,v.co.z,v.co.y)],q=faces,c=cs))
 print(label,len(cs),'quads')
start('Lateen',(-5,0,0))
spin(0,0,[(0,.84),(.13,.92),(.42,1.07),(.48,1.09)],[dark,blue,cream],12,1.94)
spin(0,0,[(.48,.053),(4,.032)],[wood],6)
for side in [-1,1]:
 rows=[[(x,y,z*side) for x,y,z in [(-.012,.71,.07),(-.012,.71,3.104),(-.012,3.65,.2),(-.012,3.91,.135)]],
       [(x+.024,y,z) for x,y,z in [(-.012,.71,.07),(-.012,.71,3.104*side),(-.012,3.65,.2*side),(-.012,3.91,.135*side)]]]
 rows[0]=[(x,y,z if i else z) for i,(x,y,z) in enumerate(rows[0])]
 rows[1][0]=(.012,.71,.07*side)
 solid(rows,[cream if side<0 else 0x405977])
finish()
start('ReadingLamp',(0,0,0))
spin(0,0,[(0,.33),(.12,.22),(.14,.063),(1.81,.045)],[blue,gold,wood],8)
box(.21,1.8,0,.46,.075,.076,wood)
spin(.4,0,[(1.306,.35),(1.34,.39),(1.8,.18),(1.82,.142)],[gold,0xf5b447,wood],10)
finish()
start('Basin',(4,0,0))
spin(0,0,[(0,.84),(.08,.87),(.29,.984),(.32,1),(.41,1),(.435,.93),(.37,.89)],[cream,cream,blue,gold,teal,cream],20)
finish()
start('Trough',(0,-3,0))
box(0,0,0,.85,.16,.52,wood)
for side in [-1,1]:
 box(0,.08,.24*side,.85,.18,.05,0xc58754)
 box(.4*side,.08,0,.05,.18,.43,0xc58754)
 box(0,-.05,.23*side,.89,.06,.052,blue)
finish()
start('RoofLoft',(0,5,0))
for side in [-1,1]:
 rows=[]
 for x in [-4.375,-4.25,-3.61,0,3.61,4.25,4.375]:
  curve=.21*(abs(x)/4.375)**6
  rows.append([(x,y+curve,z*side) for y,z in [(5.58,0),(5.87,0),(5.07,1.92),(3.79,4.54),(3.58,4.54),(4.88,1.92)]])
 solid(rows,[red,wood,red,red,wood,red],dark)
box(0,5.89,0,8.8,.16,.21,gold)
finish()
(out/'HarborFixtures.json').write_text(json.dumps(dict(parts=parts),separators=(',',':')))
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Harbor.blend'))
bpy.ops.export_scene.gltf(filepath=str(out/'Harbor.glb'),export_format='GLB')
with zipfile.ZipFile(out/'Modules.zip','w',zipfile.ZIP_DEFLATED) as z:
 for ob in bpy.context.scene.objects:
  bpy.ops.object.select_all(action='DESELECT');ob.select_set(True)
  path=out/(ob.name+'.glb');bpy.ops.export_scene.gltf(filepath=str(path),use_selection=True);z.write(path,path.name)
