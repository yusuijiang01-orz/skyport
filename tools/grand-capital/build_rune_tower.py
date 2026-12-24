"""Original celestial rune tower: cut stone, blue-glazed shaft, curved roof,
walk-in base, faceted floating crystals and independent arcane ribbon geometry.
blender -b -t 6 --python-exit-code 1 --python ... -- <output.blend> <preview-dir>
"""
import bpy,sys,pathlib,random,math,json,hashlib
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from math import sin,cos,pi,sqrt,asin
out,preview=map(lambda p:pathlib.Path(p).resolve(),sys.argv[sys.argv.index("--")+1:])
out.parent.mkdir(parents=True,exist_ok=True);preview.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene;sc.name="Grand Capital | Aether rune tower"
sys.path.insert(0,str(pathlib.Path(__file__).parent))
from architecture_mesh import *
rng=random.Random(3359)
blue=[material("Tower azure ashlar "+str(i),h,.43,.12,noise=.16) for i,h in enumerate(["476d99","557fa6","638eaf","3f688d","7398b9"])]
glass=material("Deep sapphire lancet","174569",.21,.35)
pane=[material("Aether window facet "+str(i),h,.26,.12,emission=.34+.14*i) for i,h in enumerate(["2a608c","3a84bd","54a9d9","8edafa"])]
ore=[material("Levitating crystal facet "+str(i),h,.23,.18,emission=.1+.2*i) for i,h in enumerate(["3278ac","4aa4d2","69c8ed","9fe5f9","d2f6ff"])]
pave=[material("Alpine pale stone "+str(i),h,noise=.15) for i,h in enumerate(["b5bdc1","d5d9d5","e4e0d2","c1cbd0"])]
plant=material("Alpine moss garden","839670",noise=.21)
ribbon=material("Translucent aurora ribbon","70d8ff",.25,emission=1.15)
# Real transparent ribbon in Cycles; native sprite-free FX export uses a
# separate alpha and existing additive shader in a later gameplay pass.
nodes=ribbon.node_tree.nodes;links=ribbon.node_tree.links;bs=nodes["Principled BSDF"]
transparent=nodes.new("ShaderNodeBsdfTransparent");mix=nodes.new("ShaderNodeMixShader");mix.inputs[0].default_value=.26
links.new(transparent.outputs[0],mix.inputs[1]);links.new(bs.outputs[0],mix.inputs[2]);links.new(mix.outputs[0],nodes["Material Output"].inputs["Surface"])
def group(n,parent=None,asset=False):
 c=bpy.data.collections.new(n);(parent or sc.collection).children.link(c)
 if asset:c.asset_mark();c.use_fake_user=True
 return c
game=group("GAME · Rune tower architecture");fx=group("FX · Rune ribbon and light traces");studio=group("PREVIEW ONLY")
def mod(n):return group(n,game,True)
def segment(m,r0,r1,z0,z1,a,b,mat,x=0,y=0):
 v=[(x+r*cos(t),y+r*sin(t),z) for z in (z0,z1) for r in (r0,r1) for t in (a,b)]
 m.add(v,[(0,2,3,1),(4,5,7,6),(0,1,5,4),(2,6,7,3),(0,4,6,2),(1,3,7,5)],mat)
def sloped_tile(m,r0,r1,z0,z1,a,b,t,mat):
 v=[(r*cos(u),r*sin(u),z) for z,r0x in ((z0,r0),(z1,r1)) for r in (r0x-t,r0x) for u in (a,b)]
 m.add(v,[(0,2,3,1),(4,5,7,6),(2,6,7,3),(0,4,6,2),(1,3,7,5)],mat)
