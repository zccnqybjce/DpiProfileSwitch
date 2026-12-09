# 操作手册

> **构建已于 2026-12-09 执行成功；验证清单大部分已执行，剩余项需要人工或物理操作（见下）。** 文档中的步骤不构成执行授权；执行前先读 [AGENTS.md](../../AGENTS.md)。技术事实与基线数值见 [DISPLAY-API-NOTES.md](DISPLAY-API-NOTES.md)。

## 前置条件

- Windows 10 / 11 x64，已装 .NET Framework 4.8（系统自带）。
- 不需要 SDK、Visual Studio、NuGet。
- 编译器 `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe` 已确认存在（2026-12-09 构建时使用）。
- `build.cmd` 与 `app.manifest` 已创建；9 个源文件均已落地。

## 构建（2026-12-09 已执行成功）

直接运行仓库根目录的 `build.cmd`（等价于下面的命令；`build.cmd` 里用的是 `-nologo` 这类短横线写法，避免 MSYS 把 `/nologo` 当成路径）。

`%FX%` = `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319`

```
"%FX%\csc.exe" -nologo -optimize+ -warn:4 -codepage:65001 -target:winexe -platform:x64 ^
  -out:"dist\DpiProfileSwitch.exe" -win32manifest:"app.manifest" ^
  -r:"%FX%\WPF\PresentationFramework.dll" /r:"%FX%\WPF\PresentationCore.dll" ^
  -r:"%FX%\WPF\WindowsBase.dll" -r:"%FX%\System.Xaml.dll" ^
  -r:"%FX%\System.Windows.Forms.dll" -r:"%FX%\System.Drawing.dll" ^
  -r:"%FX%\System.Web.Extensions.dll" -r:"%FX%\System.Xml.Linq.dll" ^
  src\*.cs
```

产物：`dist\DpiProfileSwitch.exe`（2026-12-09 构建成功，`-warn:4` 下无警告）。源码须为 UTF-8 with BOM 且只用 C# 5 语法（见 [DISPLAY-API-NOTES.md](DISPLAY-API-NOTES.md) 第 3 节）。

## 文本大小的即时生效机制（2026-12-09 已执行，结论已定）

结论：写注册表或补发广播都不能让运行中的程序刷新；改用 WinRT `UISettingsController.SetTextScaleFactor` 可以立即生效。完整调用链、IID、槽位、数值映射与已排除做法见 [DISPLAY-API-NOTES.md](DISPLAY-API-NOTES.md) 第 2 节。

实验期间的临时程序（消息探针、UIA 驱动、对照实验）都在仓库之外，实验结束后已删除；未保留探针代码。

约束仍然有效：实验与实现都不自动重启资源管理器、不注销系统。

## 验证清单（2026-12-09 已执行大部分，其余需人工或物理操作，非提权运行）

基线数值见 [DISPLAY-API-NOTES.md](DISPLAY-API-NOTES.md) 第 4 节。

验证方式：成品 `dist\DpiProfileSwitch.exe` 由仓库外的临时 UIA 驱动操作界面（点按钮、选配置、读界面文本）；缩放与文本大小另用独立的临时程序直接读 CCD 接口与注册表做对照。清单里「手动改缩放」都由该独立程序用同一 CCD 接口完成，不是通过系统设置界面。临时程序验证后已删除，未保留。

已验证通过（2026-12-09）：

1. **基线**：文本大小 113%；内置 2560×1600、150%（推荐 150%，可选 100–250%）；外接 2256×1504、200%（推荐 100%）；中文无乱码。
2. **录制往返**：录制当前状态 → 外接改 175%、内置改 125% → 切回配置 → 两块屏回到 200% / 150%。连续 3 轮，每轮独立回读一致，`profiles.json` 中的值未漂移。
3. **文本大小**：切到 150% → 用界面真实录制一份 150% 配置 → 切回 113% 配置：注册表回到 113（`0x71`），界面状态显示 113%，结果为「已生效，运行中的程序立即更新」。设置页显示 113 **未核实**，需人工打开设置页查看。
4. **撤销**：切换后点撤销，三项逐项成功，状态回到切换前快照，撤销按钮随即置灰。
5. **自身窗口**：窗口在内置屏时内置 150% → 100% → 150%；窗口移到外接屏后外接 200% → 100% → 200%。两种情况下窗口都保持可见可用（`offscreen=false`、可点「刷新」、状态与显示器列表可读）。窗口尺寸按 WPF 规则重算：内置 100% 时 980×760，外接 100% 时 735×570。观测：缩放切到 100% 后，结果列表的部分行被 UIA 报为 `offscreen`，切回后恢复，未影响操作；是否属于布局裁切**待核实**。
6. **健壮性（部分）**：把 `profiles.json` 写成截断的 JSON → 启动不崩，坏文件改名为 `profiles.json.corrupt-<时间戳>` 保留，界面提示「配置文件已损坏……」，配置列表为空；全程无提权框（未出现 `consent.exe`）。

尚未执行，需要人工或物理操作：

- **缺显示器**：禁用或拔掉外接屏 → 切换 → 内置成功、外接跳过、文本大小成功；插回后不自动切换。
- **配置里没有的屏**：只接内置时录一个配置 → 插回外接 → 切换 → 外接保持不变。
- **自定义缩放**：内置设为 160% → 显示「缩放 未知」，录制告警并存 `null`，切换时跳过；测完恢复。
- **健壮性剩余部分**：开着设置页或全屏程序时失败能报出 Win32 错误码。
- **文本大小**：设置页显示 113（见第 3 条）。

验证期间生成的测试配置与损坏文件副本已在验证后删除，本机配置目录现为空；系统状态已回到基线（内置 150%、外接 200%、文本大小 113）。

## Git

本地仓库，分支 `main`，remote 指向 GitHub 私有仓库 `zccnqybjce/DpiProfileSwitch`；`main` 与标签 `v0.1.0` 已推送，release 在网页发布。首个提交内容为本文档体系。
