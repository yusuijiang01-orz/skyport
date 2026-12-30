mergeInto(LibraryManager.library,{
 HarborThunderWeather:function(){
  try{
   var bridge=window.F26A18WeatherCombatBridge;
   if(!bridge||!bridge.getSnapshot)return -1;
   var s=bridge.getSnapshot(),mode=s&&(s.effective||s.weather);
   if(!mode)return -1;
   return mode==="rain"||mode==="storm"?1:0;
  }catch(e){return -1;}
 },
 HarborLowMemory:function(){var ua=navigator.userAgent||'';return (window.skyportLowMemory||/iPhone|iPad|iPod/.test(ua)||(navigator.platform==='MacIntel'&&navigator.maxTouchPoints>1))?1:0;},
 HarborTouchDevice:function(){return (navigator.maxTouchPoints>0 && (!window.matchMedia || window.matchMedia("(pointer: coarse)").matches))?1:0;},
 HarborInset:function(i){if(!window.portFirstFrame){window.portFirstFrame=true; window.dispatchEvent(new Event('port-first-frame'));}return window.skyInsets?window.skyInsets[i]:0;},
 HarborDesk:function(i,x,y,w,h){if(window.skyDesk)window.skyDesk(i,x,y,w,h);},
 GuideInput:function(x,y,w,h){
  var el=document.getElementById("town-search");
  if(!w){if(el){el.remove();Module.canvas.focus();}return 0;}
  if(!el){
   el=document.createElement("input");el.id="town-search";el.type="search";el.maxLength=36;
   el.placeholder="搜索地点、工作或拼音";el.autocomplete="off";
   el.style.cssText="position:fixed;z-index:99;background:#0a1c1f;border:0;border-bottom:1px solid #b79e70;border-radius:0;padding:0 14px;color:#fff;box-sizing:border-box;touch-action:manipulation;font: max(16px,2.7vh) sans-serif";
   ["keydown","keyup","keypress"].forEach(function(name){el.addEventListener(name,function(e){e.stopPropagation();if(e.key==="Enter"&&!e.isComposing){el.blur();Module.canvas.focus();}});});
   document.body.appendChild(el);
  }
  var key=[x,y,w,h].join(",");
  if(el.dataset.rect!==key){
   el.style.left=(x*100)+"%";el.style.top=(y*100)+"%";el.style.width=(w*100)+"%";el.style.height=(h*100)+"%";el.dataset.rect=key;
  }
  if(el.dataset.prev===el.value)return 0;
  el.dataset.prev=el.value;
  var n=lengthBytesUTF8(el.value)+1,ptr=_malloc(n);stringToUTF8(el.value,ptr,n);return ptr;
 },
 PortRead:function(n){
  var p=window.port;if(!p||!p.online)return 0;
  var s=n===0?p.save||"-":n===1?p.snapshot:n===3?p.reliefResult:p.message;
  if(!s)return 0;
  if(n===3)p.reliefResult="";if(n===1)p.snapshot="";if(n===2)p.message="";
  var len=lengthBytesUTF8(s)+1,ptr=_malloc(len);stringToUTF8(s,ptr,len);return ptr;
 },
 PortSend:function(n,raw){if(n===10){window.port.commitRelief(UTF8ToString(raw));return;}if(n>=2){window.portPanel(n,UTF8ToString(raw));return;}var p=window.port;if(p&&p.online)(n?p.order:p.saveGame)(UTF8ToString(raw));},
 PortRumble:function(pattern){
  if(!navigator.vibrate)return;
  try{navigator.vibrate([0,16,[44,48,75],[18,45,18],[30,34,46,45,95],110][pattern]||0);}catch(e){}
 },
 PortSound:function(n){if(window.portCue)window.portCue(n);},
 HarbourPatch:function(){var s=window.townPatch?JSON.stringify(window.townPatch):"";var size=lengthBytesUTF8(s)+1;var ptr=_malloc(size);stringToUTF8(s,ptr,size);return ptr;},
 MioResolution:function(width){if(window.setMioWidth)window.setMioWidth(width);},
 SkyportLocalQAAllowed:function(){
  return window.location.origin==="http://127.0.0.1:18780"&&new URLSearchParams(window.location.search).get("skyportQA")==="1"&&window.port&&!window.port.online?1:0;
 }
});