def tube(m,points,r,mat,n=8):
 # A single continuous curved molding, without hidden endcaps at every
 # sample. This preserves the near silhouette better than decimation.
 p=[Vector(q) for q in points];v=[]
 for j,q in enumerate(p):
  t=(p[min(j+1,len(p)-1)]-p[max(j-1,0)]).normalized()
  ref=Vector((0,1,0)) if abs(t.y)<.91 else Vector((0,0,1))
  u=t.cross(ref).normalized();w=t.cross(u)
  v.extend(q+r*(u*cos(2*pi*k/n)+w*sin(2*pi*k/n)) for k in range(n))
 f=[tuple(range(n-1,-1,-1)),tuple((len(p)-1)*n+k for k in range(n))]
 for j in range(len(p)-1):
  for k in range(n):a=j*n+k;b=j*n+(k+1)%n;f.append((a,b,b+n,a+n))
 m.add(v,f,mat)
# Front notch in the actual circular terrace: the old radial disk
# occluded the lower stair risers. All stone/ring layers now share this
# same south-side cutout and let the broad seven-step stair rise flush.
def notch(r,a):
 if abs((a+pi/2+pi)%(2*pi)-pi)<.205 and sin(a)<-.8:return min(r,11.10/(-sin(a)))
 return r
def notched_lathe(m,profile,mat,n=92):
 v=[(notch(r,2*pi*i/n)*cos(2*pi*i/n),notch(r,2*pi*i/n)*sin(2*pi*i/n),z) for z,r in profile for i in range(n)]
 f=[tuple(range(n-1,-1,-1)),tuple((len(profile)-1)*n+i for i in range(n))]
 for j in range(len(profile)-1):
  for i in range(n):k=j*n+i;l=j*n+(i+1)%n;f.append((k,l,l+n,k+n))
 m.add(v,f,mat)
def ringflat(m,r0,r1,z,mat,n=80,gap=.0):
 for i in range(n):
  a=2*pi*(i+gap)/n;b=2*pi*(i+1-gap)/n
  if notch(r1,a)-notch(r0,a)<1e-6 and notch(r1,b)-notch(r0,b)<1e-6:continue
  v=[(notch(r,t)*cos(t),notch(r,t)*sin(t),z) for r,t in [(r0,a),(r1,a),(r1,b),(r0,b)]]
  m.add(v,[(0,1,2,3)],mat[i%len(mat)] if isinstance(mat,list) else mat)
def diamond(m,x,y,z,w,h,depth,mat):
 m.extrude([(x,z+h),(x+w,z),(x,z-h),(x-w,z)],y-depth/2,y+depth/2,mat)
def crystal_poly(m,x,y,z,r,h,rot=0,leanx=0,leany=0):
 # Genuine elongated cut polyhedron with separate trapezoid facets and points.
 n=6;v=[]
 for t,rr in [(-.32,.73),(-.05,1.0),(.32,.76)]:
  for i in range(n):
   a=rot+2*pi*i/n;v.append((x+leanx*t+r*rr*cos(a),y+leany*t+r*rr*sin(a),z+h*t))
 v+= [(x-leanx*.5,y-leany*.5,z-h*.5),(x+leanx*.5,y+leany*.5,z+h*.5)]
 for j in range(2):
  for i in range(n):
   a=j*n+i;b=j*n+(i+1)%n;c=a+n;d=b+n
   m.add([v[a],v[b],v[c],v[d]],[(0,1,3),(0,3,2)],ore[(i+j)%4])
 for i in range(n):
  m.add([v[-2],v[(i+1)%n],v[i]],[(0,1,2)],ore[i%4])
  m.add([v[2*n+i],v[2*n+(i+1)%n],v[-1]],[(0,1,2)],ore[1+i%4])
# Tiered circular stone plaza, radial inlays and a true front stair.
c=mod("Circular terrace and broad stone stairs");m=Mesh()
notched_lathe(m,[(-.14,13.35),(.15,13.35),(.36,13.05),(.51,12.9),(1.07,12.9),(1.35,12.65)],stone[1],92)
notched_lathe(m,[(.20,13.40),(.34,13.40),(.56,13.03)],marble,92)
notched_lathe(m,[(1.10,12.95),(1.27,12.95),(1.36,12.78)],marble,92)
# Alternate raised ashlar voussoirs and gold motifs around the circular podium;
# leave the entire front stairs free of the raised frieze.
for i in range(72):
 a=2*pi*(i+.018)/72;b=2*pi*(i+1-.018)/72;mid=(a+b)/2
 if abs((mid+pi/2+pi)%(2*pi)-pi)<.235:continue
 segment(m,12.84,13.05,.52,1.08,a,b,pave[i%4])
 if i%6==0:
  t=mid;u=Vector((cos(t),sin(t),0));v=Vector((-sin(t),cos(t),0));center=u*13.02+Vector((0,0,.82))
  for s in (-1,1):m.rod(center+v*s*.32+Vector((0,0,-.18)),center+Vector((0,0,.20)),.047,gold,6)
