"""Actual authored ground-floor visual inspection (preview-only lighting)."""
import bpy,sys,pathlib
from mathutils import Vector
out=pathlib.Path(sys.argv[sys.argv.index("--")+1]).resolve()
s=bpy.context.scene;c=bpy.data.cameras.new("Ground-floor route inspection");o=bpy.data.objects.new(c.name,c);s.collection.objects.link(o);o.location=(-1.65,-4.35,1.82);o.rotation_euler=(Vector((-2,4.2,2.12))-o.location).to_track_quat("-Z","Y").to_euler();c.lens=20;s.camera=o
for i,(loc,target,power,col) in enumerate([((-2,-1.5,3.4),(-2,2,0),1050,(1,.78,.52)),((-2,4.4,3.4),(-2,4,0),850,(1,.82,.63)),((5,0.1,3.5),(-2,0.0,1.0),650,(.74,.84,1.0))]):
 d=bpy.data.lights.new("Author preview bounce "+str(i),"AREA");d.energy=power;d.color=col;d.size=3.;ob=bpy.data.objects.new(d.name,d);s.collection.objects.link(ob);ob.location=loc;ob.rotation_euler=(Vector(target)-ob.location).to_track_quat("-Z","Y").to_euler()
s.render.resolution_x=1540;s.render.resolution_y=900;s.cycles.samples=52;s.cycles.use_denoising=False;s.render.filepath=str(out);bpy.ops.render.render(write_still=True)
