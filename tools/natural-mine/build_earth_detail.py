"""Original periodic crushed stone/dirt albedo. No external texture source.
One 512px tile per existing ~1.7m UV repeat, shaded embedded stones only.
"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter
import random, math
N=512
rng=random.Random(68310)
def noise(scale):
    # Explicit periodic borders before bicubic upsampling.
    g=Image.new("L",(scale+2,scale+2))
    vals=[rng.randrange(256) for _ in range(scale*scale)]
    g.putdata([vals[((y-1)%scale)*scale+(x-1)%scale] for y in range(scale+2) for x in range(scale+2)])
    cell=N/scale
    return g.resize((round(N+2*cell),round(N+2*cell)),Image.Resampling.BICUBIC).crop((round(cell),round(cell),round(cell)+N,round(cell)+N))
large=noise(8); medium=noise(24); fine=noise(81); dust=noise(160)
im=Image.new("RGB",(N,N)); pix=[]
for a,b,c,d in zip(large.getdata(),medium.getdata(),fine.getdata(),dust.getdata()):
    value=132+(a-128)*.32+(b-128)*.19+(c-128)*.14+(d-128)*.11+rng.uniform(-5,5)
    pix.append(tuple(max(0,min(255,round(value*k))) for k in (1.035,.985,.915)))
im.putdata(pix)
# Layers of partly buried irregular pebbles. Randomly displaced copies cross
# the tile borders; faint contact shading and faceted light are baked to albedo.
draw=ImageDraw.Draw(im)
def shade(base,delta):
    return tuple(max(0,min(255,round(v+delta))) for v in base)
for count,size,contrast in ((150,(12,34),1.0),(530,(3,10),.65),(1300,(1,3),.5)):
    for _ in range(count):
        cx,cy=rng.uniform(0,N),rng.uniform(0,N)
        # Mineral clusters rather than a repeating cobblestone pavement.
        if large.getpixel((int(cx),int(cy)))<103 and rng.random()<.75:continue
        radius=rng.uniform(*size)/2;aspect=rng.uniform(.42,.95); rot=rng.uniform(0,math.tau)
        n=rng.randint(5,8);pts=[]
        for k in range(n):
            a=rot+k*math.tau/n; r=radius*rng.uniform(.7,1.2)
            pts.append((math.cos(a)*r,math.sin(a)*r*aspect))
        value=rng.uniform(106,169);base=(value*1.01,value*.985,value*.95)
        for dx in (-N,0,N):
            for dy in (-N,0,N):
                x,y=cx+dx,cy+dy
                if not -radius-3<x<N+radius+3 or not -radius-3<y<N+radius+3:continue
                shape=[(x+u,y+v) for u,v in pts]
                draw.polygon([(u+1.4,v+1.8) for u,v in shape],fill=shade(base,-35*contrast))
                draw.polygon(shape,fill=shade(base,-6*contrast))
                center=(x-radius*.15,y-radius*aspect*.16)
                for k,(u,v) in enumerate(pts):
                    a=math.atan2(v/aspect,u)
                    delta=(-math.cos(a+math.pi/4)*16+6)*contrast
                    draw.polygon([center,shape[k],shape[(k+1)%n]],fill=shade(base,delta))
                if radius>3:
                    for k in range(n):
                        a,b=shape[k],shape[(k+1)%n]
                        if (a[0]+b[0]-2*x)+(a[1]+b[1]-2*y)<-radius*.5:
                            draw.line([a,b],fill=shade(base,19*contrast),width=1)
# Fine grain on top unifies the facets with soil.
p=list(im.getdata());im.putdata([shade(v,rng.uniform(-5,5)) for v in p])
# A narrow blur removes excessive pixel shimmer while retaining gravel detail.
im=im.filter(ImageFilter.GaussianBlur(.42))
out=Path(__file__).resolve().parents[2]/"SkyportUnity/Assets/Resources/NaturalMine/earth-detail-base.png"
im.save(out,optimize=True)
print("MINE_EARTH_DETAIL_PASS",out,im.size)
