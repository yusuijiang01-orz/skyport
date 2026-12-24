"""Grand Capital: original central portal landmark, using the user's approved
white stone / blue slate / gold Gothic direction. Actual geometry, not a texture.
Run blender -b -t 6 --python tools/grand-capital/build_portal.py -- <output.blend> <preview-dir>
"""
import bpy, pathlib, sys, math, random, json, hashlib, struct
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from math import sin,cos,pi,sqrt
root=pathlib.Path(__file__).resolve().parents[2];out,preview=map(lambda p:pathlib.Path(p).resolve(),sys.argv[sys.argv.index("--")+1:])
out.parent.mkdir(parents=True,exist_ok=True);preview.mkdir(parents=True,exist_ok=True);random.seed(411)
bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene;sc.name="Central Portal | 44m architectural asset"
def group(name,parent=None,asset=False):
 c=bpy.data.collections.new(name);(parent or sc.collection).children.link(c)
 if asset:c.asset_mark();c.use_fake_user=True
 return c
game=group("GAME · Portal architecture");magic=group("FX · Separate emissive geometry");preview_c=group("PREVIEW ONLY")
def linear(x):return x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4
materials=[]
def material(name,hex,rough=.56,metal=0,noise=0,emission=0):
 m=bpy.data.materials.new(name);m.use_nodes=True;rgb=[int(hex[k:k+2],16) for k in (0,2,4)];m["game_rgb"]=rgb
 c=tuple(linear(v/255) for v in rgb);bs=m.node_tree.nodes["Principled BSDF"];bs.inputs["Base Color"].default_value=(*c,1);bs.inputs["Roughness"].default_value=rough;bs.inputs["Metallic"].default_value=metal
 if noise:
  n=m.node_tree.nodes.new("ShaderNodeTexNoise");n.inputs["Scale"].default_value=4.5;n.inputs["Detail"].default_value=3;tc=m.node_tree.nodes.new("ShaderNodeTexCoord");m.node_tree.links.new(tc.outputs["Object"],n.inputs["Vector"]);r=m.node_tree.nodes.new("ShaderNodeValToRGB")
  r.color_ramp.elements[0].position=.15;r.color_ramp.elements[0].color=(*[x*(1-noise) for x in c],1)
  r.color_ramp.elements[1].position=.85;r.color_ramp.elements[1].color=(*[min(1,x*(1+noise)) for x in c],1)
  m.node_tree.links.new(n.outputs["Fac"],r.inputs[0]);m.node_tree.links.new(r.outputs[0],bs.inputs["Base Color"])
  bump=m.node_tree.nodes.new("ShaderNodeBump");bump.inputs["Strength"].default_value=.12;bump.inputs["Distance"].default_value=.045;m.node_tree.links.new(n.outputs["Fac"],bump.inputs["Height"]);m.node_tree.links.new(bump.outputs["Normal"],bs.inputs["Normal"])
 if emission:bs.inputs["Emission Color"].default_value=(*c,1);bs.inputs["Emission Strength"].default_value=emission
 m.diffuse_color=tuple(v/255 for v in rgb)+(1,);materials.append(m);return m