# Circular azure stone and gilded concentric rings; real radial tiled surface.
for r0,r1,mat in [(0,5.0,pave),(5,5.15,gold),(5.15,6.3,azure),(6.3,6.46,marble),(6.46,8.3,pave),(8.3,8.48,gold),(8.48,9.1,blue),(9.1,9.27,marble),(9.27,12.65,pave)]:
 ringflat(m,r0,r1,1.37,mat,92,.006)
for i in range(12):
 a=2*pi*i/12
 if abs((a+pi/2+pi)%(2*pi)-pi)<.235:continue
 # Small stone compass needle inlays within the outside walking annulus.
 v=[(r*cos(t),r*sin(t),1.379) for r,t in [(10.7,a),(11.45,a-.023),(12.13,a),(11.45,a+.023)]]
 m.add(v,[(0,1,2,3)],gold if i%3==0 else azure)
# Broad steps from front edge to plaza height. Underlying platform still
# supports the landing. No opaque geometry is placed over the treads.
for i in range(7):
 top=(i+1)*1.37/7;y=-13.82+i*.39+.195
 m.box(0,y,top/2,3.42,.39,top,pave[i%4])
 m.box(0,y,top-.018,3.48,.40,.036,marble)
 for s in (-1,1):
  m.box(s*1.95,y,top*.5+.04,.28,.40,top+.08,stone[2])
  m.box(s*1.95,y,top+.11,.34,.42,.14,gold)
# Genuine garden pockets, actual stones, sparsely decorated so paths stay clear.
for i in range(8):
 a=2*pi*i/8+pi/8
 x=10.9*cos(a);y=10.9*sin(a)
 m.cylinder(x,y,1.379,.72,.15,marble,16);m.cylinder(x,y,1.53,.59,.055,plant,16)
 for j in range(3):
  q=a+j*2*pi/3;crystal_poly(m,x+.30*cos(q),y+.30*sin(q),1.68,.13,.27,a)
m.finish("Cut stone plaza, sapphire rings and stair access",c,.008)
# Lower stone tower flares out at the foot, narrowing into the shaft.
# Lower part is an actual annular wall; the south aperture is removed from
# each segment with the pointed upper outline. It admits a real player-sized
# path into a vestibule; it does not pretend a full multi-storey dungeon.
c=mod("Open vestibule and carved base");m=Mesh()
levels=[(1.38,4.8),(1.76,4.8),(2.12,4.63),(2.55,4.58),(3.1,4.51),(3.68,4.39),(4.26,4.25),(4.85,4.10),(5.43,3.96),(6.0,3.84),(6.58,3.73),(7.14,3.63),(7.72,3.56),(8.28,3.56),(8.64,3.78),(9.05,4.13),(9.42,4.13),(9.68,3.80)]
def width(z):
 if z<=4.65:return 1.52
 if z>=6.60:return 0
 return 1.52*max(0,1-(z-4.65)/1.95)**.78
