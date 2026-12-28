import fs from 'node:fs';
import path from 'node:path';
import {MeshoptSimplifier as S} from 'meshoptimizer';
await S.ready;
if(process.argv.length!==4)throw Error('Usage: node simplify.mjs RAW_INPUT_DIR OUTPUT_DIR');
const raw=path.resolve(process.argv[2]);
const out=path.resolve(process.argv[3]);fs.mkdirSync(out,{recursive:true});
const m=JSON.parse(fs.readFileSync(raw+'/room_manifest.json','utf8'));
const targets={32:[.10,.018],31:[.18,.012],18:[.20,.005],23:[.30,.004],24:[.35,.004],29:[.40,.004],21:[.40,.006],15:[.40,.004],13:[.45,.004],16:[.50,.004],30:[.45,.004]};
const report=[];
for(const g of m.meshes){
 const setting=targets[g.material];if(!setting)continue;
 const b=fs.readFileSync(raw+'/mesh_'+String(g.material).padStart(2,'0')+'.bytes');
 const n=b.readUInt32LE(4),ni=b.readUInt32LE(8);
 if(b.length!==12+n*32+ni*4)throw Error('bad source');
 // Exact weld includes normals and texture coordinates so seams are retained.
 const verts=new Float32Array(n*8),oldToNew=new Uint32Array(n);
 const keyMap=new Map();let nv=0;
 for(let i=0;i<n;i++){
  const key=b.subarray(12+i*32,12+(i+1)*32).toString('hex');
  let v=keyMap.get(key);if(v===undefined){v=nv++;keyMap.set(key,v);for(let k=0;k<8;k++)verts[v*8+k]=b.readFloatLE(12+i*32+k*4)}oldToNew[i]=v;
 }
 const pos=new Float32Array(nv*3),attrs=new Float32Array(nv*5);
 for(let i=0;i<nv;i++){pos.set(verts.subarray(i*8,i*8+3),i*3);attrs.set(verts.subarray(i*8+3,i*8+8),i*5)}
 const idx=new Uint32Array(ni);for(let i=0;i<ni;i++)idx[i]=oldToNew[b.readUInt32LE(12+n*32+i*4)];
 const [ratio,error]=setting;let [newidx,err]=S.simplifyWithAttributes(idx,pos,3,attrs,5,[.015,.015,.015,.025,.025],null,Math.floor(ni*ratio/3)*3,error,['ErrorAbsolute','Permissive','RegularizeLight','PreserveFolds']);
 const remap=new Map();let count=0;for(let i=0;i<newidx.length;i++){const old=newidx[i];if(!remap.has(old))remap.set(old,count++);newidx[i]=remap.get(old)}
 const ob=Buffer.alloc(12+count*32+newidx.length*4);ob.write('RLM1');ob.writeUInt32LE(count,4);ob.writeUInt32LE(newidx.length,8);
 for(const [old,ix] of remap)for(let k=0;k<8;k++)ob.writeFloatLE(verts[old*8+k],12+ix*32+k*4);
 for(let i=0;i<newidx.length;i++)ob.writeUInt32LE(newidx[i],12+count*32+i*4);
 fs.writeFileSync(path.join(out,'mesh_'+String(g.material).padStart(2,'0')+'.bytes'),ob);
 report.push({group:g.material,name:m.materials[g.material].name,old:ni/3,new:newidx.length/3,error_m:err,vertices:count});
}
const result={original:m.importTriangles,optimized:m.importTriangles-report.reduce((x,g)=>x+g.old-g.new,0),groups:report};
fs.writeFileSync(path.join(out,'simplification.json'),JSON.stringify(result,null,2));console.log(JSON.stringify(result));
