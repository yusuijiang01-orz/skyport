"""Original Rock Crawler Blender source. All rigidly weighted parts are genuine 3D geometry.
Run blender -b --python create_crawler.py -- <repository-root>.
"""
import bpy, math, sys, pathlib, random
import numpy as np
from mathutils import Vector, Quaternion
root=pathlib.Path(sys.argv[sys.argv.index("--")+1])
out=root/"Art/Enemies/RockCrawler";out.mkdir(parents=True,exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
rng=random.Random(4721)
parts=[]; bones=[("root",None,(0,0,0)),("chest","root",(0,0,.30)),("head","chest",(0,-.37,.30))]
for side in (-1,1):
 s="L" if side<0 else "R"
 for i,y in enumerate((-.25,.015,.28)):
  hip=(side*.27,y,.32);knee=(side*(.49 if i!=1 else .57),y+(-.08 if i==0 else .07 if i==2 else 0),.34)
  bones.extend([(f"leg_{s}{i}_upper","chest",hip),(f"leg_{s}{i}_lower",f"leg_{s}{i}_upper",knee)])
 bones.append((f"jaw_{s}","head",(side*.12,-.53,.22)))
def mat(name,c,metal=0,rough=.65,emit=None):
 m=bpy.data.materials.new(name);m.diffuse_color=(*c,1);m.use_nodes=True
 bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(*c,1);bs.inputs['Metallic'].default_value=metal;bs.inputs['Roughness'].default_value=rough
 if emit:bs.inputs['Emission Color'].default_value=(*emit,1);bs.inputs['Emission Strength'].default_value=.55
 return m
dark=mat("Chitin underside",(.028,.047,.041),.12,.65)
shell=mat("Weathered jade chitin",(.21,.29,.24),.25,.48)
# Deterministic 256px authored mineral coloration: layered mottling, curved fine veins.
N=256;Y,X=np.mgrid[0:N,0:N].astype(np.float32);X/=N;Y/=N
f=(np.sin(X*math.tau*5+np.sin(Y*math.tau*3)*1.6)+np.sin(Y*math.tau*7+np.sin(X*math.tau*4)*2.2))*.5
g=np.sin((X+Y)*math.tau*17+np.sin(Y*math.tau*5)*1.7)
noise=np.random.default_rng(4721).normal(0,.018,(N,N))
c=np.clip(.52+.065*f+.027*g+noise,0,1)
vein=np.maximum(0,np.abs(np.sin((X*.7+Y)*math.tau*8+np.sin(X*math.tau*3)*1.1))-.975)*18
pixels=np.stack([np.clip(c*.45+vein*.11,0,1),np.clip(c*.62+vein*.17,0,1),np.clip(c*.57+vein*.12,0,1),np.ones_like(c)],axis=-1).astype(np.float32)
im=bpy.data.images.new("CrawlerCarapace",width=N,height=N,alpha=True);im.pixels.foreach_set(pixels.ravel());im.filepath_raw=str(out/"CrawlerCarapace.png");im.file_format='PNG';im.save();im.pack()
bs=shell.node_tree.nodes.get('Principled BSDF');tex=shell.node_tree.nodes.new('ShaderNodeTexImage');tex.image=im;shell.node_tree.links.new(tex.outputs['Color'],bs.inputs['Base Color'])
trim=mat("Scored shell rims",(.095,.17,.13),.28,.48)
legmat=mat("Slate exoskeleton",(.10,.16,.14),.21,.52)
claw=mat("Obsidian mandible",(.035,.05,.046),.43,.38)
gold=mat("Amber mouth joints",(.23,.115,.037),.25,.64)
crystal=[mat("Jade mineral deep",(.06,.32,.15),.38,.25, (.025,.12,.045)),mat("Jade mineral bright",(.15,.69,.37),.28,.20,(.045,.24,.10)),mat("Jade mineral pale",(.37,.87,.55),.30,.21,(.06,.22,.09))]
eye=mat("Amber-green eyes",(.52,.94,.35),.15,.22,(.23,.46,.06))
def tag(o,n,b,m,smooth=True):
 o.name=n;o.data.materials.append(m)
 for p in o.data.polygons:p.use_smooth=smooth
 parts.append((o,b));return o
def sphere(n,p,sc,b,m,seg=16,rings=8,rot=None):
 bpy.ops.mesh.primitive_uv_sphere_add(segments=seg,ring_count=rings,location=p)
 o=bpy.context.object;o.scale=sc
 if rot:o.rotation_mode='QUATERNION';o.rotation_quaternion=rot
 return tag(o,n,b,m)
def link(n,a,b,r1,r2,bone,m,seg=10):
 a,b=Vector(a),Vector(b);d=b-a
 bpy.ops.mesh.primitive_cone_add(vertices=seg,radius1=r1,radius2=r2,depth=d.length,location=(a+b)/2)
 o=bpy.context.object;o.rotation_mode='QUATERNION';o.rotation_quaternion=d.to_track_quat('Z','Y')
 return tag(o,n,bone,m)
def crystalmesh(n,p,rad,h,tilt,bone):
 p=Vector(p);axis=Vector(tilt).normalized();q=axis.to_track_quat('Z','Y');nside=6
 verts=[]
 for z,r in [(0,rad*.76),(h*.62,rad),(h*.88,rad*.68)]:
  for i in range(nside):
   a=math.tau*i/nside;verts.append(p+q@Vector((math.cos(a)*r,math.sin(a)*r,z)))
 verts.append(p+axis*h)
 faces=[tuple(range(nside-1,-1,-1))]
 for j in range(2):
  for i in range(nside):faces.append((j*nside+i,j*nside+(i+1)%nside,(j+1)*nside+(i+1)%nside,(j+1)*nside+i))
 for i in range(nside):faces.append((2*nside+i,2*nside+(i+1)%nside,18))
 me=bpy.data.meshes.new(n);me.from_pydata(verts,[],faces);me.update();o=bpy.data.objects.new(n,me);bpy.context.collection.objects.link(o);parts.append((o,bone))
 for m in crystal:me.materials.append(m)
 for i,f in enumerate(me.polygons):f.material_index=(i+len(n))%3;f.use_smooth=False
# Organic underbody, overlapping armored carapace and scored rims.
sphere("Abdomen underbody",(0,.10,.28),(.34,.49,.21),"chest",dark,24,12)
sphere("Pronotum armor",(0,-.20,.40),(.38,.30,.22),"chest",shell,24,12)
sphere("Main split carapace L",(-.17,.18,.43),(.228,.43,.245),"chest",shell,24,12)
sphere("Main split carapace R",(.17,.18,.43),(.228,.43,.245),"chest",shell,24,12)
for s in (-1,1):
 for i,y in enumerate((-.035,.11,.26,.39)):
  sphere("Layered rim %s %s"%(s,i),(s*(.31-.015*i),y,.40-.013*i),(.067,.145,.105),"chest",trim,12,6,Quaternion((0,0,1),s*.18))
 for i in range(4):
  y=.03+i*.115
  crystalmesh("Mineral edge %s %s"%(s,i),(s*(.20+i*.013),y,.55-.021*i),.055+rng.random()*.026,.11+rng.random()*.095,(s*.35,.22,1),"chest")
crystalmesh("Central ore spear",(0,.19,.59),.105,.29,(.13,.28,1),"chest")
crystalmesh("Central companion ore",(-.075,.33,.57),.068,.19,(-.34,.28,1),"chest")
crystalmesh("Rear ore",(0,.42,.48),.068,.18,(.10,.6,1),"chest")
sphere("Head armored mask",(0,-.43,.31),(.235,.21,.16),"head",shell,20,10)
sphere("Mouth opening",(0,-.55,.24),(.14,.08,.075),"head",dark,14,7)
for s,name in ((-1,"L"),(1,"R")):
 for i in range(2):
  sphere("Eye "+name+str(i),(s*(.165+i*.033),-.522+i*.045,.347+i*.038),(.043-i*.006,.032,.032),"head",eye,12,6)
 a=(s*.12,-.53,.22);b=(s*.22,-.64,.19);c=(s*.20,-.76,.17);d=(s*.075,-.80,.19);bn="jaw_"+name
 sphere("Mandible base "+name,a,(.065,.065,.058),bn,gold,12,6)
 link("Mandible base blade "+name,a,b,.062,.048,bn,claw,12)
 link("Mandible bend "+name,b,c,.048,.032,bn,claw,12)
 link("Mandible hook "+name,c,d,.038,.004,bn,claw,12)
 link("Mandible tooth "+name,(s*.19,-.69,.19),(s*.096,-.709,.20),.026,.004,bn,trim,8)
 # Low, forward feelers stay clear of attack silhouette.
 link("Antenna base "+name,(s*.12,-.54,.40),(s*.17,-.66,.44),.016,.011,"head",trim,8)
 link("Antenna tip "+name,(s*.17,-.66,.44),(s*.28,-.77,.48),.011,.004,"head",claw,8)
 for i,y in enumerate((-.25,.015,.28)):
  a=Vector((s*.27,y,.32));b=Vector((s*(.49 if i!=1 else .57),y+(-.08 if i==0 else .07 if i==2 else 0),.34));c=Vector((s*(.64 if i!=1 else .70),y+(-.17 if i==0 else .12 if i==2 else .025),.025));up=f"leg_{name}{i}_upper";low=f"leg_{name}{i}_lower"
  sphere("Hip armor "+up,a,(.080,.088,.07),up,trim,12,6)
  link("Tapered femur "+up,a,b,.065,.052,up,legmat,12)
  sphere("Femur raised plate "+up,(a+b)*.5,(.10,.060,.063),up,shell,14,7,(b-a).to_track_quat('X','Z'))
  sphere("Knee "+low,b,(.062,.062,.052),low,trim,12,6)
  link("Tapered tibia "+low,b,c,.054,.023,low,legmat,12)
  link("Tibia ridge "+low,b+Vector((s*.018,0,.02)),(b+c)*.5,.035,.019,low,shell,8)
  link("Hook foot "+low,c,c+Vector((s*.024,-.084,-.014)),.026,.003,low,claw,10)
# Real editable skeleton at authored anatomical joints.
armdata=bpy.data.armatures.new("Rock Crawler Skeleton");arm=bpy.data.objects.new("Rock Crawler Skeleton",armdata);bpy.context.collection.objects.link(arm)
bpy.context.view_layer.objects.active=arm;arm.select_set(True);bpy.ops.object.mode_set(mode='EDIT')
for name,parent,head in bones:
 b=armdata.edit_bones.new(name);b.head=head;b.tail=Vector(head)+Vector((0,0,.13))
 if parent:b.parent=armdata.edit_bones[parent]
bpy.ops.object.mode_set(mode='OBJECT')
for o,b in parts:
 vg=o.vertex_groups.new(name=b);vg.add(list(range(len(o.data.vertices))),1,'REPLACE')
 m=o.modifiers.new("Rigid articulated skin","ARMATURE");m.object=arm
# Studio camera and lights are source-only, never exported to Unity.
scene=bpy.context.scene
bpy.ops.object.camera_add(location=(2.6,-3.2,2.25));cam=bpy.context.object;cam.rotation_euler=(Vector((0,0,.35))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.type='ORTHO';cam.data.ortho_scale=2.15;scene.camera=cam
for name,pos,power,color,size in [('Key',(2,-3,4),340,(.8,.94,1),3),('Rim',(-3,2,2),470,(.27,.75,.56),2),('Fill',(-2,-2,1),140,(1,.78,.52),2)]:
 bpy.ops.object.light_add(type='AREA',location=pos);o=bpy.context.object;o.name=name;o.data.energy=power;o.data.color=color;o.data.shape='DISK';o.data.size=size;o.rotation_euler=(Vector((0,0,.35))-o.location).to_track_quat('-Z','Y').to_euler()
scene.world.color=(.07,.08,.09);scene.render.engine='BLENDER_EEVEE';scene.render.resolution_x=900;scene.render.resolution_y=700;scene.render.resolution_percentage=100
bpy.ops.wm.save_as_mainfile(filepath=str(out/"RockCrawler.blend"))
tri=0
for ob,_ in parts:ob.data.calc_loop_triangles();tri+=len(ob.data.loop_triangles)
print("CRAWLER_SOURCE",len(parts),"parts",len(bones),"bones",tri,"triangles")
