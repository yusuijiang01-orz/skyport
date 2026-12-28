# 旧采石场 · 角色与巨兽造型稿

这组文件供美术检查。Unity 仍引用项目原有的角色、怪物和动作。

| 文件 | 用途 |
| --- | --- |
| Mio-guide.png、Quartz-guide.png | 按矿洞参考画面生成的三视设计稿。原画只有主角背影，脸部细节属于补充设计。 |
| Mio.blend、Quartz.blend | 可编辑静态模型。Sculpt 集合中只有一份模型，单位为米，Z 轴向上，正面朝 -Y。用 Cycles 渲染检查着色。 |
| Mio.glb、Quartz.glb | 旋转检查轮廓、材质分区和顶点色。未烘焙 Blender 程序材质，针织、皮革和岩石细节以 .blend 为准。 |
| Mio-model.png、Quartz-model.png | 同一个三维模型的正、侧、背正交渲染。相机略微俯视以呈现脚底接地关系。 |
| Mio-portrait-model.png、Mio-knit.png、Mio-boots.png | 同一模型的面部多角度、毛衣及鞋靴近景渲染。 |

## 复现

使用 Python 3.11、bpy 4.4.0、NumPy 1.26.4 和 SciPy 1.15.2。建议在独立环境里执行。下面两条生成命令会覆盖同名模型和渲染结果，请先另存手工修改的文件。

```sh
python -B mio.py --both
python -B guardian.py
```

单独运行 `python -B verify.py` 可以回读两份 Blender 源文件，检查网格数据和坐标，重新导入两个 GLB 并核对物体数量、三角面总数和主角顶点色通道。

## 使用限制

脚本按解剖部位分组，部分组名沿用游戏骨骼名称。网格包含交叠的独立部件，尚未做动画拓扑、UV 展开、贴图烘焙、LOD、骨骼绑定及表情。巨兽按岩猿轮廓设计，没有沿用旧模型的角和尾巴。绑定时需要重新核对关节位置、拳击触地、旧攻击范围和动作时间。尚未进行 Unity 或 WebGL 实机测试。
