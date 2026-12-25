# 王城冒险者行会区（第八座作者地标）
原创独立木石建筑与小型训练庭院，位于原计划保留地块 (104, -28, 8.02)（Blender xy 平面，z 高度）。32×22 米铺地区；主体双层，蓝灰石块、雕花梁架、交叉高坡蓝瓦、真拱门、开放木门与阳台，原创罗盘纹公会旗帜、几何公告栏、公会接待台、桌椅、酒桶、货箱、室外练习假人、座椅与分枝树木。后续室内打磨把一层灰盒换为实际木石侧墙、木结构顶梁、低位壁柱、织物旗帜、平面厚度地毯、黄铜吊灯、雕饰接待台与真实多彩书架；主入口和一层接待空间真实无阻；二层阳台只作为建筑美术，尚无楼梯及玩法功能。窗格使用实体有色几何而非参考图片，公告纸条及训练道具不是已接入的交互。
- 8 座真实地标作者模型现已全部存在并进入同一城市作者候选；原运行包仍只有 6 座，未改 Unity 或实际玩家存档。
- 作者模型 97,354 三角面、9 个模块；同源近/远景真实 SKF1 69,536 / 39,892 三角面、9 / 8 批。源候选 69,574 / 39,930，原生导出舍弃38个零面积面；保留真正一层入口、承重地面和侧院，精简瓦片、石块、局部拱饰。
- 作者和两级实际打包各 597 地面 / 1755 身体净空射线通过；整城重新打开后本体、原有路线连接和训练庭院合计 3,177 项真实几何检测通过；旧路线、六地标、商街和教堂的组合证明均保持。不是Unity实际操控/帧率验收。
- 参考仅限用户私有图，不把参考图放入仓库或贴在模型表面。
## 重建与验证
```sh
blender -b -t 5 --python-exit-code 1 --python tools/grand-capital/build_adventurer_guild.py -- Art/Town/GrandCapital/AdventurerGuild/Adventurers_District.blend /tmp/guild.png
for mode in near far; do
  blender -b -t 3 --python-exit-code 1 --python tools/grand-capital/build_adventurer_guild.py -- /tmp/guild-$mode.blend /tmp/guild-$mode.png no-render $mode source Art/Town/GrandCapital/AdventurerGuild/Adventurers_District.blend
  blender -b /tmp/guild-$mode.blend -t 3 --python-exit-code 1 --python tools/grand-capital/export_guild_lods.py -- /tmp/guild-$mode-native Art/Town/GrandCapital/AdventurerGuild/Adventurers_District.blend
done
python tools/grand-capital/verify_guild.py /tmp/guild-near-native /tmp/guild-far-native
```
重新保存作者模型会产生新哈希，应重新生成、验证所有对应统计。后续要有真实的公会委托、技能成长和训练交互，不能将本次作者布置当成已实现玩法。
