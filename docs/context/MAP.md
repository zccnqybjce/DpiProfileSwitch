# 位置与配置映射

本文件是目录、版本、配置、部署位置的权威来源。文件布局的设计意图见 [DESIGN.md](DESIGN.md)。

## 当前实际（2026-12-09 核对）

| 项 | 现状 |
|---|---|
| 项目根 | 仓库根目录，本地 git 仓库，分支 `main`，无 remote |
| 目录内容 | 仅文档：`AGENTS.md`、`PROJECT_INDEX.md`、`README.md`、`docs/context/**` |
| 源码 | 无 |
| 依赖 | 无（无 NuGet、无包管理） |
| 配置文件 | 无 |
| 产物 | 无（未构建） |
| 部署 | 未部署，无发布授权 |

## 计划中的位置（均未创建）

| 对象 | 位置 | 状态 |
|---|---|---|
| 源码 | `src\*.cs`，9 个文件 | 计划 |
| 构建脚本 | `build.cmd` | 计划 |
| 应用清单 | `app.manifest`（asInvoker + PerMonitorV2） | 计划 |
| 外部代码署名 | `NOTICE.txt` | 计划 |
| 构建产物 | `dist\DisplaySwitch.exe` | 计划 |
| 用户配置 | `%LOCALAPPDATA%\DisplaySwitch\profiles.json`，同目录保留 `.bak` | 计划 |
| 损坏配置备份 | `%LOCALAPPDATA%\DisplaySwitch\profiles.json.corrupt-<时间戳>` | 计划 |
| `.gitignore` | 仓库根 | 待代码落地后再补 |

## 版本

- 目标框架：.NET Framework 4.8
- 编译器：系统自带 `csc.exe`，版本见 [DISPLAY-API-NOTES.md](DISPLAY-API-NOTES.md) 第 3 节
- 项目版本号：未定义

## 部署

未部署，未获发布授权。分发方式待核实。
