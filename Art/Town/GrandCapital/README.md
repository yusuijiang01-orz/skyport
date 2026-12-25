# 浮空港 · 山间王城（新版美术方向）

用户否定首版 104×130 米白盒尺度，随后提供鸟瞰图和八座独立建筑参考。新版以更大的依山而建、白石蓝瓦、金饰与蓝色魔法、上城圣殿和中央广场的世界观为基准。保留原新手港和原副本，**不是另建游戏**。旧白盒仍在历史路径保存，仅作被否定的尺度验证底稿，不能直接扩放。

`plan.json` 是 280×260 米的新版预留方案（占地约为先前白盒 5.38 倍），分层高度 0/8/22 米。中轴视野走向圣殿，东侧中央传送门广场，西侧浮空魔法区，南侧原有矿洞交通衔接；中间用真实街道与树林花园连通并安排可达坡道。八座地标独立制作，有明确的功能和预留地块。规划之后已有独立三层实际地形和几何通行骨架，见下方地形章节；仍非 Unity 实际行走验证，不能称为整个新城建成。

| 地标 | 当前制作状态 |
| --- | --- |
| 天使圣殿 | 真实模型、十级石阶与近景已接入上城源码，Unity 实机待验收 |
| 中央传送门广场建筑 | 真实模型与按需近景已接入主城源码，Unity 实机待验收 |
| 魔法学院塔楼 | 真实模型、五级石阶及阅读大厅接入上城源码，技能功能与Unity验收待完成 |
| 教堂式尖顶建筑 | 预留场地，待独立模型 |
| 主城城门 | 四圆塔及实际拱门已接入主城源码，Unity 实机待验收 |
| 矿区入口大厅 | 双侧岩晶及真实通行入口已接入原连续矿洞源码，Unity 实机待验收 |
| 浮空符文塔 | 真实七级石阶、近景和符文FX已接入主城源码，Unity 实机待验收 |
| 冒险者行会 | 预留场地，待新主城两层木石模型，原港湾行会保留 |

## 传送门精度样板
`Portal/Central_Portal.blend` 为实际原创几何建模：双尖塔与逐片蓝瓦、石柱、尖拱砌石、蓝色珐琅及连续金饰嵌边、双侧柱廊、八级入口石阶、独立星盘徽记与青蓝能量旋线。实际尺寸 43.40×17.47×29.15 米。7 个建筑集合可独立调节，魔法效果单独集合。模型材质来自程序化自身参数，不把用户参考图作为贴图，不提交用户私有图。

- 作者细节版 213,592 三角面，不作为默认移动版使用；从实际保存的 Blender 文件移除微小 Bevel，烘焙近景候选 69,648 三角面；再对独立模块生成远景候选 29,944 三角面。三个层级每批均实际导出 SKF1，单批顶点 <65,535，7 批静态网格（特效另计）。生产 VRAM/Draw Call/帧率与 LOD 视觉需真实 Unity 验收。
- 63 条实际 Blender BVH 检测射线在 X -4 至 +4 米、Z 1.3 至 6 米通过中央尖拱，在三个层级都通过；基础台阶/平台的步高、坡道、角色控制器和传送功能尚未接入游戏内验证。
- 预留地块检查：全部 8 个地标的规划矩形互不重叠且位于对应标高的地块及新版范围内；不代表真实完整城市可达。中央传送门实际模型在预留 44×18×30 米内。

```sh
blender -b -t 6 --python tools/grand-capital/build_portal.py -- Art/Town/GrandCapital/Portal/Central_Portal.blend /tmp/portal-preview
blender -b Art/Town/GrandCapital/Portal/Central_Portal.blend -t 4 --python tools/grand-capital/export_portal_mobile.py -- /tmp/portal-near near
blender -b Art/Town/GrandCapital/Portal/Central_Portal.blend -t 4 --python tools/grand-capital/export_portal_mobile.py -- /tmp/portal-far far
# 将两个输出目录的 mobile-stats.json 分别保存为 Portal/mobile-near.json、Portal/mobile-far.json
python3 tools/grand-capital/verify_plan_and_portal.py
```

真实 Blender 渲染只供建筑美术验收，尚未成为 Unity 主城，未改线上或存档。

## 南城门第二座地标
[Gate/README.md](Gate/README.md) 记录城门尺寸、真实几何、三层 LOD 和110 条贯通射线验证，近景69196 / 远景30508 三角面。已接入当前主城源码，Unity待验收。

## 矿区入口大厅第三座地标
[MineHall/README.md](MineHall/README.md) 记录石拱、双翼瞭望塔、矿车、晶簇、自然贯通洞道及带地面支撑的实际几何检测。原连续矿洞入口已连接当前主城源码，Unity待验收。

## 三层城市地形与实际路线骨架
[Terrain/README.md](Terrain/README.md) 记录实际连续山体、四条可达缓坡、两组石阶、中央广场与已建6座真实地标的相对链接组装。10条路线在作者实际几何与原生远景候选网格组合均通过验证，2处未建地标保持预留。后续已有 Unity 载入、移动及原港湾/矿洞交通的源码候选，实际构建尚未验证。

## 首个主城可游览候选（Unity 源码）
[Terrain/Runtime_Candidate.md](Terrain/Runtime_Candidate.md) 记录61批真正打包的原生网格、可通行格、已有角色移动接入、码头进入/原副本返回/传送门回港和回归测试。不是已构建试玩包。

## 浮空符文塔第四座作者资源
[RuneTower/README.md](RuneTower/README.md) 记录曲面蓝石、真开口、悬晶、独立螺旋符文几何和近/远景导出验证。浮空符文塔已加入同一城市路线与运行包。

## 天使圣殿第五座地标
[AngelSanctuary/README.md](AngelSanctuary/README.md)：62.9米高、十级石阶和真实开放门廊，位于22米上城台地。该地标已完成独立建模并接入同一运行源码候选，现只缺教堂与行会，以及真正密集的居住、交易街巷。

## 魔法学院第六座作者资源
[MagicAcademy/README.md](MagicAcademy/README.md)：中央天文尖塔、双翼书斋、完整弧形穹顶、四座悬晶观测台和可通行的五级石阶/阅读室。6/8 座作者模型与Unity源码接入均已完成。未来需真实技能成长功能，不把建筑当作功能已落地。

## 东区教堂第七座作者资产（尚未进入运行包）
[Cathedral/README.md](Cathedral/README.md)：双塔尖顶、蓝瓦、玫瑰花窗、金属雕花、开放礼拜堂入口；实际作者场景链接及原生候选 LOD 验证通过。七座已具作者模型，运行源码仍为原六座，不计作游戏实机验收；冒险者行会尚未建模，整城商业级美术仍未通过。

## 冒险者行会第八座作者资产
[AdventurerGuild/README.md](AdventurerGuild/README.md)：真实木石梁架、双层行会、公告栏、开放入口及一层接待厅、真实侧庭练习假人模型。8/8 个作者地标已在同一真实主城作者场景，近/远候选模型与3,177项整城组合路径通过；没有接入公会任务/练习玩法。原 Unity 候选仍为6/8。
