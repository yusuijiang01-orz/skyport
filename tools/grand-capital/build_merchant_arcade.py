"""An authored, continuous royal shopping street for Skyport.
Detailed physical building modules and genuine previously approved market/fountain
collections. A separate art sample, not a new runtime or fake playable scene.
blender -b -t 6 --python-exit-code 1 --python tools/grand-capital/build_merchant_arcade.py -- <blend> <preview-dir> [draft]
"""
import bpy,sys,pathlib,json,hashlib,math,random
from mathutils import Vector,Matrix
from mathutils.bvhtree import BVHTree
from math import pi,sin,cos,sqrt
from collections import defaultdict
sys.path.insert(0,str(pathlib.Path(__file__).parent))
args=sys.argv[sys.argv.index("--")+1:];out,preview=map(lambda x:pathlib.Path(x).resolve(),args[:2]);draft="draft" in args[2:]
out.parent.mkdir(parents=True,exist_ok=True);preview.mkdir(parents=True,exist_ok=True)
root=pathlib.Path(__file__).resolve().parents[2]
bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene;sc.name="Skyport | Royal merchants arcade — true model"
from architecture_mesh import *
rng=random.Random(88752)
def group(n,parent=None):
 c=bpy.data.collections.new(n);(parent or sc.collection).children.link(c)
 if parent:c.asset_mark();c.asset_data.description="Original editable Skyport royal architectural module; meters, street faces -Y."
 return c
game=group("GAME · Royal merchants arcade architecture");studio=group("PREVIEW ONLY");detail=group("GAME · Actual original merchandise and window modules")
limestone=[material("Warm cut limestone "+str(i),v,.72,noise=.20) for i,v in enumerate(["dfd9c7","dad2bb","d7cfba","c4c0ae","ece6d8","d8d9d1"])]
plaster=material("Ivory mineral plaster","d8cec1",.78,noise=.20);mortar=material("Weathered mortar grooves","91928e",.85,noise=.22)
oak=material("Aged honey oak","925f3e",.66,noise=.24);darkwood=material("Dark carved timber","483727",.67,noise=.20);woodend=material("Polished carved oak","b88758",.50,noise=.16)
copper=material("Patinated bronze detail","9e7951",.40,.52,noise=.13);iron=material("Blackened wrought iron","4c5556",.44,.54,noise=.14)
slate2=[material("Weathered individually laid blue slate "+str(i),v,.49,noise=.26) for i,v in enumerate(["375672","416987","4b7590","314b65","456581","577d98"])]
windows=material("Lead-glass cobalt inset","204563",.29,.17,noise=.08);amber=material("Warm interior lamp glass","e7b773",.34,.02,emission=.38)
cloths=[material("Woven dyed market fabric "+str(i),v,.87,noise=.11) for i,v in enumerate(["7a3634","d0b989","2e6d70","355e82","806750"])]
plant=[material("Planter botanical crown "+str(i),v,.82,noise=.23) for i,v in enumerate(["537749","789453","8da55b","476545"])]
bloom=[material("Flower pot petal "+str(i),v,.59) for i,v in enumerate(["d69666","bc5063","dfd4ae","7769ae"])]
pave=[material("Hand laid street paving "+str(i),v,.76,noise=.24) for i,v in enumerate(["c6baa3","d7cbb8","b8b7aa","c9c4b5","b1b7b5","dcd0b8"])]
def finish(m,n,c,bevel=0):return m.finish(n,c,bevel)
def quad(m,x0,x1,y0,y1,z,mat):m.add([(x0,y0,z),(x1,y0,z),(x1,y1,z),(x0,y1,z)],[(0,1,2,3)],mat)
def window(m,x,y,z,w,h,stained=False):
 # A deep dark recess beneath a bronze/stone layered pointed surrounding
 # tracery; actual leaded panels are geometry, not a decal.
 bot=z;top=z+h;spring=top-w*.48;hw=w/2
 shape=[(x-hw,bot),(x+hw,bot),(x+hw,spring)]
 for i in range(1,13):
  a=pi*i/12;shape.append((x+hw*cos(a),spring+hw*.96*sin(a)))
 m.extrude(shape,y-.09,y+.09,windows if stained else deep)
 # carved sill/foundation, stone arch voussoirs and vertical jambs
 m.box(x,y-.18,bot-.085,w+.44,.37,.16,limestone[1])
 m.box(x,y-.25,bot-.18,w+.25,.27,.12,marble)
 for s in (-1,1):
  XX=x+s*(hw+.09);m.box(XX,y-.17,(bot+spring)/2,.14,.25,spring-bot+.06,limestone[0])
  m.box(XX,y-.25,bot+.14,.25,.31,.19,marble)
  m.box(XX,y-.25,spring-.07,.22,.29,.13,limestone[1])
 for i in range(14):
  a=pi*i/14;b=pi*(i+1)/14
  pts=[(x+r*cos(t),spring+r*.96*sin(t)) for r,t in ((hw+.015,a),(hw+.18,a),(hw+.18,b),(hw+.015,b))]
  m.extrude(pts,y-.25,y-.10,limestone[i%6])
 m.box(x,y-.18,(bot+top)/2,.071,.13,h-.12,gold if stained else oak)
 for dz in (.38,.68):
  m.box(x,y-.19,bot+(spring-bot)*dz,w-.07,.12,.055,copper if stained else darkwood)
 if stained:
  for s in (-1,1):
   m.rod((x+s*hw*.62,y-.18,bot+.2),(x,y-.18,top-.09),.035,gold,6)
  m.torus(x,y-.21,spring+.03,hw*.41,.034,bright,24,6)
 else:
  # Actual folded shutters, painted mineral blue with worn wood slats.
  for s in (-1,1):
   xx=x+s*(hw+.32);m.box(xx,y-.15,(bot+spring)/2,.39,.15,spring-bot,slate[1])
   for i in range(6):m.box(xx,y-.245,bot+(i+.7)*(spring-bot)/6,.36,.04,.052,woodend)
