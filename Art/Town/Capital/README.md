# 浮空港 · 主城（第一版空间白盒）

此目录是现有 Skyport 的原创大型主城制作资产；用户要求不能只是新手小村。没有替换原地图，不含 Unity 场景入口、实际 NPC 或保存逻辑。

- 104 × 130 米区域，南部到港入口，19 米高门塔，12 米净宽/至少 8 米高的可通行拱门。下城中心罗盘广场、市场和工匠区；20 米长的坡道抬升 4 米至上城，公会/学院与北端 39 米最高点的建筑群。
- 原模块化库的可编辑集合实例、原创喷泉、独立原创石墙/城门/高塔；所有空间尺寸与路网使用同一 `layout.json`。三张 Blender 渲染从人体高度及总览审查尺度，绝非实机。
- Blender 4.3.2 重新打开真实 .blend 检查 30 个建筑/墙体包围盒，装饰超出名义包围盒最多 0.36 米；路网计算在 0.45 米角色半径外另留 0.40 米边界。门拱核心范围实际几何最低 9.10 米。共 208,902 三角面（含路线地表和预览标尺），30 个建筑逻辑组成；生产版需要建筑级静态合批与视距裁剪，不能把细零件作为独立运行时绘制对象。
- 路线验证在 0.5 米栅格、禁止切角，从南门入口到 11 个功能坐标全部可达。入口至中心广场 44 米，至市场/工匠约 63 米，至最高公会/学院 122 米（4 米/秒约31秒，不是实机耗时）。地形坡度 20%。实际 Unity 碰撞、角色爬坡、遮挡、镜头与 NPC 互动待接入验证。

```sh
python3 tools/capital/verify_layout.py Art/Town/Capital/routes.json
blender -b -t 6 --python tools/capital/build_capital.py -- Art/Town/Capital/Capital_Blockout.blend /tmp/capital-preview
blender -b Art/Town/Capital/Capital_Blockout.blend -t 4 --python tools/capital/verify_model.py
```

下一批：高质量入城区域、可实际步行的地面/碰撞网格、从现有港湾的独立传送与功能区基础交互。场景白盒不可当作已上线主城。