stone=[material("Porcelain limestone / "+str(i),h,noise=.12) for i,h in enumerate(["dadddb","cbd2d5","e5e5dc","d4d9db","dce1e2"])]
shade=material("Deep cool stone joint","8c9aa7",noise=.16);marble=material("Carved ivory","f0ede2",rough=.47,noise=.09)
slate=[material("Glazed navy slate "+str(i),h,.55,noise=.17) for i,h in enumerate(["304e6e","3c5f82","496b8b","355879","4e7492"])]
azure=material("Blue enamel inset","447fa9",.36,.18,noise=.1);deep=material("Recessed cobalt glazing","173e66",.32,.22);gold=material("Warm brushed gilding","c4a15b",.34,.62);bright=material("Polished gilt edge","e5c889",.28,.63)
crystal=material("Azure crystal facets","4eb9dc",.28,.24,emission=.85);cyan=material("Arcane cyan core","53d8ff",.25,emission=4);ice=material("White-blue rune","b7efff",.25,emission=6)
class Mesh:
 def __init__(self):self.v=[];self.f=[];self.m=[]
 def add(self,v,f,m):
  n=len(self.v);self.v.extend(v);self.f.extend(tuple(n+i for i in fa) for fa in f);self.m.extend([materials.index(m)]*len(f))
 def box(self,x,y,z,w,d,h,m):
  if min(w,d,h)<=0:return
  v=[(x+a*w/2,y+b*d/2,z+c*h/2) for c in (-1,1) for b in (-1,1) for a in (-1,1)]
  self.add(v,[(0,2,3,1),(4,5,7,6),(0,1,5,4),(2,6,7,3),(0,4,6,2),(1,3,7,5)],m)
 def extrude(self,pts,y0,y1,m):
  n=len(pts);v=[(x,y,z) for y in (y0,y1) for x,z in pts]
  self.add(v,[tuple(range(n-1,-1,-1)),tuple(range(n,2*n))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)],m)
 def lathe(self,x,y,profile,m,n=16,offset=0):
  v=[(x+r*cos(2*pi*i/n+offset),y+r*sin(2*pi*i/n+offset),z) for z,r in profile for i in range(n)]
  f=[tuple(range(n-1,-1,-1)),tuple((len(profile)-1)*n+i for i in range(n))]
  for j in range(len(profile)-1):
   for i in range(n):k=j*n+i;l=j*n+(i+1)%n;f.append((k,l,l+n,k+n))
  self.add(v,f,m)
 def cylinder(self,x,y,z,r,h,m,n=16):self.lathe(x,y,[(z,r),(z+h,r)],m,n)
 def rod(self,a,b,r,m,n=8):
  a,b=Vector(a),Vector(b);u=(b-a).normalized();ref=Vector((0,0,1)) if abs(u.z)<.9 else Vector((1,0,0));v=u.cross(ref).normalized();w=u.cross(v)
  vs=[p+r*(cos(2*pi*i/n)*v+sin(2*pi*i/n)*w) for p in (a,b) for i in range(n)]
  self.add(vs,[tuple(range(n-1,-1,-1)),tuple(range(n,2*n))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)],m)
 def torus(self,x,y,z,r,thick,m,n=64,k=8): # XZ plane
  verts=[(x+(r+thick*cos(2*pi*j/k))*cos(2*pi*i/n),y+thick*sin(2*pi*j/k),z+(r+thick*cos(2*pi*j/k))*sin(2*pi*i/n)) for i in range(n) for j in range(k)]
  faces=[(i*k+j,((i+1)%n)*k+j,((i+1)%n)*k+(j+1)%k,i*k+(j+1)%k) for i in range(n) for j in range(k)];self.add(verts,faces,m)
 def ring(self,x,y,z,r0,r1,d,m,n=64):
  v=[(x+r*cos(2*pi*i/n),y+a*d/2,z+r*sin(2*pi*i/n)) for a in (-1,1) for r in (r0,r1) for i in range(n)]
  f=[]
  for i in range(n):j=(i+1)%n;f.extend([(i,j,j+n,i+n),(i+2*n,i+3*n,j+3*n,j+2*n),(i,i+2*n,j+2*n,j),(i+n,j+n,j+3*n,i+3*n)])
  self.add(v,f,m)
 def transformed(self,other,dx=0,dy=0,dz=0,yaw=0):
  a=yaw*pi/180;n=len(self.v);self.v.extend([(dx+x*cos(a)-y*sin(a),dy+x*sin(a)+y*cos(a),dz+z) for x,y,z in other.v]);self.f.extend(tuple(n+i for i in f) for f in other.f);self.m.extend(other.m)
 def finish(self,name,parent,bevel=0.0):
  me=bpy.data.meshes.new(name);me.from_pydata(self.v,[],self.f);me.update();o=bpy.data.objects.new(name,me);parent.objects.link(o)
  for m in materials:me.materials.append(m)
  for p,i in zip(me.polygons,self.m):p.material_index=i
  if bevel:
   mod=o.modifiers.new("Stone edge light","BEVEL");mod.width=bevel;mod.segments=1;mod.limit_method="ANGLE"
  return o
def mod(name):return group(name,game,asset=True)
def profile(a,spring,center=0,n=16):
 # Pointed arch: two intersecting circular arcs, exactly mirrored at apex.
 right=[(center-a+2*a*cos(pi/3*i/n),spring+2*a*sin(pi/3*i/n)) for i in range(n+1)]
 left=[(2*center-x,z) for x,z in right]
 return right,left
