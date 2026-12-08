# 操作手册

> **以下构建与验证步骤均未执行过。** 文档中的步骤不构成执行授权；执行前先读 [AGENTS.md](../../AGENTS.md)。技术事实与基线数值见 [DISPLAY-API-NOTES.md](DISPLAY-API-NOTES.md)。

## 前置条件

- Windows 10 / 11 x64，已装 .NET Framework 4.8（系统自带）。
- 不需要 SDK、Visual Studio、NuGet。
- 编译器路径 `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe` 的存在性待首次构建时确认。
- `build.cmd` 与 `app.manifest` 尚未创建，需先按 [DESIGN.md](DESIGN.md) 落地。

## 构建（未执行）

`%FX%` = `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319`

```
"%FX%\csc.exe" /nologo /optimize+ /warn:4 /codepage:65001 /target:winexe /platform:x64 ^
  /out:"dist\DisplaySwitch.exe" /win32manifest:"app.manifest" ^
  /r:"%FX%\WPF\PresentationFramework.dll" /r:"%FX%\WPF\PresentationCore.dll" ^
  /r:"%FX%\WPF\WindowsBase.dll" /r:"%FX%\System.Xaml.dll" ^
  /r:"%FX%\System.Web.Extensions.dll" /r:"%FX%\System.Xml.Linq.dll" ^
  src\*.cs
```

预期产物：`dist\DisplaySwitch.exe`。源码须为 UTF-8 with BOM 且只用 C# 5 语法（见 [DISPLAY-API-NOTES.md](DISPLAY-API-NOTES.md) 第 3 节）。

## 待执行实验：文本大小的即时生效机制（未执行）

目的：确定写完注册表后，如何让运行中的程序立即更新字号。

1. 写一个临时消息探针窗口，记录收到的 `WM_SETTINGCHANGE`（wParam 与 lParam 字符串）和 `WM_DPICHANGED`。
2. 手动在「设置 > 辅助功能 > 文本大小」拖动滑块，观察并记录系统实际广播的内容。
3. 用记录到的参数复现广播，分别在记事本、资源管理器、设置窗口上确认是否真的即时变化。
4. 把结论写回 [DISPLAY-API-NOTES.md](DISPLAY-API-NOTES.md) 第 2 节，替换「待核实」；删除探针代码。

约束：实验期间不自动重启资源管理器，不注销系统。

## 验证清单（未执行，需在本机手动测试，非提权运行）

基线数值见 [DISPLAY-API-NOTES.md](DISPLAY-API-NOTES.md) 第 4 节。

1. **基线**：文本大小 113%；内置屏 150%（推荐 150%，可选 100–250%）；外接屏 200%（推荐 100%）。
2. **录制往返**：录制当前状态 → 手动把外接改成 175%、内置改成 125% → 切回配置 → 两块屏回到 200% / 150%；来回 3 次无漂移。
3. **文本大小**：录制一个 150% 的配置 → 切到 113% 的配置 → 注册表回到 113，设置页显示 113。
4. **撤销**：切换后点撤销，逐项成功，按钮随即置灰。
5. **缺显示器**：禁用或拔掉外接屏 → 切换 → 内置成功、外接跳过、文本大小成功；插回后不自动切换。
6. **配置里没有的屏**：只接内置时录一个配置 → 插回外接 → 切换 → 外接保持不变。
7. **自身窗口**：窗口放在内置屏上，内置 150% → 100% → 150% 来回切，窗口保持可见可用；外接屏上同样测一次。
8. **自定义缩放**：内置设为 160% → 显示「缩放 未知」，录制告警并存 `null`，切换时跳过；测完恢复。
9. **健壮性**：手动改坏 `profiles.json` → 启动不崩、坏文件被改名保留并提示；全程不弹提权框；开着设置页或全屏程序时失败能报出 Win32 错误码。

## Git

本地仓库，分支 `main`，无 remote，未 push。首个提交内容为本文档体系。
