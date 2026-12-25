"""Render actual candidate scene from original art directions, not a concept.
blender -b <Grand_Terrain_ArtPass.blend> -t 6 --python-exit-code 1 --python tools/grand-capital/preview_capital_art_pass.py -- <output-folder> [aerial|promenade]
"""
import bpy,pathlib,sys
from mathutils import Vector
args=sys.argv[sys.argv.index("--")+1:];out=pathlib.Path(args[0]).resolve();out.mkdir(parents=True,exist_ok=True);which=args[1] if len(args)>1 else "aerial"
sc=bpy.context.scene
if which=="promenade":
 d=bpy.data.cameras.new("Promenade inspection");ob=bpy.data.objects.new(d.name,d);sc.collection.objects.link(ob)
 ob.location=(8,-22,12);ob.rotation_euler=(Vector((0,72,28))-ob.location).to_track_quat("-Z","Y").to_euler();d.lens=26;d.clip_end=1500;sc.camera=ob
elif which!="aerial":raise ValueError(which)
sc.render.engine="CYCLES";sc.render.resolution_x=1600;sc.render.resolution_y=900;sc.render.resolution_percentage=100;sc.cycles.samples=40;sc.cycles.use_denoising=False
sc.render.image_settings.file_format="PNG";sc.render.filepath=str(out/("Grand_Capital_Promenade.png" if which=="promenade" else "Grand_Capital_Terraced_City.png"))
bpy.ops.render.render(write_still=True)
