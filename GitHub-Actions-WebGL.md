# 浮空港 GitHub Actions WebGL 独立预览构建

工作流位于 .github/workflows/skyport-webgl-preview.yml，只对 codex/natural-mine-boss-preview 分支生效，不发布线上版本，不操作 main，不使用 live 数据库。

## 构建环境
Unity 6000.7.1f1 + WebGL；GameCI 官方 Linux 镜像 ubuntu-6000.7.1f1-webgl-4.0.0（已确认镜像存在，固定 digest）。GitHub 标准公开仓库 runner 免费，但需留意 artifact 保留与容量。初次构建从 GitHub Actions 拉取大镜像，执行前清理临时 runner 的无关 SDK 空间。

## Unity 正版授权
根据 GameCI 的 Activation 文档（https://game.ci/docs/github/activation/），Personal 许可证需要在 GitHub 仓库 Settings > Secrets and variables > Actions 设置 UNITY_LICENSE、UNITY_EMAIL、UNITY_PASSWORD。专业许可证可采用 UNITY_SERIAL + 对应账号凭据。仅通过 GitHub 原生 secrets 页面配置，永远不要把值写进源代码、日志或聊天。许可证须符合 Unity 授权条款。

工作流只检查 secret 名称是否有值，然后在构建步骤激活。不要把账号密码、授权序列或许可证直接发给代理。若初次失败是 secrets 未配置，设置后在 Actions 的失败运行中重新执行失败任务。分支尚未合并到 main 时，workflow_dispatch 在 GitHub UI 可能不可用；分支的新推送会触发构建。

## 构建与预览
- Preflight 验证 Unity 版本、场景、矿洞 mesh/nav 资源及现有两组经济测试。
- Unity 使用 WebForge.BuildCI 构建到 build/WebGL/MioWeb，不覆盖原有“站点/MioWeb”本地发布路径。
- 生成包含 Unity WebGL 资源与原有 Node.js server 的独立预览 artifact；先启动本地服务验证首页、X-Skyport 响应头、WASM 资源及本地账号 API；记录实际 Git 提交与内容版本并清除测试数据库。
- 若产物成功，下载 Actions 的 skyport-webgl-preview artifact，解压后在 server 目录运行 Node.js 24: node mobile.mjs --bundle-preview，打开 http://127.0.0.1:18780（必须使用该精确地址，不用 localhost）。预览仅使用同包目录中的 preview-harbor.sqlite；新建本地测试账号，不使用线上凭据。此为独立本地预览，不含生产数据库。
- 服务冒烟测试通过不代表游戏已实际试玩。需要玩家实机验证动作、碰撞、界面、移动端和渲染之后才合并发布。

## 实际画面验收（仅独立试玩）
CI 构建使用 SKYPORT_LOCAL_QA 编译符号，正式 Build() 不包含此入口。QA 只能在 127.0.0.1:18780 的独立游客预览、显式 QA 查询参数、且关闭在线存档时执行；QA 期间不会写存档。
有真实 artifact 之后运行 tools/playtest/verify_webgl.py，输入解压目录和验收输出目录。它用 Chromium 启动真实 WebGL，核验内容版本，实际加载城镇新喷泉/摊位和矿洞的两只原始骨骼 Boss，捕捉实际 Unity 画面；测试装备店按钮扣款与武器模型更新，运行已有战斗闭环 QA。自动选择场景用于截图，不等于真实玩家通关。无 Unity 构建时不要用占位文件运行本脚本。