def archband(m,center,y,spring,a0,a1,depth,mat,n=18,gap=.0):
 p0=profile(a0,spring,center,n);p1=profile(a1,spring,center,n)
 for si in range(2):
  left=p0[si];right=p1[si]
  for i in range(n):
   f=i+gap;g=i+1-gap
   def interp(ps,t):
    x,z=ps[i];x1,z1=ps[i+1];u=t-i;return (x+(x1-x)*u,z+(z1-z)*u)
   pts=[interp(left,f),interp(right,f),interp(right,g),interp(left,g)]
   m.extrude(pts,y-depth/2,y+depth/2,mat[i%len(mat)] if isinstance(mat,list) else mat)
def lancet(m,x,y,b,w,h,light=False):
 # layered pointed arch window, deep blue recess, central mullion, gilded lip
 a=w*.5;spring=b+h-a*sqrt(3)
 pts=[(x-a,b),(x+a,b)]+profile(a,spring,x,12)[0]+list(reversed(profile(a,spring,x,12)[1]))
 m.extrude(pts,y-.03,y+.08,deep)
 for i,(aa,bb,mat) in enumerate([(a,a+.13,marble),(a+.015,a+.055,gold)]):archband(m,x,y-.03-i*.02,spring,aa,bb,.12,mat,12)
 for s in (-1,1):
  m.box(x+s*(a+.065),y-.06,(b+spring)/2,.13,.18,spring-b,marble)
  m.box(x+s*(a+.035),y-.17,(b+spring)/2,.045,.07,spring-b,gold)
 m.box(x,y-.09,b+(h-.35)/2,.075,.08,h-.35,bright);m.box(x,y-.10,b-.035,w+.30,.30,.13,marble)
 if light:
  m.ring(x,y-.115,spring+.12,.14,.19,.05,crystal,16)
def finial(m,x,y,z,h):
 m.lathe(x,y,[(z,.22),(z+.13,.23),(z+.21,.13),(z+h*.45,.09),(z+h,.02)],gold,8)
