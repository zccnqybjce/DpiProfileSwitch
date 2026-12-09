# 位置与配置映射

本文件是目录、版本、配置、部署位置的权威来源。文件布局的设计意图见 [DESIGN.md](DESIGN.md)。

## 当前实际（2026-12-09 核对）

| 项 | 现状 |
|---|---|
| 项目根 | 仓库根目录，本地 git 仓库，分支 `main`，remote 指向 GitHub 私有仓库 `zccnqybjce/DpiProfileSwitch` |
| 目录内容 | 文档 + 已开始落地的构建与源码文件（见下表） |
| 源码 | `src\*.cs` 共 9 个文件，全部已创建 |
| 依赖 | 无（无 NuGet、无包管理） |
| 配置文件 | 无（用户配置在 `%LOCALAPPDATA%\DpiProfileSwitch\profiles.json`，当前尚未生成） |
| 产物 | `dist\DpiProfileSwitch.exe`（2026-12-09 构建成功，未纳入版本库） |
| 部署 | 已发布 `v0.1.0`（GitHub Releases，附带未签名 exe；由用户于 2026-12-09 确认，仓库私有、外部无法核实） |

## 计划中的位置

| 对象 | 位置 | 状态 |
|---|---|---|
| 源码 | `src\*.cs`，9 个文件 | 已创建 |
| 构建脚本 | `build.cmd` | 已创建，已执行成功 |
| 应用清单 | `app.manifest`（asInvoker + PerMonitorV2） | 已创建 |
| 外部代码署名 | `NOTICE.txt` | 已创建 |
| 许可证 | `LICENSE`（MIT） | 已创建 |
| 构建产物 | `dist\DpiProfileSwitch.exe` | 已构建（不入库） |
| 用户配置 | `%LOCALAPPDATA%\DpiProfileSwitch\profiles.json`，同目录保留 `.bak` | 运行时生成 |
| 损坏配置备份 | `%LOCALAPPDATA%\DpiProfileSwitch\profiles.json.corrupt-<时间戳>` | 运行时生成 |
| `.gitignore` | 仓库根 | 已创建（忽略 `dist/`） |

## 版本

- 目标框架：.NET Framework 4.8
- 编译器：系统自带 `csc.exe`，版本见 [DISPLAY-API-NOTES.md](DISPLAY-API-NOTES.md) 第 3 节
- 项目版本号：`v0.1.0`（标签已推送，release 已发布）

## 部署

已发布 `v0.1.0`：GitHub 私有仓库 `zccnqybjce/DpiProfileSwitch` 的 Releases，附带未签名的 `DpiProfileSwitch.exe`。发布在网页完成，由用户于 2026-12-09 确认；本机无 `gh`、仓库私有，外部无法核实发布状态。未做安装分发。
