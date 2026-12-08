# DisplaySwitch

记录并切换 Windows「每屏缩放比例 + 系统文本大小」的小工具，服务笔记本的两种使用形态：单独带走用，以及架高后离得较远并接上外接显示器。

> **状态：未实现。** 当前仓库只有文档，没有源码和可执行程序；未构建、未测试、未安装验证、未验收、未获发布授权。

## 计划中的用法（未实现，未验证）

1. 打开主窗口，查看当前每块屏的缩放比例与系统文本大小。
2. 把系统调成想要的样子，点「录制为新配置」保存。
3. 换形态时选中某个配置，点「切换到所选配置」，界面逐项显示成功 / 跳过 / 失败。
4. 点「撤销上次切换」回到切换前的状态。

记录范围、明确排除的项、显示器对不上时的处理方式见 [docs/context/DECISIONS.md](docs/context/DECISIONS.md)；具体设计方案见 [docs/context/DESIGN.md](docs/context/DESIGN.md)。

## 文档入口

- [AGENTS.md](AGENTS.md) — 项目规则，接手先读
- [PROJECT_INDEX.md](PROJECT_INDEX.md) — 「任务 → 文件」路由
- [docs/context/NOW.md](docs/context/NOW.md) — 当前目标、进展、下一步
- [docs/context/DECISIONS.md](docs/context/DECISIONS.md) — 已确认决策
- [docs/context/DESIGN.md](docs/context/DESIGN.md) — 未实施的设计方案
- [docs/context/DISPLAY-API-NOTES.md](docs/context/DISPLAY-API-NOTES.md) — 已核实的技术事实与本机基线
- [docs/context/RUNBOOK.md](docs/context/RUNBOOK.md) — 构建与验证步骤（未执行）
- [docs/context/RISKS.md](docs/context/RISKS.md) — 风险与验证缺口
- [docs/context/MAP.md](docs/context/MAP.md) — 目录、版本、配置、部署位置
- [docs/context/history/README.md](docs/context/history/README.md) — 历史记录索引

## 许可与署名

互操作结构体形状计划参考 `zac15987/DisplayProfileManager`（MIT），落地时在 `NOTICE.txt` 保留署名（该文件尚未创建）。本项目自身的许可尚未定义。
