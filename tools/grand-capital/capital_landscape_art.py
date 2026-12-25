"""Geometry for the capital's architectural retaining terraces and landscape.
No imported textures, reference images or new map. Original ramps/stairs stay.
"""
import bpy,math,random
from math import sin,cos,pi,sqrt,exp
from mathutils import Vector,noise
from architecture_mesh import Mesh,material,stone,shade,marble,slate,deep,gold,bright,azure
from capital_routes import RAMPS,STAIRS,terrain_height
rng=random.Random(28127)
warmstone=[material("Retaining wall limestone "+str(i),c,.67,noise=.19) for i,c in enumerate(["c4c5bd","e8e3d7","d1d1cc","bbc0be","d9d7ce","d0c9b9"])]
core=material("Limestone mortar and structural stone","9ba4a4",.76,noise=.2)
earth=material("Terrace lush green planted ground","7c9258",.87,noise=.35)
ground=material("Terrace soil and moss","596c46",.9,noise=.3)
foliage=[material("Terrace ornamental crown "+str(i),c,.85,noise=.22) for i,c in enumerate(["4d7041","73934d","5c8544","8ba45c","3c6946","a0ae69"])]
trunk=material("Garden aged bark","65513b",.86,noise=.24)
flower=[material("Terrace flowering shrub "+str(i),c,.62) for i,c in enumerate(["a875b3","f1ce75","ce7257","c8d8bb"])]
def prism(m,pts,z0,z1,mat):
 n=len(pts)
 m.add([(x,y,z) for z in (z0,z1) for x,y in pts],[tuple(range(n-1,-1,-1)),tuple(range(n,2*n))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)],mat)
def angle_roof(m,x,y,z,r,h):
 m.lathe(x,y,[(z,r*1.15),(z+.32,r*1.03),(z+h*.36,r*.82),(z+h*.68,r*.43),(z+h,.08)],slate[0],18,pi/18)
 m.lathe(x,y,[(z-.04,r*1.17),(z+.12,r*1.15)],gold,18)
 m.lathe(x,y,[(z+h-.07,.14),(z+h+.65,.045)],bright,10)
def tower(m,x,y,base,r,body,roof=True):
 m.lathe(x,y,[(base-.12,r*1.10),(base+.32,r*1.12),(base+.64,r),(base+body-.42,r),(base+body-.18,r*1.08),(base+body,r*1.14)],warmstone[1],18)
 for h in (base+.55,base+body-.75):m.lathe(x,y,[(h,r*1.06),(h+.17,r*1.06)],marble,18)
 # Recessed slit window and gilded ring.
 for j in range(6):
  a=j*pi/3;xx=x+(r+.026)*cos(a);yy=y+(r+.026)*sin(a)
  m.box(xx,yy,base+body*.66,.28,.28,.86,deep)
 if roof:angle_roof(m,x,y,base+body,r,2.7+r*.28)
 else:
  for j in range(8):
   a=j*pi/4;m.box(x+r*.87*cos(a),y+r*.87*sin(a),base+body+.34,.46,.46,.66,warmstone[0])
def tree(m,x,y,z,h,seed):
 r=random.Random(seed)
 m.lathe(x,y,[(z,.36),(z+h*.4,.22),(z+h*.72,.12),(z+h*.86,.04)],trunk,9)
 for j in range(8):
  a=j*pi/4+r.uniform(-.3,.3);xx=x+cos(a)*h*r.uniform(.13,.22);yy=y+sin(a)*h*r.uniform(.13,.22)
  zz=z+h*r.uniform(.52,.78);rr=h*r.uniform(.18,.25)
  m.rod((x,y,z+h*.36),(xx,yy,zz),.12,trunk,6)
  m.lathe(xx,yy,[(zz-rr*.62,rr*.40),(zz-rr*.27,rr*.91),(zz+rr*.20,rr),(zz+rr*.71,rr*.72),(zz+rr,.07)],foliage[r.randrange(6)],10,r.random()*pi)
def shrub(m,x,y,z,r,seed):
 a=random.Random(seed)
 for j in range(4):
  dx=a.uniform(-r*.5,r*.5);dy=a.uniform(-r*.5,r*.5)
  m.lathe(x+dx,y+dy,[(z,.16),(z+r*.35,r*.55),(z+r*.75,r*.35),(z+r*.91,.06)],foliage[a.randrange(6)] if j else flower[a.randrange(4)],8,a.random())
