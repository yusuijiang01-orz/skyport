# 浮空港 Skyport

Unity WebGL 游戏与 Node.js 服务端。

- SkyportUnity：Unity 工程，使用 ProjectSettings/ProjectVersion.txt 指定的版本。
- server：账号、存档和经营服务源码。需要支持 node:sqlite 的 Node.js。

先构建 WebGL 并将产物放入 server/MioWeb，再运行 server/mobile.mjs。运行时数据库保存在项目目录之外的上一级。请勿提交数据库或凭据。
