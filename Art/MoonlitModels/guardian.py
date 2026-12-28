"""Quartz, the quarry guardian. Separate plates and pivot groups, neutral pose."""
from studio import *
from scipy.spatial import ConvexHull
from random import uniform as rand,choice

basalt=mat('Faults','262328',.84,grain=(28,.023,.82))
granite=[mat('Gneiss '+str(i),c,.67,.08,grain=(36,.016,.65)) for i,c in enumerate(['454247','514d4d','595758','655e58','726961','897c6c'])]
moss=[mat('Lichen '+str(i),c,.91,grain=(53,.022,.81)) for i,c in enumerate(['4a4b29','66672c','8b863d'])]
tooth=mat('Old ivory','c9a477',.43,.09,grain=(35,.005,.45))
gold=mat('Pyrite','e0a443',.36,.74,.18)
black=mat('Deep slate','191619',.64)
ember=mat('Iris','ff7309',.23,.14,3)
hot=mat('Flame','ffdd73',.19,.1,6)
gem=[mat('Beryl '+str(i),c,.2,.29,.19,grain=(9,.008,.9)) for i,c in enumerate(['20666c','288b91','44b9b6','82e0d1','c4fff2'])]
ice=mat('Bright edges','b2ece3',.19,.35,.28)
def rock(p,r,rot=(0,0,0),tone=2,taper=0,rough=.12,palette=granite,count=63,seam=False):
    # Clip randomly cleaved planes into a broad squarish stone.
    q=Euler(rot).to_matrix()
    verts=[]
    phi=rand(0,tau)
    for i in range(count):
        z=2*(i+.5)/count-1
        a=phi+2.399963*i
        v=V((sqrt(1-z*z)*cos(a),sqrt(1-z*z)*sin(a),z))
        v/=sum(abs(c)**3 for c in v)**(1/3)
        v*=rand(1-rough,1+rough)
        v.x*=1+z*taper
        v.y*=1+z*taper*.53
        verts.append(V(p)+q@V((v.x*r[0],v.y*r[1],v.z*r[2])))
    hull=ConvexHull(verts)
    f=[]
    ms=[]
    used=list(map(int,hull.vertices))
    lut={j:i for i,j in enumerate(used)}
    edges=set()
    for tri,plane in zip(hull.simplices,hull.equations):
        a,b,c=map(int,tri)
        if (verts[b]-verts[a]).cross(verts[c]-verts[a]).dot(V(plane[:3]))<0: b,c=c,b
        f.append((lut[a],lut[b],lut[c]))
        edges.update([(a,b),(b,c),(c,a)])
        index=tone+choice([-1,0,0,0,0,0,1])+round(plane[2]*.7)
        ms.append(palette[max(0,min(index,len(palette)-1))])
    add([verts[i] for i in used],f,ms,False)
    if seam:
        i=max(used,key=lambda i:verts[i].z)
        path=[i]
        for j in range(5):
            options=[b for a,b in edges if a==i and b not in path]
            if not options: break
            i=min(sorted(options),key=lambda k:verts[k].y+verts[k].z*.56)
            path.append(i)
        tube(gold,[verts[i] for i in path],[rand(.001,.006) for i in path],5)
def crust(p,r,n):
    for i in range(n):
        a=rand(0,tau)
        t=rand(0,1)
        w=rand(.028,.079)
        rock((p[0]+r[0]*t*cos(a),p[1]+r[1]*t*sin(a),p[2]+r[2]*(1-t*t)),(w,w*.87,w*.56),tone=choice([0,1]),palette=moss,count=18)
def prism(p,w,h,ang):
    q=Euler(ang).to_matrix()
    n=7
    rows=[]
    for z,r in [(0,.75),(.2,1),(.72,.96),(.76,.92),(1,.025)]:
        row=[]
        for a in angles(n):
            dr=w*r*rand(.97,1.03)
            row.append(V(p)+q@V((dr*sin(a),-dr*cos(a),h*(z+rand(-.026,.026)))))
        rows.append(row)
    for j in range(4):
        for i in range(n):
            a,b,c,d=rows[j][i],rows[j][(i+1)%n],rows[j+1][(i+1)%n],rows[j+1][i]
            k=choice([[2,3,4],[0,1,2,2,3],[2,3,3,4],[1,2,3,4]][j])
            add([a,b,c,d],[(0,1,2),(0,2,3)],[gem[k],gem[max(0,min(4,k+choice([-1,0,1]))) ]],False)
            tube(ice,[a,d],w*.012,5)
            if j==1:
                u=rand(.24,.75)
                v=rand(.12,.42)
                path=[a.lerp(b,u),a.lerp(c,v),d.lerp(b,.47),c.lerp(d,1-u)]
                tube(gold if i%2 else ice,path,[.001,.0035,.0018,.0006],5)
    add(rows[0]+rows[-1],[tuple(reversed(range(n))),tuple(range(n,2*n))],gem[2],False)