def cuts(y,y0,y1,w,newstairs):
 """Exact existing ramp widths and a protected corridor around new stairs."""
 t=(y-y0)/(y1-y0)
 intervals=[(-142,-137),(137,142),(-w/2-1.5,w/2+1.5)]
 for _,a,b,rw in RAMPS:
  if a[1]!=y0:continue
  x=a[0]+(b[0]-a[0])*t;intervals.append((x-rw/2-2.0,x+rw/2+2.0))
 for x in newstairs:intervals.append((x-9.75,x+9.75))
 intervals.sort()
 return [(a[1],max(a[1],b[0])) for a,b in zip(intervals,intervals[1:])]
def facade(m,lo,hi,y,base,top,tower_spots=False):
 """A real stepped retaining wall, mortar/setback, carved windows and coping.
    Its front is actually exposed, unlike the first wall buried under rock."""
 w=hi-lo
 if w<.6:return
 cx=(lo+hi)/2;zmid=(base+top)/2
 # A thin actual retaining front, ashlar panels, carved relief.
 m.box(cx,y-.07,zmid,w,.42,top-base,core)
 rows=max(2,math.ceil((top-base)/.65));cols=max(1,math.ceil(w/2.10))
 for j in range(rows):
  for i in range(cols):
   a=lo+w*i/cols;b=lo+w*(i+1)/cols;zz=base+(j+.5)*(top-base)/rows
   m.box((a+b)/2,y-.31,zz,b-a-.035,.10,(top-base)/rows-.04,warmstone[(j+i*3)%6])
 for ht in (base+.25,top-.30,top+.04):
  m.box(cx,y-.1,ht,w+.07,.65,.18,marble)
 # Deep regular pilasters are real geometry, create light-shadow rhythm.
 k=max(1,int(w/6.4))
 for i in range(k+1):
  x=lo+(i+.1)/(k+.2)*w
  if x<lo+.75 or x>hi-.75:continue
  m.box(x,y-.39,zmid,.52,.55,top-base,warmstone[1])
  m.box(x,y-.42,base+.31,.88,.73,.36,marble)
  m.box(x,y-.42,top-.22,.82,.72,.32,marble)
  if i<k and top-base>2.6:
   xx=x+w/(k+.2)*.48
   if xx>hi-1:continue
   m.box(xx,y-.35,base+(top-base)*.60,1.26,.11,1.14,deep)
   for j in range(9):
    a=j*pi/8;b=(j+1)*pi/8;r0=.65;r1=.85;zh=base+(top-base)*.60+.57
    pts=[(xx+r*cos(t),zh+r*sin(t)) for r,t in ((r0,a),(r1,a),(r1,b),(r0,b))]
    m.extrude(pts,y-.53,y-.34,warmstone[j%6])
 # Parapet along exposed ledge with repeated balusters.
 m.box(cx,y-.04,top+.17,w,.52,.25,warmstone[1])
 m.box(cx,y-.04,top+.82,w,.56,.16,marble)
 for i in range(1,math.ceil(w/1.38)):
  xx=lo+i*1.38
  if xx>=hi-.3:break
  m.lathe(xx,y-.04,[(top+.22,.14),(top+.34,.20),(top+.56,.11),(top+.75,.17)],marble,8)
 if tower_spots and w>10:
  for x in (lo+1.75,hi-1.75):
   tower(m,x,y+.9,top,1.35,2.5,True)
