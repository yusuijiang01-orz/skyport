"""An actual 280x260 metre three-terrace Grand Capital authoring scene.
Links the six real landmark .blend collections (not studio or reference art).
All route tests use evaluated geometry, including linked structures.
blender -b -t 6 --python-exit-code 1 --python tools/grand-capital/build_grand_terrain.py -- <blend> <preview>
"""
import bpy,sys,pathlib,random,math,json,hashlib
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from math import sin,cos,pi,sqrt
from collections import defaultdict
out,preview=map(lambda p:pathlib.Path(p).resolve(),sys.argv[sys.argv.index("--")+1:])
root=pathlib.Path(__file__).resolve().parents[2];base=root/"Art/Town/GrandCapital"
out.parent.mkdir(parents=True,exist_ok=True);preview.mkdir(parents=True,exist_ok=True)
plan=json.loads((base/"plan.json").read_text());rng=random.Random(7405)
bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene;sc.name="Grand Capital | Three terraces and connected routes"
sys.path.insert(0,str(pathlib.Path(__file__).parent))
from architecture_mesh import *
from capital_routes import PLATFORMS,RAMPS,STAIRS,EDGES,NODES,DESTINATIONS,segments,polyline,routes,terrain_height,verify_layout,slope,in_polygon
# Original art palette: pale worn limestone, wind-cut mountain rock, blue
# architectural metal, muted greens. All surfaces exist as real geometry.
cliff=[material("Weathered mountain rock "+str(i),h,noise=.24) for i,h in enumerate(["778588","718184","667479","8b9997","9ea8a5","536c75"])]
grass=[material("Terrace alpine garden "+str(i),h,noise=.22) for i,h in enumerate(["798d69","849770","6f8461","90a27a"])]
path=[material("Pale worn paving "+str(i),h,noise=.12) for i,h in enumerate(["c8c7b8","b7bdb9","d2d1c5","b5bcb9","c1c3b6"])]
soil=material("Deep garden earth","626c57",noise=.22)
wood=material("Alpine cedar wood","766246",noise=.18)
leaves=[material("Alpine pine "+str(i),h,noise=.18) for i,h in enumerate(["3b6559","4b7562","597f66","738c70"])]
water=material("Shallow glacial turquoise","44879a",.24,.28,noise=.06)
trail=material("Raised terrace line","e6d3a2",.54,.22)
def group(n,parent=None,asset=False):
 c=bpy.data.collections.new(n);(parent or sc.collection).children.link(c)
 if asset:c.asset_mark();c.use_fake_user=True
 return c
game=group("GAME · Grand terrain");
walk=group("Walkable terrace and ramp surfaces",game,True);rock=group("Rock retaining terrain",game,True);paving=group("Roads and central compass plaza",game,True);stairs=group("Central monumental stairways",game,True);garden=group("Terrace gardens and boundary stone",game,True)
landmarks=group("LINKED · Six existing original landmarks");reserved=group("PREVIEW · Two undeveloped site outlines");studio=group("PREVIEW ONLY")
# Terrain top sampled in true in-polygon grid; use a convex polygon shared
# with the independent route math. The slab under the walkable top isn't a false plane.
surface=Mesh()
for name,h,p in PLATFORMS:
 surface.add([(x,y,h) for x,y in p],[tuple(range(len(p)))],grass[1])
 # Closed slab wall plus jagged visible native mountain shelf under its edge.
 m=Mesh();n=len(p)
 # Subdivide each contour into ~6m sections, then vary lower layers.
 pts=[]
 for a,b in zip(p,p[1:]+p[:1]):
  k=math.ceil(math.dist(a,b)/6)
  pts.extend([(a[0]+(b[0]-a[0])*i/k,a[1]+(b[1]-a[1])*i/k) for i in range(k)])
 n=len(pts);v=[]
 center=Vector((sum(x for x,y in p)/len(p),sum(y for x,y in p)/len(p)))
 for lev in range(4):
  for i,(x,y) in enumerate(pts):
   q=Vector((x,y));u=(q-center).normalized()
   # lower layers taper inward toward the rocky core; top is exact.
   inset=0 if lev==0 else (2.3 if lev==1 else 6.0 if lev==2 else 12.5)+rng.uniform(-1.4,1.4)
   zz=h if lev==0 else (h-1.1 if lev==1 else h-8.0 if lev==2 else h-21)+rng.uniform(-.3,.3)*(0 if lev==1 else 3)
   q-=u*inset;v.append((q.x,q.y,zz))
 for j in range(3):
  for i in range(n):
   k=j*n+i;l=j*n+(i+1)%n;a=v[k];b=v[l];c=v[k+n];d=v[l+n];mat=cliff[(i+j*2)%len(cliff)]
   m.add([a,b,c,d],[(0,2,1),(1,2,3)],mat)
 m.add(v[-n:],[tuple(reversed(range(n)))],cliff[5])
 m.finish(name+" cliff under terrace",rock,0)
 # Low retaining coping only along exterior sides, never across ramp landings.
