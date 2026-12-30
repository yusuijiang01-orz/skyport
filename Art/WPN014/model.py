"""Editable WPN014 mesh, in metres. Run with stock Python 3 from any folder."""
from argparse import ArgumentParser
from math import acos, atan2, cos, pi, sin, sqrt, tau
from pathlib import Path
from struct import pack

here = Path(__file__).resolve().parent
assets = here.parents[1] / 'SkyportUnity' / 'Assets' / 'Resources'
# Albedo and finish, in vertex RGBA. Independent metal seams split normals.
palette = {
    'edge': (0xE0F1FF, 222), 'steel': (0x93ADCD, 186),
    'polish': (0xBBCFE2, 210), 'midnight': (0x101B46, 129),
    'lapis': (0x192E67, 138), 'recess': (0x060C29, 92),
    'chased': (0x9B5723, 161), 'gold': (0xF6B641, 204),
    'litGold': (0xFFE193, 219), 'pearl': (0xC7EFFF, 246),
    'wrap': (0x101940, 39), 'braid': (0x344577, 62),
}
palette.update(wood=(0x824323,40),grain=(0xAE7046,45),heart=(0x402115,29),
               leather=(0x633320,39),seam=(0x965536,54),shadow=(0x425773,151),
               silk=(0x1740BF,34),cobalt=(0x102390,50),azure=(0x358AEE,67))
verts, faces = [], []

def vertex(p):
    verts.append(p)
    return len(verts)-1

def unit(p):
    s = sqrt(sum(v*v for v in p))
    return tuple(v/max(1e-16,s) for v in p)

def sub(a,b):
    return tuple(x-y for x,y in zip(a,b))

def cross(a,b):
    x,y,z = a
    i,j,k = b
    return y*k-z*j, z*i-x*k, x*j-y*i

def sweep(rows, mat, name, flip=False, loop=False, caps=True):
    """Closed even sections. Caps use paired edges and a centre vertex."""
    rings = [[vertex(p) for p in row] for row in rows]
    def add(face, material):
        faces.append((face[::-1] if flip else face, material, name))
    n = len(rows[0])
    for i in range(len(rows) if loop else len(rows)-1):
        a,b = rings[i],rings[(i+1)%len(rows)]
        for j in range(n):
            k = (j+1)%n
            add((a[j],b[j],b[k],a[k]), mat(i,j) if callable(mat) else mat)
    if loop or not caps:
        return
    for ring in (rings[0],rings[-1][::-1]):
        mid = vertex(tuple(sum(verts[k][c] for k in ring)/n for c in range(3)))
        for j in range(0,n,2):
            add((ring[j],ring[j+1],ring[(j+2)%n],mid), mat(0,0) if callable(mat) else mat)

# WPN014. Positive Z points from the shoe to the cutting tip, in metres.
def turn(profile,name,material,count=16):
    sweep([[(r*cos(tau*j/count),r*sin(tau*j/count),z) for j in range(count)]
           for z,r in profile],material,name,flip=True)

turn([(0,.009),(.014,.023),(.038,.034),(.06,.034),(.074,.028),(.14,.024)],
     'Heel',lambda i,j: ('edge','steel','gold','chased','steel')[i])
turn([(.104,.021),(.147,.023),(.55,.0205),(1.19,.021),(1.49,.023),(1.62,.022)],
     'Ironwood',lambda i,j:['heart','grain','heart','wood','grain','wood','wood','heart'][j%8],24)
for n,z in enumerate([.091,.133,1.213,1.241,1.437,1.473,1.53,1.572,1.651]):
    r=.027 if n<4 else .037
    turn([(z-.009,r-.004),(z-.006,r),(z+.005,r),(z+.011,r-.004)],
         'Fillet_%02d'%n,lambda i,j:['chased','gold','litGold'][i])