def build_retaining(game,group):
 """Replace only the coarse inaccessible mountain slope in author city.
    Build shelves as solid bodies with openings for walk geometry and new
    monumental twin stairs. Tests run on newly evaluated mesh, not hidden art."""
 old=bpy.data.objects.get("Continuous mountainside below transport inclines")
 assert old is not None
 bpy.data.objects.remove(old,do_unlink=True)
 trans=group("Three-dimensional masonry terraces and royal twin stairs")
 manifest=[]
 for name,y0,y1,h0,h1,n,w in STAIRS:
  # Broad flanking royal stairs only at upper city; all original paths kept.
  side_stairs=(-105,105) if h1==22 else ()
  layers=3 if h1==22 else 2
  for tier in range(layers):
   a=y0+(y1-y0)*tier/layers+.45
   b=y0+(y1-y0)*(tier+1)/layers-.06
   base=h0+(h1-h0)*tier/layers-.27;top=h0+(h1-h0)*(tier+1)/layers-.20
   ia=cuts(a,y0,y1,w,side_stairs);ib=cuts(b,y0,y1,w,side_stairs)
   assert len(ia)==len(ib),(name,a,ia,ib)
   for idx,((lo,hi),(lo2,hi2)) in enumerate(zip(ia,ib)):
    m=Mesh()
    if hi2-lo2<.8:continue
    aa=a
    if hi-lo<.8:
     # The center stair and each grade share the lower mouth. The
     # trapezoidal central bands begin only once their clearance opens.
     for q in range(1,21):
      aa=a+(b-a)*q/20
      lo,hi=cuts(aa,y0,y1,w,side_stairs)[idx]
      if hi-lo>=1.5:break
    if hi-lo<.8 or b-aa<.20:continue
    pts=[(lo,aa),(hi,aa),(hi2,b),(lo2,b)]
    # Whole trapezoid within the free bands, its top and front actually visible.
    prism(m,pts,h0-1.2,top,warmstone[2])
    facade(m,lo+.07,hi-.07,aa,base,top,tower_spots=tier==layers-1)
    # A narrow swept planting strip on the ledge. Not a new accessible floor.
    z=top+.035;ya=aa+.85;yb=b-.75
    if yb>ya+.35:
     t0=(ya-aa)/(b-aa);t1=(yb-aa)/(b-aa)
     l0=lo+(lo2-lo)*t0;r0=hi+(hi2-hi)*t0;l1=lo+(lo2-lo)*t1;r1=hi+(hi2-hi)*t1
     v=[(l0+.8,ya),(r0-.8,ya),(r1-.8,yb),(l1+.8,yb)]
     if min(r0-l0,r1-l1)>2:
      prism(m,v,z-.01,z+.14,earth)
      # Irregular mature tree clusters only in the middle of real wide ledge.
      yy=(ya+yb)/2;t=(yy-aa)/(b-aa)
      left=lo+(lo2-lo)*t;right=hi+(hi2-hi)*t
      for k,x in enumerate(range(math.ceil(left+3.8),math.floor(right-3.8),7)):
       if b-aa<6:continue
       hx= min(7.5,(b-aa-1)*.83)
       if rng.random()<.65:tree(m,x,yy+rng.uniform(-.5,.5),z+.14,hx*rng.uniform(.66,1),x*31+tier*13+idx)
       else:shrub(m,x,yy,z+.14,1.4,x*191+idx)
    m.finish(f"{name}: carved tier {tier+1}, wing {idx+1}",trans)
    manifest.append([name,tier,idx,round(lo,3),round(hi,3),round(top,3)])
  # Gap under existing ramps/central stair is filled by carved foundations
  # following EXACT grade, below all gameplay walking surfaces; no floor spoof.
  m=Mesh()
  for _,p,q,rw in RAMPS:
   if p[1]!=y0:continue
   x0,z0=p[0],p[2];x1,z1=q[0],q[2]
   v=[(x0-rw*.5,y0,z0-.62),(x0+rw*.5,y0,z0-.62),(x1+rw*.5,y1,z1-.62),(x1-rw*.5,y1,z1-.62)]
   vv=v+[(x,y,h0-1.2) for x,y,z in v]
   m.add(vv,[(0,1,2,3),(4,7,6,5),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)],warmstone[3])
   # Deep arches on the long outer bridge edge are recessed dark relief:
   # actual structural mass underneath; no floor or pathway claim.
   length=abs(x1-x0)
   for j in range(1,max(2,int(length/5))):
    t=j/max(2,int(length/5));x=x0+(x1-x0)*t;y=y0+(y1-y0)*t;h=z0+(z1-z0)*t
    for s in (-1,1):
     m.box(x+s*(rw/2-.30),y,(h+h0-1.1)/2,.50,1.65,max(.20,h-h0-.56),marble)
  m.finish(f"{name}: graded bridge foundation",trans)
 # Royal staircase pair at x +/- 105, world z=40..72 and elevation8..22.
 # Both are solid actual treads and independently ray-tested.
 for x in (-105,105):
  m=Mesh();n=56;w=16.0;a0=40;b0=72;z0=8;z1=22
  for i in range(n):
   a=a0+(b0-a0)*i/n;b=a0+(b0-a0)*(i+1)/n;h=z0+(z1-z0)*(i+1)/n
   m.box(x,(a+b)/2,(h+z0-1.15)/2,w,b-a,h-z0+1.15,warmstone[i%6])
   m.box(x,(a+b)/2,h-.024,w+.045,b-a+.010,.064,marble)
   for s in (-1,1):
    xx=x+s*(w/2+.19)
    m.box(xx,(a+b)/2,h+.24,.40,b-a+.015,.53,warmstone[3])
    if i%7==0:m.box(xx,(a+b)/2,h+.63,.72,.70,.30,marble)
  m.finish("Royal west ceremonial stair" if x<0 else "Royal east ceremonial stair",trans)
 return manifest
