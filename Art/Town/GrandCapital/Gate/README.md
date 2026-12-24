# 浮空港 · 南城门

用户参考中的白灰石城墙、四座圆塔、城垛、金色饰边、天使徽记与开放拱门独立建模，统一新版山城的蓝灰白石与金饰，但不复制外部贴图。现为原项目的实际 Blender 制作资产，不是游戏截图。

- 约 75.01 × 12.71 × 20.42 米（主体顶高 20.27m，底部略低于地平面 0.15m）；位于 76×18×21 米南城门预留范围内。四座圆形独立塔、两面幕墙、中央门楼及天使浮雕共 8 个可编辑集合。
- 圆塔逐块装饰石材、交错砌石、拱形蓝色墙面窗、悬挑托石和真实开放城垛；两侧幕墙可见城垛走道和楼梯，中央保留完整的真实拱门空间与打开状态的木门，天使徽记采用实际浮雕羽毛和人物轮廓。
- 通行验证：从城门前后贯通、横向 -4.8～+4.8 米、高 0.2～7.3 米共 110 条 BVH 射线在作者模型、近景、远景全部无交叉。此为几何开口，不是游戏中可行走、爬楼梯或人群交互测试。
- 作者版共 235,620 三角面；保存后重新打开 Blender、移除微小 bevel，并仅对门楼附加饰面进行轻度减面，得近景 69,196 三角面，独立模块减面得远景 30,508 三角面；实际烘焙 SKF1 候选，各八模块顶点少于 65,535，可按地标批次合并，仍需真实 Unity LOD/移动端性能验收。原始高细节不直接用作运行时默认模型。
- 原出生港湾、线上版本、存档和游戏地图未修改。后续待与主城地形/城墙/城门入口及可交互功能接入。

```sh
blender -b -t 6 --python-exit-code 1 --python tools/grand-capital/build_city_gate.py -- Art/Town/GrandCapital/Gate/City_Gate.blend /tmp/gate-preview
blender -b Art/Town/GrandCapital/Gate/City_Gate.blend -t 4 --python-exit-code 1 --python tools/grand-capital/export_gate_lods.py -- /tmp/gate-near near
blender -b Art/Town/GrandCapital/Gate/City_Gate.blend -t 4 --python-exit-code 1 --python tools/grand-capital/export_gate_lods.py -- /tmp/gate-far far
# 将两输出目录的 mobile-stats.json 保存为 Gate/mobile-near.json 和 Gate/mobile-far.json。
python3 tools/grand-capital/verify_city_gate.py
```
