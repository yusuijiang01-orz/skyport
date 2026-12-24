# 矿洞双 Boss 原模接入（开发分支）
- 最终战：矿晶巨兽。模型来自 `Art/Bosses/QuartzBeast/Quartz_Beast.blend`，完整 18,302 三角面、22 骨。
- 中段精英：矮人符文守护者。模型来自 `Art/Bosses/DwarfRuneGuardian/Dwarf_Rune_Guardian.blend`，完整 17,972 三角面、16 骨，含盾、背镐、采掘锤。
- 两个源文件保留不变。Blender 导出 SKB1 只包含骨骼绑定的游戏模型，不包含棚拍灯光/相机/底座。Unity 运行时构建原始 UV、材质、刚性骨权重的 SkinnedMeshRenderer；无需额外 FBX/glTF 插件。
- 巨兽第一版：晶甲冲锋/撞柱破甲、左右爪三段连招、震地、低血量加速；每段锁定预警，精准滚动可打断连招。矮人第一版：锤击、盾击—横锤—重锤三段、符文震地，首次击中前预警锁定，闪避进入反击窗口。装甲破碎状态提高晶体发光强度。非完整动画库，动作由骨骼姿态曲线控制；更细的咬击、尾扫、符文盾与场地装置机制等留待 Unity 实机迭代。
- 仅源代码和素材接入；不等同于 Unity 编译成功、实机动作精度、材质视觉验收或生产发布。
- 独立检查：`python3 tools/boss-rig/verify_rig.py`；控制器测试：`dotnet run --project tests/quarry-duel/QuarryDuel.Tests.csproj`（Unity test doubles，不渲染、不模拟真实物理）。
- GitHub Actions 预检验证这些资源和逻辑。WebGL 仍需合法 Unity 授权，构建成功后才可测试实际游戏。