part('pelvis')
rock((0,.81,1.34),(.71,.81,.62),tone=0,count=110)
part('chest')
rock((0,-.17,1.56),(.83,1.07,.75),(.17,0,0),0,count=138)
for s in [-1,1]:
    rock((s*.36,-.79,1.65),(.49,.53,.49),(.06,-s*.2,0),1,count=122)
    for i in range(5):
        rock((s*(.65-.035*i),-.49+.31*i,1.47+.086*i),(.21,.43,.28),(.59,.25*s,0),1+i%2,taper=.36,seam=i==1)
    for i in range(6):
        rock((s*(.47-.029*i),-.88+.39*i,2.18-.058*i),(.34,.38,.21),(-.23,.37*s,-s*.32),2+i%2,taper=-.32,seam=i%2==0)
    for i in range(3):
        rock((s*.29,1.48-.09*i,1.32+.21*i),(.34,.18,.27),(-.54,-s*.5,0),1+i%2,taper=.36)
for i in range(6):
    rock((0,-.32+.37*i,2.34-.076*i),(.29,.34,.2),(-.27,0,0),3,taper=-.43,seam=i%2==0)
part('chest | crown')
prism((0,-.26,2.18),.37,1.2,(-.085,0,.26))
for s in [-1,1]:
    prism((s*.36,.19,2.04),.19,.99,(-.33,.34*s,.27))
    prism((s*.68,-.46,2.02),.135,.74,(.19,.56*s,.28))
    for j in range(8):
        a=j*pi/8
        rock((s*.55*sin(a),-.22+.65*cos(a),2.33),(.14,.16,rand(.13,.25)),(-.2*cos(a),s*.39*sin(a),0),2,taper=-.61,count=38)
    crust((.385*s,-.41,2.41),(.31,.44,.079),39)
