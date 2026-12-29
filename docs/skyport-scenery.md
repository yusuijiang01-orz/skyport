# 浮空港 · 听风台

从主街沿喷泉右侧的石板路向东，到白帆码头上桥。走到长桥转角，北边通往王城，南边的灯笼坡道通往听风台。沿坡道走到罗盘中心，向南看双汐岛，向东看天衡阁。下坡回到转角后向西回港。

## 游戏相机实拍

| 主街与星槎行宫 | 白帆长桥与王城南门 |
| --- | --- |
| ![主街](skyport-scenery/street.png) | ![长桥](skyport-scenery/bridge.png) |
| 暮夜码头与引航灯 | 听风台与双汐岛 |
| ![码头](skyport-scenery/dock-night.png) | ![听风台](skyport-scenery/terrace.png) |

## 场景结构

沿用 `Assets/Valley.unity` 及原有角色控制器。主港建造时，`Harbour.cs` 调用 `HarborVista.cs` 生成远海与群岛，`WindTerrace.cs` 生成栈道和平台。远岛是有视差的三维远景，当前可步行探索的新增区域是栈道和听风台。没有新增传送点或改动账号、任务、奖励规则。

平台中心在世界坐标 X 46、Z −74，较长桥高 8.4 米。坡面网格与角色共用高度曲线。修改坡道时，同时检查 `CausewayFloor` 的边界、桥头栏杆开口、桥上方向提示与存档恢复。

## 本地复测

在仓库根目录运行下列命令。如 Unity 安装在其他位置，将 `SKYPORT_UNITY_EXE` 设置为 6000.7.1f1 的编辑器路径。

```powershell
python tools/playtest/fast_preview.py render --scenes isles-street,isles-street-night,isles-plaza,isles-dock,isles-dock-night,isles-bridge,isles-east,isles-south,isles-meadow,isles-walk,isles-ramp,isles-terrace,isles-terrace-night,isles-return
```

`isles-walk` 通过游戏移动逻辑往返，检查坡面高度、左右护栏、平台外沿、安全区和内存中的存档点恢复。其余机位用于画面对比。输出在 `LocalPreviewQA/FastPreview` 下，每次运行独立保存。检查日志中的 `WIND_TERRACE_WALK_PASS`，并核对着色器编译信息和实际画面。截图取自编辑器游戏相机，不含界面。
