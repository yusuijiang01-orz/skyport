"""Build a reusable collection-asset library from Skyport's original editable models.
Source geometry/materials/modifiers are preserved. Collection instance offsets
are real assembly anchors; no runtime mesh is replaced by this art-only tool.
Run: blender -b -t 6 --python tools/harbor-modules/build_modules.py -- <output.blend> <preview-dir>
"""
import bpy, json, re, sys, pathlib, math, hashlib
from mathutils import Vector
root=pathlib.Path(__file__).resolve().parents[2]
out,preview=map(lambda p:pathlib.Path(p).resolve(),sys.argv[sys.argv.index("--")+1:])
out.parent.mkdir(parents=True,exist_ok=True);preview.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(root/"Art/Town/GuildHall/Guild_Hall.blend"))
scene=bpy.context.scene
guild=bpy.data.collections["GAME · Adventurer Guild"]
with bpy.data.libraries.load(str(root/"Art/Town/MarketStalls/Market_Stalls.blend"),link=False) as (src,dst):
    dst.collections=[next(x for x in src.collections if x.startswith("GAME 2 "))]
grocer=dst.collections[0]
scene.collection.children.link(grocer)
bpy.context.view_layer.update()
modules={}
manifest={"format":1,"coordinate_system":"Blender meters: Z up, local -Y faces street","modules":{},"assemblies":{}}
def base(o):return re.sub(r"\.\d{3}$","",o.name)
def group(o,market=False):
    n=base(o)
    if market:
        if n.startswith(("Woven awning","Scalloped valance","Canvas edge","Rear cross","Front cross","Carved canopy","Wood upright","Rope-wrapped","Brass upright","Brass lantern","Lantern ")):
            return "Market_Awning"
        if n.startswith(("Slatted produce","Crate rail","Fresh produce","Small stem")):return "Market_Produce"
        return "Market_Counter"
    if n.startswith(("Foundation","Masonry ashlar","Side masonry")):return "Foundation"
    if n.startswith(("Solid guild","Carved facade","Horizontal timber","Diagonal braces","Side timber","Side frame")):return "WallShell"
    if n.startswith(("Arched stone","Stone pilaster","Guild door","Door ","Cut voussoir","Keystone","Stone entrance")):return "EntryArch"
    if n.startswith(("Window carved","Inset blue","Central mullion","Horizontal mullion","Window sill","Teal folding")):return "Window_L" if o.matrix_world.translation.x<0 else "Window_R"
    if n.startswith(("Lantern ","Ember lantern")):return "Lantern_L" if o.matrix_world.translation.x<0 else "Lantern_R"
    if n.startswith(("Banner pole","Guild hanging","Cloth gilded","Pennant diamond")):
        x=o.matrix_world.translation.x
        if n=="Guild hanging pennant":x=sum(v.co.x for v in o.data.vertices)/len(o.data.vertices)
        return "Pennant_L" if x<0 else "Pennant_R"
    if n.startswith(("Side window","Side glazing","Side mullion")):return "SideWindows"
    if n.startswith(("Chimney",)):return "Chimney"
    if n.startswith(("Guild sign","Sign chain","Compass star","Sign central")):return "CompassSign"
    if n.startswith(("Gabled roof","Individual slate","Eave rake","Long eave","Carved eave","Gable ","Attic ","Ridge cap")):return "SlateRoof"
    raise ValueError(n)
anchors={"Foundation":(0,0,0),"WallShell":(0,0,.5),"EntryArch":(0,-2.42,0),
 "Window_L":(-1.99,-2.42,1.20),"Window_R":(1.99,-2.42,1.20),
 "Lantern_L":(-1.24,-2.42,2.31),"Lantern_R":(1.24,-2.42,2.31),
 "Pennant_L":(-2.72,-2.42,3.01),"Pennant_R":(2.72,-2.42,3.01),
 "SideWindows":(0,0,.5),"Chimney":(1.76,.72,4.23),"CompassSign":(0,-2.42,3.16),
 "SlateRoof":(0,0,3.30),"Market_Awning":(0,-1.15,0),"Market_Counter":(0,-1.15,0),
 "Market_Produce":(0,-1.15,.975)}