def tower(x):
 c=mod("Tower east" if x>0 else "Tower west")
 m=Mesh();fy=1.18;# base and tapering dressed masonry
 m.lathe(x,0,[(fy,2.7),(fy+.24,2.7),(fy+.31,2.46),(fy+.61,2.46),(fy+.84,2.17),(fy+1.05,2.0)],marble,12,pi/12)
 m.lathe(x,0,[(fy+1.05,1.99),(4,1.85),(13.8,1.70),(15.8,2.08),(16.40,2.22),(17.3,2.22)],stone[1],12,pi/12)
 # Individual course blocks along the taper, with tiny recessed joints.
 n=12
 for row in range(25):
  z=2.25+row*.53
  if z>=15.3:break
  rr=1.98-.026*(z-2.25)
  if z>13.8:rr=1.70+(z-13.8)*.24
  for i in range(n):
   a=2*pi*(i+.03+(row%2)*.5)/n;b=2*pi*(i+.97+(row%2)*.5)/n
   rin=rr-.045;rout=rr+.025
   v=[(x+r*cos(j),r*sin(j),h) for h in (z,z+.50) for r in (rin,rout) for j in (a,b)]
   m.add(v,[(0,2,3,1),(4,5,7,6),(0,1,5,4),(2,6,7,3),(0,4,6,2),(1,3,7,5)],stone[(row+i*3)%5])
 # tall corner buttresses, carved blue panels and gold shaft rails
 for i in range(8):
  a=i*pi/4;ux=cos(a);uy=sin(a)
  m.rod((x+ux*2.02,uy*2.02,2.15),(x+ux*1.78,uy*1.78,14.75),.145,marble,8)
  m.rod((x+ux*2.10,uy*2.10,2.2),(x+ux*1.87,uy*1.87,14.67),.045,gold,6)
 for direction in (0,90,180,270):
  p=Mesh();lancet(p,0,-1.91,3.1,1.25,4.1,True);lancet(p,0,-1.80,11.0,1.19,3.3,True)
  for zz in (8.27,9.47):
   pts=[(0,zz+.48),(.31,zz),(0,zz-.48),(-.31,zz)]
   p.extrude(pts,-1.87,-1.78,gold);p.extrude([(x0*.71,zz+(z0-zz)*.75) for x0,z0 in pts],-1.89,-1.875,azure)
  m.transformed(p,x,0,0,direction)
 for zz,ra in [(2.0,2.13),(7.1,1.91),(14.9,2.08),(16.4,2.38),(17.05,2.45)]:
  m.lathe(x,0,[(zz-.085,ra),(zz+.085,ra)],gold,12,pi/12)
 # belfry: octagonal true masonry pillars around recessed arched glazing
 m.lathe(x,0,[(17.25,2.38),(17.6,2.4),(17.8,2.19),(20.25,2.19),(20.5,2.55)],marble,8,pi/8)
 for direction in (0,90,180,270):
  p=Mesh();lancet(p,-.61,-2.10,17.78,.72,2.20);lancet(p,.61,-2.10,17.78,.72,2.20);m.transformed(p,x,0,0,direction)
 for i in range(8):
  a=i*pi/4+pi/8;m.rod((x+2.05*cos(a),2.05*sin(a),17.52),(x+2.18*cos(a),2.18*sin(a),20.25),.19,marble)
 m.lathe(x,0,[(20.2,2.35),(20.32,2.58),(20.53,2.60),(20.70,2.69),(20.82,2.69)],gold,12,pi/12)
 m.finish("Tapered shaft · individual stone courses",c,.012)
 # Curved slate spire, real overlapping tiles. Face count intentionally bounded.
 r=Mesh();height=6.8
 def radius(u):return .17+2.58*((1-u)**1.68)
 r.lathe(x,0,[(20.82+j*height/18,radius(j/18)) for j in range(19)],slate[0],24)
 for row in range(16):
  u0=row/16;u1=min(1,(row+1.06)/16);z0=20.82+u0*height;z1=20.82+u1*height;r0=radius(u0)+.04;r1=radius(u1)+.04
  for j in range(22):
   a=2*pi*(j+.035+.5*(row%2))/22;b=2*pi*(j+.965+.5*(row%2))/22
   v=[(x+r0*cos(a),r0*sin(a),z0),(x+r0*cos(b),r0*sin(b),z0),(x+r1*cos(b),r1*sin(b),z1),(x+r1*cos(a),r1*sin(a),z1)]
   r.add(v,[(0,1,2,3)],slate[(row+j*3)%len(slate)])
 for i in range(8):
  a=i*pi/4
  for j in range(10):
   u0=j/10;u1=(j+1)/10
   r.rod((x+radius(u0)*cos(a),radius(u0)*sin(a),20.82+u0*height),(x+radius(u1)*cos(a),radius(u1)*sin(a),20.82+u1*height),.046,gold,5)
 finial(r,x,0,27.5,1.65);r.finish("Curved slate roof · individual shingles",c)
# Multi-tier terrain contact and broad steps separate from collision-free portal frame.
base=mod("Platform and 8-step approaches");m=Mesh()
m.box(0,0,.18,43.4,9.5,.36,stone[1]);m.box(0,0,.40,43.0,9.15,.12,marble);m.box(0,0,.82,41.9,8.7,.80,stone[0])
m.box(0,0,1.18,42.1,8.85,.05,marble)
for s in (-1,1):
 for i in range(8):
  zz=.15*(i+1);yy=s*(8.45-i*.53);m.box(0,yy,zz*.5,18.7,.56,zz,stone[(i+1)%5]);m.box(0,yy,zz-.018,18.8,.57,.036,marble)
 # lower wing steps with flared cheeks
 for side in (-1,1):
  for i in range(6):
   zz=.20*(i+1);yy=s*(7.8-i*.52);m.box(side*17.4,yy,zz*.5,7.6,.54,zz,stone[i%5]);m.box(side*17.4,yy,zz-.02,7.68,.55,.04,marble)
  # angled balustrade supports
  for x in (side*9.55,side*13.3,side*21.15):
   for j in range(5):
    y=s*(8.0-j*.76);h=.25+j*.16
    m.box(x,y,h+.50,.24,.24,1.0,marble)
    m.box(x,y,h+1.02,.33,.33,.11,gold)
   m.rod((x,s*8,1.02),(x,s*4.95,1.67),.16,marble)
 # decorative platform edge inlaid bronze band
 m.box(0,s*4.37,1.12,42.1,.12,.072,gold)