# Leather wound around the two grip zones. Highlighted rolled seam.
for begin,end in ((.241,.69),(.72,1.155)):
    rows=[]
    for i in range(301):
        a=tau*i/20
        rows.append([(r*cos(a),r*sin(a),begin+(end-begin)*i/300+dz)
                     for r,dz in ((.019,0),(.022,0),(.0238,.002),(.0238,.004),
                                  (.0225,.006),(.022,.022),(.021,.028),(.019,.028))])
    sweep(rows,lambda i,j: 'seam' if j==2 else 'leather' if j in (3,4,5) else 'heart','Overwrap')
turn([(1.44,.023),(1.505,.032),(1.57,.031),(1.583,.054),(1.598,.057),
      (1.608,.051),(1.626,.038),(1.655,.032),(1.678,.04),(1.69,.035)],
     'Lotus_socket',lambda i,j:['steel','midnight','gold','litGold','gold','chased','steel','chased','gold'][i],20)
for i in range(10):
    a=tau*i/10
    sweep([[((r+.005*cos(t))*cos(a)-w*sin(t)*sin(a),
             (r+.005*cos(t))*sin(a)+w*sin(t)*cos(a),z)
            for t in (j*pi/4 for j in range(8))]
           for z,r,w in ((1.486,.03,.002),(1.55,.032,.008),(1.593,.057,.012),(1.622,.041,.006),(1.646,.033,.001))],
          'gold' if i%2 else 'litGold','Flutes',flip=True)
# Rhombic steel point with twin hollow-ground channels and polished edge bevels.
section=[(1,0),(.76,.29),(.38,.68),(.22,.51),(.13,.88),(0,1),
         (-.13,.88),(-.22,.51),(-.38,.68),(-.76,.29)]
section += [(-x,-y) for x,y in section]
profile=[(1.663,.028,.018),(1.697,.044,.026),(1.729,.073,.035),
         (1.768,.081,.036),(1.812,.076,.035),(1.961,.05,.025),
         (2.104,.015,.011),(2.15,.0007,.0006)]
sweep([[(x*w,y*h,z) for x,y in section] for z,w,h in profile],
      lambda i,j:['edge','polish','steel','shadow','edge','polish','shadow','steel','polish','edge'][j%10],
      'Spearhead',flip=True)
for side in (-1,1):
    for face in (-1,1):
        for i in range(4):
            z0=1.735+.026*i
            rows=[]
            for j in range(11):
                u=j/10
                z=z0+.023*u
                a,b=next((a,b) for a,b in zip(profile,profile[1:]) if a[0]<=z<=b[0])
                f=(z-a[0])/(b[0]-a[0])
                w,h=[a[k]+f*(b[k]-a[k]) for k in (1,2)]
                x=.395+.29*u
                y=.68-(x-.38)*.39/.38
                rows.append([(side*(x*w+dx),face*(y*h+dy),z) for dx,dy in
                             ((-.0018,-.002),(.0018,-.002),(.0018,.0006),(-.0018,.002))])
            sweep(rows,'chased' if i==0 else 'shadow','Engraved_barbs',flip=side==face)
# Cobalt lanyard with two tails. Bias along -Y, folded to catch the light.
for s in (-1,1):
    rows=[]
    for i in range(25):
        u=i/24
        x=.031*sin(8*u)+s*.033*u
        y=-.034-.238*u+.022*sin(7*u)
        z=1.552-(.19+s*.05)*u+.025*sin(9*u)
        w=.012+.014*sin(2*u)
        rows.append([(x+ax*w,y+ay*w*.56+dz,z-ay*w*.82+dz) for ax,ay,dz in
                    ((-1,-.12,0),(0,.09,0),(1,-.11,0),(1,-.1,.004),(0,.09,.004),(-1,-.12,.004))])
    sweep(rows,lambda i,j:'azure' if j in (2,5) or i==21 else 'cobalt' if j%2 else 'silk','Lanyard')
