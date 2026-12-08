# 操作手册

> **构建已于 2026-12-09 执行成功；验证清单只执行了其中一部分（见下）。** 文档中的步骤不构成执行授权；执行前先读 [AGENTS.md](../../AGENTS.md)。技术事实与基线数值见 [DISPLAY-API-NOTES.md](DISPLAY-API-NOTES.md)。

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
  -out:"dist\DisplaySwitch.exe" -win32manifest:"app.manifest" ^
  -r:"%FX%\WPF\PresentationFramework.dll" /r:"%FX%\WPF\PresentationCore.dll" ^
  -r:"%FX%\WPF\WindowsBase.dll" -r:"%FX%\System.Xaml.dll" ^
  -r:"%FX%\System.Windows.Forms.dll" -r:"%FX%\System.Drawing.dll" ^
  -r:"%FX%\System.Web.Extensions.dll" -r:"%FX%\System.Xml.Linq.dll" ^
  src\*.cs
```

产物：`dist\DisplaySwitch.exe`（2026-12-09 构建成功，`-warn:4` 下无警告）。源码须为 UTF-8 with BOM 且只用 C# 5 语法（见 [DISPLAY-API-NOTES.md](DISPLAY-API-NOTES.md) 第 3 节）。

## 文本大小的即时生效机制（2026-12-09 已执行，结论已定）

结论：写注册表或补发广播都不能让运行中的程序刷新；改用 WinRT `UISettingsController.SetTextScaleFactor` 可以立即生效。完整调用链、IID、槽位、数值映射与已排除做法见 [DISPLAY-API-NOTES.md](DISPLAY-API-NOTES.md) 第 2 节。

实验期间的临时程序（消息探针、UIA 驱动、对照实验）都在仓库之外，实验结束后已删除；未保留探针代码。

约束仍然有效：实验与实现都不自动重启资源管理器、不注销系统。

## 验证清单（部分已执行，其余需在本机手动测试，非提权运行）

2026-12-09 用构建出的 `dist\DisplaySwitch.exe` 已验证：

- 只读路径：文本大小 113%，两块屏 2560×1600 / 2256×1504，缩放 150% / 200%，推荐 150% / 100%，可选范围 100–250%，中文无乱码。
- 写缩放 + 回读校验 + 撤销：把外接屏 200% → 175%（结果「已设为 175%」），点撤销后回到 200%。
- 文本大小即时生效：切换时结果为「113%，已生效，运行中的程序立即更新」。

以下条目**尚未执行**，仍需手动测试：

基线数值见 [DISPLAY-API-NOTES.md](DISPLAY-API-NOTES.md) 第 4 节。

1. **基线**：文本大小 113%；内置屏 150%（推荐 150%，可选 100–250%）；外接屏 200%（推荐 100%）。
2. **录制往返**：录制当前状态 → 手动把外接改成 175%、内置改成 125% → 切回配置 → 两块屏回到 200% / 150%；来回 3 次无漂移。
3. **文本大小**：录制一个 150% 的配置 → 切到 113% 的配置 → 注册表回到 113，设置页显示 113，且已打开的程序立即变化（无需重启）。
4. **撤销**：切换后点撤销，逐项成功，按钮随即置灰。
5. **缺显示器**：禁用或拔掉外接屏 → 切换 → 内置成功、外接跳过、文本大小成功；插回后不自动切换。
6. **配置里没有的屏**：只接内置时录一个配置 → 插回外接 → 切换 → 外接保持不变。
7. **自身窗口**：窗口放在内置屏上，内置 150% → 100% → 150% 来回切，窗口保持可见可用；外接屏上同样测一次。
8. **自定义缩放**：内置设为 160% → 显示「缩放 未知」，录制告警并存 `null`，切换时跳过；测完恢复。
9. **健壮性**：手动改坏 `profiles.json` → 启动不崩、坏文件被改名保留并提示；全程不弹提权框；开着设置页或全屏程序时失败能报出 Win32 错误码。

## Git

本地仓库，分支 `main`，无 remote，未 push。首个提交内容为本文档体系。
