# 魔法学院塔楼｜第六座主城地标

根据用户给出的正立面方向重新原创建模：白石椭圆形学院主楼、深蓝弧形穹顶、两翼书斋、中央高尖顶、金饰天文仪盘和四座悬晶台。所有网格真实可编辑，没有引用或嵌入用户的参考图片。金饰、蓝窗、悬晶和细瓦均为三维几何及原作者材质。将来作为技能研习、职业成长与魔法学术区域，目前不声称已经实现NPC、技能界面、职业树或对应奖励。

## 真实尺度与场景资源
- 原作者几何 82,402 三角面；独立的 11 组可复用、可编辑 Asset Collections。宽45.16米、深32.63米、高43.375米，符合 (-84,91) 上城22米台地的46×34×44米规划包络。
- 真正开放南侧入口，五级0.2米石阶通向1米高学院地坪，中央大厅内设有阅读桌、真实书架、书籍及讲台；这些是实物几何，不是插图。保留教室中央通行走廊。
- 作者和两套导出分别对真实几何检测：42条入口和大厅净空射线、77条地面支撑、25条真实踏面、20条台阶与平台接缝支撑射线全部通过；检测通行宽3.3米、地坪以上最高3.6米。近景 82,402 / 远景 56,840 三角面，远景保留主体轮廓和真实通行空间，省略密集瓦片、书籍、灰浆薄面等近景细节，并减少局部装饰。
- 本轮只完成独立模型、真实近远景资源候选和验证脚本。仍未加入原游戏运行包；城市源地图及现有5座地标保持原样。下一轮接入同一地图，重跑源包实际网格、通行、控制器和原经济回归。Unity实机 FPS、材质、角色移动与职业功能待验证。

## 复验
    blender -b -t 6 --python-exit-code 1 --python tools/grand-capital/build_magic_academy.py -- Art/Town/GrandCapital/MagicAcademy/Magic_Academy.blend /tmp/academy-preview
    blender -b Art/Town/GrandCapital/MagicAcademy/Magic_Academy.blend -t 4 --python-exit-code 1 --python tools/grand-capital/export_magic_academy_lods.py -- /tmp/academy-near near
    blender -b Art/Town/GrandCapital/MagicAcademy/Magic_Academy.blend -t 4 --python-exit-code 1 --python tools/grand-capital/export_magic_academy_lods.py -- /tmp/academy-far far
    # 把两个目录的 mobile-stats.json 保存为本目录 mobile-near.json / mobile-far.json
    blender -b -t 6 --python-exit-code 1 --python tools/grand-capital/preview_magic_academy_native.py -- /tmp/academy-near /tmp/academy-native near
    blender -b -t 6 --python-exit-code 1 --python tools/grand-capital/preview_magic_academy_native.py -- /tmp/academy-far /tmp/academy-native far
    python3 tools/grand-capital/verify_magic_academy.py /tmp/academy-near /tmp/academy-far

原生资源预览是读取实际 SKF1 位置、法线、RGB 渲染的独立 Blender 画面，不代表 Unity 实机。