# Snapshot original *evaluated* data before moving the objects.
deps=bpy.context.evaluated_depsgraph_get()
original={}
def signature(o,mat):
    m=o.to_mesh();m.calc_loop_triangles()
    h=hashlib.sha256()
    for v in m.vertices:
        h.update((",".join(f"{x:.5f}" for x in v.co)+";").encode())
    for t in m.loop_triangles:
        h.update((str(tuple(t.vertices))+":"+str(t.material_index)+";").encode())
    colors=[tuple(int(c) for c in x["game_rgb"]) for x in m.materials]
    coords=[mat@v.co for v in m.vertices]
    bounds=[[round(min(v[i] for v in coords),5),round(max(v[i] for v in coords),5)] for i in range(3)]
    s={"hash":h.hexdigest(),"triangles":len(m.loop_triangles),"colors":colors,"matrix":[list(r) for r in mat],"bounds":bounds}
    o.to_mesh_clear();return s
for c,market in [(guild,False),(grocer,True)]:
    for o in list(c.objects):
        key=group(o,market)
        original[o.name]=(key,signature(o.evaluated_get(deps),o.matrix_world.copy()))
        if key not in modules:
            mc=bpy.data.collections.new("HK · "+key);mc.instance_offset=anchors[key]
            mc.asset_mark();mc.use_fake_user=True;mc.asset_data.description=f"Skyport original modular {key}. Meter-scale collection, street-facing -Y, anchor from manifest."
            modules[key]=mc
        modules[key].objects.link(o);c.objects.unlink(o)
for c in (guild,grocer):bpy.data.collections.remove(c)
# Retain original native meshes, material slots, local transforms, modifiers.
# Only instancing is changed, so reassembly is reversible without touching source.
for c in list(scene.collection.children):scene.collection.children.unlink(c)
for o in list(bpy.data.objects):
    if not o.users_collection:bpy.data.objects.remove(o)
def collection(name,sc):
    c=bpy.data.collections.new(name);sc.collection.children.link(c);return c
def instance(key,where,coll,scale=1):
    o=bpy.data.objects.new(key,None);coll.objects.link(o);o.instance_type="COLLECTION";o.instance_collection=modules[key];o.location=where;o.scale=(scale,)*3;return o
def add_recipe(name,sc,recipe):
    c=collection(name,sc)
    for key,pos,scale in recipe:instance(key,pos,c,scale)
    manifest["assemblies"][name]=[{"module":k,"position":list(p),"scale":s} for k,p,s in recipe];return c
reconstruction=[(k,p,1) for k,p in anchors.items() if k in modules]
rebuild=add_recipe("Exact original assemblies",scene,reconstruction)
bpy.context.view_layer.update();deps=bpy.context.evaluated_depsgraph_get()
checked={}
for inst in deps.object_instances:
    if not inst.is_instance or inst.object.type!="MESH":continue
    name=inst.object.original.name
    if name not in original:continue
    s=signature(inst.object,inst.matrix_world)
    old=original[name][1]
    assert s["hash"]==old["hash"] and s["colors"]==old["colors"] and s["triangles"]==old["triangles"],name
    err=max(abs(a-b) for row1,row2 in zip(s["matrix"],old["matrix"]) for a,b in zip(row1,row2))
    assert err<2e-6,(name,err)
    assert name not in checked,name
    checked[name]=err
assert checked.keys()==original.keys(),(len(checked),len(original),set(original)-set(checked))
# Source original shop and guild overlap in source scene (a validation-only scene).
scene.name="01 · Verified Assembly (source coordinates)"
manifest["verification"]={"source_objects":len(original),"reassembled_objects":len(checked),"triangles":sum(s["triangles"] for _,s in original.values()),"maximum_transform_error_m":max(checked.values()),"geometry_material_hash_match":True}
for key,c in modules.items():
    rows=[s for k,s in original.values() if k==key];a=anchors[key]
    bounds=[[round(min(s["bounds"][i][0] for s in rows)-a[i],5),round(max(s["bounds"][i][1] for s in rows)-a[i],5)] for i in range(3)]
    manifest["modules"][key]={"collection":c.name,"original_anchor":list(a),"relative_bounds_m":bounds,"objects":len(rows),"triangles":sum(s["triangles"] for s in rows)}
# A clean exploded assembly separated vertically and along facade normal.
exploded=bpy.data.scenes.new("02 · Modular architecture / exploded")
exp=[]
for k,p in anchors.items():
    if k not in modules or k.startswith("Market_"):continue
    x,y,z=p
    if k=="SlateRoof":z+=2.3
    elif k=="Chimney":z+=2.8
    elif k=="WallShell":z+=.60
    elif k=="Foundation":pass
    elif k=="EntryArch":y-=2.0
    elif k.startswith("Window_"):y-=1.86;x+=(-.45 if x<0 else .45)
    elif k.startswith("Lantern_"):y-=1.80;x+=(-.26 if x<0 else .26)
    elif k.startswith("Pennant_"):y-=1.15
    elif k=="CompassSign":y-=1.80;z+=.42
    else:z+=.60
    exp.append((k,(x,y,z),1))