def pilaster(m,x,y,b,t,w=.42):
 m.box(x,y,(b+t)/2,w,.34,t-b,limestone[0])
 m.box(x,y-.03,b+.16,w+.22,.49,.30,marble)
 m.box(x,y-.05,t-.14,w+.20,.52,.26,limestone[1])
 for h in (b+.37,t-.34):m.box(x,y-.09,h,w+.13,.40,.08,gold)
def arch(m,x,y,b,w,spring,depth=.65):
 hw=w/2;top=spring+hw
 for k in range(19):
  a=k*pi/19;c=(k+1)*pi/19
  pts=[(x+r*cos(t),spring+r*sin(t)) for r,t in ((hw,a),(hw+.32,a),(hw+.32,c),(hw,c))]
  m.extrude(pts,y-depth/2,y+depth/2,limestone[k%6])
  pts2=[(x+r*cos(t),spring+r*sin(t)) for r,t in ((hw+.33,a),(hw+.42,a),(hw+.42,c),(hw+.33,c))]
  m.extrude(pts2,y-depth/2-.04,y-depth/2+.035,marble if k!=9 else gold)
 for s in (-1,1):
  xx=x+s*(hw+.18);m.box(xx,y,(b+spring)/2,.36,depth,spring-b,limestone[0]);m.box(xx,y,b+.1,.58,depth+.22,.23,marble)
  m.box(xx,y,spring-.12,.51,depth+.2,.23,marble)
 return top+.42
def roof(m,x,y,w,d,eave,rise,seed,tilem):
 """Actual individually overlapping slate tiles, staggered on each slope."""
 rr=random.Random(seed);r0=w/2+.42;front=y-d/2-.44;back=y+d/2+.44
 shape=[(x-r0,eave),(x+r0,eave),(x+r0,eave+.17),(x,eave+rise),(x-r0,eave+.17)]
 m.extrude(shape,front,back,slate2[0])
 for s in (-1,1):
  nx=max(6,math.ceil(r0/.41));ny=max(10,math.ceil((back-front)/.42))
  for i in range(nx):
   t0=i/nx;t1=min(1,(i+1.12)/nx)
   # small slate overlaps and uneven surface bevel glints. Keep rest below.
   z0=eave+.20+(rise-.12)*t0;z1=eave+.20+(rise-.12)*t1
   xx0=x+s*r0*(1-t0);xx1=x+s*r0*(1-t1)
   for j in range(ny):
    y0=front+(j+.22*(i%2))*(back-front)/ny;y1=min(back,y0+(back-front)/ny-.017)
    if y1<=y0:continue
    off=.025+rr.random()*.027
    v=[(xx0,y0,z0+off),(xx0,y1,z0+off),(xx1,y1,z1+off),(xx1,y0,z1+off)]
    tilem.add(v+[(a,b,c-.048) for a,b,c in v],[(0,1,2,3) if s>0 else (3,2,1,0),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)],slate2[rr.randrange(len(slate2))])
  # Eaves and gilded rake with real carved supporting wood tails.
  m.rod((x+s*r0,front-.02,eave+.12),(x,front-.02,eave+rise+.05),.10,darkwood,8)
  m.rod((x+s*r0,front-.095,eave+.18),(x,front-.095,eave+rise+.10),.041,bright,8)
  m.rod((x+s*r0,back,eave+.16),(x,back,eave+rise+.08),.065,darkwood,8)
  m.box(x+s*r0,y,eave-.14,.21,back-front+.18,.21,woodend)
  for k in range(1,math.ceil((back-front)/.74)):
   yy=front+k*.74
   if yy<back:m.box(x+s*(r0-.08),yy,eave-.38,.40,.18,.35,darkwood)
 # Shaped roof ridge, little finials and gold end cap.
 m.rod((x,front-.15,eave+rise+.04),(x,back+.15,eave+rise+.04),.115,slate2[1],10)
 for yy in (front-.12,back+.12):
  m.lathe(x,yy,[(eave+rise-.05,.14),(eave+rise+.18,.19),(eave+rise+.50,.07),(eave+rise+.78,.015)],gold,10)