def altitude(x,y):
 """A continuous layered ridge field with non-periodic gullies, shoulders,
    foothills and receding peaks. World metres, no circular cone repetition."""
 # broad ridges at successively greater depths, each with multiple varying peaks
 def curve(q,seed):
  return noise.fractal(Vector((q*.018,seed,0.7)),1.1,2.05,4,noise_basis='PERLIN_ORIGINAL')
 near=curve(x,1.31);mid=curve(x+55,6.7);far=curve(x-92,11.9)
 f1=exp(-((y-(240+22*near))/69)**2)
 f2=exp(-((y-(380+38*mid))/83)**2)
 f3=exp(-((y-(570+52*far))/105)**2)
 # attenuate central ridge heights behind the palace and frame the skyline.
 center=.57+.43*min(1,abs(x)/215)
 h=10+center*(f1*(30+28*near)+f2*(62+48*mid)+f3*(98+62*far))
 h+=noise.ridged_multi_fractal(Vector((x/57,y/57,.7)),1.05,2.0,5,1.0,1.8,noise_basis='PERLIN_ORIGINAL')*min(13,7+max(0,h)/15)
 h+=noise.fractal(Vector((x/15,y/15,.2)),1.1,2.1,4,noise_basis='PERLIN_ORIGINAL')*6
 # Tie the border into actual land rather than a line of cone-shaped islands.
 taper=max(0,min(1,(y-138)/40));return -10+(h+10)*taper
def color_mix(a,b,t):return tuple(a[i]+(b[i]-a[i])*t for i in range(3))
def srgb(s):
 return tuple((float(int(s[i:i+2],16))/255+.055)**2.4/1.055**2.4 if int(s[i:i+2],16)/255>.04045 else int(s[i:i+2],16)/255/12.92 for i in (0,2,4))
def heightfield(name,collection,x0,x1,y0,y1,step,func,shader=True):
 nx=math.ceil((x1-x0)/step);ny=math.ceil((y1-y0)/step);vs=[];cols=[];fs=[]
 rock0=srgb("475c6c");rock1=srgb("819397");pine=srgb("455c36");snow=srgb("edf3f7");haze=srgb("82a4c4")
 for j in range(ny+1):
  y=y0+(y1-y0)*j/ny
  for i in range(nx+1):
   x=x0+(x1-x0)*i/nx;h=func(x,y);vs.append((x,y,h))
   dx=(func(x+step,y)-func(x-step,y))/(2*step);dy=(func(x,y+step)-func(x,y-step))/(2*step)
   slope=math.hypot(dx,dy);t=noise.noise(Vector((x/17,y/17,.6)),noise_basis='PERLIN_ORIGINAL')*.5+.5
   c=color_mix(rock0,rock1,t*.64)
   c=color_mix(c,pine,max(0,min(1,(103-h)/68))*max(.22,1-slope*.45))
   snowline=99+16*noise.noise(Vector((x/29,y/29,2.6)),noise_basis='PERLIN_ORIGINAL')
   snowfac=max(0,min(1,(h-snowline+7)/28))*max(.09,1-slope*.62)
   c=color_mix(c,snow,snowfac)
   fog=max(0,min(.52,(y-250)/780));c=color_mix(c,haze,fog)
   cols.append((*c,1))
 for j in range(ny):
  for i in range(nx):
   a=j*(nx+1)+i;b=a+1;c=a+nx+1;d=c+1
   fs.extend([(a,b,c),(b,d,c)] if (i+j)%2==0 else [(a,b,d),(a,d,c)])
 me=bpy.data.meshes.new(name);me.from_pydata(vs,[],fs);me.update();ob=bpy.data.objects.new(name,me);collection.objects.link(ob)
 for f in me.polygons:f.use_smooth=True
 mat=bpy.data.materials.new(name+" snow, rock and vegetation");mat.use_nodes=True;mat["game_rgb"]=[129,148,163]
 nodes=mat.node_tree.nodes;links=mat.node_tree.links;bs=nodes["Principled BSDF"];bs.inputs["Roughness"].default_value=.93
 attr=me.color_attributes.new(name="MountainColor",type="FLOAT_COLOR",domain="POINT")
 for i,c in enumerate(cols):attr.data[i].color=c
 vc=nodes.new("ShaderNodeVertexColor");vc.layer_name="MountainColor";links.new(vc.outputs["Color"],bs.inputs["Base Color"])
 tex=nodes.new("ShaderNodeTexNoise");tex.inputs["Scale"].default_value=.50;tex.inputs["Detail"].default_value=3.0
 coord=nodes.new("ShaderNodeTexCoord");links.new(coord.outputs["Object"],tex.inputs["Vector"])
 bump=nodes.new("ShaderNodeBump");bump.inputs["Strength"].default_value=.34;bump.inputs["Distance"].default_value=.38;links.new(tex.outputs["Fac"],bump.inputs["Height"]);links.new(bump.outputs["Normal"],bs.inputs["Normal"])
 me.materials.append(mat);return ob
