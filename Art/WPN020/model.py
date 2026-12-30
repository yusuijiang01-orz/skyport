"""Editable WPN020 mesh, in metres. Run with stock Python 3 from any folder."""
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

# True eccentric aperture and two different hollow grinds. Outer cutting
# edge, burnished flats, raised gold rails, blue field, then inner edge.
R = .318
def inner(a):
    x,y = .078,-.012
    d = x*cos(a)+y*sin(a)
    return d+sqrt(.202**2-x*x-y*y+d*d)

def polar(a,r,z):
    return r*cos(a),r*sin(a),z

rows = []
steps = 112
for i in range(steps):
    a = tau*i/steps
    r = inner(a)
    k = min(1,(R-r)/.102)
    front = [(R,0), (R-.016*k,.009), (R-.024*k,.014),
             (R-.028*k,.014), (R-.030*k,.018),
             (R-.034*k,.0215), (R-.037*k,.020),
             (R-.043*k,.020), (r+.040*k,.020),
             (r+.033*k,.020), (r+.030*k,.022), (r+.026*k,.018),
             (r+.022*k,.016), (r+.018*k,.014), (r,0)]
    section = front + [(x,-z) for x,z in front[-2:0:-1]]
    rows.append([polar(a,x,z*(.46+.54*k)) for x,z in section])

def bevel(i,j):
    b = min(j,27-j)
    a = (i+.5)*tau/steps
    if cos(a)>.72:
        return ['edge','steel','polish','steel','gold','steel','recess',
                'midnight','recess','polish','edge','steel','polish','edge'][b]
    return ['edge','polish','steel','recess','gold','litGold','lapis',
            'midnight','lapis','gold','chased','recess','steel','edge'][b]

sweep(rows,bevel,'Eclipse',loop=True)

# The return blade on the narrow side has a separate swept spine and
# silver cutting bevel. Its two horns die into the shoulders of the frame.
rows = []
for i in range(53):
    t = .002+.996*i/52
    a = -2.03+3.96*t
    width = .041*sin(pi*t)**.67
    x,y = .071+.206*cos(a),-.013+.206*sin(a)
    tangent = (.007*sin(pi*t),-.006*cos(pi*t))
    rim = [(0,.007),(.25,.017),(.54,.019),(.79,.013),(1,0),
           (.79,-.013),(.54,-.019),(.25,-.017),(0,-.007),(-.06,0)]
    # Section runs outside to inside. The narrow horns overlap the main core.
    rows.append([(x-u*width*cos(a)+tangent[0],y-u*width*sin(a)+tangent[1],
                  z*(.14+.86*sin(pi*t)**.46)) for u,z in rim])
sweep(rows,lambda i,j:['steel','polish','edge','edge','edge','edge',
                       'polish','steel','recess','recess'][j],'SilverHorn')

def wire(xy, diameter, name, material='gold', taper=True, z=.0204):
    rows = []
    for i,(x,y) in enumerate(xy):
        dx,dy = unit(sub(xy[min(i+1,len(xy)-1)],xy[max(i-1,0)]))
        t = i/(len(xy)-1)
        r = diameter*.5*((.17+.83*sin(pi*t)**.48) if taper else 1)
        rows.append([(x-dy*r*cos(j*tau/6), y+dx*r*cos(j*tau/6),
                      z-r*sin(j*tau/6)) for j in range(6)])
    for side in (-1,1):
        sweep([[(x,y,side*h) for x,y,h in row] for row in rows],material,name,side<0)

def arabesque(name, pts, diameter=.0055):
    path = [pts[0]]
    for i in range(0,len(pts)-1,3):
        for j in range(1,10):
            t = j/9
            coef = [(1-t)**3,3*t*(1-t)**2,3*t*t*(1-t),t**3]
            path.append(tuple(sum(w*p[c] for w,p in zip(coef,pts[i:i+4])) for c in (0,1)))
    wire(path,diameter,name)

for d in (0,.006):
    angles = [1.36+i*.041 for i in range(85)]
    wire([polar(a,R-.049-d,0)[:2] for a in angles],.0023,'Hairline','litGold')
arabesque('North',[(.071,.254),(.025,.285),(.012,.224),(-.015,.240),
                   (-.052,.262),(-.034,.209),(-.012,.225),(.001,.235),(-.009,.247),(-.016,.239)])
arabesque('NorthCurl',[(-.016,.242),(-.069,.275),(-.106,.212),(-.071,.213),
                       (-.049,.213),(-.054,.235),(-.067,.227)],.0063)
arabesque('West',[(-.163,-.156),(-.237,-.130),(-.262,-.053),(-.220,-.030),
                  (-.172,-.004),(-.149,-.076),(-.190,-.071),
                  (-.211,-.068),(-.200,-.045),(-.187,-.052)],.008)
arabesque('WestLeaf',[(-.222,-.106),(-.196,-.066),(-.151,-.127),(-.183,-.126),
                      (-.205,-.125),(-.196,-.102),(-.182,-.113)],.0058)
arabesque('South',[(-.219,-.116),(-.198,-.179),(-.117,-.144),(-.118,-.194),
                   (-.119,-.226),(-.165,-.209),(-.147,-.182),
                   (-.138,-.171),(-.128,-.182),(-.138,-.191)],.0075)
arabesque('SouthCurl',[(-.156,-.158),(-.067,-.16),(-.154,-.268),(-.066,-.245),
                       (-.032,-.236),(-.070,-.199),(-.081,-.224),
                       (-.085,-.236),(-.064,-.236),(-.068,-.228)],.006)
