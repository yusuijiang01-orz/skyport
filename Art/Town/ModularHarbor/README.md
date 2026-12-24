# 浮空港 · 港城建筑零件库 v1

这是原有公会、港口杂货店的真实可编辑三维零件，不是图片贴在方块上。本批为制作流程资产，不替换线上地图或原有 Unity 碰撞。

- 16 个 Blender Collection Assets，保留 751 个原始独立几何部件、材质和修改器，复组后共 20,621 三角面。
- 以米为单位，Z 向上，-Y 面街；每个资产有 collection instance offset 锚点、局部尺寸、三角面数（见 JSON）。
- 地基、墙体木构、瓦顶、石拱入口、两种窗户、侧窗组、双灯笼、双旗帜、烟囱、罗盘徽记、帆布棚、柜台、商品陈列分别可选、替换或实例化。墙体本身是原固定尺寸整体壳体，尚不是任意长度的墙板网格；窗灯旗可单独复用。
- 打开 `Harbor_Modules.blend`，Scene 02 为实际拆件，Scene 03 为用同批零件重新装配的港口杂货屋示例。Scene 01 保留两份原模型的源坐标，仅用于几何验证，原店铺与公会在这个验证场景会重叠。Asset Browser 中选择当前文件的 Collection Assets，可拖入资产，在其他场景中通过实例锚点布置；要编辑独立几何，可从原集合创建副本或 Make Instances Real。
- 模块生成时对原 751 个对象逐项比对修改器求值后的网格拓扑、顶点、材质颜色和实例世界矩阵，零偏差。重新打开保存的 .blend 后实际导出组合商铺为一份 SKF1 静态网格：43,377 顶点、19,767 三角面、1,451,772 字节，满足索引预算；该商铺只是美术示例，未改变城镇运行时，也未声明已通过 Unity 性能测试。后续更换具体建筑须检查原碰撞、互动位置与实际手机渲染。

## 重建与验证

从仓库根目录：

```sh
blender -b -t 6 --python tools/harbor-modules/build_modules.py -- Art/Town/ModularHarbor/Harbor_Modules.blend /tmp/skyport-modules
python3 tools/harbor-modules/verify_modules.py
blender -b Art/Town/ModularHarbor/Harbor_Modules.blend -t 4 --python tools/harbor-modules/export_assembly.py -- /tmp/provisioner.bytes
```

预览来自 Blender 原始模型渲染，不是 Unity 游戏画面。CI 的无 Blender 检查锁定源文件和生成文件的 SHA-256、模块/配方结构；完整几何复组与原生静态烘焙验证已在 Blender 4.3.2 执行。