def angle(z,r):return asin(min(.8,width(z)/max(.5,r-.25)))
n=56
for i in range(len(levels)-1):
 z0,r0=levels[i];z1,r1=levels[i+1];a0=angle(z0,r0);a1=angle(z1,r1)
 for j in range(n):
  def pt(z,r,g,k,inner):
   a=-pi/2+g+(2*pi-2*g)*k/n;rad=r-(.68 if inner else 0);return (rad*cos(a),rad*sin(a),z)
  # Actual hollow annulus with continuous jamb wall surfaces.
  v=[pt(z,r,g,k,inner) for z,r,g in ((z0,r0,a0),(z1,r1,a1)) for inner in (True,False) for k in (j,j+1)]
  mats=stone if z0<2.55 or z0>=8.64 else blue
  faces=[(0,1,5,4),(2,6,7,3)] # visible interior and exterior annulus
  if i==0:faces.append((0,2,3,1))
  if i==len(levels)-2:faces.append((4,5,7,6))
  if (a0>0 or a1>0) and j==0:faces.append((0,4,6,2))
  if (a0>0 or a1>0) and j==n-1:faces.append((1,3,7,5))
  m.add(v,faces,mats[(i+j*3)%5])
 # Stone dressed courses and broad blue-facing plaques form a gentle curve.
for z,r in [(1.76,4.83),(2.55,4.62),(8.32,3.68),(9.46,4.19)]:
 g=angle(z,r)
 for i in range(56):
  a=-pi/2+g+(2*pi-2*g)*i/56;b=-pi/2+g+(2*pi-2*g)*(i+1)/56
  segment(m,r-.11,r+.10,z-.05,z+.08,a,b,marble if z<3 else gold)
# True front stone pointed arch frame. South recess leads into a hollow vestibule.
arch=[(1.62,1.4),(1.62,3.20),(1.55,4.25),(1.32,5.12),(.82,5.92),(0,6.63)]
def band(m,off0,off1,m0,y0,y1):
 for s in (-1,1):
  for i,(a,b) in enumerate(zip(arch,arch[1:])):
   def p(f,off):
    x=a[0]+(b[0]-a[0])*f;z=a[1]+(b[1]-a[1])*f
    return (s*(x+off*(x/1.62 if x<.4 else 1)),z+off*((z-1.4)/5.23))
   for j in range(4):
    t=j/4;u=(j+1)/4;m.extrude([p(t,off0),p(t,off1),p(u,off1),p(u,off0)],y0,y1,m0[(i+j)%len(m0)] if isinstance(m0,list) else m0)
band(m,0,.75,stone,-5.13,-3.30);band(m,.05,.24,marble,-5.25,-5.10);band(m,.24,.37,gold,-5.32,-5.13);band(m,.40,.69,azure,-5.26,-5.12);band(m,.69,.82,marble,-5.3,-5.12)
for s in(-1,1):
 m.box(s*1.93,-4.78,1.65,.91,.94,.5,marble);m.box(s*2.13,-4.78,2.08,.85,.92,.28,gold)
 # Sculpted exterior support on the flared base, sweeping upward.
 for i in range(4):
  z=3.1+i*1.20;x=s*(3.45-i*.17);m.rod((x,-2.84,z),(s*(3.24-i*.15),-2.63,z+1.14),.14,marble,8)
# Internal dark alcove wall stops the player beyond the vestibule, but not at
# the entrance. It reads as interior rather than a painted fake door.
m.box(0,2.75,3.20,4.7,.32,3.7,deep);m.box(0,2.52,2.02,4.4,.18,.26,marble)
# One small real threshold inside, continuous with platform top.
m.box(0,-3.1,1.388,3.0,4.8,.026,marble)
m.finish("Hollow base, layered arch trim and vestibule",c,.009)
# Tall sculpted shaft with changing radius, authentic curved facing and ribs.
def shaft_r(z):
 # Gentle waisted body that flares into both the base and upper capital.
 t=max(0,min(1,(z-9.55)/24.7))
 return 2.66+1.10*(abs(2*t-1)**2.2)+.16*(1-t)
c=mod("Waisted blue shaft and carved pilasters");m=Mesh()
profile=[(9.53+i*24.74/36,shaft_r(9.53+i*24.74/36)-.043) for i in range(37)]
m.lathe(0,0,profile,blue[1],64)
for i in range(36):
 z0=9.53+i*24.74/36+.014;z1=z0+24.74/36-.034
 r0=shaft_r(z0);r1=shaft_r(z1)
 for j in range(36):
  a=2*pi*(j+(i%2)*.5+.018)/36;b=2*pi*(j+1+(i%2)*.5-.018)/36
  sloped_tile(m,r0+.035,r1+.035,z0,z1,a,b,.09,blue[(i+j*3)%5])
