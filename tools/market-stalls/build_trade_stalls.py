"""Original decorative harbor smith / outfitter stalls (Blender 4.3).
Keep original 3.22 x 1.74m storefront envelope; existing licensed grocer
atlas tiles reused. No gameplay/collision changes.
"""
import bpy, bmesh, math, struct, sys, json, random
import numpy as np
from pathlib import Path
from mathutils import Vector
from math import sin,cos,pi
root=Path(__file__).resolve().parents[2]
out=Path(sys.argv[sys.argv.index("--")+1]).resolve() if "--" in sys.argv else root/"Art/Town/HarborTradeStalls"
out.mkdir(parents=True,exist_ok=True)
tex=root/'LocalPreviewQA/market-art-sample/pbr-export'
rng=random.Random(17234)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
mats={};groups={};objs=[]
def linear(v):return v/12.92 if v<=.04045 else ((v+.055)/1.055)**2.4
def make_mat(name,rgb,tile=-1,rough=.7,metal=0,strength=.5):
 m=bpy.data.materials.new(name);m.use_nodes=True
 nodes=m.node_tree.nodes;bs=next(n for n in nodes if n.type=='BSDF_PRINCIPLED')
 tint=tuple(linear(v) for v in rgb)
 bs.inputs['Base Color'].default_value=(*tint,1);bs.inputs['Roughness'].default_value=rough;bs.inputs['Metallic'].default_value=metal
 m.diffuse_color=(*tint,1)
 if tile>=0:
  path=tex/({0:'wood-albedo.jpg',1:'canvas-ivory-albedo.jpg',2:'canvas-green-albedo.jpg'}[tile])
  if path.is_file():im=bpy.data.images.load(str(path),check_existing=True)
  else:
   atlas=bpy.data.images.load(str(root/"SkyportUnity/Assets/Resources/TownLandmarks/grocer-albedo.png"),check_existing=True)
   arr=np.array(atlas.pixels[:],dtype=np.float32).reshape((1024,1024,4));x,y=[(0,0),(512,0),(0,512)][tile]
   patch=arr[y+16:y+496,x+16:x+496].copy()
   im=bpy.data.images.new("Existing atlas tile "+str(tile),width=480,height=480,alpha=True)
   im.pixels.foreach_set(patch.ravel())
  im.pack()
  t=nodes.new('ShaderNodeTexImage');t.image=im
  mul=nodes.new('ShaderNodeMixRGB');mul.blend_type='MULTIPLY';mul.inputs[0].default_value=1;mul.inputs[2].default_value=(*tint,1)
  # Match the existing grocer shader's measured warm wood calibration.
  if tile==0:mul.inputs[2].default_value=(min(1,tint[0]*2.8),min(1,tint[1]*2.4),min(1,tint[2]*2.0),1)
  m.node_tree.links.new(t.outputs['Color'],mul.inputs[1]);m.node_tree.links.new(mul.outputs[0],bs.inputs['Base Color'])
 mats[name]=(tile,strength,rough,*tint,metal)
 return m
wood=make_mat('Golden weathered oak',(.83,.80,.68),0,.74,0,.7)
edge=make_mat('Polished honey rim',(.99,.88,.69),0,.50,0,.65)
darkwood=make_mat('Carved timber recess',(.54,.48,.42),0,.83,0,.65)
linen=make_mat('Canvas ivory',(.98,.96,.91),1,.86,0,.51)
rust=make_mat('Russet canvas',(.50,.24,.16),1,.86,0,.55)
teal=make_mat('Teal canvas',(.76,.94,.93),2,.83,0,.52)
steel=make_mat('Forged steel',(.61,.67,.72),-1,.34,.75)
dark=make_mat('Dark oxide',(.24,.28,.31),-1,.72,.62)
edgeSteel=make_mat('Polished steel edges',(.88,.91,.92),-1,.23,.82)
brass=make_mat('Patinated brass',(.67,.50,.27),-1,.42,.58)
leather=make_mat('Leather dark',(.22,.12,.075),-1,.89)
leather2=make_mat('Leather warm',(.48,.30,.17),-1,.79)
glass=make_mat('Amber glass',(.97,.75,.38),-1,.29,.1)
bluegem=make_mat('Azure inset',(.22,.67,.81),-1,.28,.22)
redgem=make_mat('Ruby inset',(.62,.29,.23),-1,.30,.18)
charcoal=make_mat('Soot and charcoal',(.13,.11,.09),-1,.92)
def obj(o,name,m):
 o.name=name;o.data.materials.append(m);objs.append(o);return o
