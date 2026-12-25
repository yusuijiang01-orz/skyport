"""Render actual candidate scene from original art directions, not a concept.
blender -b <Grand_Terrain_ArtPass.blend> -t 6 --python-exit-code 1 --python tools/grand-capital/preview_capital_art_pass.py -- <output-folder> [aerial|promenade|merchant|merchant-close] [draft]
"""
import bpy,pathlib,sys
from mathutils import Vector
args=sys.argv[sys.argv.index("--")+1:];out=pathlib.Path(args[0]).resolve();out.mkdir(parents=True,exist_ok=True);which=args[1] if len(args)>1 else "aerial"
sc=bpy.context.scene
if which=="promenade":
 d=bpy.data.cameras.new("Promenade inspection");ob=bpy.data.objects.new(d.name,d);sc.collection.objects.link(ob)
 ob.location=(8,-22,12);ob.rotation_euler=(Vector((0,72,28))-ob.location).to_track_quat("-Z","Y").to_euler();d.lens=26;d.clip_end=1500;sc.camera=ob
elif which in ("merchant","merchant-close"):
 d=bpy.data.cameras.new("Actual royal merchants street inspection");ob=bpy.data.objects.new(d.name,d);sc.collection.objects.link(ob)
 if which=="merchant":ob.location=(-28,-22,33);target=(-59,14,15);d.lens=31
 else:ob.location=(-53,-1.2,11.02);target=(-60.2,12,12.82);d.lens=26
 ob.rotation_euler=(Vector(target)-ob.location).to_track_quat("-Z","Y").to_euler();d.clip_end=1500;sc.camera=ob
elif which=="cathedral":
 d=bpy.data.cameras.new("Actual eastern cathedral inspection");ob=bpy.data.objects.new(d.name,d);sc.collection.objects.link(ob)
 ob.location=(114,29,47);target=(75,93,41);d.lens=33
 ob.rotation_euler=(Vector(target)-ob.location).to_track_quat("-Z","Y").to_euler();d.clip_end=1500;sc.camera=ob
elif which=="guild":
 d=bpy.data.cameras.new("Actual adventurers district inspection");ob=bpy.data.objects.new(d.name,d);sc.collection.objects.link(ob)
 ob.location=(135,-83,26);target=(102,-27,14.5);d.lens=43
 ob.rotation_euler=(Vector(target)-ob.location).to_track_quat("-Z","Y").to_euler();d.clip_end=1500;sc.camera=ob
elif which!="aerial":raise ValueError(which)
sc.render.engine="CYCLES";sc.render.resolution_x=1600;sc.render.resolution_y=900;sc.render.resolution_percentage=100;sc.cycles.samples=40;sc.cycles.use_denoising=False
sc.render.image_settings.file_format="PNG"
names={"aerial":"Grand_Capital_Terraced_City","promenade":"Grand_Capital_Promenade","merchant":"Royal_Merchant_District","merchant-close":"Royal_Merchant_Street_Close","cathedral":"Eastern_Cathedral_District","guild":"Adventurers_District_in_Capital"}
draft="draft" in args[2:]
if draft:sc.cycles.samples=8;sc.render.resolution_percentage=60
sc.render.filepath=str(out/(names[which]+("_draft" if draft else "")+".png"))
bpy.ops.render.render(write_still=True)
