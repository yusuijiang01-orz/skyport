"""Blender 4.4. Standalone modelling studies, units in metres, facing -Y."""
from math import *
from pathlib import Path
import bpy, random, sys
from mathutils import Vector as V, Euler
from collections import defaultdict

root=Path(__file__).resolve().parent
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
bpy.context.preferences.filepaths.save_version=0
fig=bpy.data.collections.new("Sculpt")
sc.collection.children.link(fig)
pieces=defaultdict(lambda:[[],[],[],[]])
finishes={}
pigments={}
knit_coords={}
random.seed(47)
def rgb(hex):
    return tuple(((int(hex[i:i+2],16)/255+.055)/1.055)**2.4 for i in [0,2,4])+(1,)
def mat(name,code,rough=.52,metal=0,glow=0,grain=None):
    m=bpy.data.materials.new(name)
    m.diffuse_color=rgb(code)
    m.use_nodes=True
    p=m.node_tree.nodes.get('Principled BSDF').inputs
    p['Base Color'].default_value=m.diffuse_color
    p['Metallic'].default_value=metal
    p['Roughness'].default_value=rough
    if glow:
        p['Emission Color'].default_value=m.diffuse_color
        p['Emission Strength'].default_value=glow
    if grain: finishes[m]=grain
    return m

def texture(m,g):
    scale,depth,contrast=g
    tree=m.node_tree
    def node(t,x,y):
        a=tree.nodes.new('ShaderNode'+t)
        a.location=(x,y)
        return a
    link=tree.links.new
    p=tree.nodes.get('Principled BSDF').inputs
    c=node('TexCoord',-1150,40)
    noise=node('TexNoise',-900,40)
    link(c.outputs['Object'],noise.inputs[0])
    noise.inputs['Scale'].default_value=scale
    noise.inputs['Detail'].default_value=5
    noise.inputs['Roughness'].default_value=.68
    bump=node('Bump',-400,-270)
    bump.inputs['Strength'].default_value=.52
    bump.inputs['Distance'].default_value=depth
    link(noise.outputs[0],bump.inputs['Height'])
    link(bump.outputs[0],p['Normal'])
    ramp=node('ValToRGB',-440,50)
    for i,e in enumerate(ramp.color_ramp.elements):
        e.position=.29+.42*i
        e.color=tuple(x*(1+contrast*(2*i-1)) for x in m.diffuse_color[:3])+(1,)
    link(noise.outputs[0],ramp.inputs[0])
    link(ramp.outputs[0],p['Base Color'])
    if m.name.endswith('wool'):
        # Knit chevrons in garment coordinates. The ridges follow the fold.
        uv=node('Attribute',-1950,900)
        uv.attribute_name='Knit'
        xy=node('SeparateXYZ',-1770,890)
        link(uv.outputs['Vector'],xy.inputs[0])
        def mathop(x,y,op,a,b=None):
            item=node('Math',x,y)
            item.operation=op
            link(a,item.inputs[0])
            if isinstance(b,(float,int)): item.inputs[1].default_value=b
            elif b is not None: link(b,item.inputs[1])
            return item.outputs[0]
        wave=mathop(-1580,980,'PINGPONG',xy.outputs[0],1.)
        phase=mathop(-1380,980,'MULTIPLY',wave,5.3)
        v=mathop(-1190,810,'SUBTRACT',xy.outputs[1],phase)
        thread=mathop(-990,810,'COSINE',v)
        ridge=mathop(-820,810,'MULTIPLY',thread,.165)
        weave=mathop(-630,810,'ADD',ridge,noise.outputs[0])
        link(weave,bump.inputs['Height'])
        link(weave,ramp.inputs[0])
        p['Sheen Weight'].default_value=.06

def part(name):
    global active
    active=name
def add(v,f,m,smooth=True):
    verts,faces,mats,flags=pieces[active]
    off=len(verts)
    verts.extend(v)
    faces.extend(tuple(off+j for j in face) for face in f)
    mats.extend(m if isinstance(m,list) else [m]*len(f))
    flags.extend([smooth]*len(f))

def rings(rows,m,smooth=True,caps=True):
    n=len(rows[0])
    faces=[]
    for i in range(len(rows)-1):
        for j in range(n):
            k=i*n+j
            l=i*n+(j+1)%n
            faces.append((k,l,l+n,k+n))
    if caps:
        faces.extend([tuple(reversed(range(n))),tuple(range((len(rows)-1)*n,len(rows)*n))])
    add([p for row in rows for p in row],faces,m,smooth)
def angles(n):
    return [tau*i/n for i in range(n)]
