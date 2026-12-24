# 浮空符文塔 · 第四座地标独立作者资源

按用户参考的高耸蓝石塔体、曲面蓝瓦尖顶、白石金饰、环形塔坪与悬浮晶石进行原创几何建模。塔宽约26.8米，南侧石阶最外至-13.835米，最高46.82米（适配28×28米、47米高度预留地块）；原地块位于中央城区 (-105, 0)，世界基准高度8米。现已在原城市规划位置接入运行候选源码。

- 6个可独立编辑的作者集合：圆形石坪和石阶、真实开口底座、曲面蓝石塔身与白石金边肋骨、尖拱长窗和晶石纹章、雕刻灯亭与曲面蓝瓦尖顶、8枚独立悬浮晶石。塔身并非直接放大普通村庄房屋。
- 实际作者169,400三角面；从最初约305,652面通过连续曲线管带和去除不可见重复内部面优化，而非靠强力近景塌缩。近景77,676三角面（去微倒角保留曲面面片），远景35,336三角面；每个网格顶点低于65,535，实际编码为六个SKF1静态候选。远景只简化高处装饰，保留实际入口、塔坪和悬浮晶石。
- 实际透明青蓝螺旋光带、31枚原创符号的实体细线和发光边线为单独作者FX；实际候选11,416三角面、22,328顶点，带每顶点Alpha，独立SKF1且不参与碰撞。当前为静态几何，后续才在Unity添加运动和专用效果播放。原参考图没有嵌入或上传仓库。
- 三个实际网格层次的BVH均通过30条入口净空射线（实测1.6米横宽、从塔坪起至少3.2米净高）与60条圆形台面通行支撑射线（入口实际是空心门廊，不是贴图）。内侧仅为小门廊，并未假装制作完整塔内楼层或副本。

复现：

    blender -b -t 6 --python-exit-code 1 --python tools/grand-capital/build_rune_tower.py -- Art/Town/GrandCapital/RuneTower/Rune_Tower.blend /tmp/rune-preview
    blender -b Art/Town/GrandCapital/RuneTower/Rune_Tower.blend -t 4 --python-exit-code 1 --python tools/grand-capital/export_rune_tower_lods.py -- /tmp/rune-near near
    blender -b Art/Town/GrandCapital/RuneTower/Rune_Tower.blend -t 4 --python-exit-code 1 --python tools/grand-capital/export_rune_tower_lods.py -- /tmp/rune-far far
    # 保存上述两目录 mobile-stats.json 为 mobile-near.json / mobile-far.json
    blender -b -t 6 --python-exit-code 1 --python tools/grand-capital/preview_rune_tower_native.py -- /tmp/rune-near /tmp/rune-native-preview
    python3 tools/grand-capital/verify_rune_tower.py

第四座独立模型已通过重新组装、导出和真实碰撞路线验证，连接到原 Unity 运行候选源码，包含可步行台阶和小门廊、按需近景和独立原作者FX。完整Unity构建仍待验证。真实 Blender 和独立原生网格渲染均不是 Unity 实机截图。

继续核对实际台阶时，发现最初圆形塔坪边缘盖住低阶踏面。已在真实石台几何开出南侧连续缺口，保留七级台阶（实际高差约0.196米），作者及两个候选层均新增21条踏面高度检测并全部通过。当前候选已据此接入实际几何采样的角色通行格，步行上台阶和返回均通过headless测试。
