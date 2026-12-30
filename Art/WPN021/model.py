"""WPN021 • metres, +Z up the haft, +Y along the two striking faces.
Authoring OBJ, Blender material library and the existing Unity quad layout.
Run with Python 3. No external modules, asset sources or Unity installation.
"""
import math as m
from pathlib import Path
from struct import pack

here=Path(__file__).resolve().parent
assets=here.parents[1]/'SkyportUnity'/'Assets'/'Resources'
pi,sin,cos=m.pi,m.sin,m.cos
head=.846
# Finish byte encodes surface roughness, with the upper range reserved for light.
palette={
 'iron':(0x273441,165),'gunmetal':(0x172434,155),'facet':(0x435063,181),
 'edge':(0xb6c6d2,215),'face':(0x68788c,192),'bevel':(0x8799a8,201),
 'black':(0x0a121f,105),'bronze':(0x805022,161),'gold':(0xd7a447,199),
 'wire':(0xffdb82,215),'hide':(0x0c1320,22),'grip':(0x20314b,43),
 'welt':(0x394963,61),'enamel':(0x082b63,117),'ion':(0x1270ff,244),
 'rune':(0x65dfff,255)
}
def sub(a,b):return tuple(x-y for x,y in zip(a,b))
def unit(p):
    size=max(1e-10,m.sqrt(sum(a*a for a in p)))
    return tuple(x/size for x in p)
def cross(a,b):
    x,y,z=a;u,v,w=b
    return y*w-z*v,z*u-x*w,x*v-y*u
verts=[]; faces=[]
def ring(row):
    ids=[]
    for p in row:ids.append(len(verts));verts.append(p)
    return ids
