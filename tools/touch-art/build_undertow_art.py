"""Original three-state Undertow pictogram, shared neutral lens and white blade silhouette."""
from pathlib import Path
from PIL import Image, ImageDraw
import math
root=Path(__file__).resolve().parents[2]
out=root/'SkyportUnity/Assets/Resources/UndertowActionAtlas.png'
atlas=Image.new('RGBA',(1024,256))
for i in range(3):
    size=512
    tile=Image.new('RGBA',(size,size));pix=tile.load()
    for y in range(size):
        for x in range(size):
            r=math.hypot(x-size/2,y-size/2)/(size*.5)
            if r>=.935:continue
            a=(.29+.18*r) if i==0 else (.38+.16*r) if i==1 else (.47+.09*r)
            rgb=(35,49,54) if i==0 else (75,106,102) if i==1 else (19,31,35)
            pix[x,y]=(*rgb,int(a*255*min(1,(.935-r)*size/2)))
    d=ImageDraw.Draw(tile,'RGBA')
    d.ellipse((size*.043,size*.043,size*.957,size*.957),outline=(219,240,226,84 if i==1 else 42),width=5)
    opacity=(246,255,81)[i];scale=(.85,.80,.82)[i]
    def poly(ps,alpha=opacity):
        d.polygon([((64+(x-64)*scale)*4,(64+(y-64)*scale)*4) for x,y in ps],fill=(245,248,235,alpha))
    # Two original tapered sweep crescents, diagonal sword and compact guard.
    poly([(7,62),(14,36),(30,18),(55,10),(72,14),(43,24),(27,42),(20,59),(24,75),(30,83),(18,75)],int(opacity*.92))
    poly([(120,65),(112,91),(95,109),(73,118),(54,114),(82,102),(99,83),(106,67),(103,52),(96,43),(111,51)],int(opacity*.92))
    poly([(38,80),(94,23),(106,20),(101,35),(45,89)])
    poly([(32,76),(39,70),(53,84),(46,91),(39,85),(25,100),(18,93)])
    tile=tile.resize((256,256),Image.Resampling.LANCZOS)
    d=ImageDraw.Draw(tile);d.rectangle((0,0,255,2),fill=(0,0,0,0));d.rectangle((0,253,255,255),fill=(0,0,0,0));d.rectangle((0,0,2,255),fill=(0,0,0,0));d.rectangle((253,0,255,255),fill=(0,0,0,0))
    atlas.paste(tile,(i*256,0))
atlas.save(out,optimize=True)
print('Original neutral-lens Undertow icon:',out.stat().st_size,'bytes')
