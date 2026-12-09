# 显示设置相关技术事实

本文件是技术事实的权威来源，其他文档只写摘要 + 链接。

**核验范围**：2026-12-08 只读探测，Windows 11（OS 10.0.26200）x64，本机两块显示器（1 内置 + 1 外接）。2026-12-09 追加「文本大小」写入实验，以及用成品做的写入与切换验证（缩放写入、录制往返、撤销、自身窗口缩放来回、损坏配置恢复）：期间临时改过缩放与系统文本大小，结束时已恢复为内置 150%、外接 200%、文本大小 113。除特别注明外均为**只读探测**。标注「待核实」的条目不得当作结论使用。

## 1. 每屏缩放比例（未公开的 CCD 接口）

| 项 | 结论 | 证据 |
|---|---|---|
| 读取 | `DisplayConfigGetDeviceInfo`，`header.type = -3` | 本机两块屏均返回成功 |
| 写入 | `DisplayConfigSetDeviceInfo`，`header.type = -4` | 与开源实现一致；**2026-12-09 已在本机执行写入并回读一致**（外接 200% → 175% → 撤销回 200%，另在录制往返中多次写入 125% / 175% / 150% / 200%） |
| 归属 | 缩放是 **source** 的属性，用 `adapterId` + `sourceId`，不是 target | 本机按 source 定位读取成功 |
| 读取结构体 | `DISPLAYCONFIG_SOURCE_DPI_SCALE_GET { header; int minScaleRel; int curScaleRel; int maxScaleRel; }`，32 字节 | `Marshal.SizeOf` 实测 |
| 写入结构体 | `DISPLAYCONFIG_SOURCE_DPI_SCALE_SET { header; int scaleRel; }`，24 字节 | `Marshal.SizeOf` 实测 |
| 对齐 | 默认顺序布局（对齐 4）。**不要加 `Pack = 8`**，否则调用返回 87 | 实测 |
| 生效方式 | 无需注销，即时生效 | 开源项目结论；2026-12-09 本机写入后回读一致，界面与显示器列表随即更新 |

### 档位换算

`DpiVals = { 100, 125, 150, 175, 200, 225, 250, 300, 350, 400, 450, 500 }`

- 推荐档位索引 `recIdx = -minScaleRel`
- 当前百分比 `= DpiVals[recIdx + curScaleRel]`
- 可选范围 `= DpiVals[recIdx + minScaleRel] … DpiVals[recIdx + maxScaleRel]`
- 写入时 `scaleRel = 目标档位索引 - recIdx`

### 枚举与身份

- `QueryDisplayConfig(QDC_ONLY_ACTIVE_PATHS = 0x2)` 需两段式取缓冲；**mode 数组不能传 `IntPtr.Zero`**（实测返回 122）。
- 身份取 `DisplayConfigGetDeviceInfo` type 2（`DISPLAYCONFIG_TARGET_DEVICE_NAME`，用 **target** 的 `adapterId` + `id`）中的 `monitorDevicePath`（EDID 派生）。
- **`monitorFriendlyDeviceName` 在本机两块屏上都是空字符串**，不可用于显示或匹配。
- 本机两块屏的 `sourceId` 均为 0，**必须用 (`adapterId`, `sourceId`) 组合**定位。
- 结构体尺寸（`Marshal.SizeOf` 实测）：`DISPLAYCONFIG_PATH_INFO` = 72，`DISPLAYCONFIG_TARGET_DEVICE_NAME` = 420，`DISPLAYCONFIG_SOURCE_DEVICE_NAME` = 84。

### 交叉验证（仅诊断用途）

`HKCU\Control Panel\Desktop\PerMonitorSettings\<key>\DpiValue` 的值与 `curScaleRel` 完全一致（本机为 0 与 4）。**不作为写入路径。**

## 2. 系统文本大小

