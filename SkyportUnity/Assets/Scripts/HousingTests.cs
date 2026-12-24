#if UNITY_STANDALONE
public partial class Pass {
 static void CheckHouseRules(){
  void Check(bool ok,string why){if(!ok)throw new System.Exception("Housing: "+why);}
  var h=new HousingSave();
  Check(h.Valid()&&!h.Visible(true,0,10),"default private");
  h.open=true;
  Check(h.Visible(true,0,10)&&!h.Visible(false,20,10),"sale");
  h.lease=20;
  Check(h.Visible(false,20,19)&&!h.Visible(false,20,20)&&!h.Visible(false,30,19)&&!h.Visible(true,20,19),"lease boundary");
  Check(!h.PlacePiece(0,1)&&!h.PlacePiece(0,-1)&&!h.PlacePiece(3,2)&&!h.PlacePiece(1,0,true),"invalid edit");
  for(int i=0;i<3;i++){
   Check(h.PlacePiece(i,6+i)&&h.PlacePiece(i,3+i),"place and move");
   for(int j=1;j<=5;j++)Check(h.PlacePiece(i,0,true)&&h.Find(i).turn==j%4,"rotation");
  }
  Check(!h.PlacePiece(1,3)&&h.Find(1).cell==4&&h.Find(1).turn==1&&h.pieces.Length==3,"occupied cell");
  h.pieces[1].turn=4;Check(!h.Valid(),"bad turn");
  h.pieces[1].turn=0;h.pieces[2].cell=4;Check(!h.Valid(),"overlap");
  h.pieces[2]=null;Check(!h.Valid(),"null piece");
 }
 void HousingQA(){
  CheckHouseRules();
  var h=new HousingSave{open=true};
  for(int i=0;i<3;i++){h.PlacePiece(i,6+i);h.PlacePiece(i,0,true);}
  var save=new Save{manor=true,life=new Life{house=h}};
  var copy=UnityEngine.JsonUtility.FromJson<Save>(UnityEngine.JsonUtility.ToJson(save));
  var read=copy.life.house;
  if(!read.Valid()||!read.Visible(copy.manor,0,1)||read.pieces.Length!=3)throw new System.Exception("Housing save");
  for(int i=0;i<3;i++)if(read.Find(i).cell!=6+i||read.Find(i).turn!=1)throw new System.Exception("Housing layout");
  if(roomLayout!=null)throw new System.Exception("Run HousingQA outside a room");
  try{
   visiting=arranging=true;roomLayout=read;
   EditHome(0);EditHome(0,true);
   if(read.Find(0).cell!=6||read.Find(0).turn!=1)throw new System.Exception("Visitor edit");
  }finally{roomLayout=null;visiting=arranging=false;}
  UnityEngine.Debug.Log("HOUSING QA PASS");
 }
}
#endif