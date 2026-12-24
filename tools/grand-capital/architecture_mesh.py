"""Shared original Grand Capital geometry and material primitives. Import after resetting scene; no render or write on import."""
import bpy
from mathutils import Vector
from math import sin,cos,pi,sqrt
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