for s,side in [(-1,'R'),(1,'L')]:
    part('hind_'+side+'_upper')
    rock((.62*s,1.05,1.18),(.4,.55,.57),(-.65,.21*s,0),1,count=100)
    for i in range(4):
        rock((s*(.79+.085*sin(i)),.74+i*.19,1.16+.1*sin(i)),(.16,.27,.39),(-.6,.23*s,.07),2+i%2,taper=.29,seam=i==1)
    rock((s*.67,.76,.9),(.29,.32,.28),tone=2)
    part('hind_'+side+'_shin')
    rock((s*.68,1.18,.68),(.29,.49,.28),(-.69,.2*s,.05),1)
    for i in range(3):
        rock((s*.85,.99+i*.205,.83-i*.127),(.135,.28,.16),(-.48,.05,.04),3)
    rock((s*.71,1.48,.43),(.245,.222,.31),tone=2,taper=.3)
    part('hind_'+side+'_paw')
    rock((s*.72,1.31,.213),(.32,.425,.201),(-.17,0,0),2)
    for i in range(4):
        rock((s*(.484+i*.153),1.01-.067*sin(i),.123),(.096,.241,.124),(.12,0,0),3,count=50)
    part('fore_'+side+'_upper')
    rock((s*.89,-.59,1.905),(.558,.59,.51),(.15,.16*s,0),1,count=126)
    rock((s*1.1,-.65,1.55),(.39,.425,.545),(.28,-s*.55,0),1,count=98)
    for i in range(6):
        a=i*.65
        rock((s*(.84+.443*sin(a)),-.62-.437*cos(a),2.055+.064*cos(a)),(.22,.24,.31),(.28*cos(a),s*.38*sin(a),-s*.27),2+i%2,taper=.35,seam=i%2==0)
        rock((s*(.86+.34*sin(a)),-.62-.31*cos(a),2.25),(.24,.22,.175),(.34*cos(a),s*.52*sin(a),0),2+i%2)
    crust((s*.962,-.727,2.378),(.41,.37,.067),56)
    rock((s*1.145,-.928,1.589),(.258,.185,.366),(.44,-s*.6,0),3,taper=-.16,seam=True)
    rock((s*1.299,-.498,1.5),(.24,.23,.382),(-.22,-s*.4,0),2,taper=.34)
    part('fore_'+side+'_shin')
    rock((s*1.347,-.88,1.006),(.348,.4,.602),(-.74,-s*.08,0),1,count=120)
    for j in range(3):
        for i in range(6):
            a=i*tau/6+.19*j
            rock((s*(1.34+(.264-.012*j)*sin(a)),-.711-.232*j-.197*cos(a),1.203-.23*j+.14*cos(a)),(.172,.183,.279),(-.715,s*(.42*sin(a)+.21),.05),2+(i+j)%2,taper=.43,seam=i%3==0)
    prism((s*1.415,-1.03,1.22),.118,.386,(.42,s*.38,.41))
    prism((s*1.578,-1.115,.718),.115,.419,(.22,s*.51,.32))
    crust((s*1.44,-1.067,1.344),(.26,.205,.03),24)
    crust((s*1.568,-1.206,.864),(.163,.19,.04),18)
    rock((s*1.268,-1.337,.558),(.415,.31,.248),(-.52,0,0),3,seam=True)
    part('fore_'+side+'_paw')
    rock((s*1.23,-1.455,.341),(.416,.38,.306),(.341,0,0),1,count=113)
    for i in range(4):
        x=s*(.927+i*.21)
        y=-1.639-.074*sin(i*1.05)
        rock((x,y+.093,.372),(.137,.224,.19),(.73,0,.05),3,seam=i==0)
        rock((x,y-.04,.227),(.12,.133,.212),(-.124,s*.08,0),3+i%2,taper=.106,count=63)
        rock((x,y-.027,.106),(.108,.131,.106),(-.31,-s*.063,0),3,count=44)
    rock((s*.824,-1.458,.236),(.137,.192,.192),(-.346,s*.44,0),3)

part('neck')
rock((0,-1.053,1.937),(.542,.474,.543),tone=1)
for i in range(3):
    rock((0,-1.24+.233*i,2.33+.061*i),(.235,.266,.253),(-.39,0,0),3,-.54,seam=i==0)
part('head')
rock((0,-1.414,1.864),(.42,.372,.485),tone=1,count=152,rough=.055)
rock((0,-1.673,2.132),(.19,.132,.268),(-.32,0,0),4,.23,rough=.065,seam=True)
rock((0,-1.754,2.139),(.098,.063,.17),(-.32,0,0),4,-.54,rough=.05)
for s in [-1,1]:
    for j in range(4):
        rock((s*(.343+.029*j),-1.511+.119*j,1.894+.081*j),(.127,.16,.297),(-.41,s*.623,-.076),2+j%2,-.54,count=43)
    for i in range(3):
        rock((s*(.377-.026*i),-1.518,1.864-.146*i),(.101,.162,.2),(-.46,-s*.44,0),2+i%2,.63)
    rock((s*.214,-1.651,2.078),(.134,.115,.247),(-.32,s*.45,0),3,.14,seam=True)
    rock((s*.39,-1.463,1.947),(.103,.111,.126),(.42,s*.476,0),3)
    rock((s*.415,-1.558,1.957),(.042,.036,.078),(.23,s*.46,0),palette=[black])
    rock((s*.177,-1.746,1.901),(.159,.102,.107),(0,-s*.26,0),palette=[black],rough=.035)
    ball(ember,(s*.162,-1.839,1.893),(.061,.032,.029),(0,-s*.36,0))
    ball(hot,(s*.156,-1.863,1.892),(.033,.016,.026))
    ball(black,(s*.156,-1.882,1.89),(.005,.003,.021))
    rock((s*.168,-1.818,1.996),(.175,.105,.076),(.1,-s*.47,s*.29),4,rough=.063,seam=True)
    rock((s*.224,-1.736,1.809),(.144,.102,.074),(.04,-s*.35,s*.28),3,rough=.08)
    rock((s*.232,-1.634,1.658),(.128,.128,.177),(.137,s*.42,0),2,.15)
    rock((s*.084,-1.826,1.655),(.131,.122,.103),(.11,s*.15,0),4,rough=.049)
