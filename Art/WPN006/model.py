"""Blender -b --factory-startup -P model.py. Units below are mm in Mio joint space."""
import bpy, bmesh, re
from pathlib import Path
from math import pi, sin, cos
from mathutils import Quaternion

here=Path(__file__).resolve().parent
res=here.parents[1]/'SkyportUnity/Assets/Resources'
bpy.ops.wm.read_factory_settings(use_empty=True)
rig={}
for item in (res/'Mio/Mio.prefab').read_text(encoding='utf8').split('--- !u!1 &')[1:]:
    def values(field):
        return [float(x) for x in re.findall(r': ([-+0-9.eE]+)',re.search(field+r': (.*)',item)[1])]
    if 'm_LocalPosition:' in item:
        rig[re.search('m_Name: (.*)',item)[1]]=values('m_LocalPosition'),values('m_LocalRotation')
palette=['10182732','23334ba2','516681bc','a6bdd3da','044da8cd','008cffff','67eeffff','e2ffffff','111f348b']
mats=[]
for i,col in enumerate(palette):
    m=bpy.data.materials.new(['Seal','Gunmetal','Titanium','Chamfer','Cobalt','Plasma','Ion','Arc','Blued steel'][i])
    m.diffuse_color=tuple((x/255)**2.2 for x in bytes.fromhex(col)[:3])+(1,)
    m['photon_rgba']=col
    m.metallic=.7 if 0<i<5 else .1
    m.roughness=.29
    mats.append(m)

# Profile sweeps. Consecutive closed loops form a hollow shell or a raised lens.
def sweep(center,profile,n=16,p=.78,bank=0,disc=False):
    start=len(verts)
    for y,a,b,c in profile:
        for j in range(n):
            t=(j+.5)*2*pi/n
            def sp(x): return abs(x)**p*(1 if x>=0 else -1)
            x,z=a*sp(cos(t)),b*sp(sin(t))
            if disc:x,y1=y,x
            else:y1=y
            X,Z=x*cos(bank)-z*sin(bank),x*sin(bank)+z*cos(bank)
            verts.append(((center[0]+X)*side*.001,(center[1]+y1)*.001,(center[2]+Z)*.001))
    for k,(_,_,_,c) in enumerate(profile):
        for j in range(n):
            def idx(u,v):return start+(u%len(profile))*n+v%n
            faces.append((idx(k,j),idx(k,j+1),idx(k+1,j+1),idx(k+1,j)))
            colors.append(c)

def pad(at,a,b,h,c,bank=0,disc=False,n=8,p=.42):
    # Quad cap strips spanning the innermost rings.
    start=len(verts)
    sweep(at,[(-h,.82*a,.82*b,8),(-.65*h,a,b,c),(.6*h,a,b,c),(h,.84*a,.84*b,c)],n,p,bank,disc)
    del faces[-n:]
    del colors[-n:]
    for k in (start,start+3*n):
        for j in range(n//2-1):
            faces.append((k+j,k+j+1,k+n-2-j,k+n-1-j))
            colors.append(c)

def finish(name,parent=None):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(verts,[],faces)
    for m in mats:mesh.materials.append(m)
    for f,c in zip(mesh.polygons,colors):f.material_index=c
    bm=bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    assert all(e.is_manifold for e in bm.edges)
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    ob=bpy.data.objects.new(name,mesh)
    collection.objects.link(ob)
    ob.parent=parent
    if parent:
        pos,q=rig[name]
        ob.location=pos
        ob.rotation_mode='QUATERNION'
        ob.rotation_quaternion=Quaternion((q[3],*q[:3]))
    else:
        ob.location=(side*.09,0,0)
        ob.rotation_euler.y=side*pi/2
    verts.clear();faces.clear();colors.clear()
    return ob

verts,faces,colors=[],[],[]
def build():
    global collection,side
    for side,suffix in [(-1,'.L'),(1,'.R')]:
        collection=bpy.data.collections.new('Photon'+suffix)
        bpy.context.scene.collection.children.link(collection)
        length=rig['Hand'+suffix][0][1]*1000
        sweep((0,length,0),[(-108,39,40,2),(-105,44,45,1),(-89,43,45,8),(-30,35,38,2),(-18,33,35,0),(-18,25,26,0),(-108,32,33,0)],32)
        for y,r,c in [(-99,45,3),(-91,44,5),(-84,43,8),(-34,37,4),(-28,36,6),(-22,35,1)]:
            sweep((0,length+y,0),[(-3,r-2,r,c),(-2,r,r+2,c),(2,r,r+2,2),(3,r-2,r,0),(3,r-5,r-3,0),(-3,r-5,r-3,0)],32)
        for j in range(12):
            t=j*pi/6
            for r,w,h,c in [(40,10,23,1),(44,8,20,2),(46,6,17,8),(47,4.6,14,5),(48,2.4,11,6)]:
                pad((-r*cos(t),length-60,-r*sin(t)),2,w,h,c,t)
        fore=finish('Forearm'+suffix)
        sweep((0,0,0),[(-20,27,28,0),(-9,28,29,8),(12,26,32,0),(43,26,34,0),(43,21,28,0),(-20,21,22,0)])
        for j in [-1,1]:
            pad((-16,23,j*22),11,10,24,2,j*-.36)
            pad((-26,21,j*23),2,3,18,3,j*-.36)
            for y in (8,34):pad((-29,y,j*22),2.7,2.7,1.5,8,0,True)
        pad((-25,21,0),6,22,25,1)
        for x,r,h,c in [(-31,19,3,3),(-34,16,2,8),(-36,13,2,4),(-38,11,1.2,5),(-39,8,1,6),(-40,4,.8,7)]:
            pad((x,22,0),r,r,h,c,0,True,24,1)
        for z in (-17,-5,7,19):
            pad((-13,44,z),11,5.9,9,2)
            pad((-22,46,z),3,4,5,5)
        hand=finish('Hand'+suffix,fore)
        for finger in ['Index','Middle','Ring','Little','Thumb']:
            parent=hand
            last=2 if finger=='Thumb' else 3
            for k in range(1,last+1):
                name=finger+'.0'+str(k)+suffix
                d=rig[finger+'.0'+str(k+1)+suffix][0][1]*1000 if k<last else (22 if last==2 else 13)
                w=8.7 if last==2 else 5.55 if finger!='Little' else 5.12
                sweep((0,0,0),[(0,w,w,0),(2,w+1,w,1),(d-2,w+1,w,2),(d,w,w,0),(d,w-2,w-2,0),(0,w-2,w-2,0)],12)
                pad((-w,d*.5,0),3,w*.91,d*.46,2)
                pad((-w-3,d*.48,0),1.3,w*.67,d*.31,5 if k==1 else 8)
                if k==1:pad((-w-4,d*.41,0),.9,w*.42,d*.14,6)
                if k==last:pad((0,d,0),w,w,2.4,1)
                parent=finish(name,parent)
build()
exec((here/'export.py').read_text(encoding='utf8'))
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(here/'WPN006.blend'))