# Independent merchant modules as foreground side row, each anchor selectable.
exp += [("Market_Awning",(6.4,1.8,0),.95),("Market_Counter",(6.4,-.4,0),.95),("Market_Produce",(6.4,-2.5,.1),.95)]
add_recipe("Exploded architecture and shop modules",exploded,exp)
variant=bpy.data.scenes.new("03 · Assembled harbor provisioner")
recipe=[(k,p,1) for k,p in anchors.items() if k in modules and not k.startswith("Market_") and k not in ("CompassSign","Pennant_L","Pennant_R")]
# Attach the original grocer's counter, canopy and merchandise to the building
# without modifying a single module; a distinct authoring example, not map replacement.
recipe += [("Market_Counter",(2.05,-3.44,0),.72),("Market_Awning",(2.05,-3.44,0),.72),("Market_Produce",(2.05,-3.44,.975*.72),.72)]
add_recipe("Provisioner assembled from shared modules",variant,recipe)
def studio(sc,center,camera,scale,res):
    coll=collection("STUDIO (not game geometry)",sc)
    def light(n,p,power,c,s):
        d=bpy.data.lights.new(n,"AREA");d.energy=power;d.color=c;d.shape="DISK";d.size=s
        o=bpy.data.objects.new(n,d);coll.objects.link(o);o.location=p;o.rotation_euler=(Vector(center)-o.location).to_track_quat("-Z","Y").to_euler()
    ground=bpy.data.meshes.new("Studio ground");ground.from_pydata([(-100,-100,-.10),(100,-100,-.10),(100,100,-.10),(-100,100,-.10)],[],[(0,1,2,3)]);ground.update()
    m=bpy.data.materials.new("Warm studio sand");m.diffuse_color=(.47,.47,.40,1);ground.materials.append(m);o=bpy.data.objects.new("Studio floor",ground);coll.objects.link(o)
    light("Golden daylight",(-6,-9,14),3500,(1,.86,.71),9);light("Cool sky fill",(10,-2,12),2800,(.66,.85,1),8);light("Edge light",(1,8,12),2600,(1,.95,.83),7)
    world=bpy.data.worlds.new("Harbor studio sky");world.use_nodes=True;world.node_tree.nodes["Background"].inputs[0].default_value=(.20,.25,.28,1);world.node_tree.nodes["Background"].inputs[1].default_value=.7;sc.world=world
    d=bpy.data.cameras.new("Model camera");o=bpy.data.objects.new("Model camera",d);coll.objects.link(o);o.location=camera;o.rotation_euler=(Vector(center)-o.location).to_track_quat("-Z","Y").to_euler();d.type="ORTHO";d.ortho_scale=scale;sc.camera=o
    sc.render.engine="CYCLES";sc.cycles.samples=40;sc.cycles.use_denoising=False;sc.render.resolution_x,sc.render.resolution_y=res;sc.render.resolution_percentage=100;sc.view_settings.view_transform="AgX";sc.render.image_settings.file_format="PNG"
studio(exploded,(2.3,-.35,3.1),(5,-21,15),15.8,(1800,1450))
studio(variant,(0,-.2,2.45),(8,-14,8),10.4,(1400,1200))
# Original preview assets aren't instanced in the library.
bpy.context.window.scene=exploded
manifest["source_sha256"]={str(p):hashlib.sha256((root/p).read_bytes()).hexdigest() for p in [pathlib.Path("Art/Town/GuildHall/Guild_Hall.blend"),pathlib.Path("Art/Town/MarketStalls/Market_Stalls.blend")]}
print("MODULE_VERIFIED",json.dumps(manifest["verification"]),flush=True)
bpy.ops.wm.save_as_mainfile(filepath=str(out),compress=True)
manifest["blend_sha256"]=hashlib.sha256(out.read_bytes()).hexdigest()
out.with_suffix(".json").write_text(json.dumps(manifest,indent=2)+"\n")
for sc,name in [(exploded,"Skyport_Modular_Harbor.png"),(variant,"Skyport_Provisioner.png")]:
    bpy.context.window.scene=sc;sc.render.filepath=str(preview/name);bpy.ops.render.render(write_still=True)
