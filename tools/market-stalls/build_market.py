"""Skyport's five original venue stalls; editable Blender source and native static meshes.
All local geometry fits the original StreetDetails collision footprint.
"""
import bpy, math, random, struct, sys, pathlib, json
from mathutils import Vector
from math import pi,sin,cos
random.seed(15)
bpy.ops.object.select_all(action="SELECT");bpy.ops.object.delete(use_global=False)
scene=bpy.context.scene
for c in list(bpy.data.collections):
 if c.name!="Collection":bpy.data.collections.remove(c)
blend,out,preview=map(pathlib.Path,sys.argv[sys.argv.index("--")+1:])
out.mkdir(parents=True,exist_ok=True)
previewColl=bpy.data.collections.new("PREVIEW ONLY");scene.collection.children.link(previewColl)
def lin(x):return x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4
def mat(name,h,metal=0,rough=.6):
 m=bpy.data.materials.new(name);m.use_nodes=True;rgb=tuple(int(h[i:i+2],16) for i in (0,2,4));m["game_rgb"]=rgb
 bs=m.node_tree.nodes.get("Principled BSDF");bs.inputs["Base Color"].default_value=tuple(lin(x/255) for x in rgb)+(1,)
 bs.inputs["Roughness"].default_value=rough;bs.inputs["Metallic"].default_value=metal
 return m
wood=mat("Weathered golden oak","9c7146");edge=mat("Polished oak edge","bf9363");woodDark=mat("Carved timber recess","68472d")
cloth=mat("Canvas natural ivory","f1e0ba",0,.86);brass=mat("Patinated brass","ba955a",.45,.44)
iron=mat("Brushed steel","8c9eaa",.5,.46);dark=mat("Dark forged metal","46515b",.55,.53)
glass=mat("Lantern ivory glass","ffe3a0",0,.38);red=mat("Apple","c34d3a",0,.55);leaf=mat("Leaf green","5f8b4f");yellow=mat("Harvest orange","e8aa4e");bread=mat("Baked bread","c58d50");cork=mat("Pressed cork","a88757");parchment=mat("Parchment","ead7ad");jade=mat("Jade crystal","56a89b",.22,.34);bluegem=mat("Sky gemstone","60a8ca",.2,.3);purple=mat("Amethyst","9679bc",.18,.36)
variants=[("灯塔酒馆","b34c3e"),("港口杂货店","347d66"),("海运拍卖行","536e91"),("红炉铁匠铺","a66f41"),("猎人装备店","286d78")]
def link(o,coll):
 for c in list(o.users_collection):c.objects.unlink(o)
 coll.objects.link(o);return o
def make(name,v,f,m,coll):
 data=bpy.data.meshes.new(name);data.from_pydata(v,[],f);data.update();o=bpy.data.objects.new(name,data);coll.objects.link(o);o.data.materials.append(m);return o
def box(name,p,dim,m,coll,bevel=.012,rot=(0,0,0)):
 bpy.ops.mesh.primitive_cube_add(size=1,location=p,rotation=rot);o=link(bpy.context.object,coll);o.name=name;o.dimensions=dim;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);o.data.materials.append(m)
 if bevel:mod=o.modifiers.new("Soft edges","BEVEL");mod.width=bevel;mod.segments=1
 return o
def pipe(name,a,b,r1,r2,m,coll,n=10):
 a,b=Vector(a),Vector(b);v=b-a
 bpy.ops.mesh.primitive_cone_add(vertices=n,radius1=r1,radius2=r2,depth=v.length,location=(a+b)/2)
 o=link(bpy.context.object,coll);o.name=name;o.rotation_euler=v.to_track_quat("Z","Y").to_euler();o.data.materials.append(m);return o
def ico(name,p,r,m,coll,scale=(1,1,1),sub=1):
 bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=sub,radius=r,location=p);o=link(bpy.context.object,coll);o.name=name;o.scale=scale;o.data.materials.append(m);return o
