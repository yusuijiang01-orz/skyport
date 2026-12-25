"""Original thrust pictogram, three-state RGBA texture using the existing UI palette."""
from pathlib import Path
from PIL import Image, ImageDraw
import math
root=Path(__file__).resolve().parents[2]
out=root/'SkyportUnity/Assets/Resources/GaleActionAtlas.png'
atlas=Image.new('RGBA',(1024,256))
for i in range(3):
 size=512
 tile=Image.new('RGBA',(size,size));pix=tile.load()
 for y in range(size):
  for x in range(size):
   r=math.hypot(x-size/2,y-size/2)/(size*.5)
   if r>=.935:continue
   # quiet translucent lens consistent with 4 original controls
   a=(.29+.18*r) if i==0 else (.38+.16*r) if i==1 else (.47+.09*r)
   rgb=(35,49,54) if i==0 else (75,106,102) if i==1 else (19,31,35)
   pix[x,y]=(*rgb,int(a*255*min(1,(.935-r)*size/2)))
 d=ImageDraw.Draw(tile,'RGBA')
 d.ellipse((size*.043,size*.043,size*.957,size*.957),outline=(219,240,226,84 if i==1 else 42),width=5)
 opacity=(246,255,81)[i];scale=(.76,.71,.73)[i]
 def points(ps):
  return [((64+(x-64)*scale)*4,(64+(y-64)*scale)*4) for x,y in ps]
 def poly(ps,alpha=opacity):d.polygon(points(ps),fill=(245,248,235,alpha))
 # Long lance-like blade and compact gauntlet along the dash direction.
 poly([(46,79),(43,69),(91,24),(117,10),(105,36),(57,83)])
 poly([(39,70),(46,77),(58,83),(50,91),(40,83),(24,99),(17,92)])
 # Three distinct wind trails taper into the shaft; not another crescent.
 for ps,a in [([(12,70),(21,57),(60,43),(37,61)],.88), ([(8,90),(19,79),(40,75),(28,85)],.70), ([(49,104),(60,91),(95,72),(79,92)],.86)]:
  poly(ps,int(opacity*a))
 tile=tile.resize((256,256),Image.Resampling.LANCZOS)
 # Clear sampled gutter (no atlas bleed).
 d=ImageDraw.Draw(tile);d.rectangle((0,0,255,2),fill=(0,0,0,0));d.rectangle((0,253,255,255),fill=(0,0,0,0));d.rectangle((0,0,2,255),fill=(0,0,0,0));d.rectangle((253,0,255,255),fill=(0,0,0,0))
 atlas.paste(tile,(i*256,0))
atlas.save(out,optimize=True)
assert atlas.size==(1024,256)
for i in range(3):
 a=atlas.crop((i*256,0,(i+1)*256,256));assert sum(p[3]>0 for p in a.getdata())>20000
 assert all(a.getpixel((x,0))[3]==0 and a.getpixel((x,255))[3]==0 for x in range(256))
assert not atlas.crop((768,0,1024,256)).getbbox()
print('PASS original three-state thrust atlas',out.stat().st_size,'bytes')
