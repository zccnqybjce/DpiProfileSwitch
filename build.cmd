@echo off
setlocal
set FX=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319

if not exist "%FX%\csc.exe" (
  echo [build] csc.exe not found: "%FX%\csc.exe"
  exit /b 1
)
if not exist dist mkdir dist

"%FX%\csc.exe" -nologo -optimize+ -warn:4 -codepage:65001 -target:winexe -platform:x64 ^
  -out:"dist\DpiProfileSwitch.exe" -win32manifest:"app.manifest" ^
  -r:"%FX%\WPF\PresentationFramework.dll" ^
  -r:"%FX%\WPF\PresentationCore.dll" ^
  -r:"%FX%\WPF\WindowsBase.dll" ^
  -r:"%FX%\System.Xaml.dll" ^
  -r:"%FX%\System.Windows.Forms.dll" ^
  -r:"%FX%\System.Drawing.dll" ^
  -r:"%FX%\System.Web.Extensions.dll" ^
  -r:"%FX%\System.Xml.Linq.dll" ^
  src\*.cs

if errorlevel 1 (
  echo [build] failed
  exit /b 1
)

echo [build] ok: dist\DpiProfileSwitch.exe
endlocal