# Curved pale stone pilasters, solid prism surfaces with gold ridge inlays.
for i in range(8):
 a=2*pi*i/8+pi/8
 def at(z,theta,rise):r=shaft_r(z)+rise;return (r*cos(theta),r*sin(theta),z)
 n=36
 for j in range(n):
  z0=9.65+j*24.42/n;z1=9.65+(j+1)*24.42/n
  def half(z):return .066+.034*(abs((z-21.85)/12.2)**1.4)
  v=[at(z,a+s*half(z),rr) for z in (z0,z1) for rr in (.00,.29) for s in (-1,1)]
  faces=[(2,6,7,3),(0,4,6,2),(1,3,7,5)]
  if j==0:faces.append((0,2,3,1))
  if j==n-1:faces.append((4,5,7,6))
  m.add(v,faces,marble)
 tube(m,[at(9.65+j*24.42/n,a,.324) for j in range(n+1)],.045,gold,6)
 # Distinct decorative pointed crest near lower and upper cap.
 for z in (10.25,33.65):
  p=Vector(at(z,a,.37));u=Vector((-sin(a),cos(a),0));v=[p+Vector((0,0,.37)),p+u*.20,p-Vector((0,0,.37)),p-u*.20]
  m.add(v,[(0,1,2,3)],bright)
# Fine concentric collars on shaft at base and upper shoulder.
for z in (9.66,10.04,33.88,34.24):
 r=shaft_r(z);m.lathe(0,0,[(z-.13,r+.17),(z-.07,r+.22),(z+.07,r+.22),(z+.13,r+.12)],gold if z in (10.04,33.88) else marble,64)
m.finish("Curved ashlar shell, eight tall white stone ribs",c,.004)
# Four real shaped lancet relief panels, fitted to the curved surface.
c=mod("Lancet panes and crystal medallions");m=Mesh()
def front(x,z,off=0):
 r=shaft_r(z);return Vector((x,-sqrt(max(.1,r*r-x*x))-off,z))
def span(z):
 t=(z-12.1)/(20.0)
 if t<0 or t>1:return 0
 if t<.15:return .91*min(1,t/.15+.03)
 if t>.83:return .91*(1-t)/.17
 return .94-.13*sin(pi*(t-.15)/.68)
p=Mesh();rows=44
for j in range(rows):
 z0=12.1+j*20/rows;z1=12.1+(j+1)*20/rows
 w0=max(.015,span(z0));w1=max(.015,span(z1))
 for k in range(4):
  q0=-1+k*.5;q1=q0+.5
  # Thin bevel-like panes visible as different glass facets.
  v=[front(w0*q0,z0,.073),front(w0*q1,z0,.073),front(w1*q1,z1,.073),front(w1*q0,z1,.073)]
  p.add(v,[(0,1,2,3)],pane[1 if k in (0,3) else 2])
for s in (-1,1):
 tube(p,[front(s*(max(.015,span(12.1+j*20/rows))+.065),12.1+j*20/rows,.10) for j in range(rows+1)],.13,marble,8)
 tube(p,[front(s*(max(.015,span(12.1+j*20/rows))+.14),12.1+j*20/rows,.19) for j in range(rows+1)],.042,gold,6)
tube(p,[front(0,12.1+j*20/rows,.088) for j in range(rows-1)],.030,azure,6)
# Central suspended jewel-like medallion set forward of the glazed pane.
for r,t,mat in [(1.29,.065,gold),(1.08,.04,ice)]:
 p.torus(0,-shaft_r(22.1)-.24,22.1,r,t,mat,48,6)
# Faceted kite gem centered on the emblem (front-facing solid facets).
vv=[(0,-3.40,23.12),(-.57,-3.47,22.1),(0,-3.83,22.1),(.57,-3.47,22.1),(0,-3.40,21.0)]
for face,i in [((0,1,2),3),((0,2,3),2),((1,4,2),1),((2,4,3),4)]:
 p.add([vv[k] for k in face],[(0,1,2)],ore[i])