# Floor inlay within real central walk route, all under foot level.
for i in range(12):
 a=i*pi/6;r=2.80
 m.rod((r*cos(a),r*sin(a),1.21),(r*cos(a+pi/6),r*sin(a+pi/6),1.21),.021,gold,6)
m.finish("Stepped ivory plinth and paved ritual approach",base,.008)
# twin spires and independent wings
tower(-10.0);tower(10.0)
for sx in (-1,1):
 c=mod("Open colonnade west" if sx<0 else "Open colonnade east");m=Mesh()
 # three arched bays on each flank; open between pillars.
 for y in (-2.75,2.75):
  for j in range(4):
   x=sx*(12.9+j*2.55)
   m.lathe(x,y,[(1.2,.34),(1.35,.55),(1.63,.55),(1.78,.33),(5.24,.26),(5.40,.35),(5.53,.5)],marble,10)
   m.cylinder(x,y,5.50,.51,.12,gold,10)
  for j in range(3):
   x=sx*(14.175+j*2.55);archband(m,x,y,5.48,1.10,1.30,.42,stone,10)
  m.box(sx*16.725,y,7.63,8.2,.77,.40,marble);m.box(sx*16.725,y,7.86,8.2,.79,.12,gold)
 # blue hipped roof with gilding & subtle raised slate strips
 xx=sx*16.725
 m.extrude([(xx-4.25,7.9),(xx+4.25,7.9),(xx+4.10,8.07),(xx,10.3),(xx-4.10,8.07)],-3.2,3.2,slate[1])
 for side in (-1,1):
  for row in range(10):
   a=(row/10)*4.10;b=((row+1)/10)*4.10
   for j in range(12):
    y0=-3.19+j*.53+(row%2)*.075;y1=min(3.22,y0+.51)
    if y1<=y0:continue
    q=[(xx+side*a,y0,10.30-a*.54+.032),(xx+side*b,y0,10.30-b*.54+.032),(xx+side*b,y1,10.30-b*.54+.032),(xx+side*a,y1,10.30-a*.54+.032)]
    m.add(q,[(0,1,2,3)],slate[(row+j*2)%5])
 for y in (-3.22,3.22):
  m.rod((xx-4.25,y,7.93),(xx,y,10.34),.085,gold);m.rod((xx,y,10.34),(xx+4.25,y,7.93),.085,gold)
 for x in (xx-4.1,xx+4.1):finial(m,x,0,8.25,.70)
 m.finish("Side gallery · open bays, columns and blue roof",c,.012)
# Wide open Gothic arch, multiple stone & enamel bands, continuous clear passage.
frame=mod("Central pointed portal frame");m=Mesh()
for s in (-1,1):
 x=s*5.95
 m.box(x,0,2.05,2.35,4.05,1.7,stone[2]);m.box(x,0,2.96,2.09,3.9,.24,gold)
 m.box(x,0,5.1,2.15,3.65,4.3,stone[1]);m.box(x,0,7.34,2.39,3.8,.24,marble)
 for face in (-1,1):
  y=face*1.91
  m.box(s*5.35,y,5.12,.24,.24,4.3,marble);m.box(s*5.72,y+face*.03,5.12,.31,.21,4.25,azure)
  m.box(s*5.93,y+face*.07,5.12,.074,.16,4.25,gold);m.box(s*6.50,y,5.1,.20,.28,4.3,marble)
 # between central pilaster and tower, a solid lower walled arcade wing with narrow decorative door
 m.box(s*8.05,0,5.55,1.9,2.9,8.7,stone[1]);m.box(s*8.05,0,10.1,2.0,3.05,.34,marble)
 for face in (-1,1):
  p=Mesh();lancet(p,0,-1.56,2.0,1.22,5.6,True);m.transformed(p,s*8.05,0,0,0 if face<0 else 180)
# Stone voussoirs bear actual thickness, while per-face blue inlays and trim add complexity.
archband(m,0,0,7.46,4.90,7.1,3.52,stone,22,gap=.016)
for face in (-1,1):
 y=face*1.84
 archband(m,0,y,7.46,4.90,5.12,.24,marble,22)
 archband(m,0,y+face*.12,7.46,5.12,5.20,.13,bright,22)
 archband(m,0,y+face*.08,7.46,5.20,5.68,.16,azure,22)
 archband(m,0,y+face*.14,7.46,5.69,5.78,.10,gold,22)
 archband(m,0,y,7.46,5.78,6.44,.23,marble,22)
 archband(m,0,y+face*.17,7.46,6.46,6.54,.11,bright,22)
 archband(m,0,y,7.46,6.55,7.00,.22,slate[2],22)
 archband(m,0,y+face*.12,7.46,7.00,7.12,.12,gold,22)
