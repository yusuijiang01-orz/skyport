# 矿区入口大厅 · 原创三维建筑

面向低城区 40 × 28 × 17 米地块，按用户想要的白灰石大尖拱、屋顶蓝瓦、双翼矿业看守塔、木梁雨棚与左右天然矿晶山壁独立建模。入口不是贴图、背景板或填满的假门。完整洞道正后两端开放，铺地和岩壁是真实几何；侧轨矿车不挡主通道。预留未来从大主城进入原有连续矿洞的入口，当前未改变原游戏中的矿洞或路线。

- 8 个可编辑资产集合：中央石拱与山墙、主屋顶、两侧翼楼及木柱廊、贯通自然岩洞、两侧晶矿岩壁、铺地/铁轨/矿车。
- 作者版 224,464 三角面，实际约 39.38×27.40 米、最高 16.33 米；最低岩面 -0.41 米作为地下交界。近景候选 66,458、远景候选 31,772 三角面，分别实际编码为八个 SKF1 静态网格，单批顶点均小于 65,535。近景去小倒角，远景只减面装饰外壳，实际洞道与地面保持不动。导出候选未纳入 Unity 场景。
- 三个层级分别在实际 Blender BVH 中做 49 条贯通射线（中央净空至少 6 米宽 × 4.5 米高），与 70 条连续地面支撑射线。全部通过。不能证明实际角色碰撞、传送或设备帧率。
- 独立材质及几何，原用户参考图不嵌入模型、不提交仓库。

```sh
blender -b -t 6 --python-exit-code 1 --python tools/grand-capital/build_mine_hall.py -- Art/Town/GrandCapital/MineHall/Mine_Hall.blend /tmp/minehall-preview
blender -b Art/Town/GrandCapital/MineHall/Mine_Hall.blend -t 4 --python-exit-code 1 --python tools/grand-capital/export_mine_hall_lods.py -- /tmp/minehall-near near
blender -b Art/Town/GrandCapital/MineHall/Mine_Hall.blend -t 4 --python-exit-code 1 --python tools/grand-capital/export_mine_hall_lods.py -- /tmp/minehall-far far
# Copy exported mobile-stats.json into mobile-near.json / mobile-far.json
python3 tools/grand-capital/verify_mine_hall.py
```

真实 Blender 渲染供美术验收。此版本尚无完整主城/实际矿洞入口。

渲染棚内另有一块位于地块之后的深色背板，用来避免尚未连接的后端入口透出摄影棚白光。它不在任何作者建筑集合/候选游戏网格中，不是实际矿洞连接或封堵；贯通射线不包含摄影棚。