def gable_relief(m,x,y,w,z,rise,style):
 # Layered limestone or aged timber inset surrounded by gilded edges.
 hw=w/2+.34
 pts=[(x-hw+.35,z+.32),(x+hw-.35,z+.32),(x,z+rise-.22)]
 m.extrude(pts,y-.065,y+.06,plaster if style!=1 else slate2[1])
 for side in (-1,1):
  m.rod((x+side*(hw-.26),y-.17,z+.34),(x,y-.17,z+rise-.15),.073,woodend if style==0 else marble,8)
  m.rod((x+side*(hw-.13),y-.22,z+.28),(x,y-.22,z+rise-.06),.031,gold,6)
 for j in range(-4,5):
  xx=x+j*w/10;top=z+rise*(1-abs(xx-x)/hw)-.28
  if abs(j)<=1:continue
  if top>z+.72:
   m.box(xx,y-.115,(z+.4+top)/2,.115,.13,top-z-.40,oak if style==0 else limestone[1])
 m.box(x,y-.15,z+.39,w-.04,.17,.17,marble)
 for j in (-1,1):
  xx=x+j*w*.21;zz=z+rise*.42
  m.torus(xx,y-.15,zz,.31,.040,gold,24,6)
  for a in range(4):
   k=a*pi/2+.5;m.rod((xx,y-.16,zz),(xx+.19*cos(k),y-.16,zz+.19*sin(k)),.020,bright,6)
def frieze(m,x,y,z,w):
 m.box(x,y,z,w,.16,.31,limestone[3])
 for i in range(math.ceil(w/.61)):
  xx=x-w/2+(i+.5)*w/math.ceil(w/.61)
  m.box(xx,y-.115,z,.31,.17,.14,limestone[i%6])
  if i%3==0:m.torus(xx,y-.216,z,.083,.019,copper,14,5)
 m.box(x,y-.11,z+.19,w,.25,.07,gold)
def rosette(m,x,y,z,r):
 m.torus(x,y,z,r,.043,gold,30,6)
 for k in range(8):
  a=k*pi/4;xx=x+r*.55*cos(a);zz=z+r*.55*sin(a)
  m.rod((x,y, z),(xx,y,zz),.025,copper,6)
  m.torus(xx,y-.045,zz,r*.18,.025,bright,14,5)
 m.torus(x,y-.06,z,r*.20,.036,bright,24,6)
def wall_bands(m,x,w,y,z0,z1):
 # Surface tile joints are true near geometry, finer than coarse city blocks.
 nz=math.ceil((z1-z0)/.58);nx=math.ceil(w/1.18)
 for j in range(nz):
  for i in range(nx):
   xa=x-w/2+i*w/nx;xb=x-w/2+(i+1)*w/nx
   zz=z0+(j+.5)*(z1-z0)/nz
   m.box((xa+xb)/2,y-.025,zz,xb-xa-.028,.075,(z1-z0)/nz-.033,limestone[(i*5+j*3)%6])
def banner(m,x,y,z,w,h,col):
 # Hanging dyed cloth, loose folds and real embroidered gold contour.
 verts=[];faces=[];nx=9;ny=12
 for j in range(ny+1):
  t=j/ny
  for i in range(nx+1):
   u=i/nx;zz=z-h*t+(sin(pi*u)*.33 if j==ny else 0);yy=y+sin(u*3*pi)*.075*sin(t*pi*.8)+.045*sin(t*7+u*5)
   verts.append((x+(u-.5)*w,yy,zz))
 for j in range(ny):
  for i in range(nx):
   q=j*(nx+1)+i;faces.append((q,q+1,q+nx+2,q+nx+1))
 m.add(verts,faces,col)
 m.rod((x-w*.60,y,z+.04),(x+w*.60,y,z+.04),.036,copper,8)
 for d in (-1,1):
  m.rod((x+d*w*.43,y-.025,z-.10),(x+d*w*.43,y-.025,z-h+.24),.018,bright,6)
 m.torus(x,y-.09,z-h*.42,w*.20,.025,bright,24,6)
