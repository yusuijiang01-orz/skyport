# 入口左轨矿车 · 美术候选

基线为 ba52199f8b797698dbffb1a9643bf78be1e07adf，原 NaturalMine 文件的 Git 对象编号及大小见 [baseline.txt](baseline.txt)。地形、导航、矿道入口、可破坏支柱和补给箱沿用原件。原轨道靠墙的另一根钢轨已有部分埋进岩体，搁浅矿车靠墙侧嵌入岩缝，临近轨道的轮缘由垫木和止轮块支撑。仅对地面同坐标的拆分顶点合并法线，减轻湿面三角形接缝。新增 6 组 SKM1 网格，共 5,448 个三角面，车灯使用有距离衰减的材质光照。没有新增碰撞、实时 Light 或阴影贴图。

## 素材与授权

- [Rock Face 03](https://polyhaven.com/a/rock_face_03) 用于岩壁和装载的碎岩。
- [Gravelly Sand](https://polyhaven.com/a/gravelly_sand) 用于地面。
- 两者均来自 Poly Haven，按[站点资产许可](https://polyhaven.com/license)使用 [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)。仅使用贴图数据。六份 1K JPG 的校验值见 [cc0-sha256.txt](cc0-sha256.txt)。下载模板为 https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/{id}/{id}_{map}_1k.jpg ，map 取 diff、nor_gl、rough。
- 矿车、铜件、车灯、晶簇由 build_siding.py 原创生成，复用项目木材和铁材。原有主岩壁、轨道、矿井支架及其他资产的权属保持原样。
- 原始 JPG 不进 Unity。pack_surfaces.py 调整色调，将每套缩至两张 512² PNG。底色走 sRGB，线性 RGB 分别储存切线法线 X、Y 和重映射的粗糙度。原 build_slate_detail.py 与 build_earth_detail.py 仅供历史对照，生成新版本时最后运行 pack_surfaces.py。

## 复现与检查

在仓库根目录使用 Python 3.11、bpy 4.4、NumPy 1.26 和 Pillow。将六张校验过的 JPG 放在 .mine-work 下。贴图、模型、验证、预览可独立运行。

```powershell
python tools/natural-mine/pack_surfaces.py
python tools/natural-mine/build_siding.py
python tools/natural-mine/verify_siding.py
python tools/natural-mine/verify_props.py
python tools/natural-mine/preview_siding.py
```

- [标准跟随视角](offline-route.png) 取角色局部 z=-10.5，向前看，镜头后退 4.8 米，垂直视野 48°。[侧轨近景](offline-wagon.png) 用于检查车轮、灯具和装载。
- 两张均是 Blender Cycles 双线程 CPU 离线小样，从导出后的 SKM1 读回。使用独立布光与 Principled 材质近似，不包含运行时闸门、封边、角色、战斗或 UI。以 Unity 实机为准。
- verify_siding.py 检查 SKM1 索引、法线、绕序、UV、纹理导入、材质绑定和车灯坐标。按原导航左侧两角探针的行变化逐段裁切三角形，离可行走角色中心的最小余量约 0.054 米。此值不包含角色模型宽度。
- QA 请在 Unity 6000.7.1f1 和 WebGL 核对着色器目标 3.0、实际法线方向、贴图压缩、近墙角色穿插与相机遮挡、进出矿井的切线计算及帧耗、第三段双支柱灭灯。未执行游戏验收。
