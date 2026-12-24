// Authenticated POST /api/visit. An empty payload picks a random neighbour.
// Consent is tied to ownership or to the specific lease that was opened.
export function visit(get,uid,b){
 const empty={ok:false}
 if(!Number.isSafeInteger(uid)||uid<=0||!b||Array.isArray(b)||typeof b!=='object'||
    (Object.hasOwn(b,'uid')&&b.uid!==uid)||Object.keys(b).some(k=>k!=='uid'))return empty
 const now=Date.now()*10000+621355968000000000
 const row=get(`SELECT json_extract(save,'$.life.house.pieces') AS pieces
 FROM users WHERE id<>? AND CASE WHEN json_valid(save) THEN
   json_type(save,'$.life.house.open')='true'
   AND json_type(save,'$.life.house.pieces')='array'
   AND json_array_length(save,'$.life.house.pieces') BETWEEN 0 AND 3
   AND ((json_type(save,'$.manor')='true' AND json_extract(save,'$.life.house.lease')=0)
     OR (json_type(save,'$.manor')='false' AND json_type(save,'$.life.rentEnd')='integer'
      AND json_extract(save,'$.life.rentEnd')>?
      AND json_extract(save,'$.life.house.lease')=json_extract(save,'$.life.rentEnd')))
 END ORDER BY random() LIMIT 1`,uid,now)
 if(!row)return empty
 let pieces
 try{pieces=JSON.parse(row.pieces)}catch{return empty}
 if(!Array.isArray(pieces)||pieces.length>3)return empty
 const view=[],cells=new Set(),kinds=new Set()
 for(const p of pieces){
  if(!p||typeof p!=='object'||Array.isArray(p))return empty
  const {kind,cell,turn}=p
  if(![kind,cell,turn].every(Number.isInteger)||kind<0||kind>2||cell<0||cell>8||
     cell===1||turn<0||turn>3||cells.has(cell)||kinds.has(kind))return empty
  cells.add(cell);kinds.add(kind)
  view.push({kind,cell,turn})
 }
 return {ok:true,pieces:view}
}