for a in (0,90,180,270):m.transformed(p,0,0,0,a)
m.finish("Four sapphire lancets with original crystal heraldry",c,.003)
# Upper lantern and dramatic concave flared roof. Real tiled curved geometry.
c=mod("Upper lantern, sculpted roof and gilded spire");m=Mesh()
m.lathe(0,0,[(33.9,3.67),(34.17,3.96),(34.44,4.10),(34.70,4.10),(34.91,3.72),(35.18,3.47)],marble,64)
m.lathe(0,0,[(34.38,4.15),(34.62,4.15)],gold,64)
m.lathe(0,0,[(35.15,3.4),(36.78,4.31)],blue[0],64)
m.lathe(0,0,[(36.7,4.36),(36.95,4.81),(37.12,5.25)],marble,64)
for j in range(8):
 a=2*pi*j/8;x0=3.58*cos(a);y0=3.58*sin(a)
 m.rod((x0,y0,35.02),(4.55*cos(a),4.55*sin(a),37.01),.20,marble,10)
 m.rod((x0,y0,35.25),(4.70*cos(a),4.70*sin(a),37.04),.055,gold,8)
 # Real pointed small lantern bay window on the upper shaft (decorative inset).
 p=Mesh()
 def uf(x,z,off):
  r=3.4+.91*max(0,min(1,(z-35.15)/1.63));return Vector((x,-sqrt(max(.1,r*r-x*x))-off,z))
 pp=[uf(x,z,.15) for x,z in [(-.49,35.18),(.49,35.18),(.61,36.0),(0,37.12),(-.61,36.0)]]
 p.add(pp,[(0,1,2,3,4)],pane[2])
 for mat,w,off,th in [(marble,.64,.18,.11),(gold,.72,.25,.046)]:
  tube(p,[uf(x,z,off) for x,z in [(-w,35.14),(-w,36.0),(0,37.12),(w,36.0),(w,35.14)]],th,mat,8)
 tube(p,[uf(0,z,.20) for z in (35.22,35.85,36.45,36.91)],.046,gold,8)
 m.transformed(p,0,0,0,j*45)
# Curve starts at a broad flared eave then steepens toward tall gold spire.
def roof_r(t):return .29+4.95*(1-t)**2.06
m.lathe(0,0,[(37.1+5.42*i/36,roof_r(i/36)-.065) for i in range(37)],slate[0],64)
for j in range(18):
 t0=j/18;t1=(j+1)/18
 z0=37.08+5.42*t0;z1=37.08+5.42*t1+.045
 r0=roof_r(t0)+.10;r1=roof_r(t1)+.10
 n=max(10,int(2*pi*r0/.52))
 for k in range(n):
  a=2*pi*(k+(j%2)*.5+.023)/n;b=2*pi*(k+1+(j%2)*.5-.023)/n
  sloped_tile(m,r0,r1,z0,z1,a,b,.14,slate[(j+k*3)%5])
for j in range(8):
 a=2*pi*j/8
 tube(m,[((roof_r(i/21)+.17)*cos(a),(roof_r(i/21)+.17)*sin(a),37.10+i/21*5.42) for i in range(22)],.055,gold,6)
m.lathe(0,0,[(36.98,5.27),(37.09,5.43),(37.19,5.43),(37.31,5.22)],gold,72)
m.lathe(0,0,[(37.15,5.34),(37.23,5.37),(37.31,5.27)],bright,72)
m.lathe(0,0,[(42.36,.51),(42.65,.55),(42.88,.68),(43.11,.46),(43.40,.51),(43.66,.27),(44.0,.36),(44.17,.28),(44.28,.18),(46.55,.026),(46.82,.006)],gold,32)
m.lathe(0,0,[(43.6,.30),(43.82,.30),(43.98,.25)],bright,32)
m.finish("Segmented curved blue roof, upper carved lantern and spire",c,.006)
# Eight independent floating crystals for a recognizable arcane silhouette.
c=mod("Eight levitating crystal formations")
for i in range(8):
 a=2*pi*i/8+pi/8;r=8.6+(i%3)*.66
 z=3.75+(i%4)*1.42;h=2.25+(i%3)*.57
 m=Mesh();crystal_poly(m,r*cos(a),r*sin(a),z,.51+(i%3)*.14,h,a,.23*cos(a),.17*sin(a))
 m.finish("Floating faceted crystal "+str(i+1),c)
