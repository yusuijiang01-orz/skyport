# 主城运行候选（源码，未实际构建）

原项目的 Unity 目录已接入一个延迟加载的独立主城区域，不占用原村庄或者原矿洞位置。仍然只有三座真建筑和三层山体，其他五座地标尚未建造。位置不是持久存档字段，退出/重开默认按原港湾逻辑启动，不保存新的坐标或改动线上。

## 原游戏入口

- 原白帆码头，靠近领班后点击「前往主城」。
- 用原摇杆或 WASD 移动、右键/滑动转向，空格跳跃、K/Shift 翻滚，沿城门、阶梯、坡道至中央广场和上城。
- 矿区入口大厅正面点击「进入矿洞」，仍使用原连续矿洞、原三阶段、装备技能与Boss。现有副本冷却、奖励与撤离流程不变，回到主城原入口坐标。
- 城门外出发点或中央传送门前场可「返回白帆码头」；回程释放网格资源，还原相机与自动攻击设置。原有经营和投资状态不变，后台经营时钟继续按旧逻辑。
- 新区域暂时没有额外怪物与新经营NPC；其余五座地标预留和法阵特效未接入，使用已验证远景网格候选，后续近景保真与真正帧率待打磨。

## 模型与控制

Capital.bytes 压缩约2.84MB，32个真实原生远景网格单独分批，无外部素材图片。实际原数据来自 Terrain/combined-far.json 验收的四组网格，构建脚本逐一核对 SHA256 并烘焙真实城市变换。总124116三角面。由同一实际组合BVH下采样0.5米网格（561×521，209974个可走中心点），保守排除建筑体、陡坡/悬崖、地面支撑不连续和实体障碍，单步拆分0.1米，检测拐角与台阶高度。格子法仍不替代引擎真机碰撞与手感验证。

源代码：
- GrandCapitalData.cs 负责有界压缩文件解包、实际mesh数据和移动格验证。
- GrandCapital.cs 使用原有角色、鼠标/手机HUD、相机和原矿洞入口，按需载入并释放真正Mesh。独立 shader 材质模式不使用原码头地砖规则。
- 原入口/退出逻辑接入而非另建游戏。已有账号、经济、任务、技能、地图及原存档不改变。

复现：
    # 按各地标及地形 README 生成同一组合远景目录
    blender -b -t 4 --python-exit-code 1 --python tools/grand-capital/build_runtime_bundle.py -- /tmp/capital-far /tmp/gate-far /tmp/portal-far /tmp/mine-far SkyportUnity/Assets/Resources/GrandCapital/Capital.bytes
    python3 tools/grand-capital/verify_runtime_bundle.py
    dotnet run --project tests/capital-travel/CapitalTravel.Tests.csproj

源码/数据的7153项Headless断言及旧测试通过。实际Unity编译、移动、渲染与设备表现没有在云端运行。QA候选已加入实际WebGL的资本入口、传送门步行、矿洞往返、回港测试。用户在本机编译后，再判断是否接近正式游戏体验。未发布线上。
