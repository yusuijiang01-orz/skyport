"""Build the original breakable mine timber support and supply chest. Blender 5.x, headless.
Blender +Z up; game conversion (x,z,y). Exact authored envelopes preserve runtime rules.
"""
import bpy, math, sys, struct, json, random
from pathlib import Path
from mathutils import Vector
import numpy as np
ROOT=Path(__file__).resolve().parents[2]; RES=ROOT/'SkyportUnity'/'Assets'/'Resources'/'NaturalMine'; ART=ROOT/'Art'/'MineProps'; ART.mkdir(exist_ok=True,parents=True)
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
for m in list(bpy.data.materials): bpy.data.materials.remove(m)
rng=random.Random(2246)
# A subtle original pitted, hammered iron texture, with fine oxidation.
N=256; rng_np=np.random.default_rng(2254); yy,xx=np.mgrid[0:N,0:N]; broad=np.sin(xx*.032+np.cos(yy*.041)*2)+.5*np.cos(yy*.055); fine=rng_np.normal(0,.018,(N,N)); pits=(rng_np.random((N,N))<.045)*-.055
iron=np.clip(.46+broad*.026+fine+pits,0,1); rgba=np.stack([iron*.84,iron*.89,iron*.94,np.ones_like(iron)],axis=-1).astype(np.float32)
im=bpy.data.images.new('Hand worked iron',N,N,alpha=True);im.pixels.foreach_set(rgba.ravel());im.filepath_raw=str(RES/'iron-base.png');im.file_format='PNG';im.save();im.pack()
M={}
def material(name,tint,tex='',em=(0,0,0),rough=.78):
    m=bpy.data.materials.new(name);m.diffuse_color=(*tint,1);m.use_nodes=True;bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(*tint,1);bs.inputs['Roughness'].default_value=rough;bs.inputs['Metallic'].default_value=.5 if tex=='iron' else 0
    if tex:
        tex_path=RES/('slate-detail-base.png' if tex=='slate' and (RES/'slate-detail-base.png').exists() else tex+'-base.png')
        img=im if tex=='iron' else bpy.data.images.load(str(tex_path),check_existing=True)
        img.pack();n=m.node_tree.nodes.new('ShaderNodeTexImage');n.image=img;mul=m.node_tree.nodes.new('ShaderNodeMixRGB');mul.blend_type='MULTIPLY';mul.inputs[0].default_value=1;mul.inputs[2].default_value=(*tint,1);m.node_tree.links.new(n.outputs['Color'],mul.inputs[1]);m.node_tree.links.new(mul.outputs[0],bs.inputs['Base Color'])
    if max(em)>0: bs.inputs['Emission Color'].default_value=(*em,1);bs.inputs['Emission Strength'].default_value=1.5
    M[name]=(m,tint,tex,em);return m
wood=material('Dark aged cedar',(.86,.77,.66),'timber'); wood2=material('Split honey cedar',(1.12,.91,.67),'timber'); wood3=material('Weathered plank',(.61,.56,.49),'timber'); slate=material('Slate foot',(.67,.75,.82),'slate'); ironmat=material('Forged iron',(.66,.73,.79),'iron'); brass=material('Old brass patina',(.96,.69,.37),'iron'); dark=material('Deep split',(.075,.048,.038)); edge=material('Worn edge',(.55,.40,.24)); amber=material('Lantern hot glass',(.98,.56,.18),'',(.8,.34,.065)); cyan=material('Supply sigil',(.08,.47,.48),'',(.12,.49,.43)); paint=material('Faded ochre warning',(.72,.40,.13));
props={};cur=[]
def attach(o,mat,name):
    o.name=name;o.data.materials.append(mat);cur.append(o);return o

def box(name,loc,size,mat,bevel=.012,rot=None,grain='vertical'):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.dimensions=size;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if rot:o.rotation_euler=rot
    attach(o,mat,name);o['grain']=grain
    if bevel:
        mod=o.modifiers.new('Hand rounded edges','BEVEL');mod.width=bevel;mod.segments=2;bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier=mod.name)
    return o

