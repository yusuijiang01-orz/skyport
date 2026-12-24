# Run with Blender 4.x: blender -b <model.blend> -P export_unity.py -- <resource dir>.
import bpy,sys,struct,math,json
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
args=sys.argv[sys.argv.index('--')+1:];out=Path(args[0]);out.mkdir(parents=True,exist_ok=True)
objects=[o for o in bpy.context.scene.objects if o.type=='MESH' and not o.hide_render and not o.name.startswith('COL_')]
def bvh(objects):
    vs=[];fs=[]
    for o in objects:
        me=o.data;me.calc_loop_triangles();base=len(vs)
        vs.extend([o.matrix_world@v.co for v in me.vertices]);fs.extend([tuple(base+i for i in t.vertices) for t in me.loop_triangles])
    return BVHTree.FromPolygons(vs,fs,all_triangles=True)
# The authored rail corridor must remain physically passable. Clear small
# rock components encroaching on the rail approaches (keep tall wall masses),
# then derive both exported geometry and navigation from this same adjusted scene.
controls=[(-2.9,-14),(-3.7,-9),(-4.7,-4),(-5.0,.1),(-3.8,2.2),(-2.65,4.8),(-.8,7.4),(.15,10.4),(-.9,14.6),(-1.3,19.5),(-.4,23.5)]
def catmull(ps,steps=14):
    p=[Vector((x,y,0)) for x,y in ps];out=[]
    for i in range(len(p)-1):
        a=p[max(i-1,0)];b=p[i];c=p[i+1];d=p[min(i+2,len(p)-1)]
        for j in range(steps):
            t=j/steps;out.append(.5*(2*b+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t))
    out.append(p[-1]);return out
line=catmull(controls)
def rail_dist(x,z):
    best=1e9
    for a,b in zip(line,line[1:]):
        if max(a.y,b.y)<z-1.6 or min(a.y,b.y)>z+1.6:continue
        dx=b.x-a.x;dz=b.y-a.y;u=((x-a.x)*dx+(z-a.y)*dz)/max(.000001,dx*dx+dz*dz)
        u=max(0,min(1,u));best=min(best,(x-a.x-u*dx)**2+(z-a.y-u*dz)**2)
    return math.sqrt(best)
def bridge_here(x,z):
    return ((x+1.8)/3.87)**2+((z-4.4)/4.47)**2<1
import bmesh
for o in objects:
    if not o.name.startswith(('Rock_Masses','Hero_Rock')):continue
    bm=bmesh.new();bm.from_mesh(o.data);seen=set();remove=[]
    for v in bm.verts:
        if v in seen:continue
        stack=[v];seen.add(v);group=[]
        while stack:
            cur=stack.pop();group.append(cur)
            for e in cur.link_edges:
                other=e.other_vert(cur)
                if other not in seen:seen.add(other);stack.append(other)
        center=sum((o.matrix_world@q.co for q in group),Vector())/len(group)
        # Approaching either end of the real wooden bridge. Other boulders stay.
        if -2<center.y<10.8 and -.5<center.z<1.65 and rail_dist(center.x,center.y)<1.3:
            remove.extend(group)
    if remove:bmesh.ops.delete(bm,geom=remove,context='VERTS');bm.to_mesh(o.data);o.data.update()
    bm.free()
world=bvh(objects)
# Export portable Unity mesh groups with texture UVs and baked vertex lighting.
# Blender x/y/z -> Unity x/z/y, so reverse winding.
lights=[o for o in bpy.context.scene.objects if o.type=='LIGHT']
materials={}
for ob in objects:
    mesh=ob.data;mesh.calc_loop_triangles();norm=ob.matrix_world.to_3x3().inverted().transposed();uv=mesh.uv_layers.active.data
    for tri in mesh.loop_triangles:
        mat=mesh.materials[tri.material_index]
        name=mat.name
        group=materials.setdefault(name,{'vs':[],'ix':[],'keys':{}})
        normal=(norm@mesh.polygons[tri.polygon_index].normal).normalized()
        for idx in (0,2,1):
            li=tri.loops[idx];vi=tri.vertices[idx];p=ob.matrix_world@mesh.vertices[vi].co;t=uv[li].uv
            key=(tuple(round(q,5) for q in p),tuple(round(q,5) for q in normal),tuple(round(q,5) for q in t))
            if key not in group['keys']:
                col=Vector((.18,.23,.35))
                ranked=[]
                for l in lights:
                    d=l.location-p;ds=max(.10,d.length_squared)
                    strength=l.data.energy/(30*(ds+1.5))
                    ranked.append((strength,l,d))
                for strength,l,d in sorted(ranked,key=lambda r:-r[0])[:6]:
                    if strength<.018:continue
                    dlen=d.length;d.normalize();nd=max(.11,normal.dot(d))
                    hit=world.ray_cast(p+normal*.018,d,max(.01,dlen-.06))[0]
                    if hit is not None:continue
                    # Soft magnitude and warm/cool tint; no real-time light or shadow cost.
                    power=min(1.1,strength)*(.25+.75*nd)
                    col+=Vector(l.data.color)*power
                col=tuple(max(.12,min(1.4,q)) for q in col)
                group['keys'][key]=len(group['vs'])
                group['vs'].append((p.x,p.z,p.y,normal.x,normal.z,normal.y,t.x,t.y,*col))
            group['ix'].append(group['keys'][key])