# These are actual continuous mountain slopes beneath the stairs and
# switchbacks. They join the three terraces into a single landform rather
# than isolated floating slabs. The steep rock is not an accessible route;
# its crown is always at least .34m below the real walking surfaces.
transition=Mesh()
for name,y0,y1,z0,z1,nstairs,sw in STAIRS:
 steps=math.ceil((y1-y0)/2.4);nx=70;grid=[]
 for j in range(steps+1):
  t=j/steps
  for i in range(nx+1):
   x=-140+i*280/nx;y=y0+t*(y1-y0)
   h=z0+t*(z1-z0)-.60
   # The adjoining plateau sides conceal the tiny .6m downstand.
   h+=rng.uniform(-.23,.12)
   grid.append((x,y,h))
 for j in range(steps):
  for i in range(nx):
   a=j*(nx+1)+i;b=a+1;c=a+nx+1;d=c+1
   transition.add([grid[k] for k in (a,b,c,d)],[(0,1,2),(1,3,2)],cliff[2] if (i*7+j*3)%13==0 else cliff[1])
 # Continue both outer cliff skirts with an actual sloping ridge.
 for s in (-1,1):
  for j in range(steps):
   t0=j/steps;t1=(j+1)/steps
   ya=y0+t0*(y1-y0);yb=y0+t1*(y1-y0)
   ha=z0+t0*(z1-z0)-.60;hb=z0+t1*(z1-z0)-.60
   transition.add([(s*140,ya,ha),(s*140,yb,hb),(s*132,yb,hb-20),(s*132,ya,ha-20)],[(0,1,2),(0,2,3)],cliff[(j+2)%6])
