/* Deploy only on a dedicated staging route. No state, credentials, or arbitrary proxy targets. */
const ROOT='https://github.com/yusuijiang01-orz/skyport/releases/download/';
export default {async fetch(request){
 const u=new URL(request.url);
 if(!['GET','HEAD'].includes(request.method))return new Response('Method not allowed',{status:405});
 const m=u.pathname.match(/^\/patch\/([a-z0-9][a-z0-9-]{0,79})\/(manifest\.json|b-[a-f0-9]{64}(?:\.gz)?)$/);
 if(!m)return new Response('Not found',{status:404});
 const filename=m[2].startsWith('b-')&&!m[2].endsWith('.gz')?m[2]+'.gz':m[2];
 const target=ROOT+'skyport-webgl-'+m[1]+'/'+filename;
 const result=await fetch(target,{method:request.method,redirect:'follow'});
 if(!result.ok)return new Response('Patch unavailable',{status:result.status===404?404:502,headers:{'Cache-Control':'no-store'}});
 const headers=new Headers({'Content-Type':m[2]==='manifest.json'?'application/json':'application/octet-stream','Cache-Control':'public,max-age=31536000,immutable','X-Content-Type-Options':'nosniff'});
 const len=result.headers.get('Content-Length');if(len)headers.set('Content-Length',len);
 return new Response(result.body,{status:200,headers});
}};
