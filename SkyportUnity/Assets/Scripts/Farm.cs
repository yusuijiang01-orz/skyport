using System;
using UnityEngine;
using static Form;
using static UnityEngine.Mathf;

public partial class Pass {
 int selectedPlot;
 string selectedFarmCrop=FarmCrop.Pumpkin;
 string farmFeedback="选择空地播种南瓜，成熟后再收获。";
 long farmExpectedCycle;
 bool farmArmed;

 long FarmNow()=>DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
 int FarmSlotCost(string crop)=>crop==FarmCrop.Pig?data.cost[1]:crop==FarmCrop.Fruit?data.cost[2]:data.cost[0];
 long FarmSlotDuration(string crop)=>(long)(crop==FarmCrop.Pig?data.growth[1]:crop==FarmCrop.Fruit?data.growth[2]:Max(60,data.growth[0]))*1000L;
 int FarmYield(string crop)=>crop==FarmCrop.Pig?1:3;
 int FarmStockIndex(string crop)=>crop==FarmCrop.Pig?1:crop==FarmCrop.Fruit?2:0;
 string FarmName(string crop)=>crop==FarmCrop.Pig?"仔猪":crop==FarmCrop.Fruit?"柑橘":crop==FarmCrop.Pumpkin?"南瓜":crop=="wheat"?"小麦":crop=="corn"?"玉米":"萝卜";
 string FarmErrorText(FarmError e)=>e switch {
  FarmError.InvalidPlot=>"这块地不存在",FarmError.InvalidState=>"地块数据异常，请重新进入",
  FarmError.InvalidTime=>"时间数据异常，请重新进入",FarmError.InvalidCrop=>"请选择有效作物",
  FarmError.InvalidDuration=>"生长时间无效",FarmError.CycleMismatch=>"地块已变化，请重新选择",
  FarmError.Occupied=>"这块地已有作物",FarmError.Empty=>"这块地目前是空的",
  FarmError.NotMature=>"作物还没有成熟",FarmError.AlreadyInitialized=>"旧存档已迁移",
  _=>"暂时无法操作地块"
 };
}