# Golden crest and raised blue medallion mounted on arch crown, not floating as a collider.
for face in (-1,1):
 y=face*2.07
 pts=[(0,18.55),(-1.2,17.25),(-1.02,16.10),(0,15.41),(1.02,16.10),(1.2,17.25)]
 m.extrude(pts,y-.15,y+.15,gold)
 y0,y1=sorted((y+face*.16,y+face*.20))
 m.extrude([(x*.78,16.97+(z-16.97)*.80) for x,z in pts],y0,y1,azure)
 m.ring(0,y+face*.24,16.98,.46,.64,.10,bright,32);m.ring(0,y+face*.28,16.98,.15,.27,.06,crystal,20)
 for a in [0,pi/2,pi,3*pi/2]:
  x0=.61*cos(a);z0=16.98+.61*sin(a)
  m.rod((x0,y+face*.24,z0),(.86*cos(a),y+face*.24,16.98+.86*sin(a)),.042,bright,6)
 # small raised geometric brass and enamel inlays follow the outer arch.
 for section in profile(6.13,7.46,0,16):
  for i in range(2,15,2):
   x0,z0=section[i];pts2=[(x0,z0+.19),(x0+.16,z0),(x0,z0-.19),(x0-.16,z0)]
   y0,y1=sorted((face*1.99,face*2.035));m.extrude(pts2,y0,y1,gold)
   m.extrude([(x0+(xx-x0)*.55,z0+(zz-z0)*.55) for xx,zz in pts2],*sorted((face*2.04,face*2.06)),azure)
for s in (-1,1):
 for j in range(5):
  a=(j+1)*pi/18;xx=s*(-7.1+14.2*cos(a));zz=7.46+14.2*sin(a)
  if abs(xx)<6.8:m.extrude([(xx-.10,zz),(xx+.12,zz),(xx+s*.20,zz+.73)],-.3,.3,gold)
m.finish("Architectural frame · real voussoirs and layered trims",frame,.012)
# Celestial ring sits above the arch. Kept in editable geometry plus separate VFX.
halo_c=mod("Astrolabe crown");m=Mesh();y=0;z=22.10
m.ring(0,y,z,3.35,3.65,.36,gold,72);m.ring(0,y-.14,z,3.58,3.68,.15,bright,72)
m.ring(0,y,z,2.86,2.97,.23,gold,64)
for i in range(12):
 a=i*pi/6;px=3.48*cos(a);pz=z+3.48*sin(a)
 m.rod((2.92*cos(a),y,z+2.92*sin(a)),(px,y,pz),.046,gold,6)
 # pointed cardinal glyphs and tiny ornaments
 if i%3==0:
  u=(cos(a),sin(a));v=(-u[1],u[0]);points=[(u[0]*4.15,z+u[1]*4.15),(px+v[0]*.38,pz+v[1]*.38),(u[0]*3.1,z+u[1]*3.1),(px-v[0]*.38,pz-v[1]*.38)]
  m.extrude(points,-.16,.16,bright)
 else:m.cylinder(px,y,pz-.08,.105,.16,azure,8)
# Curved stone/gold mounting arms from arch apex to halo, attaching the sculpture.
for s in (-1,1):
 m.rod((s*.9,0,18.3),(s*1.95,0,19.18),.18,gold,12);m.rod((s*1.95,0,19.18),(s*2.6,0,20.05),.10,bright,10)
m.finish("Bronze celestial ring and cardinal ornaments",halo_c)
# Separate game FX mesh (emissive in preview, shader work required for future Unity).
f=Mesh()
for y in (-.21,.21):
 f.torus(0,y,22.1,3.03,.075,cyan,80,6);f.torus(0,y,22.1,2.75,.039,ice,72,6)
 for i in range(16):
  a=i*pi/8;px=2.95*cos(a);pz=22.1+2.95*sin(a)
  f.rod((px-.12*sin(a),y,pz+.12*cos(a)),(px+.12*cos(a),y,pz+.12*sin(a)),.025,ice,5)
