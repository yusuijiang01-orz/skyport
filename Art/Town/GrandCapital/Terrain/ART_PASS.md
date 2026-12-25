# 主城整体美术试验稿：不再以独立建筑数量为验收

2026-12-25 08:02 用户重新并列主城目标图与现有组装场景，明确指出差距太大。首轮整体整改保留原项目、280×260m实际地形、六座真实地标与原通行骨架。暂缓另外两座地标，先把城作为完整建筑群而不是独立建筑展示场。原参考仅在私人会话中使用；仓库未引入参考图、贴图截图或外部音乐。

新独立作者候选 Grand_Terrain_ArtPass.blend 与可复现脚本：
- 正面王城视线：真实高拱、塔亭及背后城堡轮廓围合天使圣殿；不是改个镜头就算达标。
- 实体南墙向两侧延伸；上下层由分段白石挡墙、城垛及柱塔接续，保留旧阶梯和缓坡开口，实际检测第一版塔柱侵入路线后更改位置。
- 中央区与上城采用石质铺装与实际金色地面嵌条；增加蓝晶路灯、花园和九处真实装饰性街区亭屋。
- 雪山为程序化多层几何远景；这里只是作者场景布景，未进入 Unity 运行包，禁止称为实际实机截图。
- 用户参考细节仍不足：城市坡地、成组的帝王台阶、城堡轮廓、街巷/屋檐层次、植被形态、实际运行材质和魔法效果都待持续打磨。经济、学院技能及交互尚未因本稿改变。

复现：
    blender -b Art/Town/GrandCapital/Terrain/Grand_Terrain.blend -t 6 --python-exit-code 1 --python tools/grand-capital/build_capital_art_pass.py -- Art/Town/GrandCapital/Terrain/Grand_Terrain_ArtPass.blend /tmp/CapitalArtPass.png
    blender -b Art/Town/GrandCapital/Terrain/Grand_Terrain_ArtPass.blend -t 4 --python-exit-code 1 --python tools/grand-capital/verify_capital_art_pass.py

候选与现有运行地图分离，保留原源码、资源包和原经济/副本的最新可验证状态。仅当整体美术与实际通行通过再实施移动端预算、原生网格和碰撞网格接入，随后用本机 Unity 构建验证。