def balcony(m,x,y,z,w):
 m.box(x,y-.65,z,w+.30,1.45,.25,limestone[1])
 m.box(x,y-.72,z+.16,w+.15,1.23,.09,oak)
 for i in range(3):
  xx=x+(i-1)*w*.33;m.box(xx,y-.31,z-.21,.23,.67,.62,darkwood);m.box(xx,y-.55,z-.27,.36,.39,.17,marble)
 m.rod((x-w/2,y-1.26,z+.95),(x+w/2,y-1.26,z+.95),.052,iron,10)
 for j in range(math.ceil(w/.32)+1):
  xx=x-w/2+j*w/math.ceil(w/.32)
  m.rod((xx,y-1.26,z+.17),(xx,y-1.26,z+.91),.022,iron,8)
  if j%2==0:m.torus(xx,y-1.27,z+.53,.11,.016,copper,12,5)
 # Side cheeks and flowering balcony boxes.
 for s in (-1,1):
  XX=x+s*w/2;m.rod((XX,y-.06,z+.95),(XX,y-1.26,z+.95),.04,iron,8)
 for s in (-1,1):
  xx=x+s*w*.28;m.box(xx,y-1.12,z+.43,w*.33,.38,.36,oak)
  for i in range(4):
   xxx=xx+(i-1.5)*w*.082
   m.lathe(xxx,y-1.12,[(z+.61,.10),(z+.82,.19),(z+1,.06)],plant[i%4],8)
   m.lathe(xxx,y-1.12,[(z+.86,.03),(z+.97,.105),(z+1.03,.055)],bloom[i%4],7)
def door(m,x,y,w=1.65,h=2.85):
 m.box(x,y-.015,h/2,w,.13,h,darkwood)
 for i in range(8):
  xx=x+(i-3.5)*w/8;m.box(xx,y-.11,h/2,w/8-.014,.055,h-.16,oak)
 m.box(x,y-.16,h*.32,w-.07,.056,.10,copper);m.box(x,y-.16,h*.74,w-.07,.056,.10,copper)
 m.torus(x+.24,y-.21,h*.46,.10,.026,gold,16,6)
 for side in (-1,1):pilaster(m,x+side*(w/2+.16),y-.22,0,h+.2,.20)
# Floor and paving, all physically walkable continuous slab.
c=group("Marble and worn paving, arcade foundation",game);m=Mesh()
m.box(0,-4,-.13,48,26,.26,mortar)
for j,y in enumerate(range(-16,9)):
 for i in range(40):
  x=-22+i*1.10+(j%2)*.035
  if x+1.07>22:continue
  quad(m,x,x+1.058,y+.018,y+.975,.012,pave[(i*3+j*5)%6])
for x in (-21.85,21.85):
 # Side curb has a genuine 2.6m opening aligned to the walking axis,
 # enabling entry from the main city without stepping over a planter.
 for ya,yb in ((-16.5,-9.65),(-7.05,8.5)):
  m.box(x,(ya+yb)/2,.11,.17,yb-ya,.19,limestone[1])
# Actual ornamental stone compass treatment around fountain, flush.
for i in range(64):
 a=i*pi/32;b=(i+1)*pi/32
 m.add([(r*cos(t),-12+r*sin(t),.026) for r,t in ((2.8,a),(2.94,a),(2.94,b),(2.8,b))],[(0,1,2,3)],gold)
finish(m,"Hand-laid paving and sunken gold circle",c)
# West shop block: warm timber and limestone, real recessed detailed frontage.
c=group("West stone and carved timber merchant house",game);m=Mesh()
x=-14;y=1.2;w=13.6;d=11.4;front=y-d/2;h=10.9
m.box(x,y,h/2,w,d,h,plaster)
m.box(x,y,.30,w+.22,d+.18,.57,limestone[1]);wall_bands(m,x,w,front-.06,.62,3.9)
for z in (4.08,7.3,10.7):m.box(x,y,z,w+.37,d+.35,.22,limestone[1])
for s in (-1,1):
 xx=x+s*(w/2-.31);pilaster(m,xx,front-.23,.4,h,.48)
 for z in (4.28,7.52):
  m.box(xx,front-.29,z+1.48,.24,.34,3,oak)
# Four distinct front second-floor windows under timber grid.
for j in range(4):
 xx=x+(j-1.5)*2.88;window(m,xx,front-.07,4.58,1.48,2.20,False)
 window(m,xx,front-.07,7.74,1.36,2.28,True)
 m.box(xx-1.39,front-.20,7.53,.16,.28,6.06,darkwood)
 if j%2==0:m.rod((xx-1.19,front-.18,4.34),(xx-.84,front-.18,4.99),.11,oak,6)
