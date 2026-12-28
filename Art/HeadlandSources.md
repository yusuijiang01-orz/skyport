# 浮空港环境材质来源

`SkyportUnity/Assets/Resources/Headland/` 使用 [Poly Haven](https://polyhaven.com/) 的 1K JPG 材质，按 [CC0](https://polyhaven.com/license) 提供。文件名沿用素材标识，基础色省略 `_diff_1k`，OpenGL 法线图以 `_nor_gl` 结尾。

| 材质 | 本地用途 |
| --- | --- |
| [Cobblestone Floor 05](https://polyhaven.com/a/cobblestone_floor_05) | 街道、广场铺装和细节法线 |
| [Cobblestone Floor 07](https://polyhaven.com/a/cobblestone_floor_07) | 山村旧石路 |
| [Bark Willow 02](https://polyhaven.com/a/bark_willow_02) | 树干和木构件 |
| [Mossy Rock](https://polyhaven.com/a/mossy_rock) | 岩石、墙脚、石缝、矿洞和主城表面 |
| [Weathered Brown Planks](https://polyhaven.com/a/weathered_brown_planks) | 码头和木桥 |
| [Leafy Grass](https://polyhaven.com/a/leafy_grass) | 林地 |
| [Grass Path 2](https://polyhaven.com/a/grass_path_2) | 土路和路肩 |

镜头后处理采用独立编写的 Unity 内置管线着色器。技术参考包括 [KinoObscurance](https://github.com/keijiro/KinoObscurance) 的屏幕空间遮蔽思路及 [Unity Post Processing](https://github.com/Unity-Technologies/PostProcessing) 的泛光和调色流程。未引入这两个项目的代码或运行时依赖。

## 字体与港口原画

登录、菜单标题和序章使用 [Noto Serif SC](https://github.com/google/fonts/tree/main/ofl/notoserifsc) 的静态字重 570 中文子集，重命名为 Harbor Mincho。网页内嵌 WOFF2，Unity 使用 HarborMincho.ttf。保留原作者的版权信息和 [SIL OFL 1.1](../SkyportUnity/Assets/Resources/HarborMincho-OFL.txt) 授权。

原画使用内置 image_gen 生成，再移除画中的固定飞空艇。压缩后的底图为 [title-backdrop.jpg](../server/title-backdrop.jpg)。船体、螺旋桨、旗帜、鸟群、水面与灯塔由网页实时绘制。游戏内侧栏复用同一底图。

### 初稿提示词

A single original, wide 16:9 atmospheric landscape painting as full-bleed key art for the title screen of Skyport, a small seaside trading-adventure RPG. No lettering or typography anywhere, no UI. Hand-painted background artist quality, confident economical brushwork and crisp readable shapes in the focal area with dry edges and a delicate gouache texture, beautiful light that feels observed from life. A bright late spring morning in a modest medieval cliffside port, seen from the cool shade of an old stone arcade high above a sheltered blue-green harbor. Deliberate asymmetric composition for a game menu: the entire left third is the quiet deep petrol shadow of an enormous ivy-covered stone arch and dark foreground parapet in rich subtle shade, softly painted, uncluttered, very low contrast with room for a title later. The arch recedes into the top. Through the opening across the center and into the right side, pale sunlight strikes a single striking weathered ivory lighthouse with one broad rust red horizontal band and a slate lantern cap, about 70 percent across the frame. The lighthouse stands on a rocky outcrop connected to a lively harbor of a few white plaster and dark oak cottages, slate tile and muted ochre roofs, long piers, and small white lateen sails. In the foreground on the right a tiny brass compass rose crowning a circular stone fountain, a few deep violet foxgloves and delicate meadow grasses. A single small ochre canvas airship with a wooden gondola drifts above the water at the middle distance. A few faraway soft, blue, steep coastal peaks. A summer sky with magnificent luminous cream cumulus clouds, pale silver light sparkling on the tide, translucent marine haze. Restrained palette of ultramarine, celadon, warm parchment, umber and a single strong red accent. Thoughtful quiet storytelling like a beautifully illustrated travel book. Human scale harbor. Keep a few details sharp and edges selectively broken. Do not include people, dragons, huge castles, magical particles, spotlights, border, typography, text, logo, signature, watermarks, fake UI, oversaturated cyan, high contrast HDR, digital airbrush or 3D render. Wide cinematic image, edge to edge.

### 清理底图提示词

Make a clean background plate for a 16:9 video game scene. Preserve this image exactly including the framing, the entire shaded arch and the lighting. Erase only the one small floating airship in the sky near the center, including the gondola, replacing it with continuous soft cloudy sky so a fully animated airship can fly in front later. Keep every boat on the water. Leave the lighthouse at the right, the garden, foreground fountain, water, quay and everything else unchanged. No lettering. Same dimensions.