def box(name,p,sz,m,b=.013,rot=None):
 bpy.ops.mesh.primitive_cube_add(size=1,location=p);o=bpy.context.object;o.dimensions=sz;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 if rot:o.rotation_euler=rot
 obj(o,name,m)
 if b:
  mod=o.modifiers.new('Soft worn edges','BEVEL');mod.width=b;mod.segments=2;bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier=mod.name)
 return o
def rod(name,a,b,r,m,n=12,r2=None,smooth=True):
 a,b=Vector(a),Vector(b);d=b-a
 bpy.ops.mesh.primitive_cone_add(vertices=n,radius1=r,radius2=r if r2 is None else r2,depth=d.length,location=(a+b)*.5)
 o=bpy.context.object;o.rotation_euler=d.to_track_quat('Z','Y').to_euler()
 if smooth:
  for f in o.data.polygons:f.use_smooth=len(f.vertices)==4
 return obj(o,name,m)
def ico(name,p,scale,m,s=2):
 bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=s,radius=1,location=p);o=bpy.context.object;o.scale=scale;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 return obj(o,name,m)
def mesh(name,verts,faces,m):
 me=bpy.data.meshes.new(name);me.from_pydata(verts,[],faces);me.update()
 o=bpy.data.objects.new(name,me);bpy.context.scene.collection.objects.link(o);return obj(o,name,m)
def curve_h(x,y):
 u=(y+.80)/1.40
 # Smooth curved fabric travels over the posts, with a gentle cloth belly.
 return 2.285+.39*u-.056*sin(pi*u)-.025*cos(pi*x/1.49)**2*sin(pi*u)
def roof(dye):
 # Each strip shares identical edges and uses continuous support. No solid strips crossing beams.
 for i in range(12):
  a=-1.49+i*2.98/12;b=-1.49+(i+1)*2.98/12
  v=[];faces=[]
  for j in range(11):
   y=-.80+j*.14
   for x in (a,b):v.append((x,y,curve_h(x,y)))
  for j in range(10):faces.append((2*j,2*j+1,2*j+3,2*j+2))
  o=mesh('Seamed curved canvas',v,faces,linen if i%3==1 else dye)
  for f in o.data.polygons:f.use_smooth=True
  vv=[(a,-.805,curve_h(a,-.8)),(b,-.805,curve_h(b,-.8))]
  for j in range(7):
   x=b-(b-a)*j/6;vv.append((x,-.815,2.142-.038*sin(pi*j/6)))
  mesh('Hanging scalloped edge',vv,[tuple(range(len(vv)))],linen if i%3==1 else dye)
 for x in (-1.40,1.40):
  for j in range(10):
   a=-.79+j*.139;b=a+.139
   rod('Continuous roof support',(x,a,curve_h(x,a)-.045),(x,b,curve_h(x,b)-.045),.029,edge,8)
 rod('Front awning rod',(-1.45,-.78,2.23),(1.45,-.78,2.23),.025,darkwood,10)
 rod('Rear awning rod',(-1.45,.58,2.61),(1.45,.58,2.61),.035,edge,10)
