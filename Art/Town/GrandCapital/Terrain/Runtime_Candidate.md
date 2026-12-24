# 主城运行候选（源码，未实际构建）

原项目的 Unity 目录已接入一个延迟加载的独立主城区域，不占用原村庄或者原矿洞位置。仍然只有四座真建筑和三层山体，其他四座地标尚未建造。位置不是持久存档字段，退出/重开默认按原港湾逻辑启动，不保存新的坐标或改动线上。

## 原游戏入口

- 原白帆码头，靠近领班后点击「前往主城」。
- 用原摇杆或 WASD 移动、右键/滑动转向，空格跳跃、K/Shift 翻滚，沿城门、阶梯、坡道至中央广场和上城。
- 矿区入口大厅正面点击「进入矿洞」，仍使用原连续矿洞、原三阶段、装备技能与Boss。现有副本冷却、奖励与撤离流程不变，回到主城原入口坐标。
- 城门外出发点或中央传送门前场可「返回白帆码头」；回程释放网格资源，还原相机与自动攻击设置。原有经营和投资状态不变，后台经营时钟继续按旧逻辑。
- 新区域暂时没有额外怪物与新经营NPC；其余四座地标预留。按需加载四座建筑近景组与原传送门、符文塔独立发光几何；帧率、切换时机与实际Unity表现待验收。

## 模型与控制

Capital.bytes 压缩约3.66MB，38个真实原生远景网格单独分批，无外部素材图片。实际原数据来自 Terrain/combined-far.json 验收的五组网格，构建脚本逐一核对 SHA256 并烘焙真实城市变换。总159452三角面。由同一实际组合BVH下采样0.5米网格（561×521，208563个可走中心点），保守排除建筑体、陡坡/悬崖、地面支撑不连续和实体障碍，单步拆分0.1米，检测拐角与台阶高度。格子法仍不替代引擎真机碰撞与手感验证。

源代码：
- GrandCapitalData.cs 负责有界压缩文件解包、实际mesh数据和移动格验证。
- GrandCapital.cs 使用原有角色、鼠标/手机HUD、相机和原矿洞入口，按需载入并释放真正Mesh。独立 shader 材质模式不使用原码头地砖规则。
- 原入口/退出逻辑接入而非另建游戏。已有账号、经济、任务、技能、地图及原存档不改变。

复现：
    # 按各地标及地形 README 生成同一组合远景目录
    blender -b -t 4 --python-exit-code 1 --python tools/grand-capital/build_runtime_bundle.py -- /tmp/capital-far /tmp/gate-far /tmp/portal-far /tmp/mine-far /tmp/rune-far SkyportUnity/Assets/Resources/GrandCapital/Capital.bytes
    python3 tools/grand-capital/verify_runtime_bundle.py
    dotnet run --project tests/capital-travel/CapitalTravel.Tests.csproj

源码/数据的7284项Headless断言及旧测试通过。实际Unity编译、移动、渲染与设备表现没有在云端运行。QA候选已加入实际WebGL的资本入口、传送门步行、矿洞往返、回港测试。用户在本机编译后，再判断是否接近正式游戏体验。未发布线上。


## 近景几何画质修复（原生资源包实际复验）
首次仅远景网格的独立解包渲染发现城墙与尖拱在近距离有明显三角缺口。因此没有把该版本当画质通过。新增四个可按需加载的实际近景压缩包，沿用原作者模型的近景候选：南城门69196、传送门69648、矿区入口66458、符文塔77676 三角面；传送门、符文塔额外接入原作者8492和11416个非碰撞发光几何三角面。靠近时只加载一个最邻近地标近景，关闭同一地标远景；离开释放近景（阈值滞回避免反复加载）。远地标保持远景。基础远景加单个近景与独立传送门FX的最大候选可见三角面213208。组合近景实际几何314870三角面（不含非碰撞FX）同样通过6216地面、18369净空和88石阶射线。

     blender -b -t 4 --python-exit-code 1 --python tools/grand-capital/build_capital_near.py -- /tmp/capital-far /tmp/gate-near /tmp/portal-near /tmp/mine-near /tmp/rune-near SkyportUnity/Assets/Resources/GrandCapital
     blender -b -t 6 --python-exit-code 1 --python tools/grand-capital/preview_native_capital.py -- SkyportUnity/Assets/Resources/GrandCapital /tmp/capital-native-preview
     python3 tools/grand-capital/verify_runtime_bundle.py

第二条直接读取真正压缩包中的几何和颜色，使用独立Blender灯光将近景与远景组合渲染，供发现模型破损；不是Unity实机画面或实际Shader截图。没有把预览远山或参考图掺入包。若设备不支持透明特效 shader，只略去非碰撞光带，保留原建筑，避免不透明带破坏画面。实际设备的帧率与加载延迟、角色新场景切换待验证。

## 第四座符文塔通行验证
真实南侧七级台阶由同一远景碰撞采样烘焙；塔坪9.425m。单步高度容错只在该窄阶梯区域放宽至0.43m，其他地面保持原0.34m，塔体和平台边缘保守阻挡。12条通行回归包含塔前至门廊 (-105,-2) 再原路下台阶。近景合并几何对入口逐0.1m、三横向采样，423条支撑、1260条身体净空通过。塔内目前只有小门廊；没有新NPC、传送或塔内副本。新增真实Unity QA场景 capital-rune，未执行。

## 第五座天使圣殿通行与近景集成（最新）
圣殿放置于 (0,99)，平台基准22米。按实际十级踏面和门廊支撑包烘焙 24.055 米厅面，真实城市往返从 (0,80.5) 至 (0,99.5)；护栏、建筑实体、平台边缘保守阻挡。0.5米格恰落石阶缝时只在极窄接缝区容许相邻两个0.2米踏面。实际合并近景验证588条地面支撑、1755条身体净空通过。13条（含圣殿往返）运行路径、旧码头和矿洞接口及近远景失效回退验证通过。
新远景包50批、228289三角面，4,828,950字节压缩，18,675,562字节解压；198472个可走格。新增独立圣殿近景12批、137946三角面、1,791,089字节。仅一个最邻近建筑使用近景；可见候选最大297398三角面，移动端实际帧率和内存需实测。原四个近景包字节保持不变。组合近景452816三角面（不含FX）。7436项真实包和实际C#控制器的headless断言通过；旧308矿洞、57技能、HUD绘制合同与6个服务端测试通过。Unity QA新增 capital-angel，未执行；尚未编译及发布。
复现命令：对远景组合与 build_runtime_bundle.py 在原 rune-far 后追加 angel-far，对 build_capital_near.py 在 rune-near 后追加 angel-near。真实建筑与地图无需重建已有游戏。其余三座地标、商业街区、NPC/交互及整体高质量城市构图仍不通过。