# Street-level shop doors and glazed product displays with actual metal surrounds.
for j in (-1,0,1):
 xx=x+j*4.0
 if j==0:door(m,xx,front-.22)
 else:
  window(m,xx,front-.17,.82,2.6,2.4,False)
  m.box(xx,front-.34,.66,3.0,.61,.23,woodend)
# Corner quoin blocks and decorative carved cornice.
for s in (-1,1):
 for j in range(12):
  m.box(x+s*(w/2-.12),front-.25,.50+j*.86,.50 if j%2==0 else .73,.32,.72,limestone[j%6])
 for yy in (-3.7,0.0,3.8):
  m.box(x+s*(w/2+.06),yy,6.5,.13,1.85,2.3,windows)
  m.box(x+s*(w/2+.19),yy,5.28,.33,2.17,.16,marble)
balcony(m,x,front-.10,4.23,3.70)
banner(m,x-5.65,front-.34,7.19,1.0,2.0,cloths[0])
rm=Mesh();tiles=Mesh();roof(rm,x,y,w,d,h,4.75,66,tiles);finish(rm,"West structural slate roof and carved eaves",c,.009);finish(tiles,"West individual overlapping native roof shingles",c)
# Carved attic medallion, ornamental timber gable, tiny rooftop chimney.
gable_relief(m,x,front-.49,w,h,4.75,0);rosette(m,x,front-.67,h+2.1,.72);frieze(m,x,front-.32,10.48,w-.10);m.box(x,front-.54,h+.55,4.9,.20,.13,gold)
m.box(x+3.9,y+2.7,h+3.7,1.04,1.25,3.2,limestone[2])
m.box(x+3.9,y+2.7,h+5.29,1.35,1.55,.35,marble)
finish(m,"West merchant real roof, stone and timber frontage",c,.012)
# Central open market hall; the three actual stone arches open into a goods
# chamber with a continuous accessible arcade floor. Back walls separate it.
c=group("Open royal auction hall, carved arcades and clerestory",game);m=Mesh();x=0;front=-4.9;back=7.0;w=13.7
# Real side/back solid volumes, no fake facade in the lower arch passage.
for s in (-1,1):m.box(s*(w/2-.27),(front+back)/2,2.42,.54,back-front,4.84,limestone[2])
m.box(0,back-.3,2.42,w,.60,4.84,limestone[2])
# Open front arch jamb geometry, columns and solid spandrel above real opening.
top=0
for i in (-1,0,1):
 xx=i*4.35;top=arch(m,xx,front,.08,3.05,2.56,.75)
for xx in (-6.58,-2.18,2.18,6.58):pilaster(m,xx,front-.45,.02,4.53,.32)
for xx in (-4.35,0,4.35):
 rosette(m,xx,front-.50,4.32,.19)
 # Real bronze glazed hanging interior luminaire, not a flat glow sprite.
 m.rod((xx,-.1,4.55),(xx,-.1,3.90),.026,copper,8)
 m.lathe(xx,-.1,[(3.90,.09),(3.83,.28),(3.52,.28),(3.43,.11)],amber,10)
 for z0 in (3.47,3.84):m.lathe(xx,-.1,[(z0,.30),(z0+.045,.30)],gold,10)
 for k in range(8):
  a=k*pi/4
  m.rod((xx+.28*cos(a),-.1+.28*sin(a),3.48),(xx+.28*cos(a),-.1+.28*sin(a),3.87),.018,copper,6)
m.box(0,front,5.14,w,.82,1.02,limestone[2])
for zz in (4.64,5.63):m.box(0,front-.2,zz,w+.39,1.04,.19,marble)
# Rear interior niches and stone ceiling, exposed structural ribs.
m.box(0,(front+back)/2,4.78,w,back-front,.21,limestone[1])
for i in (-1,0,1):
 xx=i*4.35
 arch(m,xx,back-.66,.05,2.62,2.27,.22)
 m.box(xx,back-.76,1.75,2.32,.08,3.05,deep)
 for yy in (-1.4,2.6,5.1):
  m.rod((xx-1.55,yy,4.54),(xx+1.55,yy,4.54),.10,oak,8)
# Real upper stone arcade clerestory, upper hall, stained windows.
m.box(0,1.05,7.90,w,11.9,4.22,limestone[3])
for zz in (5.85,8.9,10.05):m.box(0,1.05,zz,w+.35,12.3,.23,marble)
for j in (-2,-1,0,1,2):
 xx=j*2.18;window(m,xx,front-.12,6.02,1.55,2.65,True)
 pilaster(m,xx-1.02,front-.26,5.85,9.72,.19)