| 项 | 结论 |
|---|---|
| 位置 | `HKEY_CURRENT_USER\SOFTWARE\Microsoft\Accessibility` → 值 `TextScaleFactor`，`REG_DWORD` |
| 本机当前值 | **113**（2026-12-08 只读读取） |
| 粒度与范围 | 1% 粒度，100–225；不能按 5% 取整 |
| 键或值缺失 | 视为 100；撤销时若原本无此值应删除该值，而不是写 100 |
| `HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Accessibility` | 本机**不存在**（曾被误认为正确路径） |
| 同键其他值 | `CursorColor`、`CursorType`、`CursorSize`，与本项目无关，不读写 |
| **写入方式（已核实）** | WinRT `Windows.UI.ViewManagement.Core.UISettingsController.SetTextScaleFactor(double)`，**未打包的普通桌面进程可直接调用** |
| **运行中的程序是否即时变化（已核实）** | **是**。调用后系统发出与手动操作相同的广播，Edge、记事本、任务栏等立即重排，无需重启程序或注销 |
| 只写注册表（已核实无效） | 系统不产生任何广播，任务栏与设置页尺寸不变 |
| 写注册表 + 复现真实广播序列（已核实无效） | 设置页与任务栏截图前后完全一致 |

### 2.1 写入调用链（2026-12-09 本机实测）

- 该类**不能直接激活**：`RoActivateInstance` 返回 `0x80004001`（E_NOTIMPL），必须走工厂。
- 激活：`RoGetActivationFactory(HSTRING("Windows.UI.ViewManagement.Core.UISettingsController"), IID_IInspectable)` 返回 `hr = 0`。
- 静态接口 IID `{eb3c68cc-c220-578c-8119-7db324ed26a6}`；`RequestDefaultAsync()` 在 vtable 槽 6，返回 `IAsyncOperation<UISettingsController>`。
- 异步对象的接口 IID 在本机为 `{bc3153c5-58d0-5b0b-a9a5-1b7cc2faef5f}`。**实现时应通过 `IInspectable::GetIids` 动态取得，不要硬编码**。`IAsyncInfo` = `{00000036-0000-0000-C000-000000000046}`，`get_Status` 在槽 7（0=Started 1=Completed 2=Canceled 3=Error）。
- `IAsyncOperation<T>` 只有 3 个方法：Completed 的 get/put 占槽 6、7，`GetResults` 在槽 8。
- 控制器实例的默认接口 IID `{78a51ac4-15c0-5a1b-a75b-acbf9cb8bb9e}`，方法按元数据顺序排在槽 6 起：`SetAdvancedEffectsEnabled(bool)`、`SetAnimationsEnabled(bool)`、`SetAutoHideScrollBars(bool)`、`SetMessageDuration(uint)`、`SetTextScaleFactor(double)` → **`SetTextScaleFactor` 在槽 10**。
- 编译期无法引用该类型：系统只有 `C:\Windows\System32\WinMetadata\*.winmd`，缺少联合元数据 `Windows.winmd`（`csc` 引用会报 CS0012；`Assembly.LoadFrom` 加载 winmd 被 CLR 拒绝，`0x80131515`）。**实现用 P/Invoke + 手写 vtable 委托，不依赖 winmd。**
- 文档称该 API 需要 IoT `systemManagement` 能力；本机未打包、无包标识的桌面进程调用成功。**其他系统版本或打包环境下是否仍可用：待核实。**

### 2.2 数值映射：系统按 `trunc(value × 100)` 取整

| 传入 | 结果 |
|---|---|
| `1.13` | 112（掉 1%） |
| `1.134` / `1.135` / `1.139` | 113 |
| `1.005` / `1.255` / `2.255` | 100 / 125 / 225 |

**必须传 `(percent + 0.5) / 100.0`**，直接传 `percent / 100.0` 会掉 1%。写入后应回读注册表核对。

### 2.3 真实生效时的广播序列（探针记录）

`WM_SYSCOLORCHANGE(0x0015)` → `WM_SETTINGCHANGE(0x001A)` wParam=42 lParam=0 → wParam=0 lParam=`"WindowsThemeElement"` → wParam=24 / 4131 / 34 / 13（lParam 为空串）→ wParam=42 lParam=`"WindowMetrics"`，整体跨度约 0.3–5.5 秒。

### 2.4 已排除的做法

