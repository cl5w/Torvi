@echo off
cd /d "%~dp0"
set FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
if not exist "%FW%\csc.exe" set FW=%WINDIR%\Microsoft.NET\Framework\v4.0.30319
"%FW%\csc.exe" /nologo /codepage:65001 /target:winexe /platform:anycpu /optimize+ /nowarn:4014 ^
  /win32icon:logo\torvi.ico /win32manifest:src\Torvi.manifest /resource:logo\torvi-1024.png,Torvi.logo.png /resource:logo\torvi-small.png,Torvi.logo-small.png /resource:logo\torvi.ico,Torvi.ico ^
  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.ServiceProcess.dll /r:System.Xaml.dll ^
  /r:"%FW%\WPF\PresentationFramework.dll" /r:"%FW%\WPF\PresentationCore.dll" /r:"%FW%\WPF\WindowsBase.dll" ^
  /out:Torvi.exe src\*.cs