def loft(m,sections,n=32,power=1,fn=None,smooth=True):
    rows=[]
    def powr(x): return copysign(abs(x)**power,x)
    for z,rx,ry,cx,cy in sections:
        row=[]
        for a in angles(n):
            p=V((cx+rx*powr(sin(a)),cy-ry*powr(cos(a)),z))
            row.append(fn(p,a) if fn else p)
        rows.append(row)
    rings(rows,m,smooth)
def ball(m,p,r,rot=(0,0,0),n=18):
    q=Euler(rot).to_matrix()
    rows=[]
    for i in range(n//2+1):
        b=pi*(i/(n//2)-.5)*.995
        rows.append([V(p)+q@V((r[0]*sin(a)*cos(b),-r[1]*cos(a)*cos(b),r[2]*sin(b))) for a in angles(n)])
    rings(rows,m)

def interp(points,steps):
    if steps==1: return points
    out=[]
    for i in range(len(points)-1):
        a,b,c,d=[points[max(0,min(i+j,len(points)-1))] for j in [-1,0,1,2]]
        for k in range(steps):
            t=k/steps
            out.append(b+.5*t*((c-a)+t*((2*a-5*b+4*c-d)+t*(3*b-3*c+d-a))))
    return out+[points[-1]]

def tube(m,points,r,n=10,steps=1,flat=1,smooth=True):
    pts=interp(list(map(V,points)),steps)
    radii=interp(r,steps) if isinstance(r,list) else [r]*len(pts)
    rows=[]
    for i,p in enumerate(pts):
        d=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized()
        if not i: u=V((1,0,0)) if abs(d.x)<.85 else V((0,1,0))
        v=d.cross(u).normalized()
        u=v.cross(d).normalized()
        rows.append([p+max(.00008,radii[i])*(cos(a)*u+sin(a)*flat*v) for a in angles(n)])
    rings(rows,m,smooth)
def rim(m,p,rx,ry,w,tilt=0,n=40):
    tube(m,[(p[0]+rx*sin(a),p[1]-ry*cos(a),p[2]+tilt*sin(a)) for a in angles(n)+[tau]],w,7)
def box(m,p,r,b=.004,rot=(0,0,0)):
    # Chamfered corners, with an inset top and bottom.
    x,y,z=r
    b=min(b,min(r)*.75)
    q=Euler(rot).to_matrix()
    rows=[]
    for dz,k in [(-z,.15),(-z+b,1),(z-b,1),(z,.15)]:
        row=[]
        for i,j in [(1,-1),(1,1),(-1,1),(-1,-1)]:
            pair=[(i*(x-b),j*(y-b+b*k)),(i*(x-b+b*k),j*(y-b))]
            if i*j>0: pair.reverse()
            row.extend([V(p)+q@V((*a,dz)) for a in pair])
        rows.append(row)
    rings(rows,m,False)
def finish(name,width,h,px):
    for key,(verts,faces,mats,flags) in pieces.items():
        mesh=bpy.data.meshes.new(key)
        mesh.from_pydata(verts,[],faces)
        slots=list(dict.fromkeys(mats))
        for m in slots: mesh.materials.append(m)
        mesh.polygons.foreach_set('material_index',[slots.index(m) for m in mats])
        mesh.polygons.foreach_set('use_smooth',flags)
        assert not mesh.validate(), key
        if key in knit_coords:
            uv=mesh.attributes.new('Knit','FLOAT_VECTOR','POINT')
            for i,vec in enumerate(knit_coords[key]): uv.data[i].vector=vec
        if key in pigments:
            col=mesh.color_attributes.new(name="Tint",type="FLOAT_COLOR",domain="POINT")
            assert len(pigments[key])==len(verts)
            col.data.foreach_set("color",[v for c in pigments[key] for v in c])
        mesh.update()
        obj=bpy.data.objects.new(key,mesh)
        fig.objects.link(obj)
    bpy.context.view_layer.update()
    print(name,len(pieces),'groups',sum(len(o.data.vertices) for o in fig.objects),'verts',sum(len(o.data.loop_triangles) for o in fig.objects),'tris',flush=True)
    bpy.ops.export_scene.gltf(filepath=str(root/(name+'.glb')),export_format='GLB',export_animations=False)
    for m,g in finishes.items(): texture(m,g)
    sc.world=bpy.data.worlds.new("Skylight")
    sc.world.use_nodes=True
    sc.world.node_tree.nodes.get("Background").inputs[0].default_value=(.48,.54,.67,1)
    sc.world.node_tree.nodes.get("Background").inputs[1].default_value=.45
    def light(label,p,energy,size,color):
        data=bpy.data.lights.new(label,'AREA')
        data.energy=energy*h*h
        data.shape='DISK'
        data.size=size*h
        data.color=color
        obj=bpy.data.objects.new(label,data)
        sc.collection.objects.link(obj)
        obj.location=V(p)*h
        obj.rotation_euler=(V((0,0,.55*h))-obj.location).to_track_quat('-Z','Y').to_euler()
    light('Apricot softbox',(-1,-1.7,1.9),85,1.15,(1,.82,.67))
    light('Cool bounce',(1.3,-1.4,1.2),35,1,(.68,.82,1))
    light('Silver rim',(.38,.75,1.62),85,.78,(.83,.93,1))
    light('Warm rim',(-1.5,.4,.85),39,.74,(1,.61,.3))
    bg=mat('Clay cyclorama','9a918c',.84)
    bpy.ops.mesh.primitive_plane_add(size=h*80,location=(0,0,-.002))
    ground=bpy.context.object
    ground.name='Studio floor'
    ground.data.materials.append(bg)
    bpy.ops.mesh.primitive_plane_add(size=h*80,location=(0,2*h,0),rotation=(pi/2,0,0))
    wall=bpy.context.object
    wall.name='Studio backdrop'
    wall.data.materials.append(bg)
    bpy.ops.object.camera_add(location=(0,-6*h,.5*h),rotation=(pi/2,0,0))
    cam=sc.camera=bpy.context.object
    cam.data.type='ORTHO'
    cam.data.ortho_scale=h*1.14
    sc.render.engine='CYCLES'
    sc.cycles.samples=10
    sc.cycles.max_bounces=4
    sc.cycles.use_denoising=True
    sc.render.threads_mode='FIXED'
    sc.render.threads=12
    sc.render.resolution_x=sc.render.resolution_y=1080
    sc.render.resolution_percentage=100
    sc.view_settings.look='AgX - Medium High Contrast'
    bpy.ops.object.select_all(action='DESELECT')
    for o in [ground,wall,cam]: o.hide_set(True)
    for area in bpy.context.screen.areas:
        if area.type=='VIEW_3D':
            space=area.spaces.active
            space.shading.color_type='MATERIAL'
            space.shading.show_cavity=True
            space.region_3d.view_distance=h*1.5
            space.region_3d.view_location=(0,0,.5*h)
            space.region_3d.view_rotation=Euler((pi*.46,0,.36)).to_quaternion()
    bpy.ops.wm.save_as_mainfile(filepath=str(root/(name+'.blend')),compress=True)
    for offset,angle in [(1,-pi/2),(2,pi)]:
        inst=bpy.data.objects.new("Turnaround",None)
        inst.instance_type='COLLECTION'
        inst.instance_collection=fig
        sc.collection.objects.link(inst)
        inst.location.x=offset*width/3
        inst.rotation_euler.z=angle
    if name=='Quartz':
        for o in list(sc.objects):
            if o.type=='LIGHT':
                clone=o.copy()
                clone.data=o.data.copy()
                clone.data.energy*=.82
                clone.location.x+=width*2/3
                sc.collection.objects.link(clone)
    cam.location.x=width/3
    cam.rotation_euler.x-=.042
    cam.location.z+=6*h*tan(.042)
    cam.data.ortho_scale=width
    if '--both' in sys.argv:
        sc.render.resolution_x=px
        sc.render.resolution_y=round(px*h*1.12/width)
        sc.render.filepath=str(root/(name+'-model.png'))
        bpy.ops.render.render(write_still=True)
    if '--both' in sys.argv:
        # Keep a close view of the same mesh and lighting for tailoring review.
        cam.location.x=0
        cam.location.z=1.285
        cam.rotation_euler.x=pi/2
        cam.data.ortho_scale=.84
        sc.render.resolution_x=1210
        sc.render.resolution_y=704
        sc.render.filepath=str(root/(name+'-knit.png'))
        bpy.ops.render.render(write_still=True)
        cam.location.x=width/3
        cam.location.z=.238
        cam.data.ortho_scale=.768
        for inst in [o for o in sc.objects if o.instance_type=='COLLECTION']:
            if inst.location.x<width*.5: inst.rotation_euler.z=-1.05
        sc.render.resolution_y=846
        sc.render.filepath=str(root/(name+'-boots.png'))
        bpy.ops.render.render(write_still=True)
    if '--portrait' in sys.argv or '--both' in sys.argv:
        cam.location.z=1.61
        cam.rotation_euler.x=pi/2
        for inst in [o for o in sc.objects if o.instance_type=='COLLECTION']:
            inst.location.x= .263 if inst.location.x<width*.5 else .526
            inst.rotation_euler.z= -.67 if inst.location.x<.4 else -pi/2
        cam.location.x=.263
        cam.data.ortho_scale=.789
        px=1650
        h=.31
        width=.789
        name+='-portrait'
    sc.render.resolution_x=px
    sc.render.resolution_y=round(px*h*1.12/width)
    sc.render.filepath=str(root/(name+'-model.png'))
    bpy.ops.render.render(write_still=True)