- 只写注册表：探针未收到任何广播，任务栏与设置页尺寸不变。
- 写注册表 + 复现上面的广播序列：设置页与任务栏截图前后一致。
- 用 UIA 驱动设置页滑块（AutomationId `SystemSettings_EaseOfAccess_Experience_TextScalingDesktop_Slider`，范围 100–225）：`RangeValuePattern.SetValue`、键盘方向键、合成鼠标拖动都只改界面数值，不写注册表也不广播。
- `ms-settings:easeofaccess-textsize` 打开的是「系统 > 屏幕」，不是文本大小页。

### 2.5 读取

读 `TextScaleFactor` 即可（缺失视为 100）。WinRT `Windows.UI.ViewManagement.UISettings.TextScaleFactor` 是只读属性（范围 1–2.25），本项目不需要它。

## 3. 编译与运行环境约束

| 项 | 结论 |
|---|---|
| 编译器 | `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`，版本 4.8.9221.0 |
| 语言版本 | **仅 C# 5**：不可用字符串插值、`?.`、`nameof`、自动属性初始化器、表达式体成员、`out var`、异常过滤器 |
| XAML | `csc.exe` 不能编译 XAML，targeting pack 未安装 → **界面全部用 C# 代码构建** |
| 源码编码 | 所有 `.cs` 存 **UTF-8 with BOM**，编译加 `/codepage:65001`；否则中文字符静默变乱码 |
| 引用程序集 | `WPF\PresentationFramework.dll`、`WPF\PresentationCore.dll`、`WPF\WindowsBase.dll`（均在 `v4.0.30319\` 下）；`System.Xaml.dll` 在 `v4.0.30319\` **根目录**，不在 `WPF\` 子目录 |
| JSON | 无 NuGet，使用 `JavaScriptSerializer`（`System.Web.Extensions.dll`） |

## 4. 本机基线观测（机器相关，换机需重新核验）

| | 路径 0（内置屏） | 路径 1（外接屏） |
|---|---|---|
| `viewGdiDeviceName` | `\\.\DISPLAY1` | `\\.\DISPLAY6` |
| adapter LUID | `0x000000000001287A` | `0x0000000000013372` |
| sourceId / targetId | 0 / 512 | 0 / 4352 |
| `outputTechnology` | `0x80000000`（INTERNAL） | `0xA`（DISPLAYPORT_EXTERNAL） |
| `monitorDevicePath` | `\\?\DISPLAY#<EDID 厂商>#<实例>#<GUID>`（已泛化） | `\\?\DISPLAY#<EDID 厂商>#<实例>#<GUID>`（已泛化） |
| EDID 厂商 / 产品 / connectorInstance | `<已泛化>` / `<已泛化>` / 0 | `<已泛化>` / `<已泛化>` / 0 |
| min / cur / max ScaleRel | -2 / 0 / 4 | 0 / 4 / 6 |
| 当前 / 推荐 / 可选范围 | **150%** / 150% / 100–250% | **200%** / 100% / 100–250% |

`monitorDevicePath` 与 EDID 厂商 / 产品码会暴露显示器型号，公开前已泛化；实测原值已于 2026-12-09 从全部历史提交中清除。匹配逻辑只用到这些字段的存在与相等性，不依赖具体取值。

## 5. 外部参考项目

2026-12-08 查阅其 README 与源码得出，状态可能已变化。

| 项目 | 结论 |
|---|---|
| `zac15987/DisplayProfileManager` | MIT；覆盖缩放、分辨率、排列、HDR、音频；README 标注已停止维护 |
| `exytral/DisplayProfileManager` | 上述项目的 fork；README 标注需要 .NET 10，许可含 Commons Clause |
| `infinition/ScaleSwitch` | 仅逐屏缩放，**没有配置档案** |
| `imniko/SetDPI` | `DpiHelper.h` 是 -3 / -4 与 `DpiVals` 的形状来源 |

结论：没有项目覆盖「系统文本大小」，且都以托盘为主，因此走自研精简版（见 [DECISIONS.md](DECISIONS.md) 决策 8）。
