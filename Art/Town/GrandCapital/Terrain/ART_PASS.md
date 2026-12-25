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

## 第二轮：真实台地和王城轮廓整改（08:12–08:22）

旧不可通行的裸岩斜面已从独立作者候选实物移除，改为两层下城、三层上城的26个实心梯形挡墙地块，沿原缓坡与中轴阶梯的实际宽度留开口；细砌石、台地拱形壁龛、石柱、栏杆、蓝瓦塔亭和真实植被均为三维网格。两侧新增16米宽、各56级的真实王城阶梯，保留原路线。大门补充六座圆形瞭望塔；宫殿补充两翼和更高拱门；原天使雕像18个实际雕刻网格按屋顶真实锚点放大1.42倍，原有六个地标源文件及殿内入口未改。中央广场周边增加五处大型花园、金色铺装轴线。程序化连续远山高程场、雪线、云层及植被为真实作者布景；森林使用7种可复用实际网格，非贴图。
- 独立重开候选，验证6216条地面、18369条身体净空、88原踏面、符文塔423/1260、圣殿588/1755及学院693/2070，新增两座侧阶梯366支撑和1080身体净空全部通过。旧运行数据的原验证脚本结果不变。两座新阶梯未加入Unity控制器和网格导航。
- 城市新增作者几何333590三角面（还未生成移动端LOD）；原运行资源、官方发布及存档均未修改。需要按分区/距离分批并大幅减面；不能把作者网格面数或此画面称为手机帧率通过。
- 仍不通过目标图美术验收：中城区建筑体量与密集街区、雕花藻井、窗框、屋瓦、石材及自然植被质感还不足，用户也明确指出细节不足。下一阶段以真实近景模块细节为验收单位，保留之前被认可的喷泉与商铺标准，不继续堆放重复房屋或伪装截图。

独立渲染俯瞰与步行视角：
    blender -b Art/Town/GrandCapital/Terrain/Grand_Terrain_ArtPass.blend -t 6 --python-exit-code 1 --python tools/grand-capital/preview_capital_art_pass.py -- /tmp/capital-art aerial
    blender -b Art/Town/GrandCapital/Terrain/Grand_Terrain_ArtPass.blend -t 6 --python-exit-code 1 --python tools/grand-capital/preview_capital_art_pass.py -- /tmp/capital-art promenade

## 第三轮：精细商业街接入实际王城作者场景

西侧中央城区原有一座重复小亭屋与冲突装饰替换为48×26米的连排商业街（[-59,14,8.02]，街面朝南）。真实3座不同外立面、逐片瓦、雕花拱窗、阳台、三道贯通拱门和用户先前认可的五类实际商品摊位、罗盘喷泉、灯笼、徽记。15个原源实例、1个实际作者建筑集合链接到同一王城，243133三角面，原六个建筑、原雕像尺度及原运行版不动。所有10份Blender链接为相对路径，能从仓库独立重开。喷泉两层水面和八道喷流仅为预览效果，和原来已存在的Unity动态喷泉不混淆；没有新增运行时商店或经济奖励。

整城实际BVH测试发现两处必须修复的真实接入问题：
1. 链接但未求值的对象matrix_local在新场景中读成单位阵，导致真实罗盘喷泉错放进商厅。现从已保存平移/Euler/缩放构建矩阵，并逐实例复核相对变换。
2. 原商街测试只到本地x±20；真实广场连接跨过0.205m高侧石缘，检测不通过。已在原模型两侧石缘各开启2.6m通行口并移开花盆，路径延至±23.2m再实际重新导出近远景，近景141405三角面21批、远景81970三角面20批，均通过1311地面/3888身体净空。
最终组合后，中心广场到商街连接另有483地面/1431身体净空射线，独立重开实物文件后每项再次通过。总计7113项新街区及连接射线；同时旧路线6216/18369/88、旧三地标入口及双侧宽阶梯原证明保持。原Unity地图、资源包、视角、经济、技能、存档皆未改动。

商街真实近景细部质量明显优于此前重复小亭屋；但完整王城仍需继续丰富两翼主要建筑、自然植被、街巷密度与真实引擎材质、交互和移动端预算。目前只接入作者候选，不代表已发布游戏或美术终验通过。

    blender -b Art/Town/GrandCapital/Terrain/Grand_Terrain_ArtPass.blend -t 6 --python-exit-code 1 --python tools/grand-capital/preview_capital_art_pass.py -- /tmp/capital-art merchant
    blender -b Art/Town/GrandCapital/Terrain/Grand_Terrain_ArtPass.blend -t 6 --python-exit-code 1 --python tools/grand-capital/preview_capital_art_pass.py -- /tmp/capital-art merchant-close

### 东区真正的建筑体量与细节（第七座作者地标）
原预留东北教堂地块已经加入真实的双塔尖顶教堂，白色分层建筑、蓝色屋顶、实体黄铜玫瑰纹样、真实入口与主礼拜堂中轴。实际整城作者链接 11 个；组合重新打开后新增 3,972 条室内及连接区射线全通过，旧 6,216/18,369 城市路线、商街 7113 项及各入口、双侧阶梯检查全部保持。源模型及近远景开发说明见 [Cathedral](../Cathedral/README.md)。原 Unity 运行包仍未修改；远处密度、近景环境、完整特色街巷和实机性能仍待验收。