arabesque('Tail',[(-.108,-.239),(-.039,-.281),(-.014,-.226),(.021,-.244),
                  (.029,-.254),(.006,-.261),(.009,-.247)],.0047)

# A relief crescent cut by a smaller circle, rotated to cradle a pearl.
mx,my = -.11,.174
outer,cut,dx = .047,.037,.019
start = acos((outer**2+dx**2-cut**2)/(2*outer*dx))
inside = atan2(outer*sin(start),outer*cos(start)-dx)
rows = []
for i in range(37):
    t = .005+.99*i/36
    a = start+t*(tau-2*start)
    b = inside+t*(tau-2*inside)
    row = []
    for u,z in [(0,0),(.15,.006),(.55,.011),(.87,.007),(1,0),(.9,-.004),(.48,-.005),(.1,-.004)]:
        x = (1-u)*outer*cos(a)+u*(dx+cut*cos(b))
        y = (1-u)*outer*sin(a)+u*cut*sin(b)
        row.append((mx+x*cos(.48)-y*sin(.48),my+x*sin(.48)+y*cos(.48),.020+z*sin(t*pi)**.55))
    rows.append(row)
for side in (1,-1):
    sweep([[(x,y,z*side) for x,y,z in row] for row in rows],
          lambda i,j:['chased','gold','litGold','gold','chased','chased','chased','chased'][j],
          'WaxingMoon',side<0)

def jewel(x,y,r,points=4,angle=0):
    n = 2*points if points else 10
    for side in (1,-1):
        rows = []
        for radius,h in [(.85,-.002),(1,.001),(.49,.005),(.17,.009)]:
            row = []
            for i in range(n):
                a = i*tau/n+angle
                q = r*radius*(1 if not points or i%2==0 else .33)
                if points==8 and i%4==2:
                    q *= .69
                row.append((x+q*cos(a),y+q*sin(a),side*(.020+h*min(1,r/.012))))
            rows.append(row)
        def facet(i,j):
            return 'pearl' if not points else ('litGold' if (i+j)%2 else 'gold')
        sweep(rows,facet,'Stars' if points else 'LunarPearl',flip=side>0)

jewel(-.089,.179,.012,0)
jewel(-.179,.082,.040,8,.14)
for x,y,r,a in [(-.228,.025,.019,.18),(-.172,.017,.011,.09),(-.214,.106,.012,.36),
                (-.148,.116,.011,.53),(-.198,.153,.012,.12),(-.228,-.007,.008,0),
                (-.169,-.09,.010,.63),(-.094,-.184,.012,.33),(-.035,-.218,.009,.08)]:
    jewel(x,y,r,4,a)
for x,y in [(-.228,.074),(-.201,.044),(-.168,.14),(-.207,-.088),(-.11,-.217)]:
    jewel(x,y,.004,0)

# The grip is a physical, wrapped chord between the inner blade roots.
def turned(profile,name,mat,count=14):
    rows = [[(-.086+r*cos(j*tau/count),y,r*sin(j*tau/count)) for j in range(count)]
            for y,r in profile]
    sweep(rows,mat,name)

turned([(-.157,.013),(-.135,.021),(-.108,.017),(.093,.017),(.115,.021),(.138,.013)],
       'Chord','wrap')
for sign in (1,-1):
    y = .106 if sign==1 else -.129
    profile = [(-.027,.018),(-.022,.022),(-.016,.022),(-.013,.020),
               (-.008,.022),(.003,.026),(.011,.023),(.021,.016)]
    turned(sorted((y+sign*d,r) for d,r in profile),'Ferrules',
           lambda i,j:'chased' if i in (0,2,3,6) else 'gold')
for i in range(13):
    y = -.106+i*.014
    turned([(y,.017),(y+.002,.0187),(y+.009,.019),(y+.014,.017)],
           'SilkGrip','braid' if i%2 else 'wrap',12)

def read_quads(path):
    """OBJ exported after hand editing. Keep original axes and material names."""
    verts.clear()
    faces.clear()
    group,material = 'WPN020',None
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
parser.add_argument('--from-obj', type=Path, nargs='?', const=here/'WPN020.obj',
                    help='Only bake the existing OBJ into the Unity resource')
args = parser.parse_args()
if args.from_obj:
    read_quads(args.from_obj)
else:
    # Export the same quads to a named OBJ and to the game's WeaponPart reader.
    with (here/'WPN020.mtl').open('w',encoding='ascii',newline='\n') as out:
        for key,(rgb,finish) in palette.items():
            colour = ' '.join(f'{(rgb>>i&255)/255:.5f}' for i in (16,8,0))
            out.write(f'newmtl {key}\nKd {colour}\nNs {finish}\n')
            out.write(f'Ks {colour}\nPm {min(1,finish/185):.3f}\nPr {1-finish/270:.3f}\n')
            if finish>230:
                out.write(f'Ke {colour}\n')

    with (here/'WPN020.obj').open('w',encoding='ascii',newline='\n') as out:
        out.write('mtllib WPN020.mtl\no WPN020\ns 1\n')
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
with (assets/'WPN020Mesh.bytes').open('wb') as out:
    out.write(pack('<II',len(ids),len(indices)))
    for i,mat in ids:
        rgb,finish = palette[mat]
        out.write(pack('<6f4B',*verts[i],*unit(normals[i,mat]),rgb>>16,rgb>>8&255,rgb&255,finish))
    out.write(pack('<%dH'%len(indices),*indices))
