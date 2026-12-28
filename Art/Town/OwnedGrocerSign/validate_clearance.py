import struct,numpy as np,json
from pathlib import Path
b=Path('SkyportUnity/Assets/Resources/TownLandmarks/grocer-near.bytes').read_bytes();p=12;data=[]
for i in range(12):
 n,ni,tile=struct.unpack_from('<iii',b,p);p+=36
 v=np.frombuffer(b,dtype='<f4',count=n*12,offset=p).reshape(n,12);p+=n*48
 idx=np.frombuffer(b,dtype='<u2',count=ni,offset=p).reshape(-1,3);p+=ni*2
 data.append(v[idx,:3])
T=np.concatenate(data)
points=np.array([[-1.17,2.214,-.771],[-.65,2.214,-.771],[-1.17,2.183,-.767],[-.65,2.183,-.767]])
def query(p):
 A,B,C=T[:,0],T[:,1],T[:,2];U=B-A;V=C-A;D=p-A
 uu=np.einsum('ij,ij->i',U,U);uv=np.einsum('ij,ij->i',U,V);vv=np.einsum('ij,ij->i',V,V);du=np.einsum('ij,ij->i',D,U);dv=np.einsum('ij,ij->i',D,V);den=uu*vv-uv*uv
 good=np.abs(den)>1e-14;s=np.zeros_like(den);t=np.zeros_like(den);s[good]=(du[good]*vv[good]-dv[good]*uv[good])/den[good];t[good]=(dv[good]*uu[good]-du[good]*uv[good])/den[good];inside=good&(s>=0)&(t>=0)&(s+t<=1)
 candidates=[];distances=[]
 q=A+U*s[:,None]+V*t[:,None];d=np.linalg.norm(q-p,axis=1);d[~inside]=np.inf;candidates.append(q);distances.append(d)
 for a,b in [(A,B),(B,C),(C,A)]:
  e=b-a;e2=np.einsum('ij,ij->i',e,e);x=np.divide(np.einsum('ij,ij->i',p-a,e),e2,out=np.zeros_like(e2),where=e2>1e-14);q=a+e*np.clip(x,0,1)[:,None];candidates.append(q);distances.append(np.linalg.norm(q-p,axis=1))
 distances=np.array(distances);i,j=np.unravel_index(np.argmin(distances),distances.shape);return candidates[i][j],distances[i,j]
result=[query(p) for p in points];near=np.array([r[0] for r in result]);distance=np.array([r[1] for r in result])
print('top hanger nearest native surface',list(zip(points.tolist(),distance.tolist(),near.tolist())))
# AABB lower sign surface excludes authored hanger high region; conservative bounds check against original mesh.
lo=[-1.26,1.44,-.862];hi=[-.56,1.89,-.699];overlap=np.all(T.max(1)>=lo,1)&np.all(T.min(1)<=hi,1);print('sign board conservative native overlap triangles',overlap.sum())
result={'hanger_top_points':points.tolist(),'distances':distance.tolist(),'nearest':near.tolist(),'body_aabb_native_triangles':int(overlap.sum())};Path('LocalPreviewQA/owned-shop-sign-v3/clearance.json').write_text(json.dumps(result,indent=2))