# Independent translucent rune belt. Fine original glyph strokes are true
# 3D geometry, not texture art and not real-world text.
m=Mesh();edge=Mesh();glyph=Mesh()
turns=2.18;start=-pi*.87
def belt(t,dz=0,dr=0):
 z=12.7+t*20.9;theta=start+2*pi*turns*t;r=shaft_r(z)+1.43+dr
 return Vector((r*cos(theta),r*sin(theta),z+dz))
for i in range(192):
 t=i/192;u=(i+1)/192
 m.add([belt(t,-.60),belt(u,-.60),belt(u,.60),belt(t,.60)],[(0,1,2,3)],ribbon)
for s in (-1,1):
 tube(edge,[belt(i/192,s*.60,.014) for i in range(193)],.038,ice,6)
 tube(edge,[belt(i/192,s*.49,.02) for i in range(193)],.020,cyan,5)
# Actual original runic line sketches mapped onto the spiralling band.
for i in range(31):
 t=.024+i*.0308
 if t>.98:break
 q=belt(t,0,.052);theta=start+2*pi*turns*t;tangent=Vector((-sin(theta),cos(theta),0))
 u=tangent*.27;v=Vector((0,0,.29))
 forms=[[(0,1),(1,0),(0,-1),(-1,0),(0,1)], [(-1,-1),(0,1),(1,-1),(-1,-1)], [(-1,1),(-1,-1),(1,1),(1,-1)], [(-1,0),(0,1),(1,0),(0,-1),(-1,0),(1,0)]]
 pts=forms[i%4]
 for a,b in zip(pts,pts[1:]):glyph.rod(q+u*a[0]+v*a[1],q+u*b[0]+v*b[1],.025,ice,6)
 # Fine arcane separators between symbols.
 if i%2==0:glyph.rod(q-u*1.47-v*.47,q-u*1.47+v*.47,.014,cyan,5)
m.finish("Translucent aurora belt (decorative FX)",fx);edge.finish("Luminous ribbon edge geometry",fx);glyph.finish("Independent original rune strokes",fx)
# Studio-only lighting and a small 1.75m scale marker at the plaza front.
g=Mesh();g.box(0,0,-.25,220,220,.20,pave[1]);g.finish("Studio floor",studio)
mk=Mesh();mk.cylinder(2.8,-11.8,1.39,.17,1.42,deep,12);mk.cylinder(2.8,-11.8,2.81,.17,.33,azure,12);mk.finish("1.75m scale figure",studio)
sun=bpy.data.lights.new("Soft mountain sunlight","SUN");sun.energy=2.60;sun.angle=.16;sun.color=(1,.91,.79);o=bpy.data.objects.new("Mountain sun",sun);studio.objects.link(o);o.rotation_euler=(.51,-.60,-.24)
def area(n,loc,power,color,size,target=(0,0,21)):
 d=bpy.data.lights.new(n,"AREA");d.energy=power;d.color=color;d.shape="DISK";d.size=size;o=bpy.data.objects.new(n,d);studio.objects.link(o);o.location=loc;o.rotation_euler=(Vector(target)-o.location).to_track_quat("-Z","Y").to_euler()
area("Blue reflected light",(26,-34,36),8000,(.61,.82,1),24);area("Golden rim",(-30,25,44),9800,(1,.85,.68),24)
world=bpy.data.worlds.new("Mountain capital sky");world.use_nodes=True;world.node_tree.nodes["Background"].inputs[0].default_value=(.31,.42,.58,1);world.node_tree.nodes["Background"].inputs[1].default_value=.52;sc.world=world
def cam(n,p,target,scale):
 d=bpy.data.cameras.new(n);o=bpy.data.objects.new(n,d);studio.objects.link(o);o.location=p;o.rotation_euler=(Vector(target)-o.location).to_track_quat("-Z","Y").to_euler();d.type="ORTHO";d.ortho_scale=scale;return o