for s in (-1,1):
 for yy in (-2.0,1.0,4.0):
  XX=s*(w/2+.05);m.box(XX,yy,7.62,.12,1.63,2.72,deep)
  m.box(XX+s*.14,yy,6.19,.34,1.98,.19,marble)
# Royal civic roof with real tiles and two decorative dormer turrets.
rm=Mesh();tiles=Mesh();roof(rm,0,1.05,w,11.9,10.18,5.4,71,tiles);finish(rm,"Market hall structural blue roof and gold fascia",c,.009);finish(tiles,"Market hall actual individual slate shingles",c)
for s in (-1,1):
 xx=s*4.35;yy=front+1.0
 m.lathe(xx,yy,[(10.2,.83),(10.7,.88),(12.8,.74),(13.08,.86),(13.16,.90)],limestone[0],12)
 m.lathe(xx,yy,[(13.12,.99),(13.44,.81),(15.18,.32),(15.70,.02)],slate2[0],14)
 m.lathe(xx,yy,[(13.12,1.02),(13.28,1.0)],gold,14)
 m.box(xx,yy-.745,12.1,.52,.08,1.0,windows)
 m.lathe(xx,yy,[(15.65,.11),(15.9,.16),(16.25,.025)],bright,10)
gable_relief(m,0,front-.50,w,10.18,5.4,1);rosette(m,0,front-.69,12.05,.82);frieze(m,0,front-.42,5.02,w-.15);frieze(m,0,front-.29,9.95,w-.15)
banner(m,-5.8,front-.44,7.4,.88,2.25,cloths[2]);banner(m,5.8,front-.44,7.4,.88,2.25,cloths[2])
finish(m,"Central real open arcades, gold tracery and slate roof",c,.010)
# East house: asymmetrical stone corner tower and rich recessed windows.
c=group("Eastern artisan house and octagonal corner tower",game);m=Mesh()
x=14;y=1.1;w=13.6;d=11.2;front=y-d/2;h=10.9
m.box(x,y,h/2,w,d,h,limestone[3]);wall_bands(m,x,w,front-.08,.25,4.0)
for zz in (4.12,7.75,10.83):m.box(x,y,zz,w+.45,d+.42,.26,marble)
for j in range(3):
 xx=x+(j-1)*3.9;window(m,xx,front-.13,4.69,2.14,2.55,True);window(m,xx,front-.12,8.02,1.72,2.35,True)
 pilaster(m,xx-1.73,front-.28,4.31,10.67,.30)
 if j==1:door(m,xx,front-.20,1.87,3.02)
 else:window(m,xx,front-.17,1.05,2.72,2.40,False)
balcony(m,x,front-.1,4.23,5.15)
rm=Mesh();tiles=Mesh();roof(rm,x,y,w,d,h,4.72,911,tiles);finish(rm,"East artisans house roof and eaves",c,.009);finish(tiles,"East individually modeled slate shingles",c)
xx=19.5;yy=-2.8
m.lathe(xx,yy,[(.02,2.0),(.55,2.15),(1.0,1.93),(12.9,1.93),(13.4,2.12),(13.68,2.15)],limestone[0],12,pi/12)
for zz in (4.15,7.8,11.55,13.36):
 m.lathe(xx,yy,[(zz,2.05),(zz+.19,2.05)],marble,12,pi/12)
 m.lathe(xx,yy,[(zz+.19,2.05),(zz+.29,2.05)],gold,12,pi/12)
for k in range(6):
 a=k*pi/3;X=xx+2*cos(a);Y=yy+2*sin(a)
 for z in (5.8,9.6,12.36):m.box(X,Y,z,.32,.32,1.15,deep)
m.lathe(xx,yy,[(13.68,2.38),(14.04,2.15),(15.58,1.65),(17.50,.80),(19.25,.12)],slate2[0],16,pi/16)
for k in range(8):
 a=k*pi/4;m.rod((xx+2.36*cos(a),yy+2.36*sin(a),13.76),(xx+.09*cos(a),yy+.09*sin(a),19.25),.043,gold,7)
m.lathe(xx,yy,[(19.18,.13),(19.47,.18),(19.95,.03)],gold,10)
gable_relief(m,x,front-.50,w,h,4.72,2);rosette(m,x,front-.67,h+2.0,.63);frieze(m,x,front-.32,10.48,w-.1);banner(m,x-5.1,front-.40,7.51,1.0,2.1,cloths[3])
finish(m,"East stone house, detailed tower and artisan balcony",c,.012)
# Genuine approved source art. Use only collection instances with source hash
# and correct preview offsets; geometry and material unchanged.
sources={}
def collections(path,select):
 full=root/path;assert full.exists();sources[str(path)]=hashlib.sha256(full.read_bytes()).hexdigest()
 with bpy.data.libraries.load(str(full),link=True) as (src,dst):
  names=[n for n in src.collections if select(n)];assert names;dst.collections=names
 return {c.name:c for c in dst.collections}
