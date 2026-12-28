"""Mio. Run with Python 3.11 and bpy 4.4.0."""
from studio import *

skin=mat('Porcelain','ce906e',.48)
ear=mat('Blush','b76c5b')
rose=mat('Rosewood','a64743',.42)
line=mat('Liner','352128')
white=mat('Pearl','fff5e3',.24)
iris=mat('Sea iris','436f83',.24)
hair=mat('Moon silver','b9a499',.35,.17,grain=(130,.0006,.25))
shine=mat('Pearl silver','ddc9bb',.33,.16)
shadow=mat('Ash silver','94817b',.45,.09)
blue=mat('Navy wool','181932',.8,grain=(315,.002,.83))
grey=mat('Heather wool','515266',.8,grain=(315,.002,.84))
trim=mat('Rib','25273f',.74)
denim=mat('Charcoal twill','37313b',.77,grain=(195,.001,.55))
cuff=mat('Washed twill','504754',.72,grain=(190,.001,.58))
boot=mat('Chestnut','472f29',.45,grain=(82,.002,.62))
leather=mat('Oiled leather','322023',.46,grain=(96,.0016,.56))
seam=mat('Edge stain','966140')
sole=mat('Stacked leather','211921')
brass=mat('Aged brass','d09952',.32,.81)
gold=mat('Gold thread','f8cd7d',.25,.72)
glass=mat('Amber glass','ffa52e',.31,.1,3)
light=mat('Wick','fff1aa',.2,0,6)
def garment(m,data,n=40,power=1):
    loft(m,[(z,x,y,0,cy) for z,x,y,cy in data],n,power)
def latch(x,y,z,w,h,ang=0):
    def pt(i,j): return (x+cos(ang)*i,y+sin(ang)*i,z+j)
    path=[pt(i*w,j*h) for i,j in [(-.8,-1),(.8,-1),(1,-.8),(1,.8),(.8,1),(-.8,1),(-1,.8),(-1,-.8),(-.8,-1)]]
    tube(brass,path,.0035,9)
    tube(gold,[pt(-w,0),pt(.14*w,0)],.0024)