def canopy(coll,accent):
 # Continuous draped canopy across 9 alternately dyed stripes; each strip
 # follows a curved profile, including the scalloped front valance.
 for k in range(9):
  a=-1.44+k*.32;b=a+.32;v=[];faces=[]
  for j in range(9):
   u=j/8;y=.60-1.40*u;z=2.64-.38*u-.055*sin(pi*u)
   for x in (a,b):v.append((x,y,z))
  for j in range(8):faces.append((2*j,2*j+1,2*j+3,2*j+2))
  o=make("Woven awning stripe",v,faces,cloth if k%2==0 else accent,coll)
  mod=o.modifiers.new("Canvas thickness","SOLIDIFY");mod.thickness=.012
  # scallop each individual stripe, softened continuous proportions
  v=[(a,-.81,2.258),(b,-.81,2.258)]
  for i in range(7):
   u=i/6;v.append((a+(b-a)*(1-u),-.814,2.125-.035*sin(pi*u)))
  make("Scalloped valance",v,[tuple(range(len(v)))],cloth if k%2==0 else accent,coll)
def create(id,name,hexcolor):
 coll=bpy.data.collections.new(f"GAME {id} {name}");scene.collection.children.link(coll)
 accent=mat("Dye "+name,hexcolor,0,.73)
 # Original market counter volume: 2.88m wide, ~1.1m deep; rear upright frame.
 box("Recessed counter carcass",(0,-.02,.43),(2.62,.99,.80),woodDark,coll,.035)
 box("Lower carved plinth",(0,-.02,.09),(2.77,1.07,.16),wood,coll,.025)
 box("Counter hardwood top",(0,-.015,.91),(2.88,1.14,.135),edge,coll,.028)
 for i in range(12):
  x=-1.23+i*.224
  box("Vertical dyed timber panel",(x,-.54,.47),(.207,.05,.58),accent if i%3==1 else wood,coll,.009)
 box("Counter gilded border",(0,-.58,.78),(2.67,.045,.061),brass,coll,.008)
 box("Center inset maker panel",(0,-.59,.44),(.53,.045,.25),woodDark,coll,.025)
 # Small carved pictograms identify each venue at a glance, not text.
 if id==1:
  box("Tavern tankard icon",(-.035,-.619,.445),(.10,.023,.112),brass,coll,.007)
  pipe("Tankard handle",(.024,-.627,.48),(.078,-.627,.48),.011,.011,brass,coll,6)
  pipe("Tankard handle base",(.078,-.627,.48),(.078,-.627,.415),.011,.011,brass,coll,6)
 elif id==2:
  ico("Grocer harvest icon",(0,-.627,.438),.067,brass,coll,(1,.33,.87),2)
  pipe("Harvest twig",(0,-.629,.488),(.025,-.629,.525),.009,.009,brass,coll,6)
 elif id==3:
  ico("Auction jewel icon",(0,-.628,.44),.077,brass,coll,(.95,.28,1.1),1)
 elif id==4:
  pipe("Smith emblem handle",(-.048,-.625,.376),(.041,-.625,.495),.012,.012,brass,coll,8)
  box("Smith emblem hammer",(.038,-.625,.50),(.113,.022,.043),brass,coll,.004)
 else:
  ico("Hunter shield emblem",(0,-.628,.445),.075,brass,coll,(.85,.28,1.12),2)
 for side in (-1,1):
  x=side*1.33
  box("Wood upright",(x,.40,1.32),(.13,.13,2.63),woodDark,coll,.018)
  box("Rope-wrapped pole base",(x,.40,.18),(.20,.20,.24),edge,coll,.015)
  for z in (.54,1.94):box("Brass upright band",(x,.40,z),(.15,.15,.067),brass,coll,.006)
  pipe("Carved canopy brace",(x,.4,1.96),(x,-.40,2.40),.037,.037,edge,coll,8)
  # Small ivory lantern with real frame and roof hanging at side.
  x=side*1.22
  pipe("Brass lantern stem",(x,-.48,2.27),(x,-.48,2.00),.018,.018,brass,coll,8)
  box("Lantern glass",(x,-.48,1.94),(.168,.168,.21),glass,coll,.012)
  box("Lantern cap",(x,-.48,2.075),(.205,.205,.047),dark,coll,.008)
  box("Lantern base",(x,-.48,1.815),(.205,.205,.047),dark,coll,.008)
  for dx in (-.083,.083):
   for dy in (-.083,.083):box("Lantern frame",(x+dx,-.48+dy,1.945),(.016,.016,.22),dark,coll,.003)
 for x in (-1.40,1.40):
  pipe("Canvas edge support",(x,.6,2.64),(x,-.8,2.25),.033,.033,edge,coll,10)
 pipe("Rear cross beam",(-1.45,.56,2.60),(1.45,.56,2.60),.054,.054,woodDark,coll)
 pipe("Front cross beam",(-1.45,-.79,2.238),(1.45,-.79,2.238),.032,.032,woodDark,coll)
 canopy(coll,accent)
 # One identifiable commodity arrangement per venue, no text decals.
 if id==1:
  for i in range(7):
   x=-.98+i*.24;y=.08 if i%2==0 else -.12;h=1.13+(.09 if i%3==0 else 0)
   m=[jade,bluegem,red][i%3] # glass color reused from jewel palette
   pipe("Beverage bottle",(x,y,.98),(x,y,h),.075,.065,m,coll,12)
   pipe("Shoulder and neck",(x,y,h),(x,y,h+.12),.065,.030,m,coll,12)
   pipe("Bottle stopper",(x,y,h+.12),(x,y,h+.165),.032,.032,cork,coll,8)
   pipe("Ivory bottle label",(x,y,1.04),(x,y,1.10),.076,.076,parchment,coll,12)
  for i in range(3):ico("Bread loaf",(.68+i*.18,-.25,1.035),.12,bread,coll,(.9,.68,.48),2)
 elif id==2:
  for i in range(3):
   x=-.83+i*.72
   box("Slatted produce crate",(x,.025,1.03),(.64,.57,.19),woodDark,coll,.015)
   for s in (-1,1):
    box("Crate rail",(x,.025+s*.27,1.145),(.67,.065,.16),edge,coll,.013)
   for ii in range(6):
    a=x+(ii%3-1)*.177;b=-.10+ii//3*.2
    ico("Fresh produce",(a,b,1.19),.097,[red,yellow,leaf][i],coll,(1,.92,.83),2)
    ico("Small stem",(a,b,1.27),.018,leaf,coll,(.6,.6,1.3),1)
 elif id==3:
  for i,m in enumerate((bluegem,jade,purple)):
   x=-.83+i*.72
   box("Auction display tray",(x,.05,1.02),(.61,.56,.095),dark,coll,.025)
   box("Velvet inset",(x,.05,1.075),(.52,.47,.035),accent,coll,.012)
   for j in range(3):
    ico("Cut mineral",(x+(j-1)*.15,.06,1.19),.109,m,coll,(.75,.66,1.19),1)
  pipe("Rolled parchment",(.67,-.25,1.02),(1.12,-.25,1.02),.064,.064,parchment,coll,12)
 elif id==4:
  for i in range(3):
   x=-.75+i*.25
   box("Stacked metal bars",(x,-.16,1.03),(.23,.40,.105),iron,coll,.018)
   if i%2==0:box("Stacked metal bars",(x,-.16,1.135),(.23,.40,.10),dark,coll,.018)
  box("Decorative small anvil",(.72,.05,1.035),(.42,.37,.12),dark,coll,.02)
  box("Anvil forged neck",(.72,.05,1.17),(.26,.24,.17),dark,coll,.02)
  box("Anvil worktop",(.72,.05,1.29),(.58,.32,.10),iron,coll,.017)
  pipe("Small smith tool handle",(-.80,.22,1.02),(.05,.26,1.03),.025,.023,edge,coll)
  box("Decorative smith tool",(.09,.26,1.04),(.17,.11,.13),iron,coll,.015)
 else:
  # Fantasy game equipment props, kept purely as visual decorative merch.
  for i in range(3):
   x=-.76+i*.52
   box("Equipment display stand",(x,.07,1.03),(.36,.36,.09),woodDark,coll,.025)
   pipe("Decorative sword grip",(x,-.22,1.09),(x,-.01,1.12),.024,.027,wood,coll,8)
   pipe("Decorative gold guard",(x-.10,-.01,1.12),(x+.10,-.01,1.12),.024,.024,brass,coll,8)
   pipe("Decorative fantasy blade",(x,-.01,1.12),(x,.36,1.21),.047,.02,iron,coll,4)
   pipe("Decorative tip",(x,.36,1.21),(x,.44,1.23),.02,0,iron,coll,4)
  box("Shield presentation stand",(.91,-.065,1.03),(.34,.34,.105),woodDark,coll,.018)
  pipe("Shield rim",(.91,-.065,1.086),(.91,-.065,1.138),.158,.158,brass,coll,16)
  ico("Crystal shield boss",(.91,-.065,1.16),.112,bluegem,coll,(.98,.98,.25),2)
 return coll