rock((0,-1.842,1.763),(.135,.102,.081),tone=3,rough=.052,taper=.13)
for s in [-1,1]:
    ball(black,(s*.059,-1.939,1.752),(.042,.012,.02),(0,-s*.52,0))
    tube(granite[4],[(s*.007,-1.94,1.733),(s*.047,-1.959,1.782),(s*.09,-1.929,1.79),(s*.128,-1.887,1.758)],[.01,.016,.019,.008],7,2,smooth=False)
part('jaw')
rock((0,-1.658,1.51),(.274,.215,.17),tone=2,taper=.23)
rock((0,-1.812,1.57),(.216,.119,.047),palette=[black],rough=.031)
rock((0,-1.837,1.518),(.212,.104,.052),tone=3,rough=.044)
for i in range(-2,3):
    rock((i*.074,-1.745,1.397+.034*abs(i)),(.062,.103,.15-.026*abs(i)),(.21,.23*i,0),2+i%2,.61,count=32)
for s in [-1,1]:
    tube(tooth,[(s*.18,-1.842,1.519),(s*.201,-1.901,1.572),(s*.213,-1.931,1.631),(s*.205,-1.95,1.692)],[.028,.044,.026,.001],10,3)
    for i in range(2):
        tube(tooth,[(s*(.117+i*.032),-1.913,1.59),(s*(.117+i*.032),-1.915,1.563)],[.016,.005],8)
# Small shale skirts break the continuous silhouettes at the major joints.
for s,side in [(-1,'R'),(1,'L')]:
    part('chest')
    for j in range(3):
        rock((s*(.299-.055*j),-.944+.052*j,1.369-.116*j),(.29,.146,.114),(.28,-s*.44,s*.43),1+j%2,.24,count=43)
        rock((s*.776,.026+.37*j,1.54+.062*j),(.112,.38,.133),(.53,.19*s,0),3,.25,count=44,seam=j==0)
    part('fore_'+side+'_upper')
    for i in range(6):
        a=i*.68
        rock((s*(.884+.478*sin(a)),-.62-.535*cos(a),1.974+.036*cos(a)),(.162,.185,.217),(-.54*cos(a),s*.61*sin(a),-.2*s),3+(i%2),.59,count=43,seam=i==1)
    for i in range(3):
        rock((s*(.72+.189*i),-1.024-.072*sin(i),2.245-.042*i),(.161,.191,.11),(.22,.38*s,0),3,-.48,count=39)
        crust((s*(.72+.189*i),-1.027-.072*sin(i),2.344-.042*i),(.191,.17,.047),23)
    crust((s*1.16,-.741,2.389),(.241,.38,.065),43)
    part('fore_'+side+'_shin')
    for j in range(3):
        for i in range(2):
            rock((s*(1.223+.186*i+.053*j),-1.446+.169*j+.05*i,.679+.212*j+.044*i),(.123,.101,.207),(-.55,s*.46,-s*.37),3+i,.49,count=51,seam=j==0)
    part('hind_'+side+'_upper')
    for j in range(3):
        rock((s*.668,1.569-j*.047,1.164+.145*j),(.223,.148,.172),(.21,-s*.43,0),3,.42,count=54,seam=j==1)
    part('hind_'+side+'_paw')
    for j in [-1,0,1]:
        rock((s*.716+j*.129,1.543,.169),(.097,.173,.172),(-.27,0,0),3,.19,count=42)
    part('head')
    for j in range(3):
        rock((s*(.342-.018*j),-1.696+.016*j,1.81-.119*j),(.071,.077,.139),(-.36,-s*.45,.09),3,.69,count=38)
    rock((s*.229,-1.793,1.848),(.125,.051,.041),(.08,-s*.37,s*.27),3,.05,rough=.049)
    rock((s*.112,-1.899,1.976),(.098,.046,.039),(.093,-s*.54,.17*s),4,.16,rough=.05)
# Set the lowest knuckle of each weight-bearing foot on the studio floor.
for key,(vertices,*_) in pieces.items():
    if key.endswith('_paw'):
        base=min(p[2] for p in vertices)
        vertices[:]=[(x,y,max(0,z-base-.013)) for x,y,z in vertices]
finish('Quartz',12.23,3.44,2160)
