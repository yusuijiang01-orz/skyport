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
