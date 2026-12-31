@echo off
rem Builds "Starlit Jump List Order.exe" with the C# compiler that is part of Windows.
rem Nothing is downloaded or installed. The result and build.log are written to this folder.
setlocal
cd /d "%~dp0"
set "FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%FW%\csc.exe" set "FW=%WINDIR%\Microsoft.NET\Framework\v4.0.30319"
if not exist "%FW%\csc.exe" (
    echo The C# compiler that comes with Windows was not found.> build.log
    type build.log
    pause
    exit /b 1
)
"%FW%\csc.exe" /nologo /target:winexe /platform:anycpu /optimize+ /warn:0 "/out:Starlit Jump List Order.exe" /win32icon:App.ico /win32manifest:App.manifest /resource:Window.xaml,Window.xaml /resource:App.ico,App.ico "/r:%FW%\WPF\PresentationFramework.dll" "/r:%FW%\WPF\PresentationCore.dll" "/r:%FW%\WPF\WindowsBase.dll" "/r:%FW%\System.Xaml.dll" App.cs Themes.cs Starlight.cs Finder.cs Core.cs > build.log 2>&1
if errorlevel 1 (
    echo Build FAILED. The compiler said:
    type build.log
    pause
    exit /b 1
)
echo Build succeeded.>> build.log
echo Built "Starlit Jump List Order.exe" in this folder.
pause
