using UnityEngine;
using static UnityEngine.Mathf;
using static Form;
using V=UnityEngine.Vector3;

public partial class Pass {
 Material wetBed,rockFace,oldOak,geode,leaves,stream,flame,mist;
 Material CaveSurface(int kind,string texture=null){
  var m=new Material(Resources.Load<Shader>("NaturalMine/"+(kind==7?"GrottoAir":"GrottoLit")));
  if(kind!=7)m.SetFloat("_Mode",kind);
  if(texture!=null)m.mainTexture=Resources.Load<Texture2D>("NaturalMine/"+texture);
  naturalMineMaterials.Add(m);return m;
 }
 void PrepareCave(){
  wetBed=CaveSurface(0,"GrottoStone");rockFace=CaveSurface(1,"GrottoStone");
  oldOak=CaveSurface(2,"timber-base");geode=CaveSurface(3);
  leaves=CaveSurface(4,"GrottoHerbs");stream=CaveSurface(5);
  flame=CaveSurface(6);mist=CaveSurface(7);
 }

 static void SculptWarden(Form f,Color rock,Color light,Color trim){
  V heart=new V(0,.79f,-.29f);
  f.RoundProp(new V(0,.72f,0),new V(.39f,.48f,.31f),rock*.67f,12,.21f);
  f.RoundProp(new V(0,1.22f,0),new V(.265f,.247f,.233f),rock,10,.23f);
  f.PropPipe(heart,heart+V.back*.087f,.137f,.105f,trim,8);
  f.PropPipe(heart+V.back*.087f,heart+V.back*.166f,.101f,.008f,light,6);
  for(int s=-1;s<=1;s+=2){
   V eye=new V(s*.096f,1.24f,-.208f);
   var brow=Quaternion.Euler(0,0,16*s);
   f.RoundProp(eye,new V(.085f,.037f,.047f),light,6,.05f,brow);
   f.RoundProp(eye+V.up*.074f,new V(.16f,.068f,.085f),rock,7,.21f,brow);
   f.PropPipe(new V(s*.19f,1.26f,0),new V(s*.32f,1.53f,.12f),.087f,.006f,trim,6);
   for(int j=0;j<3;j++){
    float y=.61f+.135f*j;
    f.RoundProp(new V(s*.23f,y,-.172f),new V(.21f,.134f,.136f),rock*(.91f+.19f*j),8,.24f,brow);
    f.RoundProp(new V(s*.53f,y,-.058f),new V(.225f,.183f,.233f),rock,9,.24f,brow);
   }
   f.RoundProp(new V(.53f*s,.48f,-.138f),new V(.207f,.201f,.218f),rock*.75f,9,.24f);
   f.RoundProp(new V(.19f*s,.31f,.012f),new V(.185f,.24f,.206f),rock,9,.17f);
   f.PropPipe(new V(.19f*s,.17f,0),new V(.19f*s,.23f,0),.21f,.19f,trim,8);
  }
 }

 void GrottoShadows(){
  if(!Below||wetBed==null)return;
  var p=hero.position;
  Vector4 heroShadow=new Vector4(p.x,p.y-lift,p.z,Clamp01(1-lift*.65f));
  Vector4 bossShadow=Vector4.zero;
  if(quarryStage==3&&quarryEnemies.Length>0&&quarryEnemies[0].hp>0){
   var b=quarryEnemies[0].obj.position;bossShadow=new Vector4(b.x,b.y,b.z,1);
  }
  wetBed.SetVector("_Walker",heroShadow);wetBed.SetVector("_Guardian",bossShadow);
  oldOak.SetVector("_Walker",heroShadow);
 }