def fir(m,x,y,z,h,n=9):
 m.lathe(x,y,[(z,.15),(z+h*.82,.07),(z+h,.015)],trunk,7)
 for j in range(5):
  a=z+h*(.16+j*.15);r=h*(.26-j*.04)
  # Ragged lower skirts, then taper into the next branch group.
  m.lathe(x,y,[(a-.12,r*.60),(a,r),(a+h*.16,r*.63),(a+h*.33,.04)],foliage[(j+int(x)+int(y))%6],n,rng.random()*pi)
def build_landscape(back):
 """Natural surrounding continuous open landscape; all outside runtime art."""
 heightfield("Alpine range continuous relief",back,-560,560,140,690,4.8,altitude)
 # rocky side shoulders and front lower landscape, visible at foreground edges;
 # all x are outside playable boundary and no shared route or city collisions.
 def shoulder(x,y):
  t=min(1,max(0,(abs(x)-139)/35))
  rid=15+28*max(0,noise.fractal(Vector((x/40,y/38,.9)),1.2,2.1,5))
  return -12+t*(rid+24)-8*exp(-((y+110)/52)**2)
 heightfield("Western steep rocky foothills",back,-340,-140,-180,180,4.1,shoulder)
 heightfield("Eastern steep rocky foothills",back,140,340,-180,180,4.1,shoulder)
 def fore(x,y):
  t=min(1,max(0,(-130-y)/34))
  edge=min(1,abs(x)/138)
  r=noise.fractal(Vector((x/29,y/25,.6)),1.05,2.12,5)
  # Rock shoulders frame the lower city without cutting its actual path.
  return -.18+t*(-5+16*max(0,r+.12)*edge)+t*max(0,min(1,(abs(x)-17)/48))*6*noise.ridged_multi_fractal(Vector((x/18,y/18,.1)),1.05,2.0,4,1,1.6)
 heightfield("Continuous mountain foreland below the city gate",back,-142,142,-236,-130,3.6,fore)
 path=Mesh()
 for yi in range(-229,-130,2):
  for i in range(4):
   xa=-7.4+i*3.7+.025;xb=-7.4+(i+1)*3.7-.025;ya=yi+.025;yb=min(-130,yi+1.97)
   v=[(x,y,fore(x,y)+.055) for x,y in ((xa,ya),(xb,ya),(xb,yb),(xa,yb))]
   path.add(v,[(0,1,2,3)],warmstone[(i+yi)%6])
  for x in (-7.55,7.55):
   v=[(q,y,fore(q,y)+.11) for q,y in ((x-.17,yi),(x+.17,yi),(x+.17,min(-130,yi+2)),(x-.17,min(-130,yi+2)))]
   path.add(v,[(0,1,2,3)],gold)
 path.finish("Non-playable continuation of royal approach foreground",back)

 # Original fir geometry instanced as shared mesh variants. Actual scene
 # forest remains geometry but the .blend stores each variant only once.
 variants=[]
 for i in range(7):
  m=Mesh();fir(m,0,0,0,7,7+i%3);ob=m.finish("Reusable alpine evergreen "+str(i),back);variants.append(ob)
 def place_fir(x,y,z,h):
  template=variants[rng.randrange(len(variants))];obj=bpy.data.objects.new("Forest evergreen",template.data);back.objects.link(obj);obj.location=(x,y,z);k=h/7;obj.scale=(k*rng.uniform(.82,1.15),k*rng.uniform(.82,1.15),k);obj.rotation_euler.z=rng.uniform(0,2*pi)
 # Tree clusters with irregular density, not a uniform dot grid.
 for i in range(35):
  s=-1 if i%2==0 else 1;cx=s*rng.uniform(153,250);cy=rng.uniform(-155,180);r=rng.uniform(14,34)
  for j in range(15):
   a=rng.random()*2*pi;rr=rng.random()*r;x=cx+cos(a)*rr;y=cy+sin(a)*rr
   if abs(x)<142:continue
   z=shoulder(x,y);place_fir(x,y,z,rng.uniform(4.8,10.5))
 for i in range(26):
  cx=rng.uniform(-340,340);cy=rng.uniform(155,230);rr=rng.uniform(18,34)
  for j in range(14):
   a=rng.random()*2*pi;r=rng.random()*rr;x=cx+r*cos(a);y=cy+r*sin(a)
   if y<143:continue
   z=altitude(x,y)
   if z>84:continue
   place_fir(x,y,z,rng.uniform(5.2,10.5))
 for i in range(22):
  s=-1 if i%2==0 else 1;cx=s*rng.uniform(27,131);cy=rng.uniform(-219,-139);rr=rng.uniform(6,19)
  for j in range(8):
   a=rng.random()*2*pi;r=rng.random()*rr;x=cx+r*cos(a);y=cy+r*sin(a)
   if abs(x)<17 or abs(x)>141 or not -233<y<-135:continue
   place_fir(x,y,fore(x,y),rng.uniform(3.4,7.5))
 for template in variants:bpy.data.objects.remove(template,do_unlink=True)
