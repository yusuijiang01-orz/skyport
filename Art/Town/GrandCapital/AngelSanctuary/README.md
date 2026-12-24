# 天使圣殿 · 主城最高地标独立作者资产

按最新鸟瞰与独立正立面参考创造真实的白石柱廊、层叠深蓝瓦屋顶、金饰尖拱和宏伟翼像，作为山城最高一层的天际线核心。原参考图片没有使用为贴图，也没有上传仓库。

- 本地宽约72.55米、深32.11米、最高62.91米。适配既有上城(0,99)、基准22米与74×34×65米预留体量；与主城组装后最高约84.91米。
- 12个独立作者集合、真正立体的十级前场中央石阶、实际敞开的主尖拱、可走门廊、后部小圣坛、双侧带真实体积石柱及蓝釉镶嵌的窗门、三层真实屋顶（分级瓦片、山墙、屋脊和金饰）。两侧门仅为装饰入口，不是功能按钮。
- 立体天使翼像独立成组。作者雕塑包含连续体积长袍及飘动披肩、真实颈和头部面部轮廓、鼻、眼睑、唇、分层发丝、自然向下伸开的手臂与实际手指、细金环；两只翼的实际主要飞羽、次级和覆盖羽、曲面羽轴均为独立几何。雕像不是临时人物贴图/立绘。
- 独立作者几何218,450面，实际保存Blend。两次源优化将中间作者327,818面降到目前数量，移除不可见砖背/瓦侧面，保留实际柱廊轮廓与每块瓦片顶面；修复侧屋顶下和门廊上的几何空隙、石阶/台面共面。近景移除微倒角后137,946三角面，远景68,837面。远景不使用近景细瓦与庭院薄铺石/羽轴重复面，保留八排粗粒度错缝蓝瓦簇、真实地面轮廓、门廊结构与翼像主要剪影。每个SKF1模块低于65,535顶点与2.2MB。
- 每个实际层级均验证42条中央尖拱净空、91条庭院支撑、50条前入口踏面高度；实测4.2米净宽、距地4.3米净高。建筑内部仅为实体相通空腔和小圣坛，不冒充完整副本或功能系统。

复现：

    blender -b -t 6 --python-exit-code 1 --python tools/grand-capital/build_angel_sanctuary.py -- Art/Town/GrandCapital/AngelSanctuary/Angel_Sanctuary.blend /tmp/angel-preview
    blender -b Art/Town/GrandCapital/AngelSanctuary/Angel_Sanctuary.blend -t 4 --python-exit-code 1 --python tools/grand-capital/export_angel_sanctuary_lods.py -- /tmp/angel-near near
    blender -b Art/Town/GrandCapital/AngelSanctuary/Angel_Sanctuary.blend -t 4 --python-exit-code 1 --python tools/grand-capital/export_angel_sanctuary_lods.py -- /tmp/angel-far far
    # 将各输出 mobile-stats.json 保存为相应 source manifest
    blender -b -t 6 --python-exit-code 1 --python tools/grand-capital/preview_angel_sanctuary_native.py -- /tmp/angel-near /tmp/angel-native-preview near
    blender -b -t 6 --python-exit-code 1 --python tools/grand-capital/preview_angel_sanctuary_native.py -- /tmp/angel-far /tmp/angel-native-preview far
    python3 tools/grand-capital/verify_angel_sanctuary.py

当前5/8座独立模型已制作；圣殿已接入同一主城运行源码，详见 Terrain/Runtime_Candidate.md 的第五座集成记录。作者独立验收记录仍保留原始时间与数据。手机帧率、真实材质与人物移动需本地 Unity 构建后验收。独立 Blender/原生网格预览不等于真实 Unity 运行截图。
