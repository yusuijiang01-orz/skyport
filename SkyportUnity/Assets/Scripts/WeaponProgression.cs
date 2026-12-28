using System;

// Shared combat/commerce progression. Commodity equipment (life.gear) is
// separate from the sword the player actually uses. Ranks are permanent.
public static class WeaponProgression {
 public const int MaxRank=4;
 static readonly int[] prices={20,55,120,240};
 static readonly string[] names={"旅人短剑","青铜猎刃","精锻长剑","苍穹钢刃","晶核之刃"};
 public static int Rank(int rank)=>rank<0||rank>MaxRank?0:rank;
 public static string Name(int rank)=>names[Rank(rank)];
 public static int NextCost(int rank)=>rank>=0&&rank<MaxRank?prices[rank]:0;
 public const int AmberDiscount=15,AmberSaleValue=10;
 public enum AmberGuide {None,Upgrade,SellSpare,Train,Earn}
 public static int AmberCost(int rank)=>NextCost(rank)>0?Math.Max(1,NextCost(rank)-AmberDiscount):0;
 public static int AmberShortfall(int rank,float coins)=>float.IsNaN(coins)||float.IsInfinity(coins)?AmberCost(rank):Math.Max(0,(int)Math.Ceiling(AmberCost(rank)-Math.Max(0,coins)));
 // Preserve one ore crystal for the discount. Recommend selling only
 // surplus crystals when their proceeds actually fund the next weapon.
 public static AmberGuide AmberPlan(int rank,float coins,int crystals,int tuition){
  int cost=AmberCost(rank);
  if(cost<=0||crystals<=0||float.IsNaN(coins)||float.IsInfinity(coins)||coins<0)return AmberGuide.None;
  if(coins>=cost)return AmberGuide.Upgrade;
  if(crystals>1&&coins+(crystals-1)*(double)AmberSaleValue>=cost)return AmberGuide.SellSpare;
  if(tuition>0&&coins>=tuition)return AmberGuide.Train;
  return AmberGuide.Earn;
 }
 public static bool CanUpgrade(int rank,float coins)=>rank>=0&&rank<MaxRank&&!float.IsInfinity(coins)&&coins>=NextCost(rank);
 public static bool TryUpgrade(ref int rank,ref float coins){
  if(!CanUpgrade(rank,coins))return false;
  coins-=NextCost(rank);rank++;return true;
 }
 public static int Bonus(int rank,int impact){
  rank=Rank(rank);return rank/2+((rank&1)==1&&impact==3?1:0);
 }
 public static int Damage(int rank,int impact,int baseDamage)=>baseDamage<=0?0:baseDamage+Bonus(rank,impact);
}
