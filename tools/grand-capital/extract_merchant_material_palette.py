"""Extract source-authored material values for the existing merchant palette.
No generated textures or new geometry. RGB-key collisions are flagged rather than
inventing an identity that the legacy SKF1 RGB-only mesh cannot distinguish.
"""
import bpy,sys,pathlib,json,hashlib,collections,math
args=sys.argv[sys.argv.index('--')+1:];out=pathlib.Path(args[0]);source=pathlib.Path(bpy.data.filepath)
rows=collections.defaultdict(list)
for m in bpy.data.materials:
 rgb=m.get('game_rgb')
 if rgb is None or len(rgb)!=3 or not m.use_nodes or m.node_tree is None:continue
 bs=next((n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED'),None)
 if bs is None:continue
 rgb=tuple(int(a) for a in rgb);rough=float(bs.inputs['Roughness'].default_value);metal=float(bs.inputs['Metallic'].default_value);emit=float(bs.inputs['Emission Strength'].default_value)
 # Restore the variation magnitude from the actual base-color ramp, in its
 # authored linear space. Unity's procedural world-space implementation is
 # an approximation, not a copy of Blender's object-space noise node graph.
 noise=0.0
 link=bs.inputs['Base Color'].links[0] if bs.inputs['Base Color'].is_linked else None
 if link and link.from_node.type=='VALTORGB':
  e=link.from_node.color_ramp.elements
  if len(e)>=2:
   vals=[((b-a)/(b+a)) for a,b in zip(e[0].color[:3],e[-1].color[:3]) if b+a>.001]
   noise=max(0.0,min(.6,sum(vals)/len(vals))) if vals else 0
 if not all(math.isfinite(x) for x in (rough,metal,noise,emit)):continue
 rows[rgb].append((m.name,tuple(round(x,4) for x in (rough,metal,noise,emit))))
entries=[];ambiguous=[]
for rgb,records in sorted(rows.items()):
 values=set(v for _,v in records)
 if len(values)>1:
  ambiguous.append({'rgb':list(rgb),'materials':[{'name':n,'props':list(v)} for n,v in records]});continue
 rough,metal,noise,emit=next(iter(values))
 entries.append({'rgb':list(rgb),'roughness':rough,'metallic':metal,'noise':noise,'emission':emit,'names':sorted(n for n,_ in records)})
out.parent.mkdir(parents=True,exist_ok=True)
out.write_text(json.dumps({'schema':1,'sourceSHA':hashlib.sha256(source.read_bytes()).hexdigest(),'entries':entries,'ambiguous':ambiguous},ensure_ascii=False,indent=2),encoding='utf8')
print('MERCHANT_PALETTE',len(entries),'unambiguous',len(ambiguous),'ambiguous',out)