for z,y,r in [(1.55,-.039,.026),(1.531,-.066,.019),(1.52,-.089,.012)]:
    sweep([[(r*cos(a)*cos(j*pi/6),y+r*sin(a),z+r*cos(a)*sin(j*pi/6)) for j in range(12)]
           for a in (-1.49,-.85,0,.85,1.49)],'gold' if r!=.019 else 'cobalt','Bells')

def read_quads(path):
    """OBJ exported after hand editing. Keep original axes and material names."""
    verts.clear()
    faces.clear()
    group,material = 'WPN014',None
    for number,line in enumerate(path.read_text(encoding='utf-8-sig').splitlines(),1):
        words = line.partition('#')[0].split()
        if not words:
            continue
        tag,*data = words
        if tag=='v':
            verts.append(tuple(map(float,data[:3])))
        elif tag in ('o','g'):
            group = ' '.join(data)
        elif tag=='usemtl':
            material = ' '.join(data)
        elif tag=='f':
            if material not in palette:
                raise ValueError(f'{path}:{number} unknown finish {material}')
            if len(data)!=4:
                raise ValueError(f'{path}:{number} export quads without triangulation')
            raw = [int(token.split('/')[0]) for token in data]
            face = tuple(i-1 if i>0 else len(verts)+i for i in raw)
            if len(set(face))!=4 or min(face)<0 or max(face)>=len(verts):
                raise ValueError(f'{path}:{number} invalid face')
            faces.append((face,material,group))
    if not faces:
        raise ValueError('No quads in source OBJ')

parser = ArgumentParser(description=__doc__)
parser.add_argument('--from-obj', type=Path, nargs='?', const=here/'WPN014.obj',
                    help='Only bake the existing OBJ into the Unity resource')
args = parser.parse_args()
if args.from_obj:
    read_quads(args.from_obj)
else:
    # Export the same quads to a named OBJ and to the game's WeaponPart reader.
    with (here/'WPN014.mtl').open('w',encoding='ascii',newline='\n') as out:
        for key,(rgb,finish) in palette.items():
            colour = ' '.join(f'{(rgb>>i&255)/255:.5f}' for i in (16,8,0))
            out.write(f'newmtl {key}\nKd {colour}\nNs {finish}\n')
            out.write(f'Ks {colour}\nPm {min(1,finish/185):.3f}\nPr {1-finish/270:.3f}\n')
            if finish>230:
                out.write(f'Ke {colour}\n')

    with (here/'WPN014.obj').open('w',encoding='ascii',newline='\n') as out:
        out.write('mtllib WPN014.mtl\no WPN014\ns 1\n')
        for p in verts:
            out.write('v %.7f %.7f %.7f\n'%p)
        prev = group = None
        for face,mat,label in faces:
            if group!=label:
                out.write('g '+label+'\n')
                group = label
            if mat!=prev:
                out.write('usemtl '+mat+'\n')
                prev = mat
            out.write('f %d %d %d %d\n'%tuple(i+1 for i in face))

normals,ids,indices = {},{},[]
for face,mat,label in faces:
    a,b,c,d = [verts[i] for i in face]
    normal = unit(cross(sub(c,a),sub(d,b)))
    for i in face:
        key = i,mat
        if key not in ids:
            ids[key] = len(ids)
            normals[key] = (0,0,0)
        normals[key] = tuple(x+y for x,y in zip(normals[key],normal))
        indices.append(ids[key])
if len(ids)>65535:
    raise ValueError('WeaponPart requires a 16-bit vertex buffer')
with (assets/'WPN014Mesh.bytes').open('wb') as out:
    out.write(pack('<II',len(ids),len(indices)))
    for i,mat in ids:
        rgb,finish = palette[mat]
        out.write(pack('<6f4B',*verts[i],*unit(normals[i,mat]),rgb>>16,rgb>>8&255,rgb&255,finish))
    out.write(pack('<%dH'%len(indices),*indices))
