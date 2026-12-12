@echo off
chcp 65001 >nul
setlocal enabledelayedexpansion

cd /d "%~dp0"
set "ROOT=%CD%"

for /L %%i in (1,1,10) do (
    set "NUM=0%%i"
    set "NUM=!NUM:~-2!"
    if not exist "%ROOT%\!NUM! Подождите..." mkdir "%ROOT%\!NUM! Подождите..."
)

for %%D in (1Code RCLconf RCLpng RCLpro) do (
    if not exist "%ROOT%\%%D" mkdir "%ROOT%\%%D"
    attrib +h "%ROOT%\%%D"
)

if exist "%ROOT%\RCeLauncher.cs" move /Y "%ROOT%\RCeLauncher.cs" "%ROOT%\1Code\RCeLauncher.cs" >nul
if exist "%ROOT%\logo.ico" move /Y "%ROOT%\logo.ico" "%ROOT%\1Code\logo.ico" >nul

(
echo @echo off
echo chcp 65001 ^>nul
echo setlocal enabledelayedexpansion
echo cd /d "%%~dp0.."
echo set "ROOT=%%CD%%"
echo set "CODE_DIR=%%ROOT%%\1Code"
echo taskkill /F /IM RCeLauncher.exe ^>nul 2^>^&1
echo timeout /t 1 /nobreak ^>nul
echo for /L %%%%i in ^(1,1,10^) do ^(
echo     set "NUM=0%%%%i"
echo     set "NUM=!NUM:~-2!"
echo     if not exist "%%ROOT%%\!NUM! Подождите..." mkdir "%%ROOT%%\!NUM! Подождите..."
echo ^)
echo if exist "%%ROOT%%\RCeLauncher.exe" ^(
echo     attrib -h "%%ROOT%%\RCeLauncher.exe"
echo     del /F /Q "%%ROOT%%\RCeLauncher.exe"
echo ^)
echo if exist "%%ROOT%%\RCLconf\config.ini" del /F /Q "%%ROOT%%\RCLconf\config.ini"
echo if exist "%%ROOT%%\RCLconf\buttons.ini" del /F /Q "%%ROOT%%\RCLconf\buttons.ini"
echo set "ICON_ARG="
echo if exist "%%CODE_DIR%%\logo.ico" set "ICON_ARG=/win32icon:\"%%CODE_DIR%%\logo.ico\""
echo set "CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
echo set "WPF=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"
echo "%%CSC%%" /nologo /target:winexe %%ICON_ARG%% /out:"%%ROOT%%\RCeLauncher.exe" /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:System.Net.Http.dll /r:"%%WPF%%\PresentationCore.dll" /r:"%%WPF%%\PresentationFramework.dll" /r:"%%WPF%%\WindowsBase.dll" /r:System.Xaml.dll "%%CODE_DIR%%\RCeLauncher.cs"
echo if exist "%%ROOT%%\RCeLauncher.exe" ^(
echo     attrib +h "%%ROOT%%\RCeLauncher.exe"
echo     start "" "%%ROOT%%\RCeLauncher.exe"
echo ^) else ^(
echo     echo [ОШИБКА] Не удалось собрать RCeLauncher.exe!
echo     pause
echo ^)
) > "%ROOT%\1Code\reinstall.bat"

set "ICON_ARG="
if exist "%ROOT%\1Code\logo.ico" set "ICON_ARG=/win32icon:"%ROOT%\1Code\logo.ico""

set "CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "WPF=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"
"%CSC%" /nologo /target:winexe %ICON_ARG% /out:"%ROOT%\RCeLauncher.exe" /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:System.Net.Http.dll /r:"%WPF%\PresentationCore.dll" /r:"%WPF%\PresentationFramework.dll" /r:"%WPF%\WindowsBase.dll" /r:System.Xaml.dll "%ROOT%\1Code\RCeLauncher.cs"

if exist "%ROOT%\RCeLauncher.exe" (
    attrib +h "%ROOT%\RCeLauncher.exe"
    start "" "%ROOT%\RCeLauncher.exe"
    move /Y "%~f0" "%ROOT%\1Code\%~nx0" >nul
) else (
    echo [ОШИБКА] Сборка не удалась! Проверьте ошибки компилятора выше.
    pause
)