part('Neck')
garment(skin,[(1.395,.094,.069,0),(1.456,.048,.051,.006),(1.526,.041,.042,.009),(1.593,.054,.05,.01)])
from portrait import sculpt_face
sculpt_face(skin,ear,brass)
part('Chest | mariner knit')
# Knit relief follows the body and sleeve cross sections, stripes share vertices.
def jumper(data,stripes,cols,rows,side=0):
    surface=[]
    uv=knit_coords[('UpperArm.L' if side>0 else 'UpperArm.R') if side else 'Chest | mariner knit']=[]
    colors=[]
    section=interp([V(row[:4]) for row in data],rows)
    centers=interp([row[4] for row in data],rows)
    for j,((z,x,y,cy),cx) in enumerate(zip(section,centers)):
        ring=[]
        for a in angles(cols*4):
            uv.append((a*cols/pi,z*tau/.0055,0))
            q=sin(a)
            c=cos(a)
            stripe=sin(a*cols+.67*sin(z*680))*.00095+.00038*cos(a*cols*2+z*1040)
            if side:
                fold=exp(-((z-1.228)/.07)**2)
                dr=stripe+.0042*fold*sin(z*156+2*c+q)+.0011*cos(a*9+z*16)
                dz=q*side*.021*min(1,(1.45-z)*12)+.003*fold*sin(2*a+z*93)
            else:
                fold=exp(-((z-1.175)/.068)**2)
                dr=stripe+.0033*fold*sin(z*154+2.7*c+q)+.0022*fold*cos(7*a+z*36)
                dr+=.0013*sin(13*a+z*7)*(.3+fold)
                dr+=.012*exp(-((abs(q)-.45)/.34)**2-((z-1.33)/.052)**2)*max(0,c)
                dz=.004*fold*sin(4*a+z*76)+.009*q*q-.008*max(0,c)*exp(-((z-1.31)/.08)**2)
            ring.append((side*cx+(x+dr)*q,cy-(y+dr)*c,z+dz))
        surface.append(ring)
        if j: colors.extend([[blue,grey,trim][stripes[(j-1)//rows]]]*len(ring))
    rings(surface,colors+[blue,blue])
jumper([(z,x,y,c,0) for z,x,y,c in [
    (1.091,.122,.091,.002),(1.104,.13,.095,.002),(1.121,.134,.097,.003),
    (1.139,.128,.094,.003),(1.155,.123,.091,.003),(1.177,.12,.087,.003),
    (1.201,.119,.086,.003),(1.222,.121,.088,.003),(1.255,.127,.092,.001),
    (1.273,.134,.099,-.002),(1.295,.145,.108,-.008),(1.324,.15,.113,-.01),
    (1.345,.149,.11,-.009),(1.366,.151,.103,-.006),(1.392,.163,.096,-.003),
    (1.414,.172,.089,0),(1.43,.148,.083,.002),(1.453,.066,.064,0)]],
    [0,0,0,1,0,0,1,1,0,0,0,1,1,0,0,1,0],94,8)
garment(blue,[(1.435,.078,.073,.002),(1.447,.071,.066,0),(1.462,.063,.06,0),(1.464,.047,.046,0)])
for a in angles(48):
    tube(trim,[(.077*sin(a),-.073*cos(a),1.438),(.062*sin(a),-.059*cos(a),1.462)],.0024,6)
part('Hips | shorts')
garment(denim,[(.89,.138,.093,.003),(.92,.165,.112,.006),(.96,.174,.123,.009),(1.01,.167,.119,.007),(1.063,.139,.103,.003),(1.116,.122,.089,0)],48,.88)
for s,key in [(-1,'R'),(1,'L')]:
    part('UpperArm.'+key)
    jumper([(1.17,.049,.048,.009,.249),(1.195,.054,.054,.011,.24),
        (1.216,.063,.064,.011,.233),(1.24,.061,.064,.01,.222),
        (1.266,.062,.064,.008,.214),(1.307,.06,.064,.004,.198),
        (1.348,.062,.065,-.001,.182),(1.381,.059,.059,0,.169),
        (1.406,.05,.05,.001,.158),(1.425,.036,.034,.002,.147),
        (1.434,.022,.021,.002,.139)],
        [0,0,0,0,1,0,1,0,0,0],44,7,s)
    def armpos(t): return (s*(.249+.38*t),.009-.15*t,1.17-t)
    tube(blue,[armpos(t) for t in [-.043,-.035,-.02,-.01,.003,.022,.035,.041,.045]],[.061,.074,.073,.064,.069,.071,.067,.061,.047],40)
    for a in angles(42):
        tube(trim,[V(armpos(t))+V((s*r*sin(a),-r*cos(a),.38*r*sin(a))) for t,r in [(-.008,.061),(.004,.067),(.019,.07),(.034,.065),(.042,.056)]],.0032,7,2)
    part('Forearm.'+key)
    # A single surface runs across the wrist and metacarpals.
    palm=interp([V(row) for row in [
        (.247,.01,1.18,.043),(.275,.002,1.115,.044),(.3,-.011,1.07,.04),
        (.344,-.039,1.002,.027),(.372,-.052,.952,.018),(.38,-.057,.932,.018),
        (.392,-.061,.898,.016),(.395,-.062,.888,.011)]],5)
    widths=interp([.041,.041,.038,.026,.021,.027,.032,.029],5)
    rows=[]
    for i,((x,y,z,rx),ry) in enumerate(zip(palm,widths)):
        d=palm[min(i+1,len(palm)-1)]-palm[max(0,i-1)]
        angle=atan2(d.x,-d.z)
        rows.append([(s*x+rx*cos(angle)*sin(a),y-ry*cos(a),z+s*rx*sin(angle)*sin(a)) for a in angles(32)])
    rings(list(reversed(rows)),skin)
    part('Hand.'+key)
    for k in range(4):
        y=-.086+k*.016
        z=.891-[.066,.072,.067,.05][k]
        tube(skin,[(s*.393,y,.901),(s*.401,y,.875),(s*.4,y,z+.016),(s*.392,y-.003,z)],[.009,.008,.0069,.004],10,3)
    tube(skin,[(s*.378,-.071,.932),(s*.365,-.089,.9),(s*.36,-.093,.878),(s*.359,-.09,.868)],[.013,.011,.009,.006],12,3)
    part('Thigh.'+key)
    def leg(m,sections,power=1):
        data=sections
        if m==boot and len(sections)>9:
            rows=[]
            for (z,rx,ry,cx),cy in zip(interp([V(row[:4]) for row in sections],5),interp([row[4] for row in sections],5)):
                strip=[]
                for a in angles(64):
                    fold=exp(-((z-.23)/.084)**2)
                    dr=fold*(.004*sin(z*136+2*sin(2*a))+.002*sin(z*212+3*cos(a)))
                    strip.append((s*cx+(rx+dr)*sin(a),cy-(ry+dr)*cos(a),z+.0035*fold*cos(4*a+z*98)))
                rows.append(strip)
            rings(rows,m)
            seamline=[V(row[16 if s>0 else 48])+V((s*.0006,0,0)) for row in rows if .165<row[0][2]<.329]
            tube(leather,seamline,.0024,7)
        else:
            loft(m,[(z,rx,ry,cx*s,cy) for z,rx,ry,cx,cy in data],36,power)
    leg(skin,[(.38,.056,.06,.145,.013),(.45,.053,.054,.131,-.009),(.482,.052,.054,.125,-.014),(.506,.054,.06,.121,-.018),(.525,.055,.062,.117,-.019),(.542,.056,.063,.116,-.014),(.566,.06,.067,.114,-.01),(.603,.066,.075,.111,-.003),(.66,.072,.088,.109,.002),(.72,.08,.096,.105,.004),(.796,.087,.1,.095,.006),(.881,.087,.104,.09,.009)])
    leg(denim,[(.747,.089,.104,.099,.009),(.786,.093,.108,.096,.008),(.848,.096,.111,.092,.008),(.914,.093,.113,.087,.007),(.974,.086,.113,.085,.008)],.86)
    leg(cuff,[(.74,.091,.107,.099,.009),(.745,.095,.111,.099,.009),(.772,.096,.112,.098,.009),(.777,.093,.108,.098,.009)],.89)
    tube(cuff,[(s*.085,-.107,1.04),(s*.108,-.097,.982),(s*.166,-.05,.958)],.003,8,4)
    tube(seam,[(s*.191,.012,.775),(s*.188,.009,.851),(s*.178,.004,.94),(s*.153,.002,1.047)],.0018,7,3)
    tube(cuff,[(s*.037,.124,.98),(s*.04,.12,.908),(s*.088,.123,.881),(s*.136,.11,.909),(s*.134,.116,.98)],.004,8)
    part('Shin.'+key+' | boots')
    leg(boot,[(.087,.035,.038,.175,.002),(.118,.042,.049,.173,.003),(.153,.047,.053,.17,.004),(.174,.044,.05,.169,.003),(.186,.05,.053,.169,.003),(.207,.045,.05,.168,.005),(.226,.051,.056,.166,.007),(.239,.048,.055,.166,.006),(.287,.059,.067,.161,.014),(.35,.069,.075,.155,.018),(.412,.069,.075,.148,.014),(.429,.062,.069,.147,.014)])
    leg(leather,[(.321,.07,.078,.157,.015),(.328,.076,.083,.157,.016),(.401,.074,.081,.15,.015),(.422,.076,.082,.148,.014),(.432,.072,.08,.147,.014),(.432,.059,.066,.147,.014)])
    for z,x,y,rx,ry in [(.344,.155,.016,.076,.083),(.153,.17,.004,.05,.057)]:
        leg(boot,[(z+dz,rx+e,ry+e,x,y) for dz,e in [(-.017,0),(-.014,.003),(.014,.003),(.017,0)]])
        for edge in [-.013,.013]:
            rim(seam,(s*x,y,z+edge),rx+.003,ry+.003,.001)
            for a in angles(40):
                tube(seam,[(s*x+(rx+.0034)*sin(b),y-(ry+.0034)*cos(b),z+edge*.69) for b in (a,a+.088)],.00052,5)
        latch(s*(x+rx*.86),y-ry*.63,z,.022,.019,s*1.03)
        for i in [-1,0,1]:
            ball(sole,(s*(x+(rx+.003)*sin(i*.28)),y-(ry+.003)*cos(i*.28),z),(.002,)*3,n=8)
    part('Foot.'+key)
    # Toe box, arch, quarters and stepped welt, lofted along the last.
    profile=[(-.185,.004,.056,.014),(-.182,.035,.068,.013),(-.169,.048,.077,.012),
        (-.145,.056,.084,.007),(-.119,.057,.086,.005),(-.09,.055,.094,.005),
        (-.066,.052,.109,.008),(-.043,.05,.139,.016),(-.02,.049,.156,.024),
        (.007,.048,.157,.025),(.035,.049,.142,.025),(.056,.045,.144,.025),
        (.069,.034,.121,.026),(.073,.004,.094,.027)]
    for upper in [True,False]:
        surf=[]
        for i,(y,w,high,low) in enumerate(interp([V(v) for v in profile],3)):
            top=high if upper else low+.022
            bottom=low+.006 if upper else low
            row=[]
            for a in angles(40):
                k=1 if upper else 1.105
                x=s*.175+w*k*copysign(abs(sin(a))**.81,sin(a))
                z=(top+bottom)*.5+(top-bottom)*.5*copysign(abs(cos(a))**(.8 if upper else .26),cos(a))
                row.append((x,y*(.997 if upper else 1.002),z))
            surf.append(row)
        colors=[(leather if i<=11 or i>=30 else boot) if upper else sole for i in range(len(surf)-1) for _ in range(40)]
        rings(surf,colors+[leather,leather])
        if upper:
            tube(boot,surf[12],.00165,7)
            for k in [10,30]:
                tube(leather,[row[k] for row in surf[19:32]],.0033,7)
        else:
            tube(boot,[row[8] for row in surf]+[row[32] for row in reversed(surf)]+[surf[0][8]],.0016,7)
    box(sole,(s*.175,.029,.015),(.05,.042,.015),.009)
    for k in range(6):
        box(sole,(s*.175,-.077-k*.016,.0075),(.05,.0068,.0075),.002)
part('Hips | fly')
tube(cuff,[(0,-.114,1.039),(.002,-.117,.99),(.003,-.114,.931),(0,-.11,.899)],.003,8,4)
tube(seam,[(.024,-.115,1.035),(.021,-.116,.956),(.016,-.116,.939),(.002,-.115,.934)],.0013,6,3)
part('Hips | harness')
garment(leather,[(1.037,.148,.111,.004),(1.043,.15,.112,.003),(1.094,.139,.104,.001),(1.102,.134,.1,.001)],48,.91)
for z,x,y in [(1.045,.151,.113),(1.094,.14,.105)]:
    rim(seam,(0,.002,z),x,y,.002)
latch(0,-.114,1.071,.038,.029)
for s in [-1,1]:
    tube(boot,[(s*.093,-.073,1.103),(s*.096,-.09,1.07),(s*.1,-.092,1.024)],.014,10,3,.43)
    ball(brass,(s*.096,-.097,1.055),(.004,)*3)
tube(boot,[(-.095,-.087,1.066),(-.137,-.098,1.013),(-.15,-.112,1)],.014)
for dz,r,m in [(0,.019,boot),(-.016,.0016,seam),(.016,.0016,seam)]:
    # Rolled diagonal band.
    rows=[]
    for a in angles(68)+[tau]:
        z=.925+.108*sin(a)
        x=.192-.035*max(0,sin(a))**2
        y=.134+.005*max(0,-sin(a))-.006*max(0,sin(a))
        rows.append([V(((x+k)*copysign(abs(sin(a))**.81,sin(a)),.004-(y+k)*copysign(abs(cos(a))**.76,cos(a)),z+dz+i*r)) for i,k in [(1,-r*.32),(1,r*.32),(-1,r*.32),(-1,-r*.32)]])
    rings(rows,m,False,False)
for i in [-.48,-.22,.04,.3,.56]:
    ball(brass,(.206*sin(i),-.141*cos(i),.925+.108*sin(i)),(.004,)*3)
part('Belt | satchel')
box(boot,(-.151,-.099,.963),(.052,.034,.064),.011,(0,.12,-.38))
box(leather,(-.16,-.122,.99),(.054,.019,.027),.009,(0,.12,-.38))
box(boot,(-.17,-.14,.97),(.01,.005,.033),.004,(0,.12,-.38))
ball(brass,(-.171,-.147,.969),(.007,)*3)
part('Belt | light')
x,y=.182,-.104
tube(boot,[(.105,-.084,1.066),(.144,-.1,1.028),(x,y,.987)],.01)
tube(brass,[(x+.023*sin(a),y,.972-.028*cos(a)) for a in angles(28)+[tau]],.003)
for z in [.81,.922]:
    loft(brass,[(z+d,w,w,x,y) for d,w in [(-.011,.047),(-.008,.052),(.008,.052),(.012,.046)]],16)
    rim(gold,(x,y,z+.005),.052,.052,.002)
loft(brass,[(z,w,w,x,y) for z,w in [(.93,.045),(.946,.031),(.951,.012),(.958,.01)]],16)
tube(glass,[(x,y,.819),(x,y,.915)],.042,8,smooth=False)
for a in angles(6):
    for da in [-1,0,1]:
        tube(brass,[(x+.046*sin(a+da*t*pi/3),y-.046*cos(a+da*t*pi/3),.817+.099*t) for t in [0,.5,1]],.0033 if not da else .0012,7)
ball(light,(x,y-.041,.866),(.008,.004,.018))

part('Head | crown')
rows=[]
for j in range(22):
    row=[]
    for a in angles(60):
        b=(j/21)*(1.49-.55*cos(a)-.19*cos(2*a)+.08*exp(-(min(a,tau-a)/.19)**2))+.008
        row.append((.077*sin(a)*sin(b),.012-.102*cos(a)*sin(b),1.616+.118*cos(b)))
    rows.append(row)
rings(list(reversed(rows)),hair)
def lock(path,r,m=hair,f=.75):
    tube(m,path,r,12,4,f)
    for j in range(7):
        dx=-.85+.28*j
        t=shine if j%3==1 else shadow
        tube(t,[(x+dx*w,y+(-1 if y<0 else 1)*w*f*sqrt(1-dx*dx),z+.0003) for (x,y,z),w in zip(path,r)],[w*.051 for w in r],5,4)
for i in range(-9,10):
    k=i/9
    path=[]
    for j in range(13):
        t=j/12
        z=1.673-t*(.52-.145*abs(k)+.029*cos(i*4))
        x=k*(.027+.079*sin(t*2.15))+.009*sin(t*19+i*1.52)+t*.008*sin(28*t+i)
        y=.059+.061*sin(pi*t)+.01*cos(i*4+t*19)+.05*t-.025*k*k
        path.append((x,y,z))
    lock(path,[.02,.024,.027,.026,.025,.024,.023,.022,.021,.019,.016,.009,.0003],[hair,shadow,hair,hair][i%4])
for s in [-1,1]:
    for j in range(8):
        t=j/7
        lock([(s*.003,-.059+.126*t,1.694+.032*sin(pi*t)+.008*t),(s*.034,-.068+.136*t,1.703-.009*t+.024*sin(t*pi)),(s*.067,-.043+.132*t,1.664+.018*t),(s*.079,.018+.08*t,1.634),(s*.071,.089,1.591),(s*.018,.116,1.56)],[.01,.014,.017,.016,.016,.003],hair if j%3 else shine)
    for i in range(9):
        u=(i+.3)/9
        lock([(s*.005,.025+.016*u,1.732-.012*u),(s*.047*u,.075,1.705+.011*(1-u)),(s*.077*u,.109-.04*u*u,1.661),(s*.071*u,.124-.025*u,1.614),(s*.013*u,.147,1.568)],[.005,.011,.014,.013,.004],shine if i%4==0 else hair)
    for j in range(8):
        t=j/7
        lock([(s*.058,-.04,1.657),(s*.071,-.034+.031*t,1.624+.022*t),(s*.064,.04,1.586+.04*t),(s*.054,.063,1.535+.036*t),(s*.072,.082,1.445)],[.01,.009,.015,.021,.005],shadow if j%3==0 else hair)
    for strand in range(3):
        path=[]
        for i in range(55):
            t=i/54
            u=t*8*pi+strand*tau/3
            a=-.48+1.98*t
            w=.082+.007*cos(u)+.062*t*t
            path.append((s*w*cos(a),.014+w*sin(a),1.66-.084*t+.012*sin(u)))
        tube(hair if strand else shine,path,.0089,9)
    for j in range(3 if s==-1 else 1):
        a=j*.009
        lock([(s*.007,-.065,1.692),(s*.038,-.079,1.689),(s*.062,-.072+a,1.642),(s*.083,-.05+a,1.594),(s*(.077+a),-.052+a,1.55),(s*.087,-.066+a,1.493),(s*(.113+a),-.088,1.45),(s*(.094+a),-.11,1.412),(s*(.102+a*.83),-.112,1.36+a*2),(s*(.085+a*.51),-.121,1.284+a*3)][:10 if s==-1 else 8],[.005,.011,.011,.009,.009,.012,.013,.012 if s==-1 else .0003,.009,.0002][:10 if s==-1 else 8],hair,.62)
    tube(blue,[(0,.162,1.575),(s*.038,.187,1.526),(s*.034,.19,1.506),(0,.165,1.57),(s*.012,.175,1.46),(s*.022,.18,1.401),(s*.01,.164,1.33+s*.03)],.0085,9,5,.34)
ball(blue,(0,.166,1.575),(.016,.012,.013))
finish('Mio',2.93,1.75,1800)
