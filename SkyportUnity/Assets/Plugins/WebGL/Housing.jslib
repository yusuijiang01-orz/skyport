mergeInto(LibraryManager.library,{
 HousingVisit:function(mode){
  var key="skyHousingVisit";
  if(mode<0){delete Module[key];return 0;}
  if(mode===1){
   var ticket=Module[key]={result:null};
   var payload={};
   Promise.resolve().then(function(){
    if(!window.port||!window.port.online)throw Error();
    return api('visit',payload);
   }).then(function(data){
    ticket.result=JSON.stringify(data);
   }).catch(function(){ticket.result='{"failed":true}';});
   return 0;
  }
  var current=Module[key];
  if(!current||!current.result)return 0;
  delete Module[key];
  var len=lengthBytesUTF8(current.result)+1,ptr=_malloc(len);
  stringToUTF8(current.result,ptr,len);
  return ptr;
 }
});