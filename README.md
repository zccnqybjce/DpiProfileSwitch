# DpiProfileSwitch

记录并切换 Windows「每屏缩放比例 + 系统文本大小」的小工具，服务笔记本的两种使用形态：单独带走用，以及架高后离得较远并接上外接显示器。

> **状态：首版已实现、构建，并已发布 v0.1.0。** 源码在 `src\`，用 `build.cmd` 生成 `dist\DpiProfileSwitch.exe`；基线、录制往返、撤销、文本大小往返、自身窗口缩放来回、损坏配置恢复已在本机验证，其余验证清单项需要人工或物理操作、尚未执行；未做安装分发、未验收。

## 下载与运行

- 从 [Releases 页面](https://github.com/zccnqybjce/DpiProfileSwitch/releases) 下载 `DpiProfileSwitch.exe` 直接运行：无需安装、无需管理员。exe 未签名，Windows SmartScreen 可能提示未知发布者。
- 或自行构建：运行 `build.cmd` 生成 `dist\DpiProfileSwitch.exe`（需要 64 位 Windows、.NET Framework 4.8 与系统自带的 `csc.exe`）。

## 用法

1. 运行 `DpiProfileSwitch.exe`，查看当前每块屏的缩放比例与系统文本大小。
2. 把系统调成想要的样子，填名称后点「录制为新配置」保存。
3. 换形态时选中某个配置，点「切换到所选配置」，界面逐项显示成功 / 跳过 / 失败。
4. 点「撤销上次切换」回到切换前的状态。

记录范围、明确排除的项、显示器对不上时的处理方式见 [docs/context/DECISIONS.md](docs/context/DECISIONS.md)；具体设计方案见 [docs/context/DESIGN.md](docs/context/DESIGN.md)。

## 文档入口

- [AGENTS.md](AGENTS.md) — 项目规则，接手先读
- [PROJECT_INDEX.md](PROJECT_INDEX.md) — 「任务 → 文件」路由
- [docs/context/NOW.md](docs/context/NOW.md) — 当前目标、进展、下一步
- [docs/context/DECISIONS.md](docs/context/DECISIONS.md) — 已确认决策
- [docs/context/DESIGN.md](docs/context/DESIGN.md) — 设计方案（已实施）
- [docs/context/DISPLAY-API-NOTES.md](docs/context/DISPLAY-API-NOTES.md) — 已核实的技术事实与本机基线
- [docs/context/RUNBOOK.md](docs/context/RUNBOOK.md) — 构建与验证步骤
- [docs/context/RISKS.md](docs/context/RISKS.md) — 风险与验证缺口
- [docs/context/MAP.md](docs/context/MAP.md) — 目录、版本、配置、部署位置
- [docs/context/history/README.md](docs/context/history/README.md) — 历史记录索引

## 许可与署名

本项目采用 [MIT 许可证](LICENSE)。互操作结构体形状参考 `zac15987/DisplayProfileManager`（MIT），署名见 [NOTICE.txt](NOTICE.txt)。
