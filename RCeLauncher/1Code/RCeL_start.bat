@echo off
chcp 65001 >nul
cd /d "%~dp0"
set "CS=%~dp0RCeLauncher.cs"
set "EXE=%~dp0RCeLauncher.exe"
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
set "WPF=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\WPF"
if not exist "%WPF%" set "WPF=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\WPF"

if exist "%EXE%" del /f /q "%EXE%"

"%CSC%" /nologo /target:winexe /optimize+ /win32icon:"%~dp0logo.ico" /out:"%EXE%" /r:System.Net.Http.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:System.Xaml.dll /r:"%WPF%\PresentationCore.dll" /r:"%WPF%\PresentationFramework.dll" /r:"%WPF%\WindowsBase.dll" "%CS%"

if exist "%EXE%" (start "" "%EXE%") else (pause)
exit /b