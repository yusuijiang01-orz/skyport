using System;
using UnityEngine;
using static Form;
using V=UnityEngine.Vector3;

public partial class Pass {
 Transform ownedShopSign,ownedShopOpen,ownedShopClosed;
 readonly Transform[] ownedShopCrates=new Transform[3];
 int ownedShopLastStock=-1;bool ownedShopLastOpen,ownedShopLastStaff;
 // Authentic authored grocer geometry is unchanged. This new emblem is a
 // visual sign of the first acquired branch, never a new gameplay object.
 void BuildOwnedShopSign(Transform grocer){
  Transform root=null;
  try{
   root=Node("Merchant ownership placard",grocer,V.zero);root.gameObject.SetActive(false);
   Transform Add(string asset, V offset){
    var raw=Resources.Load<TextAsset>("TownLandmarks/"+asset);
    if(!raw)throw new InvalidOperationException("owned shop sign asset missing: "+asset);
    var mesh=ReadTradeMesh(raw,asset);var t=Node(asset,root,offset);
    t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
    t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=grocerMaterial;
    // The original grocer root owns the shared material; this child owns only its own mesh.
    t.gameObject.AddComponent<GrocerAsset>().Own(mesh,null,null);
    return t;
   }
   Add("shop-sign",V.zero);ownedShopOpen=Add("shop-open",V.zero);ownedShopClosed=Add("shop-closed",V.zero);
   // All three visible crate markers share one authored mesh and material.
   ownedShopCrates[0]=Add("shop-crate",V.zero);
   for(int i=1;i<3;i++){
    var t=Node("Cargo token "+i,root,V.right*(i*.105f));
    t.gameObject.AddComponent<MeshFilter>().sharedMesh=ownedShopCrates[0].GetComponent<MeshFilter>().sharedMesh;
    t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=grocerMaterial;ownedShopCrates[i]=t;
   }
   ownedShopSign=root;RefreshOwnedShopSign();
  }catch(Exception e){if(root)Destroy(root.gameObject);ownedShopSign=null;Debug.LogWarning("Owned shop placard unavailable: "+e.Message);}
 }
 void RefreshOwnedShopSign(){
  if(!ownedShopSign||life==null)return;
  bool owned=life.shops>0&&life.branches!=null&&life.branches.Length>0&&life.branches[0]!=null;
  void Show(Transform t,bool enabled){if(t&&t.gameObject.activeSelf!=enabled)t.gameObject.SetActive(enabled);}
  Show(ownedShopSign,owned);if(!owned){ownedShopLastStock=-1;return;}
  var b=life.branches[0];Show(ownedShopOpen,b.open);Show(ownedShopClosed,!b.open);
  int display=Mathf.Clamp(b.stock,0,3);
  for(int i=0;i<3;i++)Show(ownedShopCrates[i],i<display);
  #if SKYPORT_LOCAL_QA
  if(b.stock!=ownedShopLastStock||b.open!=ownedShopLastOpen||b.staff!=ownedShopLastStaff)Debug.Log($"OWNED_SHOP_SIGN open={b.open} stock={b.stock} staffed={b.staff} markers={display}");
  #endif
  ownedShopLastStock=b.stock;ownedShopLastOpen=b.open;ownedShopLastStaff=b.staff;
 }
}