def rivet(name,loc,r,mat=brass,scale=(1,1,1)):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=r,location=loc);o=bpy.context.object;o.scale=scale;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);attach(o,mat,name);return o

def beam(name,a,b,width,depth,mat,bevel=.005):
    a,b=Vector(a),Vector(b);v=b-a;o=box(name,(a+b)*.5,(width,depth,v.length),mat,bevel);o.rotation_euler=v.to_track_quat('Z','Y').to_euler();return o

def band(name,z,w,h,mat):
    # Broken profile around the timber, clear lip on each face and forged corners.
    for s in (-1,1):
        box(name+' front/back',(0,s*(w/2-.018),z),(w,.058,h),mat,.008)
        box(name+' sides',(s*(w/2-.018),0,z),(.058,w-.10,h),mat,.008)
# ---- Pillar: a broken/riveted timber support with multi-piece slate plinth ----
box('Slate plinth lower',(0,0,.105),(.99,.99,.21),slate,.032)
box('Stepped foot',(0,0,.235),(.83,.83,.18),slate,.027)
box('Wood central core',(0,0,1.38),(.53,.53,2.24),wood3,.036)
for side in (-1,1):
    for j in range(3):
        at=(j-1)*.193; m=[wood,wood2,wood3][(j+(side+1)//2)%3]
        box('Vertical split post front/back',(at,side*.282,1.36),(.184,.12,2.18),m,.016)
        box('Vertical split post side',(side*.282,at,1.36),(.12,.184,2.18),m,.016)
# visible fractures, not just flat wood tint, running from weakened iron collar
for side in (-1,1):
    for off in (-.17,.13):
        pts=[(off,side*.345,.62),(off+.065,side*.347,.92),(off-.025,side*.347,1.18),(off+.047,side*.345,1.37)]
        for a,b in zip(pts,pts[1:]):beam('Split timber jagged fissure',a,b,.020,.008,dark,.001)
for z,w,h in ((.39,.765,.19),(1.13,.74,.17),(2.23,.77,.19)):
    band('Forged ring',z,w,h,ironmat)
    band('Wear upper rim',z+h*.43,w+.016,.031,brass)
    band('Wear lower rim',z-h*.43,w+.016,.025,ironmat)
    for s in (-1,1):
        for x in (-.235,.235):
            rivet('Raised bolt',(x,s*(w/2+.011),z),.041,brass,(1,.48,1));rivet('Raised bolt',(s*(w/2+.011),x,z),.041,brass,(.48,1,1))
# corbel and cap; fitted layers hold rock overhead visually, real height retained
box('Timber crown inner',(0,0,2.42),(.84,.84,.18),wood,.022)
box('Timber cap',(0,0,2.58),(.99,.99,.16),wood3,.025)
for s in (-1,1):
    box('Cap edge',(0,s*.486,2.58),(.98,.032,.11),ironmat,.006)
    beam('Knee brace',(s*.27,-.02,2.0),(s*.445,-.02,2.49),.12,.23,wood2,.014)
    beam('Knee brace',(0,s*.27,2.0),(0,s*.445,2.49),.12,.23,wood,.014)
# Front lantern, constructed with actual glowing glass, cage, mount and pagoda-like top.
for s in (-1,1):
    # Two faces for visibility when camera circles. Small lantern stays inside collision disk.
    box('Lantern mounting plate',(0,s*.36,1.84),(.23,.055,.36),ironmat,.012)
    box('Lantern warm glass',(0,s*.418,1.86),(.16,.075,.22),amber,.012)
    for x in (-.096,.096):box('Lantern cage vertical',(x,s*.468,1.86),(.026,.05,.29),ironmat,.004)
    for z in (1.725,1.995):box('Lantern engraved cap',(0,s*.445,z),(.25,.14,.047),brass,.008)
    box('Lantern roof',(0,s*.414,2.026),(.21,.14,.043),ironmat,.009)
    for x in (-.068,.068):rivet('Lantern mounting rivet',(x,s*.398,2.07),.020,brass,(1,.6,1))
    # Paint/rune chevron marks at weakening collar.
    for sg in (-1,1):beam('Breakable ochre chevron',(sg*.18,s*.352,1.38),(0,s*.352,1.52),.037,.008,paint,.003)
props['support']=cur;cur=[]
# ---- Supply chest: plank shell, curved slatted top, brass lock and handle ----
W,D=.76,.54
box('Chest dark box core',(0,0,.26),(.70,.48,.42),wood3,.012)
for side in (-1,1):
    for i in range(4):
        z=.105+i*.106;m=(wood,wood2,wood3,wood)[i]
        box('Chest horizontal face slat',(0,side*.249,z),(.72,.055,.098),m,.009,grain='horizontal')
        box('Chest horizontal end slat',(side*.362,0,z),(.055,.48,.098),m,.009,grain='horizontal')
    for x in (-.34,.34):box('Chest corner iron',(x,side*.269,.265),(.055,.042,.445),ironmat,.007)
    box('Chest lower rim',(0,side*.265,.075),(.76,.045,.077),ironmat,.009)
# curved actual top, individually fitted slats following barrel profile.
for i in range(7):
    u=-.27+i*.09; z=.49+.105*(1-(u/.31)**2); angle=math.atan(-.21*u/(.31**2))
    box('Lid curved fitted stave',(0,u,z),(.78,.095,.073),[wood,wood2,wood3][i%3],.013,rot=(angle,0,0),grain='horizontal')
for x in (-.28,.28):
    for i in range(7):
        u=-.27+i*.09; z=.538+.105*(1-(u/.31)**2);angle=math.atan(-.21*u/(.31**2))
        box('Forged curved lid strap',(x,u,z),(.077,.096,.033),ironmat,.006,rot=(angle,0,0))
    for s in (-1,1):
        box('Iron strap down front/back',(x,s*.282,.29),(.07,.045,.45),ironmat,.006)
        for z in (.13,.32,.45):rivet('Chest strap brass nail',(x,s*.311,z),.019,brass,(1,.5,1))
# Central lock plate, raised latch, glowing aqua supply icon (readable at play distance).
box('Latch housing',(0,-.312,.405),(.24,.044,.25),ironmat,.014)
box('Latch brass border',(0,-.341,.406),(.185,.025,.176),brass,.012)
box('Latch interior',(0,-.358,.407),(.125,.019,.116),dark,.007)
box('Supply diamond',(0,-.371,.411),(.082,.013,.082),cyan,.010,rot=(0,math.pi/4,0))
for x in (-.078,.078):rivet('Lock brass nail',(x,-.371,.47),.016,brass,(1,.50,1))
for s in (-1,1):
    box('Side handle mounting',(s*.396,0,.28),(.035,.25,.13),ironmat,.011)
    for y in (-.105,.105):rivet('Handle bolt',(s*.418,y,.29),.023,brass,(.55,1,1))
    beam('Handle side',(s*.43,-.095,.29),(s*.46,-.095,.19),.032,.032,brass,.004)
    beam('Handle side',(s*.43,.095,.29),(s*.46,.095,.19),.032,.032,brass,.004)
    beam('Handle grip',(s*.46,-.095,.19),(s*.46,.095,.19),.033,.033,ironmat,.005)
for x in (-.28,.28):
    for y in (-.18,.18):box('Raised chest foot',(x,y,.027),(.17,.15,.053),wood3,.009)
props['supply']=cur;cur=[]
# assign bark/grain UV by each original object's local face; wood grain flows with long axis.
def uv_map(o):
    mesh=o.data; uv=mesh.uv_layers.new(name='Authored planks') if not mesh.uv_layers else mesh.uv_layers.active
    horizontal=o.get('grain')=='horizontal'
    for p in mesh.polygons:
        n=p.normal;axis=max(range(3),key=lambda i:abs(n[i]));
        for li in p.loop_indices:
            v=mesh.vertices[mesh.loops[li].vertex_index].co
            if axis==2: a,b=v.x,v.y
            elif axis==0: a,b=v.y,v.z
            else:a,b=v.x,v.z
            if horizontal:a,b=b,a
            uv.data[li].uv=(a*1.35+.5,b*.68+.5)
for name,objs in props.items():
    for o in objs:uv_map(o)
# save real editable two-prop project, with distinct collections separated for modeling.
for name,objs in props.items():
    c=bpy.data.collections.new(name.title());bpy.context.scene.collection.children.link(c)
    for o in objs:
        for old in list(o.users_collection):old.objects.unlink(o)
        c.objects.link(o)
# Export each assembled mesh, group by material, flat normals and measured bounds. Vertex lighting is
# physical-ish warm diffuse from lantern plus cool ambient, before limited actual in-game local lights.
def export(name,objs):
    groups={};bounds=[]
    for o in objs:
        mesh=o.data;mesh.calc_loop_triangles();normal_matrix=o.matrix_world.to_3x3().inverted().transposed();uv=mesh.uv_layers.active.data
        for tri in mesh.loop_triangles:
            m=o.data.materials[tri.material_index].name;g=groups.setdefault(m,[[],[],{}]);n=(normal_matrix@mesh.polygons[tri.polygon_index].normal).normalized()
            for ix in (0,2,1):
                v=o.matrix_world@mesh.vertices[tri.vertices[ix]].co; t=uv[tri.loops[ix]].uv;bounds.append(tuple(v));k=tuple(round(c,5) for c in (*v,*n,*t))
                if k not in g[2]:
                    lighting=max(0,n.dot(Vector((-.34,-.69,.64)).normalized())); cool=max(0,n.dot(Vector((.42,.72,.54)).normalized())); ao=.72+.28*min(1,max(0,v.z/.25));
                    c=( (0.51+.36*lighting+.09*cool)*ao,(0.58+.28*lighting+.11*cool)*ao,(0.65+.19*lighting+.13*cool)*ao )
                    g[2][k]=len(g[0]);g[0].append((v.x,v.z,v.y,n.x,n.z,n.y,t.x,t.y,*c))
                g[1].append(g[2][k])
    def string(f,s): b=s.encode();f.write(struct.pack('<H',len(b)));f.write(b)
    path=RES/(name+'-prop.bytes')
    with path.open('wb') as f:
        f.write(b'SKM1');f.write(struct.pack('<I',len(groups)))
        for m,(verts,inds,_) in groups.items():
            _,tint,tex,em=M[m];string(f,m);string(f,tex);f.write(struct.pack('<6f',*tint,*em));f.write(struct.pack('<II',len(verts),len(inds)))
            for v in verts:f.write(struct.pack('<11f',*v))
            f.write(struct.pack('<%dI'%len(inds),*inds))
    lo=[min(b[i] for b in bounds) for i in range(3)];hi=[max(b[i] for b in bounds) for i in range(3)]
    return {'objects':len(objs),'materials':len(groups),'triangles':sum(len(g[1])//3 for g in groups.values()),'vertices':sum(len(g[0]) for g in groups.values()),'blender_bounds':[lo,hi],'bytes':path.stat().st_size}
stats={n:export(n,objs) for n,objs in props.items()}
assert max(abs(x) for x in [stats['support']['blender_bounds'][0][0],stats['support']['blender_bounds'][1][0]])<.55
assert stats['support']['blender_bounds'][1][2]<2.70
assert stats['supply']['blender_bounds'][1][2]<.80
# Move supply collection to side only AFTER export, so the editable source displays two individual objects.
for obj in props['supply']:obj.location.x+=1.55
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(ART/'MineProps.blend'))
(ART/'mesh-stats.json').write_text(json.dumps(stats,indent=2));print('MINE_PROP_EXPORT_PASS',json.dumps(stats),flush=True)