 // Decorative mineral plates follow the original shoulder bones until the
 // same armor transition that exposes the core. Never change reach or paw pivots.
 readonly Transform[] mantle=new Transform[3];
 void CrownBeast(MineBossRig rig){
  if(rig==null)return;
  for(int j=0;j<3;j++){
   int s=j-1;
   var anchor=rig.joints[s==0?"chest":s<0?"fore_L_upper":"fore_R_upper"];
   var f=new Form();
   for(int i=0;i<5;i++){
    float a=i*2.39f,scale=s==0?1.31f:.83f;
    V p=new V(.29f*Cos(a),.21f,.31f*Sin(a))*scale;
    V axis=new V(.22f*s+.15f*Cos(a),.48f+.12f*i,.18f+.13f*Sin(a))*scale;
    float r=scale*(.117f+.015f*i);
    var c=Hex(i%2==0?0x5cbdcd:0x91cfbd);
    f.PropPipe(p,p+axis*.78f,r*.84f,r,c,6,false);
    f.PropPipe(p+axis*.78f,p+axis,r,.003f,c*1.18f,6);
   }
   mantle[j]=f.Finish("Breakable geodes",anchor,geode);
  }
 }

 // No gameplay RNG, scene-wide lights or per-plant GameObjects.
 sealed class Grotto {
  readonly Pass game;
  readonly System.Random seed;
  public readonly Form wood=new Form(),stone=new Form(),ore=new Form(),green=new Form(),
     water=new Form(),air=new Form(),lit=new Form();
  static readonly Color iron=Hex(0x505054),oak=Hex(0x936542),brass=Hex(0xd79c50);
  float R(float a,float b)=>Lerp(a,b,(float)seed.NextDouble());
  public Grotto(Pass owner,int sector){game=owner;seed=new System.Random(5381+sector);}
  public void Bake(){
   void Save(Form f,string label,Material surface){
    if(f.pts.Count==0)return;
    var obj=f.Finish(label,game.mineRouteRoot,surface);
    obj.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   }
   Save(wood,"Worn oak and ironwork",game.oldOak);
   Save(stone,"Eroded galleries",game.rockFace);
   Save(ore,"Quartz mineral seams",game.geode);
   Save(green,"Cave garden",game.leaves);
   Save(water,"Turquoise pools",game.stream);
   Save(lit,"Hearths",game.flame);
   Save(air,"Waterfall, motes and light shafts",game.mist);
  }
  static void Panel(Form f,V a,V b,V l,V r,Color color,float u,float v,float span){
   int k=f.Add(a-l,color,u,v);
   f.Add(a+l,color,u+span,v);f.Add(b+r,color,u+span,v+span);f.Add(b-r,color,u,v+span);
   f.Join(k,k+1,k+2,k+3);
  }
  void Ribbon(V a,V b,V axis,float start,float end,int type,Color color,float alpha){
   color.a=alpha;Panel(air,a,b,start*axis,end*axis,color,type,0,1);
  }
  void Halo(V pos,float size,Color c,float strength,int type=4){
   Ribbon(pos-V.up*size,pos+V.up*size,V.right,size,size,type,c,strength);
  }
  void Plant(V root,float size,int kind){
   float angle=R(-.68f,.68f);
   float u=(kind%2)*.5f+.009f,v=(kind<2?.5f:0)+.009f;
   V top=root+V.up*size*(kind==2?-1.5f:1)+V.right*R(-.16f,.16f);
   Color shade=Hex(kind==1?0xf9e4ff:0xadc2ab);
   for(int j=0;j<2;j++){
    V side=new V(Cos(angle),0,Sin(angle))*(size*(kind==0?.79f:.53f));
    Panel(green,root,top,side,side,shade,u,v,.482f);angle+=1.57f;
   }
  }
  void Crystal(V p,float size){
   int count=seed.Next(3,7);
   for(int i=0;i<count;i++){
    float h=R(.45f,1.24f)*size;
    V basePos=p+new V(R(-.45f,.45f),-.16f,R(-.35f,.35f))*size;
    V d=new V(R(-.52f,.52f),1,R(-.32f,.32f))*h;
    float rad=h*R(.12f,.25f);
    Color c=Hex(i%3==0?0x42c8cf:i%3==1?0x5ca7ce:0x99dbd5);
    ore.PropPipe(basePos,basePos+d*.77f,rad*.81f,rad,c,6,false);
    ore.PropPipe(basePos+d*.77f,basePos+d,rad,.003f,c*1.14f,6);
   }
   Halo(p+V.up*size*.48f,size*1.27f,Hex(0x46ddea),.24f);
  }
  void Stone(V p,V scale,float tilt=0){
   stone.RoundProp(p,scale,Hex(seed.Next(2)==0?0x606465:0x68706e),10,.31f,
    Quaternion.Euler(R(-7,7),R(-17,17),tilt));
  }
  void Cascade(V center,V side,float width,float height){
   for(int j=-1;j<=1;j++){
    V a=center+side*(width*.52f*j);
    Ribbon(a,a+V.up*height,side,width*.46f,width*.36f,2,Hex(0x9be2fc),.41f);
    Halo(a+V.up*.22f,width*1.3f,Hex(0x80e4ff),.15f);
    Stone(a-V.up*.42f,new V(width*.7f,.55f,width*.56f));
   }
  }
  void Lantern(V p,float s){
   // Anchored cage, iron bands, luminous glass and a depth-tested glow.
   for(int i=-1;i<=1;i+=2){
    V q=p+V.up*(s*i*.19f);
    wood.PropPipe(q,q+V.up*(s*i*.07f),.19f*s,.115f*s,iron,8);
    wood.PropPipe(q,q+V.up*(s*i*.016f),.194f*s,.19f*s,brass,8);
    for(int j=-1;j<=1;j+=2){
     V basePos=p+new V(i*.1f,-.2f,j*.1f)*s;
     wood.Beam(basePos,basePos+V.up*(s*.4f),.027f*s,iron);
    }
   }
   lit.PropPipe(p-V.up*(.19f*s),p+V.up*(.19f*s),.112f*s,.135f*s,Hex(0xffc460),8);
   Halo(p+V.back*.16f*s,.78f*s,Hex(0xff9a32),.58f);
  }
  public void Embers(int vent){
   for(int k=-10;k<=10;k++)for(int j=-1;j<=1;j++){
    V p=new V(k*.18f,.095f,j*.32f);
    Ribbon(p,p+V.up*R(.43f,.98f),V.right,.23f,.25f,8,Color.white,1);
    Halo(p+V.up*.12f,.32f,Hex(0xff3d06),.5f);
   }
   game.vents[vent]=air.Finish("Fissure jets",game.mineRouteRoot,game.mist);
   game.vents[vent].localPosition=BelowPoint(DeepCourse.Axis(VentZ[vent]),VentZ[vent]);
  }
  public void Plank(float z,float w){
   V a=BelowPoint(DeepCourse.Axis(z),z,-.114f);
   V b=BelowPoint(DeepCourse.Axis(z+.5f),z+.5f,-.114f);
   V center=(a+b)*.5f;
   float x=R(-.073f,.073f);
   Quaternion rot=Quaternion.Euler(-Atan2(b.y-a.y,.5f)*Rad2Deg,R(-.16f,.16f),R(-.52f,.52f));
   wood.Block(center+V.right*x,new V(w*2+R(.02f,.21f),R(.19f,.226f),.484f),oak*R(.72f,1.22f),rot);
   for(int s=-1;s<=1;s+=2){
    var peg=center+rot*new V(s*(w-.24f),.124f,0);
    wood.PropPipe(peg,peg+V.up*.016f,.042f,.037f,iron,6);
   }
  }
  public void Bank(float z,int s,bool gulf){
   float x=DeepCourse.Axis(z),w=DeepCourse.Width(z);
   V edge=BelowPoint(x+w*s,z),outer=V.right*s;
   if(gulf){
    V end=BelowPoint(DeepCourse.Axis(z+.5f)+s*DeepCourse.Width(z+.5f),z+.5f);
    wood.Beam(edge-V.up*.24f,end-V.up*.24f,.27f,oak*.67f);
    float Sag(float t)=>.82f-.14f*Sin(PI*(t%3)/3);
    wood.PropPipe(edge+V.up*Sag(z),end+V.up*Sag(z+.5f),.038f,.038f,Hex(0xc39560),6,false);
    if(z%3==0){
     wood.PropPipe(edge-V.up*.45f,edge+V.up*1.02f,.087f,.09f,oak,7);
     for(int j=0;j<3;j++){
      var knot=edge+V.up*(.74f+j*.059f);
      wood.PropPipe(knot,knot+V.up*.053f,.108f,.108f,brass,7);
     }
     if(z%9==0)Lantern(edge+V.up*1.21f,.85f);
     if(seed.Next(3)==0)Plant(edge+V.up*.55f,.61f,2);
    }
    if(z%2==0){
     float d=R(2.6f,6);
     V shelf=edge+outer*d-V.up*R(2.5f,6.6f);
     Stone(shelf-V.up*5,new V(d*.6f,5.3f,R(1.7f,3.8f)),s*R(-8,8));
     Crystal(shelf,R(.8f,2.1f));
     for(int k=0;k<4;k++)Plant(shelf+V.forward*R(-1,1),R(.5f,1.6f),k%2);
    }
    if(z%12==0){
     V foot=new V(13*s,-15,z);
     Cascade(foot,new V(.6f,0,.8f*s),1.85f,R(13,20));
    }
   }else{
    if(z%1==0){
     V shore=edge+outer*R(.2f,.7f);
     Stone(shore-V.up*.22f,new V(R(.45f,1.08f),R(.34f,.9f),R(.6f,1.42f)));
     for(int i=0;i<3;i++){
      V tuft=edge-outer*R(.2f,.54f)+V.forward*R(-.5f,.5f);
      Plant(tuft-V.up*.08f,R(.32f,.96f),i==2?3:i);
     }
     if(seed.Next(5)==0)Crystal(shore,R(.85f,1.55f));
     if(seed.Next(4)==0)for(int j=0;j<4;j++){
      V basePos=edge-outer*R(.42f,.77f)+V.forward*R(-.47f,.47f),top=basePos+V.up*R(.11f,.36f);
      wood.PropPipe(basePos,top,.025f,.02f,Hex(0xe4c498),5);
      lit.RoundProp(top,new V(.096f,.056f,.096f),Hex(0xffcb72),5);Halo(top,.26f,brass,.39f);
     }
    }
    if(z%8==0&&z<265){
     V post=edge+outer*.12f;
     wood.Beam(post,post+V.up*5,.29f,oak);
     for(int k=0;k<4;k++)wood.Block(post+V.up*(k*1.15f+.32f),new V(.35f,.11f,.35f),iron);
     wood.Beam(post+V.up*3,post+V.up*4.83f-outer*1.54f,.24f,oak);
     if(s==1)wood.Block(BelowPoint(x,z,5),new V(2*w+1,.32f,.33f),oak);
     wood.Beam(post+V.up*2.7f,post+V.up*2.7f-outer*.5f,.12f,oak);
     wood.Beam(post+V.up*2.7f-outer*.43f,post+V.up*2.33f-outer*.43f,.04f,iron);
     Lantern(post+V.up*2.07f-outer*.43f,1);
    }
   }
   if(z%2==0){
    V wall=BelowPoint(s*(gulf?16:w+1.85f),z);
    Stone(wall+V.up*R(1,4),new V(R(.9f,1.68f),R(2,5.4f),R(1.6f,3.45f)),R(-12,12));
    Stone(wall+V.up*R(7,9),new V(gulf?R(4,9):w*R(.64f,1.2f),R(1.6f,2.9f),R(2,4)));
    for(int k=0;k<3;k++)Plant(wall-outer*R(.68f,1.84f)+V.up*R(4.5f,6),R(.75f,1.72f),2);
    if((gulf&&z%6==0)||z>266&&z%4==0)Crystal(wall-outer*1.32f+V.up*R(1,4),R(.86f,2.2f));
   }
   if(s==1&&z%7==0){
    V p=BelowPoint(x,z);
    Ribbon(p+V.right*1.4f-V.up*.4f,p-V.right*4+V.up*8,V.right,2.5f,1.12f,0,Hex(0xffdfae),.23f);
    for(int k=0;k<38;k++)Halo(p+new V(R(-4,4),R(.05f,4.6f),R(-3,3)),R(.012f,.056f),Hex(0xffdf8d),.72f,6);
   }
  }
  public void UpperGallery(){
   // Stay off the traversable span and the two quest interaction points.
   for(int z=-12;z<=10;z++){
    for(int s=-1;s<=1;s+=2){
     float x=s*(z< -3?3.5f:5.25f);
     while(Abs(x)>1&&!game.naturalNav.Surface(x,z,.16f))x-=s*.2f;
     if(Abs(x)<2.1f)continue;
     V p=new V(x,game.MineFloor(x,z),z);
     Plant(p-V.up*.13f,R(.38f,.76f),z%3==0?1:0);
     if(z%3==0){
      Stone(p+V.right*s*.23f-V.up*.22f,new V(.5f,.5f,.7f));
      Plant(p+V.up*3+V.right*s*.27f,1.13f,2);
     }
    }
    if(z==-6||z==6)Ribbon(new V(1,0,z),new V(-3,6,z),V.right,2.1f,.77f,0,Hex(0xfde5be),.23f);
   }
  }