def body(dye):
 box('Recessed counter',(0,-.015,.45),(2.6,.91,.80),darkwood,.025)
 box('Carved bottom plinth',(0,-.02,.095),(2.79,1.07,.17),wood,.022)
 box('Counter polished top',(0,-.02,.944),(2.86,1.14,.13),edge,.023)
 for i in range(10):
  x=-1.19+i*.264
  box('Raised oak panel',(x,-.495,.47),(.24,.075,.62),wood,.017)
  for z in (.23,.71):rod('Panel nail',(x,-.54,z),(x,-.556,z),.013,brass,6)
 for side in (-1,1):
  x=side*1.33
  box('Carved vertical post',(x,.39,1.23),(.132,.132,2.46),darkwood,.013)
  box('Post plinth',(x,.39,.14),(.205,.205,.24),edge,.018)
  for z in (.55,1.93):box('Copper belt',(x,.39,z),(.153,.153,.065),brass,.006)
  rod('Diagonal brace',(x,.39,1.98),(x,-.39,2.27),.034,wood,10)
  p=(x,-.42,1.91)
  rod('Lantern chain',(x,-.42,2.16),(x,-.42,2.055),.013,brass,8)
  box('Lantern glass',p,(.15,.15,.24),glass,.012)
  for z in (1.775,2.043):box('Lantern cap',(x,-.42,z),(.198,.198,.055),dark,.012)
  for sx in (-1,1):
   for sy in (-1,1):box('Lantern iron frame',(x+.075*sx,-.42+.075*sy,1.91),(.018,.018,.24),dark,.004)
 roof(dye)
def smith():
 body(rust)
 # Sculpted fantasy workshop display, rounded decorative anvil, ingots, hammer, sample ores and quench pot.
 box('Smith leather pad',(-.60,-.05,1.018),(.71,.68,.025),leather2,.012)
 for i in range(3):
  x=-.91+i*.19
  box('Stacked metal specimen',(x,-.18,1.085),(.164,.34,.12),steel if i%2 else dark,.018)
  if i==1:box('Sample billet',(x,-.06,1.177),(.165,.25,.065),edgeSteel,.012)
 # Build the original prop silhouette from three sculptural beveled pieces.
 box('Anvil wooden stand',(.65,.04,1.073),(.48,.43,.126),wood,.026)
 box('Anvil flanged foot',(.65,.04,1.171),(.46,.36,.080),dark,.017)
 # Narrow waist and flared cap.
 ico('Anvil curved waist',(.65,.04,1.272),(.15,.128,.12),dark,2)
 box('Anvil polished workface',(.65,.04,1.363),(.51,.32,.077),steel,.018)
 rod('Decorative tapered horn',(.39,.04,1.35),(.14,.04,1.36),.108,steel,16,.012)
 box('Anvil rear heel',(.945,.04,1.333),(.155,.216,.100),dark,.013)
 # Tool, resting on tabletop, ore samples in a small tray.
 rod('Hammer wood handle',(-.19,.19,1.044),(.17,.20,1.082),.027,wood,10)
 box('Hammer head',(.19,.20,1.095),(.148,.16,.11),dark,.019,(0,.10,.15))
 box('Ore tray',(-1.10,.24,1.04),(.36,.28,.064),darkwood,.012)
 for i in range(4):ico('Ore nugget',(-1.21+.075*i,.24,1.10+rng.random()*.035),(.052,.05,.048),bluegem if i==2 else charcoal,1)
 # Front trade medallion - sculpted and legible at distance.
 box('Smith sign tile',(0,-.571,.44),(.52,.05,.26),darkwood,.022)
 rod('Smith sign haft',(-.055,-.606,.375),(.063,-.606,.50),.017,brass,8)
 box('Smith sign head',(.057,-.606,.50),(.147,.03,.057),brass,.008)
