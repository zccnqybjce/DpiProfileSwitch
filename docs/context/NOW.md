# 当前状态

## 当前目标

补做 [RUNBOOK.md](RUNBOOK.md) 验证清单里不需要人工操作的项。已完成；剩余项需要人工或物理操作。

## 进展

- 文档体系已建立并提交（`AGENTS.md`、`PROJECT_INDEX.md`、`README.md`、`docs/context/**`）。
- 本地 git 仓库已初始化（分支 `main`），remote 指向 GitHub 私有仓库 `zccnqybjce/DpiProfileSwitch`，`main` 与标签 `v0.1.0` 已推送。
- **文本大小探针实验已完成（2026-12-09）**：结论是必须用 WinRT `UISettingsController.SetTextScaleFactor`，运行中的程序立即生效；只写注册表或补发广播都无效。结论已写入 [DISPLAY-API-NOTES.md](DISPLAY-API-NOTES.md) 第 2 节，探针与实验代码已删除，系统文本大小已恢复为 113。
- **首版已构建并验证（2026-12-09）**：`build.cmd` 构建出 `dist\DpiProfileSwitch.exe`（`-warn:4` 无警告）；只读显示、写缩放 + 回读校验、撤销、文本大小即时生效均已在成品上验证通过。
- **第二轮验证已完成（2026-12-09）**：录制往返 3 轮无漂移、撤销（含按钮置灰）、文本大小往返（150% → 113%）、自身窗口在两块屏上缩放来回、损坏 `profiles.json` 的启动恢复均通过，逐条结果见 [RUNBOOK.md](RUNBOOK.md) 验证清单。验证用的临时程序与测试配置已删除，系统状态回到基线（内置 150%、外接 200%、文本大小 113）。
- **项目已改名（2026-12-09）**：原名 `DisplaySwitch` 与 Windows 自带的 `System32\DisplaySwitch.exe` 撞名，改为 `DpiProfileSwitch`。命名空间、产物名、配置目录、文档随之更新并重新构建；改名后只做了启动冒烟，上述验证结论针对的是改名前的构建产物。
- **已发布 v0.1.0（2026-12-09）**：加 MIT 许可证后推送私有仓库，并在 Releases 发布附带未签名 exe 的 `v0.1.0`。发布在网页完成、由用户确认；本机无 `gh` 且仓库私有，外部无法核实发布状态。
- **本地历史已重写（2026-12-09）**：为公开做准备，8 个提交的作者、提交者与 `v0.1.0` 标签的 tagger 邮箱改为 GitHub noreply 地址 `91401820+zccnqybjce@users.noreply.github.com`，历史提交里的显示器标识（完整 `monitorDevicePath`、EDID 厂商/产品码）已清除；当前 HEAD 的文件内容与重写前一致。本仓库的 git 身份已改为该 noreply 地址（全局身份未改）。**远端已同步**（2026-12-09 force push 覆盖 `main`，并删除远端旧标签后重推 `v0.1.0`）；重写前的历史保留在本地分支 `backup/pre-rewrite`，该分支不推送。

## 阻塞

无。

## 下一步

剩余验证项都需要人工或物理操作，见 [RUNBOOK.md](RUNBOOK.md) 验证清单：缺显示器、配置里没有的屏、自定义缩放 160%、开着设置页或全屏程序时的失败错误码、设置页显示 113。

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
| 测试通过 | 部分（基线、录制往返、撤销、文本大小往返、自身窗口、损坏配置文件已验证；缺显示器、配置里没有的屏、自定义缩放、失败错误码、设置页显示未执行） |
| 安装验证 | 否（未做安装分发，release 直接分发 exe） |
| 用户验收 | 否 |
| 发布授权 | 是（用户授权，已在网页发布 `v0.1.0`） |
