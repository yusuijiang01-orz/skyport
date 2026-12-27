# 矿洞首段与主城引导基线

游戏源码 ba52199f8b797698dbffb1a9643bf78be1e07adf，Unity 6000.7.1f1，BuildQA 标签 minebase99。仅 QA 工作区。版本记录所列线上 0.6 · 194fd8be9998，未联网核验，未发布。

## 实机浏览器

Windows 无头 Chrome，WebGL 2，844×390，DPR 1，触摸模拟。两个独立回环预览库，每条路线各注册一个普通账号。测试脚本读取 CAUSEWAY 坐标和 load，未写入夹具。以下目录相对 LocalPreviewQA，各含 observations.json。截图与本地账号库不进 Git。

- touch-city-20261227-105944 共 26 张。five-04-city-before、05-earn-board 显示 5 金币「前往码头接单」。06-guide、07-idle 显示南门指引，等待 4 秒前后世界坐标均为 (46.92,69.08)，通过。
- 原账号摇杆过桥回码头，接单后交付面粉。02-after-wage 显示 +12，存档版本 12 余额 17。再次过桥，10-paid-hud 显示「采购矿石」，11-buy-board 显示 6 矿石 15 金。未下单。
- 清浏览器 Cookie 后重新登录，12-restored 与存档版本 17 均确认主城和 17 金币，HUD 仍为采购矿石，通过。恢复到进城检查点 (47.79,51.54)，与退出前 (47.79,69.89) 有差异。未验证任意站位精确恢复。
- touch-mine-20261227-105851 共 18 张。从码头领班选矿洞冒险，青岩矿洞 → 选择挑战副本 → 旧采石场。默认镜头不拖动，武器 0 阶，手动攻击。07-entry 见左轨、蓝晶、闸门与两只碎岩虫。08-jump 角色头部与顶部目标区重叠，09-roll 可见翻滚与冷却。10-walk 抵闸门，血量 93，铁栏横跨视野。11-strike-0 有剑弧与命中闪白，11-strike-5 有「击破」和红色受击遮罩，12-after 生命 79。03-route 中树叶曾遮住导航画面。
- 两条路线浏览器 pageerror 均为 0。仅记录首段，未评定整关、后续敌人、真机手机、帧率或完整游玩时长。

## 复测

先确认 base99/unity.log 的 FULL_CAPITAL_WEBGL_BUILD_PASS QA，产物 MobilePreviewQA-minebase99/MioWeb，本地 X-Skyport 341485e3f3d2。候选须独立构建并替换命令中的标签。使用 Windows、Chrome、Node 22.16 和 Python Playwright，从仓库根目录依次运行，回环端口 18994 需空闲。

    python tests/mine_touch.py minebase99 mine
    python tests/mine_touch.py minebase99 city

矿洞复用默认机位、跳、滚、前推摇杆、七次攻击输入。脚本的等待值为采样计划，截图开销和敌人动作会改变落点。须逐图比对同一动作，进程成功退出不能替代画面验收。主城使用坐标反馈控制摇杆，过桥偏离时需查看末帧和坐标再判断。

## 受控夹具与静态检查

未运行注入式关卡夹具。静态核对 PortRelief、Causeway、TravelCheckpoint 和 MineHudLayout 的入口与按钮。未改项目、后端、存档或经济逻辑。