def place(name,col,p,scale=1,yaw=0):
 ob=bpy.data.objects.new(name,None);detail.objects.link(ob);ob.instance_type="COLLECTION";ob.instance_collection=col;ob.location=p;ob.scale=(scale,)*3;ob.rotation_euler.z=yaw
 return ob
market=collections(pathlib.Path("Art/Town/MarketStalls/Market_Stalls.blend"),lambda n:n.startswith("GAME "))
for i,p in [(1,(-12,-6.45,0.015)),(2,(-4.35,1.6,.015)),(3,(0,1.6,.015)),(4,(4.35,1.6,.015)),(5,(11.3,-6.45,.015))]:
 col=next(c for k,c in market.items() if k.startswith("GAME "+str(i)+" "))
 ix=i-1;off=Vector(((ix%3-1)*3.4,2.3 if ix>=3 else -1.15,0))
 place("Original venue "+str(i),col,Vector(p)-off)
fount=collections(pathlib.Path("Art/Town/CompassFountain/Compass_Fountain.blend"),lambda n:n=="GAME · Compass Fountain")
place("Original compass fountain, author sample",next(iter(fount.values())),(0,-12,.015),1.12)
modules=collections(pathlib.Path("Art/Town/ModularHarbor/Harbor_Modules.blend"),lambda n:n in ("HK · Lantern_L","HK · Lantern_R","HK · CompassSign"))
for i,x in enumerate((-19,-9.2,-6.56,-2.2,2.2,6.56,10.1,17.3)):
 col=modules["HK · Lantern_L" if i%2==0 else "HK · Lantern_R"]
 place("Approved brass lantern module "+str(i),col,(x,-5.37,3.15),1.3)
place("Original guild compass sign",modules["HK · CompassSign"],(0,-5.5,5.1),1.3)
# Additional crafted shopfront props: planters and wood seats. Keep passage.
c=group("Crafted signs, timber benches and stone planters",game);m=Mesh()
for x in (-21,21):
 m.lathe(x,-5.8,[(.02,.76),(.16,.85),(.69,.76),(.86,.95),(1.00,.94)],limestone[1],16)
 for j in range(9):
  a=2*pi*j/9;xx=x+.54*cos(a);yy=-5.8+.54*sin(a)
  m.lathe(xx,yy,[(1.0,.15),(1.38,.32),(1.73,.20),(1.82,.04)],plant[j%4],10)
  m.lathe(xx,yy,[(1.56,.055),(1.72,.16),(1.81,.10)],bloom[j%4],8)
 for s in (-1,1):m.box(x+s*.44,-5.8,.62,.13,1.49,.62,marble)
for x in (-7.0,7.0):
 m.box(x,-13.8,.56,2.7,.65,.15,woodend);m.box(x,-13.52,1.05,2.70,.15,.58,oak)
 for q in (-1,1):m.box(x+q*1.02,-13.8,.28,.18,.52,.55,iron)
finish(m,"Stone foliage urns and crafted wood seats",c,.012)
# Author studio only: real geometry, transparent source links. No reference
# image or artificial 2D painterly overlay.
world=bpy.data.worlds.new("Royal merchant morning sky");world.use_nodes=True;sc.world=world
world.node_tree.nodes["Background"].inputs[0].default_value=(.25,.42,.72,1);world.node_tree.nodes["Background"].inputs[1].default_value=.48
def light(name,typ,loc,energy,color,rot=None,size=8,target=(0,0,4)):
 d=bpy.data.lights.new(name,typ);d.energy=energy;d.color=color
 if typ=="AREA":d.shape="DISK";d.size=size
 if typ=="SUN":d.angle=.10
 o=bpy.data.objects.new(name,d);studio.objects.link(o);o.location=loc;o.rotation_euler=rot if rot else (Vector(target)-o.location).to_track_quat("-Z","Y").to_euler()
light("Warm morning sun","SUN",(0,-10,15),3.1,(1,.91,.75),(.51,-.50,-.41))
light("Soft cool arcade fill","AREA",(3,-15,12),950,(.71,.85,1),size=10)
light("Warm actual goods hall interior","AREA",(0,-2.0,4.40),300,(1,.78,.55),size=5,target=(0,2.4,1.35))
light("Arcade storefront reflected light","AREA",(0,-8,2.8),160,(1,.90,.70),size=7,target=(0,2.0,1.2))
def camera(name,eye,target,lens):
 d=bpy.data.cameras.new(name);o=bpy.data.objects.new(name,d);studio.objects.link(o);o.location=eye;o.rotation_euler=(Vector(target)-o.location).to_track_quat("-Z","Y").to_euler();d.lens=lens;d.clip_end=250;return o
