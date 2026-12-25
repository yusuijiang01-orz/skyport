# 东部教堂式尖顶建筑（作者候选）
原创三维模型、实体不对称双塔（最高约50m）、高坡蓝瓦、白石分层门廊、真实金属玫瑰花窗和侧向扶壁。中轴穿过开放入口到28米深的礼拜堂中轴；未开发剧情、交互、可玩副本与照明。窗格为实体带颜色的几何闭合装饰，不是烧录参考图。
- 本地作者模型：`Eastern_Cathedral.blend`，11 个模块；世界位置 (85, 96, 22.01)（Blender x、y 水平，z高度）。六座原地标与商街保持，教堂第七座位于原预留区域。
- 同一建筑脚本的 `near`/`far` 版本保留门廊、地基、扶壁及主轮廓，分级精简小型玫瑰窗的花瓣、雕饰细分、砖瓦。实际 SKF1 导出 267,144 / 149,660 三角面，17 / 9 批。只验证了原生候选，不是 Unity 性能验收。
- 作者本体及两个原生候选各通过942条地面及2,799条身体净空检测；在整城作者场景中再次验证本体与实际连接路线共1002条支撑及2970条净空（3972项），并独立重开链接及验证六座旧地标、商街和原通行路线。实际 Unity 源码与资源包不变。
- 设计参考仅由用户提供用于私有视觉核对；未使用其图像作为模型材质，未进入公开仓库。

## 重建、导出及测试
从仓库根目录执行。两个 LOD 的中间文件和打包原生字节为可再现的候选，本仓库仅保存高精度源、真实导出统计与可运行验证器，不将它们写入游戏 Resources。
```sh
blender -b -t 5 --python-exit-code 1 --python tools/grand-capital/build_cathedral.py -- Art/Town/GrandCapital/Cathedral/Eastern_Cathedral.blend /tmp/cathedral.png no-render
for mode in near far; do
  blender -b -t 5 --python-exit-code 1 --python tools/grand-capital/build_cathedral.py -- /tmp/cathedral-$mode.blend /tmp/cathedral-$mode.png no-render $mode source Art/Town/GrandCapital/Cathedral/Eastern_Cathedral.blend
  blender -b /tmp/cathedral-$mode.blend -t 4 --python-exit-code 1 --python tools/grand-capital/export_cathedral_lods.py -- /tmp/cathedral-$mode-native Art/Town/GrandCapital/Cathedral/Eastern_Cathedral.blend
done
python tools/grand-capital/verify_cathedral.py /tmp/cathedral-near-native /tmp/cathedral-far-native
```
Blender 重新保存源模型通常产生不同文件哈希；若重建新版本，须重新记录源和实际两级导出的统计以及整城重开证明，而不是复用现有哈希。
