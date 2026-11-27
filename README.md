# TitanEditor

TT Season 6 的 WinForms GM 工具，用于维护游戏账号、角色属性、背包、仓库和技能。此版本通过 32 位 MySQL ODBC Unicode 驱动访问 TitanLinkServer 的游戏库。物品图标、物品类别和技能名称从独立的本地目录文件 `TitanEditor.mdb` 读取。

## 在 ProjectTT 工作区使用

日常测试可以在资源管理器中双击 `TTBuild/Start-LocalEditor.cmd`。先选择账号，再选择角色即可打开角色属性、背包或技能。账号已进入游戏时，请先退出到登录界面再保存。

在工作区根目录打开 PowerShell 7。首次编译或修改 C# 源码后执行第一行，日常启动执行第二行。

```powershell
.\TTBuild\Build.ps1 -Target TitanEditor
.\TTBuild\Start-LocalEditor.ps1
```

编译产物位于 `TTBuild/bin/TitanEditor.exe`。启动器将它部署到 `TTBuild/runtime/TitanEditor`，从保留的 11.11.92 服务端工具包取出配套的 `TitanEditor.mdb`，并首次复制 `Config.ini`。在仅含源码与标准服务端配置的工作区，启动器可以采用 `GameServer/ServerConfigs/Docs & Tools/TitanEditor/TitanEditor.mdb`。已部署的图鉴和配置会保留。`-PrepareOnly` 可用于只准备运行目录。

本机启动器连接 `127.0.0.1:33307/tt_s6`，使用 `TTBuild/runtime/private/mysql-link.xml` 中当前 Windows 用户的 DPAPI 凭据，向编辑器进程传入 `TT_MYSQL_PASSWORD`。独立部署时，将 EXE、图鉴、配置放在同一目录，按目标数据库填写 `[MySQL]` 的 `Driver`、`Host`、`Port`、`Database` 和 `User`，由启动环境提供该账号的口令。修改已进入游戏的角色前，请让该账号下线，避免 GameServer 的内存存档覆盖编辑结果。

## 编译环境

使用 Visual Studio 2022 MSBuild、.NET Framework 4.8 SDK 和 4.8 Targeting Pack。可以直接打开 `TitanEditor.sln`，选择 `Release | x86` 构建。运行机器需要 .NET Framework 4.8 或更高的 4.x 版本、32 位 `MySQL ODBC 8.0 Unicode Driver` 和 32 位 `Microsoft Access Driver (*.mdb)`。