hero=camera("Street ensemble hero",(24,-44,17),(0,-1,8.2),36)
detailcam=camera("Walkable arcade detail",(6,-15.2,3.0),(-1.2,-2.0,4.8),26)
sc.camera=hero;sc.render.engine="CYCLES";sc.cycles.samples=40;sc.cycles.use_denoising=False;sc.render.resolution_x=1600;sc.render.resolution_y=960;sc.render.resolution_percentage=100;sc.view_settings.view_transform="AgX";sc.view_settings.look="AgX - Medium High Contrast"
sc.render.image_settings.file_format="PNG"
# Physically verifiable open-market arcade and continuous street route.
bpy.context.view_layer.update();deps=bpy.context.evaluated_depsgraph_get()
names={o.name for o in detail.objects};game_groups={game.name}|{q.name for q in game.children_recursive};vs=[];fs=[];counts=defaultdict(int)
for inst in deps.object_instances:
 o=inst.object
 if o.type!="MESH":continue
 if inst.is_instance:
  if not inst.parent or inst.parent.original.name not in names:continue
  cat="original_linked"
 else:
  if not any(c.name in game_groups for c in o.original.users_collection):continue
  cat="new_architecture"
 m=o.to_mesh();m.calc_loop_triangles();k=len(vs);vs.extend(inst.matrix_world@v.co for v in m.vertices);fs.extend(tuple(k+i for i in t.vertices) for t in m.loop_triangles);counts[cat]+=len(m.loop_triangles);o.to_mesh_clear()
bvh=BVHTree.FromPolygons(vs,fs,all_triangles=True)
support=body=0;fail=[]
# Street has generous clear walking axis y=-8.35; arch entrances and hall
# aisle are real. Props and stalls do not occupy these checked corridors.
paths=[((-23.2,-8.35),(23.2,-8.35)),((0,-8.35),(0,-1.75)),((-5.6,-1.75),(5.6,-1.75)),((-4.35,-8.35),(-4.35,-1.75)),((4.35,-8.35),(4.35,-1.75))]
for a,b in paths:
 dx=b[0]-a[0];dy=b[1]-a[1];l=math.hypot(dx,dy);n=math.ceil(l/.18)
 for side in (-.38,0,.38):
  old=None
  for i in range(n+1):
   t=i/n;x=a[0]+t*dx-side*dy/l;y=a[1]+t*dy+side*dx/l
   hit=bvh.ray_cast(Vector((x,y,.14)),Vector((0,0,-1)),.25)[0]
   if hit is None or abs(hit.z)>.045:fail.append(["ground",x,y,list(hit) if hit else None])
   else:support+=1
   q=Vector((x,y,.015))
   if old is not None:
    d=q-old
    for z in (.35,1.15,1.93):
     hit=bvh.ray_cast(old+Vector((0,0,z)),d.normalized(),d.length)[0]
     if hit is not None:fail.append(["body",x,y,z,list(hit)])
     else:body+=1
   old=q
assert not fail,fail[:12]
report={"asset":"Royal merchant arcade","footprint_m":[48,26],"original_sources_sha256":sources,"actual_source_instances":len(names),"original_linked_triangles":counts["original_linked"],"new_authored_triangles":counts["new_architecture"],"route_ground_rays":support,"route_body_rays":body,"routes":paths,"runtime_connected":False,"preview_only_camera":True}
print("MERCHANT_ARCADE",json.dumps(report,ensure_ascii=False),flush=True)
# Relative library paths portable within original repo.
for lib in bpy.data.libraries:
 lib.filepath=str(pathlib.Path(bpy.path.abspath(lib.filepath)).resolve())
bpy.context.preferences.filepaths.save_version=0;bpy.ops.wm.save_as_mainfile(filepath=str(out),compress=True,relative_remap=True)
report["blend_sha256"]=hashlib.sha256(out.read_bytes()).hexdigest();out.with_suffix(".json").write_text(json.dumps(report,ensure_ascii=False,indent=2)+"\n")
if draft:sc.cycles.samples=8;sc.render.resolution_percentage=60
for camera,n in [(hero,"Royal_Merchant_Arcade.png"),(detailcam,"Merchant_Arcade_Close.png")]:
 sc.camera=camera;sc.render.filepath=str(preview/n);bpy.ops.render.render(write_still=True)
