# 山间王城 · 三层地形、实际建筑组装与通行骨架

按后续用户给定的鸟瞰和八座地标，以 280 × 260 米的依山阶梯城镇为基底。地形成单一连续山体，不是把原村庄放大，也不是拼贴参考图。由下港 0m、中央城区 8m、上城区 22m 三层台地、四条铺石缓坡和两组真正逐级石阶连通。中央有 44 米直径的罗盘广场；松林与花圃为当前地形的少量装饰。远山是预览布景，不是已经完成的游戏世界。

## 作者资产与几何验收

- Grand_Terrain.blend 通过相对文件链接组装现有真实南城门、中央传送门、矿区入口大厅、浮空符文塔、天使圣殿和魔法学院；原各建筑文件与位置保持独立。没有从用户原图片取材质或把原图上传。未完成的其他两座建筑只保留地块轮廓供规划，不是实际建筑。
- 四条缓坡实际坡度为 16.55%、16.55%、18.63%、18.63%，实际横向有效净宽均超过 5 米。中央直达石阶为 32+56 级、每级上升 0.25 米；踏面实际几何通过检测。后续 Unity 源码现有原角色控制器接入，实际引擎尚未编译/运行，不声称真机已爬台阶。
- 实际 10 条分支目的地路线包括城门、矿洞前后口、中心广场、传送门前场、浮空符文塔外部及学院、圣殿、两座待建建筑的外部入口。6,216 条实际 XY 起伏地面支撑射线、18,369 条身体高度路径射线（玩家半径 0.45 米的三条横向采样线、3 个身高层）与 88 条中央阶梯踏面射线全部通过。各路径中心不侵入待建建筑地块。真实 BVH 包括六座已建建筑，不靠空地图图纸检查。
- 重新独立打开 Blender 文件验证六项相对链接，实际导出九个地形 SKF1 模块。近景地形 42,303 三角面，远景 31,892；单模块顶点 <65,535。另将远景地形与六个真实远景建筑的磁盘二进制网格在同一城市坐标下组装后重跑同一批射线，全部通过，合计 285,129 三角面（不含独立魔法特效）。
- 预检曾发现建筑地块未来通行裕度不足、以及坡面减面产生潜在穿插，已通过修正路径转折和保护实际山体几何解决。这些属于实际检测捕获后修复的错误，不是已经实际试玩。
- navigation.json 保存纯米制平台多边形、缓坡、石阶、路线节点和双向连接；Walkable_Surface.bytes 保存从 Blender 实际导出的 20 三角面连续平台和坡道路面（不含楼梯，后者需引擎台阶控制）。其余大候选网格由脚本可重现导出；后续运行候选从相同合并远景网格打包至 Unity Resources。

## 复验

    blender -b -t 6 --python-exit-code 1 --python tools/grand-capital/build_grand_terrain.py -- Art/Town/GrandCapital/Terrain/Grand_Terrain.blend /tmp/capital-preview
    python3 tools/grand-capital/capital_routes.py Art/Town/GrandCapital/Terrain/navigation.json
    blender -b Art/Town/GrandCapital/Terrain/Grand_Terrain.blend -t 4 --python-exit-code 1 --python tools/grand-capital/export_grand_terrain.py -- /tmp/capital-near near
    blender -b Art/Town/GrandCapital/Terrain/Grand_Terrain.blend -t 4 --python-exit-code 1 --python tools/grand-capital/export_grand_terrain.py -- /tmp/capital-far far
    # 依六个建筑各自 README 导出远景到 /tmp/gate-far /tmp/portal-far /tmp/mine-far /tmp/rune-far /tmp/angel-far /tmp/academy-far
    blender -b --python-exit-code 1 --python tools/grand-capital/verify_combined_mobile.py -- /tmp/capital-far /tmp/gate-far /tmp/portal-far /tmp/mine-far /tmp/rune-far /tmp/angel-far /tmp/academy-far Art/Town/GrandCapital/Terrain/combined-far.json
    # 保存近远景 mobile-stats.json，并另存 terrain-00-00.bytes 为 Walkable_Surface.bytes
    python3 tools/grand-capital/verify_grand_terrain.py

仍未完成：两座建筑、城内密集街区和内部功能、实际人物动画碰撞与运动的 Unity 验收、帧率，以及玩家验收。六座远景建筑和地形已有真实 Unity 接入源码（见 Runtime_Candidate.md），不是已经构建的正式主城。

新增塔坪入口已有实际近景423条支撑与1260条净空验证。详见运行候选说明；主城仍缺密集街巷与生活经营功能。

第五座天使圣殿位于上城中心；近景组合入口验证新增588条支撑与1755条身体净空射线。真正远景碰撞网格的13条路线包括圣殿十阶及门廊往返。独立测试不代表Unity手机实机。

第六座魔法学院：真实阅读厅及五级入口石阶接入（-84,91），合并近景的693条支撑与2070条身体射线通过；格子法14条路线均通过实际C#控制器。两座待建地标及生活街区未完成。