# Radiant crystal in suspended ring: real facets.
f.lathe(0,0,[(21.25,.02),(21.80,.46),(22.25,.59),(22.98,.02)],crystal,8)
# Glow along the actual open passage edges, not a blocking wall.
for face in (-1,1):
 y=face*2.05
 archband(f,0,y,7.46,5.27,5.34,.065,cyan,24)
 for s in (-1,1):f.box(s*5.30,y,5.1,.055,.05,4.3,cyan)
# Thin orbital traces around the open middle, kept outside central floor passage.
# Two thin flowing arcane currents, a continuous luminous form instead of
# a dotted UI placeholder. No solid barrier across the opening.
for phase in (0,pi):
 def swirl(t):
  r=.30+.68*t;a=phase+2*pi*1.45*t
  return (4.05*r*cos(a),-.13+.15*sin(a),8.30+5.10*r*sin(a))
 for i in range(84):
  t=i/84;u=(i+1)/84
  f.rod(swirl(t),swirl(u),.017+.032*t,cyan if t>.18 else ice,5)
for i in range(12):
 a=2*pi*i/12
 f.lathe(3.92*cos(a),-.12,[(8.25+4.95*sin(a)-.055,.015),(8.25+4.95*sin(a),.060),(8.25+4.95*sin(a)+.055,.015)],ice,6)
f.finish("Arcane rings, crystalline center, rune traces",magic)
# Pale plaza studio ground and a simple existing human-scale marker, not part of asset.
studio_mat=material("Studio stone","a3afb5",noise=.08);gm=Mesh();gm.box(0,0,-.10,200,200,.18,studio_mat);gm.finish("Preview ground",preview_c)
# Human scale mannequin (1.80m), posed in front of central stairs.
mm=Mesh();mm.cylinder(0,-11,0,.19,1.34,deep,10);mm.cylinder(0,-11,1.34,.18,.35,azure,10);mm.finish("1.69m scale mannequin",preview_c)
def area(n,p,power,c,size,target=(0,0,12)):
 d=bpy.data.lights.new(n,"AREA");d.energy=power;d.color=c;d.shape="DISK";d.size=size;o=bpy.data.objects.new(n,d);preview_c.objects.link(o);o.location=p;o.rotation_euler=(Vector(target)-o.location).to_track_quat("-Z","Y").to_euler()
sun=bpy.data.lights.new("Soft afternoon","SUN");sun.energy=2.0;sun.angle=.11;sun.color=(1,.90,.78);o=bpy.data.objects.new("Soft afternoon",sun);preview_c.objects.link(o);o.rotation_euler=(.46,-.58,-.35)
area("Azure fill",(35,-36,32),10500,(.65,.84,1),35);area("Warm rim",(-25,25,31),14500,(1,.85,.65),30)
world=bpy.data.worlds.new("Grand capital sky");world.use_nodes=True;world.node_tree.nodes["Background"].inputs[0].default_value=(.33,.44,.55,1);world.node_tree.nodes["Background"].inputs[1].default_value=.58;sc.world=world
def cam(name,loc,at,ortho):
 d=bpy.data.cameras.new(name);o=bpy.data.objects.new(name,d);preview_c.objects.link(o);o.location=loc;o.rotation_euler=(Vector(at)-o.location).to_track_quat("-Z","Y").to_euler();d.type="ORTHO";d.ortho_scale=ortho;return o
