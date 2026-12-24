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
# Continuous rolled tile shell and raised end caps
for village in [False,True]:
 start('Mountain' if village else 'Market',(-4 if village else 4,5,0))
 for s in [-1,1]:
  for i in range(16):
   x=(i-8)*.45
   rows=[]
   for z,y in ([(0,5.02),(2.09,3.48),(3.38,3.18)] if village else [(0,2.10),(2.38,.29),(3.08,-.14)]):
    rows.append([(x+1.5*u,y+v+(.29*(abs(x+1.5*u)/3.6)**6 if village and z>3 else 0),s*z) for u,v in [(0,-.11),(.30,-.11),(.30,.025),(.195,.11),(.105,.11),(0,.025)]])
   solid(rows,[0x405977 if i%3 else 0x364b69,0x344762 if i%2 else 0x405977],gold if i%6==0 else dark)
 box(0,5.12 if village else 2.19,0,7.51,.21,.28,dark)
 for s in [-1,1]:box(s*3.68,5.16 if village else 2.23,0,.19,.28,.35,gold)
 finish()
start('Lantern',(-1,-2,1))
spin(0,0,[(-.58,.025),(-.36,.047),(-.31,.15),(-.26,.15),(-.15,.225),(.14,.225),(.26,.15),(.32,.16),(.36,.06)],[gold,dark,gold,red,0xff7635,red,gold,dark],12)
for i in range(8):box(.224*cos(pi*i/4),0,.224*sin(pi*i/4),.019,.31,.019,wood)
finish()
start('Skyship',(0,0,3.5))
rows=[];cols=[]
for i in range(-10,11):
 a=i*1.54/10
 for delta in ([-.014,.014] if i%2==0 and abs(i)<9 else [0]):
  t=a+delta
  rows.append([(3.8*sin(t),1.52*cos(t)*sin(j*pi/8),1.46*cos(t)*cos(j*pi/8)) for j in range(16)])
  cols.append(wood if delta>0 else (cream if i%2 else 0xedb56e))
solid(rows,cols[1:],gold)
spin(0,0,[(-3.03,1.35),(-2.86,2),(-2.46,2.24),(-2.3,2.31),(-2.22,2.29)],[dark,wood,teal,gold],16,.34)
for s in [-1,1]:
 for t in [-1,1]:box(1.53*s,-1.72,.47*t,.065,1.28,.065,dark)
 box(-3.53,s*.57,0,1.11,1.18,.14,teal)
 for i in range(-3,4):box(i*.42,-2.61,s*.71*sqrt(1-(i*.42/2.24)**2),.21,.18,.085,gold)
 box(0,0,s*1.45,.82,.76,.08,teal)
 box(0,0,s*1.5,.54,.1,.046,gold)
 box(0,0,s*1.5,.1,.54,.046,gold)
finish()
start('Skiff',(-5,-2,0))
rows=[]
for i in range(-8,9):
 r=sqrt(1-i*i/68);z=i*.324
 rows.append([(x*r,y+.14*(i/8)**4,z) for x,y in [(-.53,-.14),(.53,-.14),(.89,.15),(.95,.4),(.84,.4),(.75,.18),(-.75,.18),(-.84,.4),(-.95,.4),(-.89,.15)]])
# separate convex keel and gunwales for clean end caps
solid([[r[i] for i in [0,1,2,9]] for r in rows],[blue]*16)
for ids in [[2,3,4,5],[6,7,8,9]]:solid([[r[i] for i in ids] for r in rows],[cream]*16)
for i in [-5,0,5]:box(0,.31,i*.324,1.8*sqrt(1-i*i/68),.08,.27,wood)
finish()
start('Beacon',(6,-2,0))
spin(0,0,[(i*1.1,1.45-.1*i) for i in range(7)]+[(6.8,1.5),(6.97,1.5),(7,.83),(8.14,.83),(8.22,1.4),(9.3,.12),(9.62,.045)],[cream,red]*3+[dark,blue,gold,0xffc35d,dark,red,gold],16)
for i in range(12):
 a=i*pi/6
 box(.84*cos(a),7.56,.84*sin(a),.08,1.2,.08,dark)
 box(1.38*cos(a),7.21,1.38*sin(a),.054,.52,.054,wood)
for i in range(3):box(0,1.1+i*2,-1.38+.18*i,.36,.59,.13,blue)
finish()
start('Desk',(2,-2,0))
box(0,.99,0,1.55,.12,2.92,0xd39756)
box(0,.902,0,1.47,.063,2.81,gold)
for s in (-1,1):
 for t in (-1,1):
  x=s*.61;z=t*1.24
  box(x,.45,z,.14,.9,.14,wood);box(x,.09,z,.165,.12,.165,gold)
 box(0,.69,s*.99,1.32,.39,.61,dark)
 for y in [.592,.792]:
  box(-.67,y,s*.99,.078,.17,.56,wood);box(-.739,y,s*.99,.07,.054,.17,gold)
finish()
start('Planter',(0,-3,0))
spin(0,0,[(-.18,.42),(.07,.51),(.09,.55),(.16,.55),(.164,.49)],[0xad5139,wood,0xe98950,dark],8,.37)
for i in range(5):
 x=(i-2)*.18;y=.21+.048*sin(i*5)
 spin(x,.06*cos(i*3),[(.133,.043),(y,.112),(y+.063,.05),(y+.093,.092),(y+.15,.045)],[0x427345,0x80ab45,red if i%2 else cream,gold],4)
finish()
(out/'HarborKit.json').write_text(json.dumps(dict(parts=parts),separators=(',',':')))
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Harbor.blend'))
bpy.ops.export_scene.gltf(filepath=str(out/'Harbor.glb'),export_format='GLB')
with zipfile.ZipFile(out/'Modules.zip','w',zipfile.ZIP_DEFLATED) as z:
 for ob in bpy.context.scene.objects:
  bpy.ops.object.select_all(action='DESELECT');ob.select_set(True)
  path=out/(ob.name+'.glb');bpy.ops.export_scene.gltf(filepath=str(path),use_selection=True);z.write(path,path.name)
