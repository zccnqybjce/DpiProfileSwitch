# 设计方案

> **设计已按此实施（2026-12-09）。** 实现细节以 `src\` 下的代码为准。范围与排除项以 [DECISIONS.md](DECISIONS.md) 为准，技术事实以 [DISPLAY-API-NOTES.md](DISPLAY-API-NOTES.md) 为准。

## 文件布局（计划，均未创建）

```
build.cmd                    调用 csc.exe 的构建脚本
app.manifest                 asInvoker + PerMonitorV2
NOTICE.txt                   外部代码署名
src\Program.cs               [STAThread] 入口
src\NativeMethods.cs         显示配置相关的全部 P/Invoke 与结构体
src\DisplayConfigService.cs  枚举、身份识别、缩放读写、档位换算
src\TextScaleService.cs      文本大小读写（WinRT vtable 互操作）与降级路径
src\Models.cs                MonitorInfo / Profile / Snapshot / ApplyItem
src\ProfileStore.cs          配置持久化
src\SwitchEngine.cs          录制、应用、撤销、匹配、结果
src\MainWindow.cs            代码构建的 WPF 主窗口
dist\DpiProfileSwitch.exe       构建产物
```

## 构建（计划）

命令行见 [RUNBOOK.md](RUNBOOK.md)。源码必须 UTF-8 with BOM，且只能使用 C# 5 语法，约束见 [DISPLAY-API-NOTES.md](DISPLAY-API-NOTES.md) 第 3 节。

## 互操作层

- 全部 P/Invoke 与结构体集中在 `src\NativeMethods.cs`。
- `header.type` 用 `int` 而不是枚举，保证 -3 / -4 能原样往返；`targetAvailable` 用 `int`；字符串字段用 `CharSet.Unicode` + `ByValTStr`。
- 结构体使用默认顺序布局，**不加 `Pack`**。尺寸与档位换算公式见 [DISPLAY-API-NOTES.md](DISPLAY-API-NOTES.md) 第 1 节。
- 启动时断言各结构体尺寸与实测值一致，不一致直接报错。

## 文本大小

- 读写路径见 [DISPLAY-API-NOTES.md](DISPLAY-API-NOTES.md) 第 2 节。
- **主路径（已验证）**：WinRT `Windows.UI.ViewManagement.Core.UISettingsController.SetTextScaleFactor((percent + 0.5) / 100.0)`，运行中的程序立即生效；写完回读注册表核对，不一致即报失败。
- 该调用需要手写 vtable 委托（激活工厂 → 静态接口 `RequestDefaultAsync` → `GetResults` → 槽 10），集中放在 `src\TextScaleService.cs`，不依赖 winmd。
- 降级路径：API 不可用或核对失败时，改为只写注册表，结果项标「成功」并附注「部分程序需重新打开或注销后生效」。不自动重启资源管理器，不自动注销。

## 配置档案

- 位置：`%LOCALAPPDATA%\DpiProfileSwitch\profiles.json`。先写临时文件再替换，并保留 `.bak`。
- 解析失败时把坏文件改名为 `profiles.json.corrupt-<时间戳>` 并告警，不静默丢弃。
- 序列化用 `JavaScriptSerializer`；`createdAt` 存 ISO-8601 字符串。
- 字段：
  - 顶层：`formatVersion`
  - 配置：`name`、`createdAt`、`textScalePercent`、`monitors[]`
  - 显示器：`devicePath`、`edidManufactureId`、`edidProductCodeId`、`connectorInstance`、`isInternal`、`gdiName`、`friendlyName`、`scalePercent`（读不到时为 `null`）

## 匹配规则

1. 先按 `devicePath` 精确匹配。
2. 不中时退化到 EDID 对（`edidManufactureId` + `edidProductCodeId`），**仅当两侧都唯一**才采用。
3. 内置屏（`outputTechnology == 0x80000000`）只有一块，EDID 规则天然无歧义。
4. 存在歧义时报「有多台相同显示器，无法确定对应关系，请重新录制」，绝不猜测。
5. GDI 名与 `sourceId` 只用于显示，永不参与匹配。

## 应用流程

重新枚举 → 生成切换前快照 → 匹配 → 逐块写缩放并**重新读取校验**（读回不等于目标即报失败）→ 写文本大小 → 刷新界面。

- 单项失败不中断其余，逐项报告；不自动回滚，撤销按钮是逃生舱。
- 只有初始枚举失败才整体中止，此时尚未改动任何设置。

## 撤销

- 单级、仅内存、**不落盘**；重启后不可用，无快照时按钮禁用。
- 应用前捕获**所有当前活动显示器**的缩放与文本大小，包含「原本没有 `TextScaleFactor` 值」的标记，保证往返精确。
- 撤销会消耗快照，之后按钮置灰。不做多级，不做重做。

## 界面

代码构建的 WPF 主窗口，简体中文，字体 `Microsoft YaHei UI`，标题「显示设置配置切换」。四个分区：

1. **当前状态**：文本大小 + 每块屏的分辨率、缩放、推荐值、可选范围，带刷新按钮。
2. **已保存的配置**：名称 + 摘要。
3. **操作**：`切换到所选配置`、`录制为新配置`、`覆盖所选配置`、`重命名`、`删除`、`撤销上次切换`。
4. **上次操作结果**：逐项显示成功 / 跳过 / 失败，带文字而不只靠颜色。

底部状态栏。约束：

- 窗口设固定 `Width` / `Height` 与 `MinWidth` / `MinHeight`，不用 `SizeToContent`。
- 应用期间置灰界面并防重入；应用后若窗口跑出工作区则重新居中。
- 引擎内部不读取任何窗口尺寸。
- 监听 `WM_DISPLAYCHANGE` 自动刷新当前状态；**不做自动切换**。

## 边界处理

- 目标百分比不在 `DpiVals` 中，或超出该屏的可选范围：报跳过并说明原因，不静默钳制。
- 自定义缩放（如 160%）读不出来：显示「缩放 未知」，录制时存 `null` 并告警，应用时跳过；不四舍五入到最近档位。
- 同一 source 出现多条 path（克隆模式）：按 (`adapterId`, `sourceId`) 去重后再应用。
- 接入或拔出显示器：只刷新显示，不自动切换。

## 署名

`NOTICE.txt` 注明互操作结构体形状参考 `zac15987/DisplayProfileManager`（MIT）。
