"""Author WPN017 in metres. Run with Python 3.10+, no DCC/add-ons required.
Two pivoted quad objects for editing, plus a packed copy for Unity/WebGL.
Grip = sword origin, saya mouth = sheath origin, +Z runs towards the tip.
"""
import math as m
from pathlib import Path
from struct import pack

here = Path(__file__).resolve().parent
assets = here.parents[1] / 'SkyportUnity' / 'Assets' / 'Resources'
pi, sin, cos = m.pi, m.sin, m.cos
R, L, guard = 4.55, .715, .10
# The fourth byte controls the material lobe in IaiMetal.
palette = {
    'edge': (0xf5fcff, 245), 'mist': (0xb3cddd, 225), 'hamon': (0xeafaff, 250),
    'silver': (0x87a0b5, 208), 'fuller': (0x43586e, 170), 'ridge': (0xd4e2f3, 235),
    'gilt': (0xe0a33c, 195), 'gold': (0xffcf62, 231), 'patina': (0x80501d, 151),
    'same': (0xbfa361, 80), 'braid': (0x122442, 45), 'silk': (0x284b78, 65),
    'ink': (0x090e1b, 33), 'lacquer': (0x131a29, 129), 'inlay': (0x242f40, 142),
    'scarlet': (0xc92432, 61), 'cord': (0x7d0d1f, 46), 'thread': (0xee4834, 78)
}

def sub(a,b): return tuple(x-y for x,y in zip(a,b))
def add(a,b): return tuple(x+y for x,y in zip(a,b))
def scale(a,s): return tuple(x*s for x in a)
def cross(a,b):
    x,y,z=a; u,v,w=b
    return y*w-z*v,z*u-x*w,x*v-y*u
def unit(v): return scale(v,1/max(1e-10,m.sqrt(sum(x*x for x in v))))

