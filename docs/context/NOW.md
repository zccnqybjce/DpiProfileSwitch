# 当前状态

## 当前目标

跑完 [RUNBOOK.md](RUNBOOK.md) 的文本大小探针实验并开始构建。实验已完成，当前处于构建阶段。

## 进展

- 文档体系已建立并提交（`AGENTS.md`、`PROJECT_INDEX.md`、`README.md`、`docs/context/**`）。
- 本地 git 仓库已初始化（分支 `main`），无 remote，未 push。
- **文本大小探针实验已完成（2026-12-09）**：结论是必须用 WinRT `UISettingsController.SetTextScaleFactor`，运行中的程序立即生效；只写注册表或补发广播都无效。结论已写入 [DISPLAY-API-NOTES.md](DISPLAY-API-NOTES.md) 第 2 节，探针与实验代码已删除，系统文本大小已恢复为 113。
- **首版已构建并验证（2026-12-09）**：`build.cmd` 构建出 `dist\DisplaySwitch.exe`（`-warn:4` 无警告）；只读显示、写缩放 + 回读校验、撤销、文本大小即时生效均已在成品上验证通过。

## 阻塞

无。

## 下一步

按 [RUNBOOK.md](RUNBOOK.md) 的验证清单补做剩余手动测试：录制往返无漂移、缺显示器、配置里没有的屏、自身窗口缩放来回、自定义缩放、损坏配置文件。

## 证据入口

- 技术事实与本机基线：[DISPLAY-API-NOTES.md](DISPLAY-API-NOTES.md)
- 已确认决策：[DECISIONS.md](DECISIONS.md)
- 设计方案（已实施）：[DESIGN.md](DESIGN.md)
- 操作与验证步骤：[RUNBOOK.md](RUNBOOK.md)
- 风险与验证缺口：[RISKS.md](RISKS.md)
- 位置映射：[MAP.md](MAP.md)

## 状态标注

| 项 | 状态 |
|---|---|
| 代码完成 | 是（9 个源文件，可构建） |
| 测试通过 | 部分（只读、写入、撤销、文本大小即时生效已验证；其余清单项未执行） |
| 安装验证 | 否（仅在本机直接运行 `dist\DisplaySwitch.exe`，未做安装分发） |
| 用户验收 | 否 |
| 发布授权 | 否 |