def export(coll,id):
 bpy.context.view_layer.update();deps=bpy.context.evaluated_depsgraph_get();v=[];ind=[];cache={}
 for o in coll.objects:
  e=o.evaluated_get(deps);m=e.to_mesh();m.calc_loop_triangles();normal=o.matrix_world.to_3x3().inverted().transposed()
  for t in m.loop_triangles:
   rgb=tuple(int(x) for x in m.materials[t.material_index]["game_rgb"])
   for loop in (t.loops[0],t.loops[2],t.loops[1]):
    p=o.matrix_world@m.vertices[m.loops[loop].vertex_index].co;n=(normal@m.corner_normals[loop].vector).normalized()
    key=(p.x,p.z,p.y,n.x,n.z,n.y,*rgb,255)
    if key not in cache:cache[key]=len(v);v.append(key)
    ind.append(cache[key])
  e.to_mesh_clear()
 bounds=[(min(x[i] for x in v),max(x[i] for x in v)) for i in range(3)]
 assert max(abs(bounds[0][0]),abs(bounds[0][1]))<=1.61 and max(abs(bounds[2][0]),abs(bounds[2][1]))<=.87 and bounds[1][0]>=-.005 and bounds[1][1]<=2.75,(id,bounds)
 assert len(v)<65535 and len(ind)//3<10000
 with (out/f'market-{id}.bytes').open('wb') as f:
  f.write(struct.pack("<4sII",b"SKF1",len(v),len(ind)))
  for a in v:f.write(struct.pack("<6f4B",*a))
  f.write(struct.pack("<"+"I"*len(ind),*ind))
 print("STALL",id,len(v),len(ind)//3,bounds)
 return {"venue":id,"vertices":len(v),"triangles":len(ind)//3,"bounds":bounds}
collections=[];stats=[]
for id,(name,hexcolor) in enumerate(variants,1):
 coll=create(id,name,hexcolor);stats.append(export(coll,id));collections.append(coll)
# Display all five variants in a staged street, but their exports were made
# in the original local coordinates. Preview objects are not in any mesh export.
for ix,coll in enumerate(collections):
 offset=Vector(((ix%3-1)*3.4,2.3 if ix>=3 else -1.15,0))
 for o in coll.objects:o.location+=offset
ground=mat("Preview plaza sandstone","aab2a7")
box("Preview paving",(0,0,-.08),(13,8,.15),ground,previewColl,.022)
def area(name,loc,power,color,size,target=(0,0,1)):
 d=bpy.data.lights.new(name,"AREA");d.energy=power;d.color=color;d.shape='DISK';d.size=size
 o=bpy.data.objects.new(name,d);previewColl.objects.link(o);o.location=loc;o.rotation_euler=(Vector(target)-o.location).to_track_quat("-Z","Y").to_euler()
area("Warm daylight",(-5,-8,9),2200,(1,.86,.70),7);area("Sky fill",(8,-4,9),1450,(.69,.86,1),6);area("Edge light",(0,8,8),2300,(1,.92,.75),6)
world=bpy.data.worlds.new("Sky");scene.world=world;world.use_nodes=True;world.node_tree.nodes["Background"].inputs[0].default_value=(.15,.19,.23,1);world.node_tree.nodes["Background"].inputs[1].default_value=.7
d=bpy.data.cameras.new("Market kit camera");cam=bpy.data.objects.new("Market kit camera",d);previewColl.objects.link(cam);cam.location=(4,-14,12);cam.rotation_euler=(Vector((0,.3,1.2))-cam.location).to_track_quat("-Z","Y").to_euler();d.type="ORTHO";d.ortho_scale=12.1;scene.camera=cam
scene.render.engine="CYCLES";scene.cycles.samples=80;scene.cycles.use_denoising=False
scene.render.resolution_x=1600;scene.render.resolution_y=1050;scene.render.resolution_percentage=100;scene.view_settings.view_transform='AgX';scene.render.image_settings.file_format="PNG"
out.joinpath("market-stats.json").write_text(json.dumps(stats,indent=2,ensure_ascii=False))
scene.render.filepath="//MarketStalls-preview.png";blend.parent.mkdir(parents=True,exist_ok=True);bpy.ops.wm.save_as_mainfile(filepath=str(blend))
scene.render.filepath=str(preview);bpy.ops.render.render(write_still=True)