class Part:
    def __init__(self,name):
        self.name=name
        self.verts=[]; self.faces=[]
    def ring(self,points):
        ids=[]
        for p in points:
            ids.append(len(self.verts))
            self.verts.append(p)
        return ids
    def join(self,a,b,paint):
        for i in range(len(a)):
            j=(i+1)%len(a)
            self.faces.append(((a[i],a[j],b[j],b[i]),paint if isinstance(paint,str) else paint[i]))
    def cap(self,ids,paint):
        # Pair the opposite half-loops. No triangle fans at the ends.
        for i in range(len(ids)//2-1):
            self.faces.append(((ids[i],ids[i+1],ids[-2-i],ids[-1-i]),paint))
    def loft(self,rows,paint,caps=True,loop=False):
        prev=None
        for row in rows:
            nxt=self.ring(row)
            if prev is None: first=nxt
            else: self.join(prev,nxt,paint)
            prev=nxt
        if loop: self.join(prev,first,paint)
        elif caps:
            col=paint if isinstance(paint,str) else paint[0]
            self.cap(first[::-1],col); self.cap(prev,col)
    def save(self,out):
        # Split normals at material seams, preserve shared vertices along the polish.
        normals={}; numbers={}; indices=[]
        for face,mat in self.faces:
            a,b,c,d=[self.verts[k] for k in face]
            normal=unit(cross(sub(c,a),sub(d,b)))
            for i in face:
                key=i,mat
                if key not in numbers: numbers[key]=len(numbers)
                normals[key]=add(normals.get(key,(0,0,0)),normal)
                indices.append(numbers[key])
        out.write(pack('<II',len(numbers),len(indices)))
        for k in numbers:
            i,mat=k; rgb,finish=palette[mat]
            out.write(pack('<6f4B',*self.verts[i],*unit(normals[k]),rgb>>16,rgb>>8&255,rgb&255,finish))
        out.write(pack('<%dH'%len(indices),*indices))

sword=Part('WPN017_Katana')
saya=Part('WPN017_Saya')
def curved(s,x,y,z=0):
    t=s/R
    return x,(R+y)*cos(t)-R,z+(R+y)*sin(t)
def round_loop(s,rx,ry,n=20,bend=False,power=1,offset=(0,0)):
    def f(a): return m.copysign(abs(a)**power,a)
    for i in range(n):
        a=2*pi*(i+.5)/n
        x=offset[0]+rx*f(cos(a)); y=offset[1]+ry*f(sin(a))
        yield curved(s,x,y) if bend else (x,y,s)
def fitting(part,z,depth,rx,ry,col='gilt',power=.76,offset=(0,0)):
    rows=[]
    for f,k in [(-.5,.90),(-.32,1),(.32,1),(.5,.9)]:
        rows.append(round_loop(z+depth*f,rx*k,ry*k,24,part is saya,power,offset))
    part.loft(rows,col)
def rope(part,path,radius,col,loop=False,n=6):
    rows=[]; axis=(1,0,0)
    for i,p in enumerate(path):
        t=unit(sub(path[(i+1)%len(path)] if loop else path[min(i+1,len(path)-1)],
                   path[i-1] if loop or i else path[0]))
        if abs(sum(x*y for x,y in zip(axis,t)))>.99: axis=(0,1,0)
        b=unit(cross(t,axis)); axis=unit(cross(b,t))
        rows.append([add(p,add(scale(axis,radius*cos(2*pi*j/n)),scale(b,radius*sin(2*pi*j/n)))) for j in range(n)])
    part.loft(rows,col,loop=loop)

# Sharpened shinogi cross-section, steel on both flats. The nie line meanders
# independently of the bevel. Tip narrows and turns up into the back.
sections=[]
for i in range(113):
    u=i/112; s=L*u; tip=max(0,(u-.885)/.115)
    taper=(1-.21*u)*(1-.98*tip**1.65)
    w=.027*taper; thick=.0066*(1-.22*u)*(1-.96*tip**2)
    y0=-.019*tip**1.4
    wave=.37+.059*sin(s*97)+.032*sin(s*205+.8)+.019*cos(s*366)
    side=[(.53,-1),(.98,-.68),(.83,-.56),(.91,-.44),(1,-.32),(.86,wave-.06),(.81,wave+.02),(.46,.77),(.052,1)]
    sections.append([curved(s,x*thick,y0+y*w,guard) for x,y in side+[(-x,y) for x,y in reversed(side)]])
bands=['ridge','fuller','silver','ridge','silver','hamon','mist','edge']
sword.loft(sections,bands+['edge']+bands[::-1]+['ridge'])
# Ray skin, ten raised opposing silk crossings with a darker over-and-under lay.
sword.loft([round_loop(z,.016*k,.022*k,20,False,.84) for z,k in
            [(-.181,.85),(-.169,1),(-.045,.94),(.064,1),(.077,.92)]],'same')
for sign in [-1,1]:
    rows=[]
    for i in range(241):
        u=i/240; a=sign*10*pi*u; over=.00135*sign*cos(20*pi*u)
        row=[]
        for j in range(8):
            t=2*pi*j/8; h=over+.0026*cos(t)
            row.append(((.019+h)*cos(a),(.024+h)*sin(a),-.161+.217*u-.012*sin(t)*sign))
        rows.append(row)
    sword.loft(rows,['silk','braid','ink','ink','ink','ink','braid','silk'] if sign>0 else 'ink')
for z in [-.177,.066]:
    fitting(sword,z,.022,.021,.028,'patina')
    for k in [-1,1]: fitting(sword,z+k*.008,.005,.022,.029,'gold')
    fitting(sword,z,.009,.022,.029,'gilt')
# Bevelled lobed tsuba. Pierced annulus with stepped gilt lip, paired studs.
rings=[]
for z,k in [(.075,.32),(.074,.83),(.077,1),(.088,1),(.092,.84),(.091,.32)]:
    row=[]
    for i in range(48):
        a=2*pi*i/48; r=k*(1-.065*cos(a*4)+.018*cos(a*8))
        row.append((.066*r*cos(a),.083*r*sin(a),z))
    rings.append(sword.ring(row))
for i,col in enumerate(['patina','gold','gilt','gold','patina','gilt']):
    sword.join(rings[i],rings[(i+1)%6],col)
for z in [.073,.092]:
    for i in range(8):
        a=2*pi*i/8
        fitting(sword,z,.008,.006,.006,'gold',1,(.038*cos(a),.048*sin(a)))
fitting(sword,.097,.024,.021,.033,'gilt')
fitting(sword,.107,.004,.0215,.0335,'gold')

# Hollow lacquer scabbard, following the exact same circular cutting radius.
def shell(s,k=1,inner=False):
    taper=(1-.16*min(1,s/L))*k
    return round_loop(s,(.0108 if inner else .018)*taper,(.032 if inner else .040)*taper,24,True,.82)
outer=[saya.ring(shell(.738*i/42)) for i in range(43)]
for a,b in zip(outer,outer[1:]): saya.join(a,b,['inlay' if j in (4,17) else 'lacquer' for j in range(24)])
inside=[saya.ring(shell(s,1,True)) for s in [0,.012,.054,.16,.28,.42,.56,.68,.731]]
saya.join(inside[0],outer[0],'gold')
for a,b in zip(inside,inside[1:]): saya.join(b,a,'ink')
saya.cap(inside[-1][::-1],'ink'); saya.cap(outer[-1],'patina')
for s,d,k,c in [(.002,.006,1.12,'gold'),(.016,.023,1.10,'gilt'),(.029,.004,1.1,'gold'),
                 (.045,.009,1.04,'patina'),(.119,.009,1.03,'gilt'),(.222,.006,1.01,'patina'),
                 (.502,.006,1.04,'gold'),(.519,.023,1.03,'patina'),(.534,.005,1.04,'gilt'),
                 (.689,.006,1.05,'gold'),(.707,.019,1.06,'patina'),(.727,.019,1.06,'gilt')]:
    saya.loft([shell(s+d*f,k*v) for f,v in [(-.5,.97),(-.28,1),(.3,1),(.5,.97)]],c,caps=False)
fitting(saya,.74,.023,.016,.035,'gold')
for s in [.016,.516,.71]:
    for side in [-1,1]:
        fitting(saya,s,.019,.003,.010,'gold',.76,(side*.019*(1-.16*s/L),0))
# Sageo, cinched wraps, two unequal loops and twin knotted cords.
for i in range(6):
    s=.145+i*.009
    rope(saya,list(round_loop(s,.021,.042,28,True,.83)),.0056,'scarlet' if i%2 else 'cord',True)
for sign in [-1,1]:
    path=[]
    for i in range(32):
        t=2*pi*i/32
        path.append(curved(.169+sign*.06*(1-cos(t)),-.031-.012*sin(t),.026*sin(t)-.019*(1-cos(t))))
    rope(saya,path,.0056,'scarlet',True)
for i in range(3):
    rope(saya,list(round_loop(.161+.009*i,.021,.022,18,True,1,(-.033,-.003))),.006,'thread' if i==1 else 'scarlet',True)
for j in range(2):
    path=[curved(.172+(.151 if j else .052)*u+.014*sin(6*u),-.04-.028*sin(3*u+j),
                 -.015-(.28 if j else .225)*u) for u in [i/30 for i in range(31)]]
    rope(saya,path,.005,'scarlet' if j else 'cord')
    x,y,z=path[-1]
    for i in range(5):
        rope(saya,[(x,y,z),(x+.004*(i-2),y-.029,z+.005*(2-i))],.0024,'thread' if i%2 else 'scarlet')
    rope(saya,[(x,y+.01,z),(x,y-.008,z)],.009,'gilt',n=10)

with (assets/'WPN017Mesh.bytes').open('wb') as out:
    for part in [sword,saya]: part.save(out)
with (here/'WPN017.mtl').open('w') as out:
    for mat,(rgb,metal) in palette.items():
        out.write(f'newmtl {mat}\nKd '+ ' '.join(f'{(rgb>>k&255)/255:.4f}' for k in [16,8,0])+f'\nNs {metal}\n')
with (here/'WPN017.obj').open('w') as out:
    out.write('mtllib WPN017.mtl\n')
    base=1
    for part in [sword,saya]:
        out.write('o '+part.name+'\n')
        for p in part.verts: out.write('v %.7f %.7f %.7f\n'%p)
        last=None
        for indices,mat in part.faces:
            if last!=mat: out.write('usemtl '+mat+'\n'); last=mat
            out.write('f %d %d %d %d\n'%tuple(i+base for i in indices))
        base+=len(part.verts)