  public void Sanctuary(){
   V bank=BelowPoint(0,281);
   // Ruined terraced doorway above a spring, outside the playable footprint.
   water.Block(bank+V.forward*6-V.up*.24f,new V(24,.12f,12.4f),Color.white);
   V gate=bank+V.forward*6.4f;
   stone.Block(gate+V.up*.53f,new V(7,1.26f,3.4f),Hex(0x716757));
   stone.Block(gate+V.up*2.99f,new V(3.34f,3.66f,1.4f),Hex(0x161b23));
   for(int j=0;j<11;j++)stone.Block(gate+new V(0,.1f+j*.104f,-4.75f+j*.33f),new V(3.6f,.25f,.54f),Hex(0x9a9585));
   for(int i=0;i<17;i++){
    float angle=(i-8)*PI/17;
    stone.Block(gate+new V(1.75f*Sin(angle),3.83f+1.75f*Cos(angle),-1.11f),new V(.378f,.77f,.81f),Hex(i%2==0?0x968979:0x84776a),Quaternion.Euler(0,0,-angle*Rad2Deg));
   }
   for(int s=-1;s<=1;s+=2){
    V col=gate+new V(s*1.74f,1.21f,-1.16f);
    for(int j=0;j<7;j++)stone.Block(col+V.up*(.42f*j),new V(.77f,.478f,.81f),Hex(0x837668));
    for(int j=0;j<3;j++)stone.Block(col+V.up*(1.28f*j),new V(.99f,.21f,.99f),Hex(0xae996c));
    Lantern(col+V.up*1.09f+V.back*.64f,1.45f);
    Cascade(bank+new V(s*4.75f,-.22f,3.3f),V.right,1.6f,9);
    for(int i=0;i<8;i++){
     V cliff=bank+new V(s*R(5.8f,8.5f),R(-1,7),R(2,6));
     Stone(cliff,new V(R(1,2),R(1,3),R(1.4f,3)));
     Plant(cliff+V.up*1.1f,1.65f,2);
    }
    for(int i=0;i<13;i++){
     V p=bank+new V(s*R(2.6f,6.2f),-.23f,R(.1f,1.3f));
     Stone(p,new V(.93f,.52f,.8f));Plant(p+V.up*.06f,R(.37f,.94f),i%2);
     if(i%4==0)Crystal(p,R(.68f,1.31f));
    }
   }
   for(int i=-4;i<=4;i++)Stone(gate+new V(i*2,4,3.4f),new V(2.51f,8,2.37f));
   Ribbon(bank+new V(2,-.12f,-2),bank+new V(-5,9,1),V.right,3.7f,1.7f,0,Hex(0xffe6c6),.42f);
  }
 }
}
