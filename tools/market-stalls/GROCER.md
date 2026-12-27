# Venue 2 · 杂货摊

仅替换 PortArt 原有摊位分支中 kind 为 2 的渲染。两档资源、纹理或着色器不可用时继续尝试 market-2.bytes（SKF1），其后保留原程序化模型。交互点、围栏、商店逻辑与角色代码不变。

## 资源与预算

- 使用交接包中修复棚顶后的 market-grocer-near.glb、market-grocer-far.glb。来源与 SHA-256 见 grocer-sources.json。五种 Poly Haven CC0 原料来自交接清单。运行时无需 GLB、插件或网络。
- SGP1 小端文件以魔数、12 组材质与三角面数开头。每组保存顶点数、索引数、图块号、RGB/金属度/粗糙度/法线强度。每顶点 12 个 float32，按位置、法线、切线含符号、UV 排列。随后为组内 uint16 索引。反射 Z 并调整绕序和切线符号，图像 V 轴转换至 Unity。
- 每档 1 个子网格，共用 1 个材质。12 组通过顶点参数复用 6 个带边距纹理区。两张 1024² 图集分别使用 sRGB 底色与线性法线 XY、粗糙度 B。按 RGBA32 含 mip 估算两图约 10.67 MiB，实际依平台压缩。当前 PNG 合计 2,304,693 字节。近远模型合计 1,172,184 字节，均在建镇时加载。
- LODGroup 屏幕相对高度阈值 0.24。近档 13,338 面，远档 6,134 面。远档沿用已验证版，比 5,000 面目标多 1,134。正常单相机主渲染一次 draw，另有原城镇静态阴影烘焙。未测手机 GPU 帧耗。
- 项目光照保持原昼夜与港口阴影，粗糙度和金属度参与高光。木材按原街区暖色校准。未实现 GLB 可选的柠檬 IOR 与 specular 扩展。

## 复现

在仓库根目录运行，导出需要交接目录、Python、NumPy、Pillow。仅验证已提交资源时跳过首行。

```powershell
python tools/market-stalls/export_grocer.py <GLB目录>
python tools/market-stalls/verify_grocer.py
python tools/market-stalls/verify_market.py
python tools/playtest/fast_preview.py render --separate-desktop --scenes grocer-original,grocer-near,grocer-far,grocer-counter-original,grocer-counter
```

后缀 original 在当前场景临时显示旧 SKF1，far 在同一机位强制远档，near 和 counter 使用正常 LOD。仅限隔离 Editor QA。近档另检验损坏文件头和全零 UV 拒绝路径。仍需游玩验证实际跨阈值切换、围栏移动、购买及 WebGL 表现。
