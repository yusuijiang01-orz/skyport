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
# Match metre footprints of the existing seats, pier and farm sockets.
start('Bench',(-4,0,0))
for i in range(4):box(0,.47,-.29+i*.19,1.79,.09,.17,wood)
for t in [-1,1]:
 box(t*.69,.49,.28,.11,.98,.135,blue)
 box(t*.69,.23,-.27,.11,.46,.135,blue)
 box(t*.69,.388,0,.12,.08,.8,dark)
 box(t*.69,.99,.28,.135,.06,.15,gold)
for y in [.77,.94]:box(0,y,.377,1.79,.15,.08,wood)
finish()
start('Barrel',(-2,0,0))
spin(0,0,[(0,.30),(.08,.32),(.12,.33),(.32,.36),(.54,.349),(.59,.349),(.66,.337),(.685,.33),(.69,.30)],[wood,blue,0xb7693d,wood,blue,wood,gold,0x51bbcd],12)
finish()
start('Lamp',(0,0,0))
spin(0,0,[(0,.18),(.42,.16),(.5,.19),(.57,.098),(2.85,.073),(2.95,.265),(3.48,.34),(3.53,.44),(3.78,.09),(3.91,.035)],[blue,gold,dark,blue,wood,0xffce70,wood,blue,gold],8)
for i in range(4):box(.285*cos(i*pi/2),3.214,.285*sin(i*pi/2),.044,.58,.044,dark)
finish()
start('Bed',(2,0,0))
for x in [-.68,.68]:
 for z in [-.94,.94]:box(x,.17,z,.14,.34,.14,dark)
 box(x,.79,.99,.128,.78,.15,wood);box(x,1.2,.99,.15,.08,.17,gold)
box(0,.32,0,1.55,.24,2.13,wood);box(0,.76,1,1.51,.68,.105,teal)
box(0,.5,0,1.49,.23,2,cream);box(0,.63,-.31,1.52,.15,1.41,blue)
for z in [-.85,-.77,.31]:box(0,.715,z,1.53,.026,.042,gold)
for x in [-.36,.36]:spin(x,.66,[(.584,.23),(.69,.355),(.79,.265)],[cream,0xfff3dc],8,.65)
finish()
start('Bistro',(4,0,0))
spin(0,0,[(0,.32),(.08,.29),(.15,.14),(.61,.09),(.72,.31),(.74,.62),(.82,.62),(.84,.57)],[blue,gold,wood,blue,dark,wood,gold],12)
spin(0,0,[(.84,.09),(.98,.14),(1.09,.06),(1.12,.09)],[teal,blue,gold],8)
finish()
start('Bobber',(0,-2,0))
spin(0,0,[(-.16,.025),(-.07,.105),(.02,.13),(.12,.11),(.18,.025),(.34,.019)],[cream,cream,red,red,gold],8)
finish()
start('Gate',(0,5,0))
for i in [-1,1]:
 box(i*2.78,2.53,0,.56,5.06,.76,red)
 for y in [.27,3.67,4.91]:box(i*2.78,y,0,.7,.2,.9,gold if y>1 else blue)
 box(i*2.78,4.36,0,1.51,.21,1.24,wood)
box(0,4.06,0,6.8,.53,1.04,wood)
rows=[]
for x in [-3.89,-3.21,-2.7,0,2.7,3.21,3.89]:
 rows.append([(x,y+.37*(abs(x)/3.89)**6,z) for y,z in [(4.59,-.96),(4.59,.96),(4.75,.96),(5.11,.12),(5.11,-.12),(4.75,-.96)]])
solid(rows,[blue]*6,gold)
box(0,4.07,-.55,1.31,.78,.12,gold);box(0,4.07,-.63,1.19,.66,.06,teal)
finish()
start('Hull',(-7,0,0))
for kind in range(3):
 rows=[]
 for j in range(15):
  t=j/14;r=1.36*sqrt(max(.004,1-t**3));h=.2*t*t
  lo,hi,w,u=[(.11,.93+h,.76,1),(.31,.43,.89,.94),(.93+h,.99+h,.95,.95)][kind]
  rows.append([(a*r,b,j*.57) for a,b in [(-w,lo),(w,lo),(u,hi),(-u,hi)]])
 solid(rows,[[cream,blue,0xdeac7e][kind]]*14)
finish()
start('Column',(4,3,0))
spin(0,0,[(0,.47),(.06,.46),(.11,.36),(.89,.315),(.94,.4),(1,.46)],[wood,cream,0xd3c4a8,cream,gold],10)
finish()
start('Pumpkin',(2,-2,0))
spin(0,0,[(.035,.14),(.15,.31),(.33,.36),(.52,.265),(.57,.096)],[0xd86125,0xed8026,0xff9931,0xf59a38],10,.95)
spin(0,0,[(.55,.065),(.68,.037)],[0x558243],6)
finish()
(out/'HarborProps.json').write_text(json.dumps(dict(parts=parts),separators=(',',':')))
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Harbor.blend'))
bpy.ops.export_scene.gltf(filepath=str(out/'Harbor.glb'),export_format='GLB')
with zipfile.ZipFile(out/'Modules.zip','w',zipfile.ZIP_DEFLATED) as z:
 for ob in bpy.context.scene.objects:
  bpy.ops.object.select_all(action='DESELECT');ob.select_set(True)
  path=out/(ob.name+'.glb');bpy.ops.export_scene.gltf(filepath=str(path),use_selection=True);z.write(path,path.name)