def cap(ids,mat,group):
    # Opposed pairs keep the cap planar and entirely quadrilateral.
    for i in range(len(ids)//2-1):
        faces.append(((ids[i],ids[i+1],ids[-2-i],ids[-1-i]),mat,group))
def loft(rows,materials,group,caps=True,loop=False):
    rings=[ring(row) for row in rows]
    if loop:rings.append(rings[0])
    for i,(a,b) in enumerate(zip(rings,rings[1:])):
        material=materials if isinstance(materials,str) else materials[i]
        for j in range(len(a)):
            k=(j+1)%len(a)
            paint=material if isinstance(material,str) else material[j%len(material)]
            faces.append(((a[j],a[k],b[k],b[j]),paint,group))
    if caps and not loop:
        for ids,mat in ((rings[0][::-1],materials[0]),(rings[-1],materials[-1])):
            cap(ids,materials if isinstance(materials,str) else mat if isinstance(mat,str) else mat[0],group)
def xyz(axis,u,v,z):
    if axis=='Y':return u,z,head-v
    if axis=='X':return z,u,head+v
    return u,v,z
def turn(axis,profile,mats,group,n=32,offset=(0,0),power=1,loop=False):
    def shape(x):return m.copysign(abs(x)**power,x)
    def row(z,r):
        for j in range(n):
            a=2*pi*(j+.5)/n
            yield xyz(axis,offset[0]+r*shape(cos(a)),offset[1]+r*shape(sin(a)),z)
    loft([row(z,r) for z,r in profile],mats,group,loop=loop)
def band(axis,z,w,r,col,group,off=(0,0),n=24):
    turn(axis,[(z-w*.5,r*.925),(z-w*.32,r),(z+w*.32,r),(z+w*.5,r*.925)],col,group,n,off)
def pin(axis,z,u,v,size,group):
    band(axis,z,.009,size,'bronze',group,(u,v),10)
    band(axis,z+m.copysign(.005,z),.006,size*.72,'wire',group,(u,v),8)

# A full tang with a flared socket, recessed leather bed and turned ferrules.
turn('Z',[(-.208,.034),(-.202,.042),(-.18,.041),(-.145,.030),(.395,.030),(.424,.035),
          (.467,.037),(.525,.049),(.572,.066),(.69,.071),(.731,.094)],
     ['edge','gunmetal','bronze','hide','iron','gold','gunmetal','facet','iron','bronze'],'Haft')
for z,w,r,paint in [(-.208,.014,.036,'gold'),(-.187,.017,.045,'iron'),(-.17,.008,.042,'wire'),
                    (-.151,.015,.036,'gold'),(.39,.017,.036,'gold'),(.405,.004,.036,'wire'),
                    (.434,.031,.04,'face'),(.456,.008,.041,'bronze'),(.49,.021,.047,'gold'),
                    (.514,.01,.052,'wire'),(.563,.022,.072,'bronze'),(.592,.038,.079,'iron'),
                    (.608,.009,.081,'wire'),(.652,.029,.09,'gold'),(.674,.01,.093,'edge')]:
    band('Z',z,w,r,paint,'Ferrules')
# Raised overlapping leather turns with directional polished seams.
for sign in [-1,1]:
    rows=[]
    for i in range(241):
        u=i/240;a=sign*2*pi*12*u
        row=[]
        for j in range(8):
            b=j*pi/4
            r=.0318+.0024*cos(b)+.0014*sign*cos(4*a)
            row.append((r*cos(a),r*sin(a),-.14+.518*u-sign*.0105*sin(b)))
        rows.append(row)
    loft(rows,[['welt','grip','hide','hide','hide','hide','grip','grip'] if sign>0 else 'hide']*240,'Leather')
for z in [-.13,.369]:
    band('Z',z,.009,.035,'gunmetal','GripSeal')
for i in range(8):
    a=i*pi/4
    band('Z',.626,.05,.009,'bronze','SocketFlutes',(.074*cos(a),.074*sin(a)),8)
# Central forged block has a softened octagonal section. Matching striking drums.
turn('Y',[(-.202,.138),(-.182,.157),(-.139,.158),(-.11,.155),(.11,.155),(.139,.158),(.182,.157),(.202,.138)],
     ['bevel','iron','black','gunmetal','black','iron','bevel'],'Core',24,power=.53)
for side in [-1,1]:
    suffix='A' if side>0 else 'B'
    def drum(profile,mats,name,n=36):
        turn('Y',[(side*z,r) for z,r in profile][::side],mats[::side],name+suffix,n)
    drum([(.153,.146),(.165,.177),(.186,.179),(.201,.151),(.225,.141),(.241,.146),
          (.255,.168),(.273,.181),(.303,.181),(.318,.167),(.319,.146)],
         ['facet','iron','bevel','black','iron','gunmetal','edge','face','bevel','edge'],'Drum')
    drum([(.318,.159),(.321,.151),(.321,.129),(.318,.122),(.319,.115),(.321,.106)],
         ['wire','face','gunmetal','iron','face'],'Anvil',48)
    for z,w,r,paint in [(.133,.014,.177,'bronze'),(.142,.006,.18,'wire'),(.165,.008,.181,'gold'),
                        (.185,.007,.181,'edge'),(.209,.012,.153,'bronze'),(.22,.006,.15,'gold'),
                        (.233,.005,.147,'ion'),(.261,.01,.178,'gold'),(.28,.005,.183,'wire'),
                        (.30,.005,.182,'bronze')]:
        band('Y',z*side,w,r,paint,'Rim'+suffix,n=40)
    for j in range(10):
        a=j*pi/5
        pin('Y',side*.319,.14*cos(a),.14*sin(a),.006,'FaceRivets'+suffix)
    # Engraved gold-edged chevrons around both shoulders.
    for j in range(8):
        a=j*pi/4
        def rail(offset,r):
            return [xyz('Y',r*cos(a+offset+t),r*sin(a+offset+t),side*z)
                    for t,z in [(-.067,.162),(.067,.162),(.076,.186),(-.076,.186)]][::side]
        loft([rail(0,.175),rail(0,.184),rail(0,.187)],['black','gold'],'Studs'+suffix)
    # Gold framing and azure rune medallion on both broad cheeks.
    for z,w,r,mat in [(.151,.028,.114,'black'),(.166,.018,.105,'bronze'),(.176,.009,.100,'gold'),
                      (.181,.007,.092,'wire'),(.185,.006,.087,'black'),(.189,.006,.079,'ion'),
                      (.192,.006,.073,'enamel')]:
        band('X',side*z,w,r,mat,'RuneSeat'+suffix,n=40)
    for u in (-.101,.101):
        for v in (-.080,.080):
            pin('X',side*.158,u,v,.012,'Pins'+suffix)
    # Continuous inlaid bolt, split into broad bevelled sections. No flat decal.
    strokes=[(.026,.061,-.033,.000),(-.033,.000,.017,.010),(.017,.010,-.018,-.057)]
    for u,v,x,y in strokes:
        du,dv=unit((x-u,y-v))
        rows=[]
        for t,k in [(-.03,.6),(.07,1),(.93,1),(1.03,.63)]:
            rows.append([(side*.199+.004*cos(b),side*(u+(x-u)*t)+dv*.009*k*sin(b),
                          head+v+(y-v)*t-side*du*.009*k*sin(b)) for b in [i*pi/4 for i in range(8)]])
        loft(rows,'rune','Rune'+suffix)
band('Z',1.004,.024,.067,'bronze','Crown')
band('Z',1.018,.013,.051,'gold','Crown')
band('Z',1.026,.01,.037,'iron','Crown')

with (here/'WPN021.mtl').open('w') as out:
    for key,(rgb,finish) in palette.items():
        col=' '.join(f'{(rgb>>i&255)/255:.5f}' for i in (16,8,0))
        out.write(f'newmtl {key}\nKd {col}\nNs {finish}\n')
        if finish>230:out.write(f'Ke {col}\n')
normals={};ids={};indices=[]
with (here/'WPN021.obj').open('w') as out:
    out.write('mtllib WPN021.mtl\no WPN021\n')
    for p in verts:out.write('v %.7f %.7f %.7f\n'%p)
    prev=group=None
    for face,mat,label in faces:
        if group!=label:out.write('g '+label+'\n');group=label
        if mat!=prev:out.write('usemtl '+mat+'\n');prev=mat
        out.write('f %d %d %d %d\n'%tuple(i+1 for i in face))
        a,b,c,d=[verts[i] for i in face]
        normal=unit(cross(sub(c,a),sub(d,b)))
        for i in face:
            k=(i,mat)
            if k not in ids:ids[k]=len(ids);normals[k]=(0,0,0)
            normals[k]=tuple(x+y for x,y in zip(normals[k],normal))
            indices.append(ids[k])
with (assets/'WPN021Mesh.bytes').open('wb') as out:
    out.write(pack('<II',len(ids),len(indices)))
    for (i,mat) in ids:
        rgb,finish=palette[mat]
        out.write(pack('<6f4B',*verts[i],*unit(normals[i,mat]),rgb>>16,rgb>>8&255,rgb&255,finish))
    out.write(pack('<%dH'%len(indices),*indices))
