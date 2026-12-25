using System;
// Pure curves shared by warning pose and frame-locked contact.
public static class MineBossMotion {
 public static float Clamp(float v)=>Math.Max(0,Math.Min(1,v));
 public static float Smooth(float v){v=Clamp(v);return v*v*(3-2*v);}
 public static float Load(float u)=>Smooth(u/.75f)*(1-Smooth((u-.75f)/.25f));
 public static float Contact(float u)=>Smooth((u-.75f)/.25f);
 // Readable struck pose follows the real hit timer, not attack input; it
 // adds no new damage, stun or movement. Death remains on the existing .68s clock.
 public static float CrawlerRecoil(float flash)=>Smooth(Clamp((flash-.22f)/.27f));
 public static float CrawlerCollapse(float u)=>Smooth(u/.58f);
 public static float CrawlerFade(float u)=>Smooth((u-.68f)/.32f);
 public static float DwarfWarning(int attack,int chain)=>attack==2?1.10f:attack==1?(chain==0?.65f:chain==1?.54f:.92f):.76f;
 public static int DwarfDamage(int attack,int chain)=>attack==2?17:attack==1?(chain==0?8:chain==1?11:18):13;
 public static float DwarfRadius(int attack,int chain)=>attack==2?2.5f:attack==1?(chain==0?1.15f:chain==1?1.45f:1.95f):1.55f;
 public static int DwarfNext(int attack,int chain,bool dodged)=>attack==1&&chain<2&&!dodged?chain+1:-1;
}
