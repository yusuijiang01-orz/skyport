# 回旋刃 · 本地战斗候选

基线 5a24fcd383c046acd42aceb7b0179b2dd90d2fe7，分支 codex/astra-combat-lab。版本记录所列线上版本 0.6 · 194fd8be9998，本项未同步。没有修改服务器、存档字段、价格、掉落、NPC 或关卡。

## 玩法与验收条件

- 完成两单配送后在猎人装备店用 20 金买青铜猎刃。第二槽默认风刃突进。用装备店左下角切换为回旋刃，再点右侧试剑。选择仅在本次会话生效，重载恢复突进。切换免费，不刷新冷却。
- 矿洞按第二槽双月图标或 I。两种招式共用 7 秒冷却、输入缓冲与解锁条件。突进可追击，回旋刃需要先贴身，单体伤害较低。武器 1 到 4 阶基础伤害分别为 2 / 3 / 3 / 4，暴露目标多 1 点。小怪未起手时受径向击退。没有新增无敌帧或直接破甲。
- 独立九帧全身 IK 与骨盆转身，前摇 0.18 秒，从右侧 75 度起向前、左、后扫一圈，0.54 秒进入可翻滚收招，0.56 秒后可接潮刃，0.87 秒回防。用相邻采样的连续角区间判定，半径 2 米，高差上限 1.05 米，沿用大型敌人接触半径补偿和矿洞通行检测。每次施放每敌限一次。
- 使用原第二槽状态机和 Act.GaleSkill 动画轨道，日志中的 play-GaleSkill 表示共用轨道，undertow-cast 和 undertow-damage 区分实际招式。技能选择保存在 Pass 实例中，后续如需账号记忆应单独设计。

## 验证方法

在隔离工作树中使用 Unity 6000.7.1f1 的 -batchmode -nographics -buildTarget WebGL -executeMethod CapitalFullMobileBuild.BuildQA，设置 SKYPORT_QA_TAG=astra。运行以下 PowerShell 命令时每次使用新的 RUN 标识。两个入口均使用仓库 server/town.json 和独立访客数据库。不要提交这些数据库或构建输出。

```powershell
$env:SKYPORT_QA_TAG='astra'
$env:SKYPORT_QA_UNDERTOW='1'
$env:SKYPORT_QA_RUN='s3'
python -X utf8 tools/grand-capital/verify_full_city_webgl.py
$env:SKYPORT_QA_RUN='n3'
$env:SKYPORT_QA_MANUAL='1'
$env:SKYPORT_QA_GALE_FIRST='1'
python -X utf8 tools/grand-capital/verify_normal_growth_loop.py
```

## 过程记录

- 首次编译发现 TouchAtlas 局部变量重名，改名后通过。HUD 测试夹具同步技能状态和白色定义。Unity 自带 .NET SDK 10.0.303 本地覆盖 TargetFramework=net10.0，未修改工程目标。quarry-duel 1161 项、tide-skill 176 项、mine-hud 三阶段三画布通过。这些属于无引擎测试。
- 首个受控访客 s1 在购剑和换装后未命中。原因是测试只移动了敌人模型，下一帧原控制器用 center 复位。同步测试实体位置后 s2 通过。装备店截图暴露中文字库缺字，改用现有字形并检查 984 个所需字形全部覆盖。
- 普通访客 n2 摇杆推进 460 毫秒后过早挥空，敌人反击造成 7 点伤害。保留失败录像。后续只延长测试推进时间，保持技能半径、怪物行为和无敌时间不变。

## 最终实测

Unity 6000.7.1f1 WebGL QA 构建成功，日志 astra-final.log。以下两次测试在本机后台 Chrome 844×390 触屏模拟运行同一份 WebGL，隔离站点端口不同，服务端源码参与站点版本计算，故两次本地编号不同。

- 受控访客 d538ce7374b6，LocalPreviewQA/MobileBrowser-astra-s3/result.json。真实购剑、换装、技能槽点击通过。gale-spin-pose.png 在 0.350 秒前方损血 2、后方 0。扫完前后各 2，原地收招，冷却内再次请求无效。巨兽护甲损血 0 且裂纹不变，关门与起手打断无伤害。风刃突进命中 3、位移 1.91724 米，护甲及衔接潮刃通过，潮刃升级场景通过。
- 普通访客 0fbec3f031e0，LocalPreviewQA/NormalGrowthLoop-astra-n3/。无 QA 状态注入，跳过序章，两单配送 5→17→29 金，购剑剩 9 金，切换后步行进矿。触屏摇杆推进 655 毫秒再点第二槽，自动攻击关闭，clip=0.250 秒造成 2 点伤害，命中时生命 100。重载后矿洞门口检查点、9 金与武器 1 阶保持。见 undertow-actual.webm、08b-undertow-release.png、undertow-direct-touch.json 和 result.json。证据仅保留在该工作树，不随 Git 提交。
- 未测实体手机、正式发布包、完整双 Boss 通关或长时间留存。转身沿用全身 IK，未做专门的斜坡支撑脚锁定。建议集成时复核坡地脚滑、低帧率观感及双 Boss 全程平衡。若主线修改了装备店、第二技能轨道或 QA 入口，按功能逐段合并并重跑上述测试。