def gear():
 body(teal)
 # Leather-lined, sloped display boxes keep the three ceremonial fantasy props from reading as scattered sticks.
 for i,(gem,tilt) in enumerate([(bluegem,-.08),(redgem,0),(bluegem,.08)]):
  x=-.86+.51*i
  box('Equipment display plinth',(x,.02,1.04),(.43,.65,.09),darkwood,.019)
  box('Leather display insert',(x,.02,1.096),(.365,.58,.029),leather,.012)
  # purely visual game merchandise: stepped fantasy blade, decorative gold crossguard and pommel.
  rod('Leather decorative hilt',(x,-.233,1.141),(x,-.065,1.147),.029,leather2,10)
  ico('Gem pommel',(x,-.253,1.141),(.042,.038,.035),gem,2)
  rod('Decorative guard',(x-.115,-.066,1.15),(x+.115,-.066,1.15),.024,brass,10)
  v=[(x-.057,-.052,1.153),(x+.057,-.052,1.153),(x+.038,.265,1.183),(x,.37,1.195),(x-.038,.265,1.183),(x,-.052,1.177),(x,.265,1.203)]
  mesh('Fantasy blade facet A',v,[(0,5,6,4),(4,6,3)],steel)
  mesh('Fantasy blade facet B',v,[(5,1,2,6),(6,2,3)],edgeSteel)
 # Ornate shield on separate presentation stand, model front medallion and rivets.
 box('Shield stand',(.91,.04,1.045),(.42,.43,.095),darkwood,.022)
 center=(.91,.025,1.15)
 rod('Shield rim',(.91,.025,1.095),(.91,.025,1.152),.202,brass,32)
 rod('Shield face',(.91,.025,1.152),(.91,.025,1.187),.177,steel,32)
 ico('Raised shield gemstone',(.91,.025,1.202),(.073,.073,.045),bluegem,2)
 for i in range(8):
  a=i*pi/4;ico('Shield rim stud',(.91+.173*cos(a),.025+.173*sin(a),1.198),(.017,.017,.013),brass,1)
 box('Outfitter front sign',(0,-.571,.44),(.52,.05,.26),darkwood,.022)
 ico('Guild shield medallion',(0,-.607,.443),(.105,.023,.125),brass,2)
 ico('Guild medallion gem',(0,-.63,.45),(.05,.012,.06),bluegem,2)
smith();groups['smith']=objs;objs=[]
gear();groups['gear']=objs;objs=[]
def uv_assign(o):
 me=o.data;uv=me.uv_layers.active or me.uv_layers.new(name='Trade surface')
 ext=[max(v.co[i] for v in me.vertices)-min(v.co[i] for v in me.vertices) for i in range(3)];long=max(range(3),key=lambda i:ext[i])
 offset=rng.random()
 for face in me.polygons:
  axis=max(range(3),key=lambda i:abs(face.normal[i]));axes=[i for i in range(3) if i!=axis]
  if long in axes:axes.remove(long);axes.append(long)
  for li in face.loop_indices:
   v=me.vertices[me.loops[li].vertex_index].co
   uv.data[li].uv=(v[axes[0]]*1.8+offset,v[axes[1]]*.78+offset*.57)
for items in groups.values():
 for o in items:uv_assign(o)