def label(name):
    if name.startswith('Rock_'):return 'slate'
    if name.startswith('Soil'):return 'earth'
    if name.startswith('Timber'):return 'timber'
    return ''
def write_string(f,s):
    b=s.encode('utf-8');f.write(struct.pack('<H',len(b)));f.write(b)
triangles=0
with open(out/'mine-mesh.bytes','wb') as f:
    f.write(b'SKM1');f.write(struct.pack('<I',len(materials)))
    for name,g in materials.items():
        tex=label(name);m=bpy.data.materials[name];base=list(m.diffuse_color)[:3]
        if tex:base=[1.,1.,1.] if tex!='slate' else [.84,.87,.93]
        emissive=[0.,0.,0.]
        if name.startswith('Crystal_'):emissive=[v*.55 for v in list(m.diffuse_color)[:3]]
        if name.startswith('Lantern_'):emissive=[1.2,.47,.13]
        write_string(f,name);write_string(f,tex);f.write(struct.pack('<6f',*base,*emissive))
        f.write(struct.pack('<II',len(g['vs']),len(g['ix'])))
        for v in g['vs']:f.write(struct.pack('<11f',*v))
        f.write(struct.pack('<%dI'%len(g['ix']),*g['ix']));triangles+=len(g['ix'])//3
# Walkable surface is sampled from the actual exported collision proxy.
proxy=bpy.data.objects['COL_Ground_And_Bridge']
ground=bvh([proxy])
solid=bvh([o for o in objects if o.name.startswith(('Rock_Masses','Hero_Rock','Crates_','Cavern_Continuous'))])
x0=-8.2;z0=-15.6;pitch=.20;nx=83;nz=200
grid=[]
for j in range(nz):
    z=z0+j*pitch
    for i in range(nx):
        x=x0+i*pitch;h=ground.ray_cast(Vector((x,z,12)),Vector((0,0,-1)),15)[0]
        rail=rail_dist(x,z)
        # Use actual bridge footprint/tops along the same rendered rail curve.
        # The box-based collision mesh can leave hairline gaps at curved joints.
        bridge=bridge_here(x,z) and rail<.88
        if (h is None or h.z<-.65 or h.z>1.5) and not bridge:grid.append(-32768);continue
        y=max(.275,h.z if h is not None else -.65) if bridge else h.z
        # Rock protrusion or prop occupying player height. Multiple rays also
        # exclude spaces under low overhangs while keeping the bridge deck.
        blocked=False
        for elev in (.35,.95,1.50):
            p=Vector((x,z,y+elev))
            for d in ((1,0,0),(-1,0,0),(0,1,0),(0,-1,0)):
                hit=solid.ray_cast(p,Vector(d),.27)[0]
                if hit is not None:blocked=True;break
            if blocked:break
        if not blocked:
            hit=solid.ray_cast(Vector((x,z,y+1.8)),Vector((0,0,-1)),1.68)[0]
            blocked=hit is not None
        # Center rail corridor on the real bridge and its cleared approaches
        # remains valid; the rail itself is a shallow gameplay surface.
        if bridge or (-1.8<z<10.8 and rail<.72 and h is not None):blocked=False
        grid.append(-32768 if blocked else int(round(y*1000)))
with open(out/'mine-nav.bytes','wb') as f:
    f.write(b'SKN1');f.write(struct.pack('<3f2I',x0,z0,pitch,nx,nz));f.write(struct.pack('<%dh'%len(grid),*grid))
json.dump({'triangles':triangles,'mesh_groups':len(materials),'grid_width':nx,'grid_height':nz,'grid_pitch_m':pitch,'walkable_cells':sum(v!=-32768 for v in grid)},open(out/'export-stats.json','w'),indent=2)
print('Export completed',triangles,len(materials),'groups',sum(v!=-32768 for v in grid),'walk cells')