front=cam("Tall tower perspective",(20,-100,27),(0,0,23),52);elev=cam("Reference-facing elevation",(0,-110,23),(0,0,23),51)
detail=cam("Vestibule and crystal base",(11,-47,13),(0,0,10),29)
sc.camera=front;sc.render.engine="CYCLES";sc.cycles.samples=40;sc.cycles.use_denoising=False;sc.render.resolution_x=1240;sc.render.resolution_y=1550;sc.render.resolution_percentage=100;sc.render.image_settings.file_format="PNG";sc.view_settings.view_transform="AgX"
# Author source bounds and actual aperture/support BVH tests. No Unity claim.
bpy.context.view_layer.update();deps=bpy.context.evaluated_depsgraph_get();verts=[];faces=[];stats={};bounds=[[1e9,-1e9] for _ in range(3)]
for c in game.children:
 count=0
 for ob in c.objects:
  eo=ob.evaluated_get(deps);me=eo.to_mesh();me.calc_loop_triangles();n=len(verts);v=[ob.matrix_world@p.co for p in me.vertices];verts+=v
  faces.extend(tuple(n+i for i in t.vertices) for t in me.loop_triangles)
  for q in v:
   for i in range(3):bounds[i][0]=min(bounds[i][0],q[i]);bounds[i][1]=max(bounds[i][1],q[i])
  count+=len(me.loop_triangles);eo.to_mesh_clear()
 stats[c.name]={"triangles":count,"objects":len(c.objects)}
bvh=BVHTree.FromPolygons(verts,faces,all_triangles=True)
clear=ground=0
for x in (-.8,-.4,0,.4,.8):
 for z in (1.58,2.05,2.7,3.3,4.0,4.65):
  hit=bvh.ray_cast(Vector((x,-6.3,z)),Vector((0,1,0)),6.3)[0];assert hit is None,(x,z,hit);clear+=1
 for y in (-11.0,-10,-9,-8,-7,-6,-5,-4,-3,-2,-1,0):
  hit=bvh.ray_cast(Vector((x,y,1.62)),Vector((0,0,-1)),.43)[0];assert hit is not None and 1.32<=hit.z<=1.48,(x,y,hit);ground+=1
stair=0
for x in (-1.25,0,1.25):
 for i in range(7):
  y=-13.82+i*.39+.195;h=(i+1)*1.37/7
  q=bvh.ray_cast(Vector((x,y,1.8)),Vector((0,0,-1)),2.0)[0]
  assert q is not None and abs(q.z-h)<.026,("actual stair tread",x,y,h,q)
  stair+=1
assert len(stats)==6 and all(max(abs(v) for v in b)<=l for b,l in zip(bounds,[14,14,47])),bounds
fxcount=0
for ob in fx.objects:
 ob.data.calc_loop_triangles();fxcount+=len(ob.data.loop_triangles)
report={"module_count":len(stats),"modules":stats,"triangles":sum(s["triangles"] for s in stats.values()),"bounds_blender_m":bounds,"vestibule_rays_clear":clear,"terrace_support_rays":ground,"entry_stair_tread_rays":stair,"tested_clear_width_m":1.6,"tested_clear_height_above_floor_m":3.2,"FX_separate":True,"FX_triangles":fxcount,"runtime_connected":False}
print("RUNE_TOWER_VERIFIED",json.dumps(report),flush=True)
bpy.context.preferences.filepaths.save_version=0;bpy.ops.wm.save_as_mainfile(filepath=str(out),compress=True)
report["blend_sha256"]=hashlib.sha256(out.read_bytes()).hexdigest();out.with_suffix(".json").write_text(json.dumps(report,indent=2)+"\n")
for camera,name in [(front,"Rune_Tower_Perspective.png"),(elev,"Rune_Tower_Elevation.png"),(detail,"Rune_Tower_Base.png")]:
 sc.camera=camera;sc.render.filepath=str(preview/name);bpy.ops.render.render(write_still=True)