def export(name,items):
 verts=[];indices=[];cache={}
 for o in items:
  me=o.data
  if any(len(f.vertices)>4 for f in me.polygons):
   bm=bmesh.new();bm.from_mesh(me);bmesh.ops.triangulate(bm,faces=list(bm.faces));bm.to_mesh(me);bm.free();me.update()
  me.calc_loop_triangles();me.calc_tangents(uvmap=me.uv_layers.active.name);matrix=o.matrix_world.to_3x3();norm=matrix.inverted().transposed();uv=me.uv_layers.active.data
  material=mats[me.materials[0].name]
  for tri in me.loop_triangles:
   for j in (0,2,1):
    li=tri.loops[j];loop=me.loops[li];v=o.matrix_world@me.vertices[loop.vertex_index].co;n=(norm@me.corner_normals[li].vector).normalized();t=matrix@loop.tangent;t=t-n*t.dot(n)
    if t.length<.0001:t=n.orthogonal()
    t.normalize();sign=-1 if loop.bitangent_sign>0 else 1
    coords=uv[li].uv
    a=(v.x,v.z,v.y,n.x,n.z,n.y,t.x,t.z,t.y,float(sign),coords.x,coords.y,*material)
    k=tuple(round(c,5) for c in a)
    if k not in cache:cache[k]=len(verts);verts.append(a)
    indices.append(cache[k])
 low=[min(v[i] for v in verts) for i in range(3)];high=[max(v[i] for v in verts) for i in range(3)]
 assert -1.61<=low[0] and high[0]<=1.61 and -.87<=low[2] and high[2]<=.87 and -.005<=low[1] and high[1]<=2.75
 assert len(verts)<65535 and len(indices)//3<17000
 p=out/(name+'.bytes')
 with p.open('wb') as f:
  f.write(struct.pack('<4sII',b'STP1',len(verts),len(indices)))
  for v in verts:f.write(struct.pack('<12fi6f',*v))
  f.write(struct.pack('<%dI'%len(indices),*indices))
 return {'objects':len(items),'vertices':len(verts),'triangles':len(indices)//3,'bounds':[low,high],'bytes':p.stat().st_size}
clearance={}
for name,items in groups.items():
 gaps=[]
 for o in items:
  if o.name.startswith(('Seamed curved canvas','Hanging scalloped edge')):continue
  for v in o.data.vertices:
   p=o.matrix_world@v.co
   if abs(p.x)<=1.49 and -.80<=p.y<=.60 and p.z>=2.05:gaps.append((curve_h(p.x,p.y)-p.z,o.name))
 worst=min(gaps)
 assert worst[0]>.004,(name,worst)
 clearance[name]={'minimum_support_gap_m':worst[0],'closest':worst[1],'samples':len(gaps)}
(out/'roof-clearance.json').write_text(json.dumps(clearance,indent=2))
stats={n:export(n,items) for n,items in groups.items()}
(out/'stats.json').write_text(json.dumps(stats,indent=2))
# Stage original source and independent studio inspection. Native exports already use local coordinates.
for i,(name,items) in enumerate(groups.items()):
 col=bpy.data.collections.new('GAME '+name);bpy.context.scene.collection.children.link(col)
 for o in items:
  for c in list(o.users_collection):c.objects.unlink(o)
  col.objects.link(o);o.location.x+=(-1.8 if i==0 else 1.8)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(out/'HarborTradeStalls.blend'))
bpy.ops.mesh.primitive_plane_add(size=20,location=(0,0,-.04));g=bpy.context.object
g.data.materials.append(make_mat('Preview plaza',(.4,.42,.43)))
scene=bpy.context.scene;scene.render.engine='BLENDER_EEVEE_NEXT';scene.render.resolution_x=1240;scene.render.resolution_y=780;scene.render.resolution_percentage=100;scene.world.color=(.12,.12,.12)
def aim(o,target):o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
for loc,power,size,color in [((-3,-5,7),1750,5,(1,.84,.68)),((5,-1,5),1150,4,(.76,.86,1)),((0,4,5),1300,4,(1,.92,.75))]:
 bpy.ops.object.light_add(type='AREA',location=loc);l=bpy.context.object;l.data.energy=power;l.data.shape='DISK';l.data.size=size;l.data.color=color;aim(l,(0,0,1.2))
bpy.ops.object.camera_add(location=(4,-8,5.4));cam=bpy.context.object;aim(cam,(0,0,1.3));cam.data.type='ORTHO';cam.data.ortho_scale=8;scene.camera=cam
scene.render.filepath=str(out/'both.png');bpy.ops.render.render(write_still=True)
for name,x in [('smith',-1.8),('gear',1.8)]:
 cam.location=(x+.8,-4.6,3.5);aim(cam,(x,0,1.25));cam.data.ortho_scale=4.0
 scene.render.filepath=str(out/(name+'.png'));bpy.ops.render.render(write_still=True)
print('TRADE STALL STAGING PASS',json.dumps(stats),flush=True)