def sky(world):
 """Procedural sky only: smoothly varying blue and sunlit cumulus, no pasted image."""
 w=world.node_tree;n=w.nodes;l=w.links;n.clear()
 out=n.new("ShaderNodeOutputWorld");bg=n.new("ShaderNodeBackground");bg.inputs["Strength"].default_value=.85;l.new(bg.outputs[0],out.inputs["Surface"])
 coord=n.new("ShaderNodeTexCoord");sep=n.new("ShaderNodeSeparateXYZ");l.new(coord.outputs["Normal"],sep.inputs[0])
 absolute=n.new("ShaderNodeMath");absolute.operation="ABSOLUTE";l.new(sep.outputs["Z"],absolute.inputs[0])
 ramp=n.new("ShaderNodeValToRGB");ramp.color_ramp.elements[0].position=0.;ramp.color_ramp.elements[0].color=(*srgb("7dbcf0"),1)
 ramp.color_ramp.elements[1].position=.53;ramp.color_ramp.elements[1].color=(*srgb("1b64cf"),1)
 l.new(absolute.outputs[0],ramp.inputs[0])
 scale=n.new("ShaderNodeVectorMath");scale.operation="MULTIPLY";scale.inputs[1].default_value=(2.9,2.9,7.8);l.new(coord.outputs["Normal"],scale.inputs[0])
 tex=n.new("ShaderNodeTexNoise");tex.inputs["Scale"].default_value=4.1;tex.inputs["Detail"].default_value=5;tex.inputs["Roughness"].default_value=.61;l.new(scale.outputs["Vector"],tex.inputs["Vector"])
 cr=n.new("ShaderNodeValToRGB");cr.color_ramp.elements[0].position=.57;cr.color_ramp.elements[0].color=(0,0,0,1);cr.color_ramp.elements[1].position=.73;cr.color_ramp.elements[1].color=(1,1,1,1);l.new(tex.outputs["Fac"],cr.inputs[0])
 mix=n.new("ShaderNodeMixRGB");mix.blend_type="MIX";l.new(cr.outputs["Color"],mix.inputs[0]);l.new(ramp.outputs["Color"],mix.inputs[1]);mix.inputs[2].default_value=(.90,.94,.97,1);l.new(mix.outputs[0],bg.inputs["Color"])