front=cam("Architecture perspective",(25,-70,23),(0,0,14),52);elev=cam("Front elevation",(0,-70,15),(0,0,15),48)
# Small luminous halo, rendered from emissive geometry with Blender compositor.
sc.use_nodes=True;nodes=sc.node_tree.nodes;nodes.clear();rl=nodes.new("CompositorNodeRLayers");glow=nodes.new("CompositorNodeGlare");glow.glare_type="FOG_GLOW";glow.quality="HIGH";glow.threshold=1.5;glow.size=8;co=nodes.new("CompositorNodeComposite");sc.node_tree.links.new(rl.outputs["Image"],glow.inputs["Image"]);sc.node_tree.links.new(glow.outputs["Image"],co.inputs["Image"])
sc.camera=front;sc.render.engine="CYCLES";sc.cycles.samples=36;sc.cycles.use_denoising=False;sc.render.resolution_x=1800;sc.render.resolution_y=1400;sc.render.resolution_percentage=100;sc.view_settings.view_transform="AgX";sc.render.image_settings.file_format="PNG"
# Actual geometry checks, per module static mesh budget and no blockage across
# the human-size lower aperture. Exclude platform/floor and non-collider FX.
bpy.context.view_layer.update();deps=bpy.context.evaluated_depsgraph_get();statistics={};room_v=[];room_f=[];all_bounds=[[1e9,-1e9] for _ in range(3)]
for c in game.children:
 v=[];idx=[];lookup={};raw_v=[];raw_f=[]
 for ob in c.objects:
  e=ob.evaluated_get(deps);mesh=e.to_mesh();mesh.calc_loop_triangles();normal=ob.matrix_world.to_3x3().inverted().transposed();n0=len(raw_v);raw_v.extend([ob.matrix_world@a.co for a in mesh.vertices])
  for t in mesh.loop_triangles:
   rgb=tuple(int(a) for a in mesh.materials[t.material_index]["game_rgb"])
   raw_f.append(tuple(n0+i for i in t.vertices))
   for li in (t.loops[0],t.loops[2],t.loops[1]):
    p=ob.matrix_world@mesh.vertices[mesh.loops[li].vertex_index].co;n=(normal@mesh.corner_normals[li].vector).normalized()
    for j in range(3):all_bounds[j][0]=min(all_bounds[j][0],p[j]);all_bounds[j][1]=max(all_bounds[j][1],p[j])
    key=(p.x,p.z,p.y,n.x,n.z,n.y,*rgb,255)
    if key not in lookup:lookup[key]=len(v);v.append(key)
    idx.append(lookup[key])
  e.to_mesh_clear()
 assert len(v)<65535,(c.name,len(v))
 statistics[c.name]={"triangle_count":len(idx)//3,"vertices":len(v),"objects":len(c.objects)}
 # Bake actual SKF1 in temporary preview folder, not yet shipped to Unity.
 path=preview/("portal-"+str(len(statistics))+".bytes")
 with path.open("wb") as file:
  file.write(struct.pack("<4sII",b"SKF1",len(v),len(idx)))
  for k in v:file.write(struct.pack("<6f4B",*k))
  file.write(struct.pack("<"+"I"*len(idx),*idx))
 assert path.stat().st_size==12+len(v)*28+len(idx)*4
 if c.name!="Platform and 8-step approaches":
  n=len(room_v);room_v+=raw_v;room_f.extend(tuple(n+i for i in t) for t in raw_f)
bvh=BVHTree.FromPolygons(room_v,room_f,all_triangles=True);checks=0
for x in [-4,-3,-2,-1,0,1,2,3,4]:
 for z in [1.30,1.80,2.4,3.0,4.0,5.0,6.0]:
  hit=bvh.ray_cast(Vector((x,-10,z)),Vector((0,1,0)),20)[0];assert hit is None,(x,z,hit);checks+=1
assert max(abs(i) for i in all_bounds[0])<=22 and max(abs(i) for i in all_bounds[1])<=9 and max(all_bounds[2])<=30,(all_bounds,)
# Test no degenerate/NaN world bounds and actual source geometry exceeds rudimentary box complexity.
assert sum(v["triangle_count"] for v in statistics.values())>20000
stats={"source":"Central portal original authored mesh","module_count":len(statistics),"modules":statistics,"triangle_count":sum(v["triangle_count"] for v in statistics.values()),"bounds_blender_m":all_bounds,"passage_rays_clear":checks,"FX_separate":True,"runtime_connected":False}
print("PORTAL_VERIFIED",json.dumps(stats),flush=True)
bpy.context.preferences.filepaths.save_version=0;bpy.ops.wm.save_as_mainfile(filepath=str(out),compress=True)
stats["blend_sha256"]=hashlib.sha256(out.read_bytes()).hexdigest()
out.with_suffix(".json").write_text(json.dumps(stats,indent=2)+"\n")
for camera,name in [(front,"Grand_Portal_Perspective.png"),(elev,"Grand_Portal_Elevation.png")]:
 sc.camera=camera;sc.render.filepath=str(preview/name);bpy.ops.render.render(write_still=True)