# Angular outcrops are clustered away from both traversable ramps and
# the central stairs. Their geometry is authored, not a checkerboard texture.
rgen=random.Random(512)
for name,y0,y1,z0,z1,_,sw in STAIRS:
 for i in range(52):
  y=rgen.uniform(y0+2.5,y1-2.5);t=(y-y0)/(y1-y0);x=rgen.uniform(-135,135)
  rr=rgen.uniform(1.2,3.8)
  if abs(x)<sw/2+rr+3:continue
  if any(abs(x-(a[0]+(b[0]-a[0])*t))<w/2+rr+3 for _,a,b,w in RAMPS if a[1]==y0):continue
  rockbase=z0+(z1-z0)*t-.6;h=rgen.uniform(1.5,4.2)
  n=8;rot=rgen.random()*pi;verts=[]
  for frac,rad in [(0,.96),(.33,1),(.70,.72),(1,.26)]:
   for j in range(n):
    a=rot+2*pi*j/n;factor=rgen.uniform(.84,1.14)
    verts.append((x+rr*rad*factor*cos(a),y+rr*.76*rad*factor*sin(a),rockbase+h*frac+rgen.uniform(-.18,.18)))
  for j in range(3):
   for k in range(n):
    a=j*n+k;b=j*n+(k+1)%n;c=a+n;d=b+n
    transition.add([verts[a],verts[b],verts[c],verts[d]],[(0,1,2),(1,3,2)],cliff[(2+k//3)%5])
  transition.add(verts[-n:],[tuple(range(n))],cliff[2])
transition.finish("Continuous mountainside below transport inclines",rock)
# Precisely north-south cross-section means the entire ramp mouths are flush.
ramp_visual=Mesh()
for name,a,b,w in RAMPS:
 x0,y0,z0=a;x1,y1,z1=b;v=[(x0-w/2,y0,z0),(x0+w/2,y0,z0),(x1+w/2,y1,z1),(x1-w/2,y1,z1)]
 surface.add(v,[(0,1,2,3)],path[2])
 ramp_visual.add([*v,*[(x,y,z-.55) for x,y,z in v]],[(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7),(4,5,6,7)],cliff[2])
 n=math.ceil(math.dist(a,b)/2.3)
 # Graded stone route surface split into visible flagstones / narrow decorative edges.
 for i in range(n):
  t0=i/n;t1=(i+1)/n;xx0=x0+(x1-x0)*t0;xx1=x0+(x1-x0)*t1
  yy0=y0+(y1-y0)*t0;yy1=y0+(y1-y0)*t1
  hh0=z0+(z1-z0)*t0+.025;hh1=z0+(z1-z0)*t1+.025
  for j in range(6):
   f0=(j/6-.5)*w+.04;f1=((j+1)/6-.5)*w-.04
   ramp_visual.add([(xx0+f0,yy0,hh0),(xx0+f1,yy0,hh0),(xx1+f1,yy1,hh1),(xx1+f0,yy1,hh1)],[(0,1,2,3)],path[(i+j*3)%5])
  # Solid low protective edges run the full grade.
  for s in (-1,1):
   q0=(xx0+s*(w/2-.22),yy0,hh0+.24);q1=(xx1+s*(w/2-.22),yy1,hh1+.24)
   if 1<=i<n-1:ramp_visual.rod(q0,q1,.16,marble,6)
   if 1<=i<n-1 and i%3==0:
    ramp_visual.box(q0[0],q0[1],hh0+.27,.46,.63,.54,stone[2])
    ramp_visual.box(q0[0],q0[1],hh0+.58,.55,.72,.10,gold)
 # Visible piers below deck, placed beneath not through the walkable surface.
 for i in range(1,5):
  t=i/5;x=x0+(x1-x0)*t;y=y0+(y1-y0)*t;h=z0+(z1-z0)*t
  for s in (-1,1):
   q=x+s*w*.30
   ramp_visual.box(q,y,(h-.60+z0-7)/2,1.65,2.38,h-.60-(z0-7),cliff[1])
   ramp_visual.box(q,y,h-.92,2.3,2.95,.55,marble)
surface.finish("Exact walkable surfaces: 3 terraces plus 4 ramps",walk);ramp_visual.finish("Four stone inclines with grades below 20 percent",paving)
# Central stairs are a shorter route for future actual step-aware locomotion.
# They have real 25cm risers and landing treads; no simulation of player ascent.
m=Mesh()
for name,y0,y1,z0,z1,n,w in STAIRS:
 for i in range(n):
  a=y0+i*(y1-y0)/n;b=y0+(i+1)*(y1-y0)/n;h=z0+(i+1)*(z1-z0)/n
  m.box(0,(a+b)/2,(h+z0-1.2)/2,w,b-a,h-z0+1.2,stone[i%5])
  m.box(0,(a+b)/2,h-.024,w+.045,b-a+.010,.064,path[(i+1)%5])
  for s in (-1,1):
   m.box(s*(w/2+.18),(a+b)/2,h+.23,.39,b-a+.015,.52,marble)
   if i%8==0:m.box(s*(w/2+.18),(a+b)/2,h+.65,.7,.65,.32,stone[2])
m.finish("88 actual stairs and stone balustrades",stairs)
# Real paving ribbons connect the route graph on each terrace. Keep the
# portal and mine landings flush; stop paving at reserved building boundaries.
m=Mesh();seen=set()
for edge_idx,(name,a,b) in enumerate(segments()):
 if a[2]!=b[2]:continue
 dx,dz=b[0]-a[0],b[1]-a[1];l=math.hypot(dx,dz);nx,nz=-dz/l,dx/l
 # Main and mine avenues 4-7m broad. Don't add overlapping mesh under buildings.
 half=3.2 if name.startswith("arrival→gate") or name.startswith("gate_south") else 2.3
 if name in ("mine_front→mine_through","gate_south→gate_north"):half=2.2
 if name=="east_cross→guild":half=1.8
 if name in ("academy_approach→academy","cathedral_approach→cathedral","upper_square→sanctuary"):half=1.0
 # For paths passing actual structures, the existing asset floor covers
 # the interior, while the city surface remains a continuous under-layer.
 n=math.ceil(l/1.8)
 for i in range(n):
  t0=i/n;t1=(i+1)/n
  for j in range(4):
   s0=-half+2*half*j/4+.027;s1=-half+2*half*(j+1)/4-.027
   pts=[(a[0]+dx*t+nx*s,a[1]+dz*t+nz*s,a[2]+.012+edge_idx*.0012) for t,s in [(t0,s0),(t0,s1),(t1,s1),(t1,s0)]]
   # Near building thresholds, only the native floor should be visible.
   xx=sum(p[0] for p in pts)/4;yy=sum(p[1] for p in pts)/4
   if (abs(xx)<5.7 and -82.2<yy<-73.8) or (abs(xx+80)<19.65 and -114.7<yy<-87.3):continue
   if not all(terrain_height(x,y) is not None and abs(terrain_height(x,y)-a[2])<.04 for x,y,z in pts):continue
   m.add(pts,[(3,2,1,0)],path[(i+j)%5])
# Lower and upper civic open squares, central engraved circular compass.
# Inlaid annular segments real surfaces, not a photo or placeholder building.
def ring_flat(m,x,y,h,r0,r1,mat,count=96):
 for i in range(count):
  a=2*pi*i/count;b=2*pi*(i+1)/count
  m.add([(x+r*cos(t),y+r*sin(t),h) for r,t in [(r0,a),(r1,a),(r1,b),(r0,b)]],[(0,1,2,3)],mat[i%len(mat)] if isinstance(mat,list) else mat)
for r0,r1,mat in [(0,7,path),(7,7.18,gold),(7.18,14,path),(14,14.3,azure),(14.3,19.2,path),(19.2,19.55,trail),(19.55,22,path)]:
 ring_flat(m,0,0,8.045,r0,r1,mat)
for i in range(8):
 a=2*pi*i/8;v=[(0,0,8.07),(4.5*cos(a-.26),4.5*sin(a-.26),8.07),(17*cos(a),17*sin(a),8.07),(4.5*cos(a+.26),4.5*sin(a+.26),8.07)]
 m.add(v,[(0,1,2),(0,2,3)],azure if i%2==0 else trail)
# Small upper landing cobbles and entry arrival stone medallion.
ring_flat(m,0,-112,.045,2.5,6.5,path,60);ring_flat(m,0,-112,.05,2.38,2.5,azure,60)
m.finish("Connected roads and larger engraved compass plaza",paving)
# Original new landscape dressing kept well clear of all essential routes and
# all eight reserved building plots. No fake buildings are placed in open sites.
sites=[]
for b in plan["landmarks"]:
 x,y=b["center"];w,d=b.get("footprint",b.get("footprint_local"))
 if abs(b.get("yaw",0))==90:w,d=d,w
 sites.append((x,y,w/2,d/2,b["base_y"]))
def away(x,y,h,r):
 for sx,sy,w,d,level in sites:
  if abs(level-h)<.1 and abs(x-sx)<=w+r+1.8 and abs(y-sy)<=d+r+1.8:return False
 for _,a,b in segments():
  if a[2]!=h or b[2]!=h:continue
  dx=b[0]-a[0];dy=b[1]-a[1];t=max(0,min(1,((x-a[0])*dx+(y-a[1])*dy)/(dx*dx+dy*dy)))
  if math.hypot(x-a[0]-dx*t,y-a[1]-dy*t)<r+4.5:return False
 return math.hypot(x,y)>24+r or h!=8
m=Mesh()
# Actual low polygon cedars, planters and meadow island borders.
def pine(m,x,y,z,h):
 m.lathe(x,y,[(z,.32),(z+h*.87,.16)],wood,8)
 for j in range(4):
  q=z+h*(.20+j*.18);r=h*(.26-j*.041);top=q+h*(.48-j*.035)
  m.lathe(x,y,[(q,r),(q+.13,r*.98),(top,.06)],leaves[j%4],9,rng.random()*pi)
parks=[(-122,-110,0),(-40,-106,0),(50,-113,0),(105,-103,0),(-121,-72,0),(95,-75,0),
 (-120,-33,8),(-79,16,8),(-37,18,8),(36,18,8),(117,9,8),(85,31,8),
 (-125,97,22),(-43,116,22),(44,117,22),(125,96,22)]
for cx,cy,h in parks:
 p=next(p for _,hh,p in PLATFORMS if hh==h)
 for j in range(12):
  a=rng.random()*2*pi;rr=rng.uniform(1.8,11.8);x=cx+rr*cos(a);y=cy+rr*sin(a)
  if not in_polygon((x,y),p) or not away(x,y,h,3.2):continue
  pine(m,x,y,h,rng.uniform(3.1,6.5))
 # Low planted rectangular garden beds with single unobtrusive stone rim.
 if away(cx,cy,h,5) and in_polygon((cx,cy),p):
  m.box(cx,cy,h+.10,6.1,3.1,.2,stone[1]);m.box(cx,cy,h+.23,5.74,2.74,.18,grass[0])
  for j in range(5):
   q=cx+(j-2)*1.0;m.lathe(q,cy,[(h+.32,.12),(h+.69,.27),(h+.94,.05)],leaves[j%4],8)
   for side in(-1,1):
    m.box(q,cy+side*.9,h+.37,.38,.36,.11,grass[3])

m.finish("Alpine pines and raised planter gardens",garden)
# The remaining two sites are shown only as subtle preview outlines, not geometry
# colliders/building boxes. Their future envelopes are still reserved in the plan.
r=Mesh()
for b in plan["landmarks"]:
 if b["state"]!="planned":continue
 x,y=b["center"];w,d=b["footprint"];h=b["base_y"]+.05
 for s in (-1,1):
  r.box(x+s*w/2,y,h,.13,d,.05,gold)
  r.box(x,y+s*d/2,h,w,.13,.05,gold)
r.finish("Future landmark reservation outlines, no gameplay",reserved)
# Link only the authored GAME collections from original .blend source files.
specs=[
 ("city_gate",base/"Gate/City_Gate.blend","GAME · City gate architecture",None),
 ("central_portal",base/"Portal/Central_Portal.blend","GAME · Portal architecture","FX · Separate emissive geometry"),
 ("mine_hall",base/"MineHall/Mine_Hall.blend","GAME · Mine hall architecture",None),
 ("floating_rune_tower",base/"RuneTower/Rune_Tower.blend","GAME · Rune tower architecture","FX · Rune ribbon and light traces"),
 ("angel_sanctuary",base/"AngelSanctuary/Angel_Sanctuary.blend","GAME · Angel sanctuary architecture",None),
 ("academy",base/"MagicAcademy/Magic_Academy.blend","GAME · Magic academy architecture",None)]
linked_files={}
for id,p,name,fx in specs:
 site=next(b for b in plan["landmarks"] if b["id"]==id)
 with bpy.data.libraries.load(str(p),link=True) as (src,dst):
  assert name in src.collections,(id,name)
  dst.collections=[name]+([fx] if fx else [])
 for i,c in enumerate(dst.collections):
  o=bpy.data.objects.new(id+(" magic geometry" if i else " authored building"),None);landmarks.objects.link(o)
  o.instance_type="COLLECTION";o.instance_collection=c
  o.location=(*site["center"],site["base_y"]+.055)
  o.rotation_euler.z=math.radians(site.get("yaw",0))
 linked_files[id]={"source":str(p.relative_to(base)),"sha256":hashlib.sha256(p.read_bytes()).hexdigest()}
# Preview mountain peaks and a cloud-blue backdrop are outside playable terrain.
p=Mesh()
for j in range(8):
 x=-173+j*47;y=174+rng.uniform(-2,40);h=rng.uniform(60,108)
 n=13;rot=rng.random()*pi;rr=rng.uniform(36,51);vs=[]
 for level,radius in [(-45,rr),(2,rr*.90),(h*.39,rr*.65),(h*.70,rr*.42),(h*.89,rr*.21),(h,rr*.05)]:
  ox=rng.uniform(-rr*.13,rr*.13);oy=rng.uniform(-rr*.10,rr*.10)
  for k in range(n):
   a=rot+2*pi*k/n;factor=rng.uniform(.78,1.16)
   vs.append((x+radius*factor*cos(a)+ox,y+radius*factor*sin(a)+oy,level+rng.uniform(-2,2)))
 for i in range(5):
  for k in range(n):
   a=i*n+k;b=i*n+(k+1)%n;c=a+n;d=b+n
   mat=marble if i>=4 or i==3 and k%3!=0 else cliff[(k+j)%6]
   p.add([vs[a],vs[b],vs[c],vs[d]],[(0,1,2),(1,3,2)],mat)
 p.add(vs[-n:],[tuple(range(n))],marble)
p.finish("Distant mountain silhouettes (preview only)",studio)
sun=bpy.data.lights.new("Golden morning","SUN");sun.energy=2.8;sun.angle=.14;sun.color=(1,.91,.78);o=bpy.data.objects.new("Golden morning",sun);studio.objects.link(o);o.rotation_euler=(.55,-.44,-.48)
world=bpy.data.worlds.new("Mountain sky");world.use_nodes=True;world.node_tree.nodes["Background"].inputs[0].default_value=(.28,.43,.64,1);world.node_tree.nodes["Background"].inputs[1].default_value=.65;sc.world=world
def camera(n,pos,target,scale=None):
 d=bpy.data.cameras.new(n);o=bpy.data.objects.new(n,d);studio.objects.link(o);o.location=pos;o.rotation_euler=(Vector(target)-o.location).to_track_quat("-Z","Y").to_euler();d.clip_end=1000
 if scale:d.type="ORTHO";d.ortho_scale=scale
 else:d.lens=28
 return o
overview=camera("Connected three levels aerial",(195,-350,278),(0,12,5),447)
arrival=camera("Gate approach at player height",(2,-112,3.1),(0,-74,11))
plaza=camera("Central plaza toward portal",(6,-9,12),(68,0,20))
sc.camera=overview;sc.render.engine="CYCLES";sc.cycles.samples=28;sc.cycles.use_denoising=False;sc.render.resolution_x=1700;sc.render.resolution_y=1100;sc.render.resolution_percentage=100
sc.view_settings.view_transform="AgX";sc.render.image_settings.file_format="PNG"
# The six source collections actually participate in evaluated geometry.
# Assemble BVH on all built city terrain and linked real models, no preview
# landscaping, undeveloped site outlines or camera backdrop.
bpy.context.view_layer.update();deps=bpy.context.evaluated_depsgraph_get()
def in_game(ob):
 return any(c==game or c.name in game.children for c in ob.users_collection)
vs=[];fs=[];counts=defaultdict(int)
for inst in deps.object_instances:
 ob=inst.object
 if ob.type!="MESH":continue
 if inst.is_instance:
  if not inst.parent or inst.parent.original.name not in {o.name for o in landmarks.objects}:continue
  category="linked_landmarks"
 else:
  if not in_game(ob.original):continue
  category="terrain_geometry"
 me=ob.to_mesh();me.calc_loop_triangles();k=len(vs);vs.extend(inst.matrix_world@v.co for v in me.vertices);fs.extend(tuple(k+i for i in t.vertices) for t in me.loop_triangles)
 counts[category]+=len(me.loop_triangles);ob.to_mesh_clear()
assert counts["linked_landmarks"]>300000 and counts["terrain_geometry"]>5000,dict(counts)
bvh=BVHTree.FromPolygons(vs,fs,all_triangles=True)
layout_count=verify_layout();floor_checks=body_checks=0;max_error=0
for name,a,b in segments():
 dx,dz=b[0]-a[0],b[1]-a[1];l=math.hypot(dx,dz);n=math.ceil(l/.5)
 for side in (-.45,0,.45):
  old=None
  for i in range(n+1):
   t=i/n;x=a[0]+dx*t-side*dz/l;y=a[1]+dz*t+side*dx/l;z=terrain_height(x,y)
   assert z is not None,(name,x,y)
   # Cast from just above body ground to test real continuous terrain,
   # including the separate linked mine and gate floors.
   hit=bvh.ray_cast(Vector((x,y,z+.235)),Vector((0,0,-1)),.44)[0]
   assert hit is not None and abs(hit.z-z)<=.14,(name,x,y,z,hit)
   max_error=max(max_error,abs(hit.z-z));floor_checks+=1
   q=Vector((x,y,z))
   if old is not None:
    offset=q-old;length=offset.length
    for h in (.35,1.15,1.9):
     result=bvh.ray_cast(old+Vector((0,0,h)),offset/length,length)[0]
     assert result is None,(name,tuple(old),tuple(q),h,result);body_checks+=1
   old=q
# Verify physical steps individually from downward rays at their centres.
step_checks=0
for name,y0,y1,z0,z1,n,w in STAIRS:
 for i in range(n):
  yy=y0+(i+.5)*(y1-y0)/n;h=z0+(i+1)*(z1-z0)/n
  q=bvh.ray_cast(Vector((0,yy,h+.10)),Vector((0,0,-1)),.25)[0]
  assert q is not None and abs(q.z-h)<.015,(name,i,q);step_checks+=1
report={"schema":1,"dimensions_m":[280,260],"terrace_heights_m":[0,8,22],"authored_landmarks":linked_files,"terrain_triangles":counts["terrain_geometry"],"linked_landmark_triangles":counts["linked_landmarks"],"route_count":len(DESTINATIONS),"layout_sample_count":layout_count,"actual_floor_support_rays":floor_checks,"actual_body_clearance_rays":body_checks,"actual_stair_tread_rays":step_checks,"max_floor_height_error_m":round(max_error,5),"ramp_slopes":{name:round(slope(a,b),5) for name,a,b,w in RAMPS},"routes":routes(),"runtime_connected":False}
print("GRAND_TERRAIN_VERIFIED",json.dumps(report),flush=True)
# Relative links make the assembly portable with the original repository.
for lib in bpy.data.libraries:
 if pathlib.Path(bpy.path.abspath(lib.filepath)).is_absolute():
  old=pathlib.Path(bpy.path.abspath(lib.filepath)).resolve()
  if old.is_relative_to(base):lib.filepath="//"+str(pathlib.Path("..")/old.relative_to(base))
bpy.context.preferences.filepaths.save_version=0;bpy.ops.wm.save_as_mainfile(filepath=str(out),compress=True)
report["blend_sha256"]=hashlib.sha256(out.read_bytes()).hexdigest();report["plan_sha256"]=hashlib.sha256((base/"plan.json").read_bytes()).hexdigest()
out.with_suffix(".json").write_text(json.dumps(report,indent=2)+"\n")
for cam,name in [(overview,"Grand_Capital_Route_Assembly.png"),(arrival,"Grand_Capital_Gate_Approach.png"),(plaza,"Grand_Capital_Plaza_Approach.png")]:
 sc.camera=cam;sc.render.filepath=str(preview/name);bpy.ops.render.render(write_still=True)
