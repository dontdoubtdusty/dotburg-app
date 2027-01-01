@echo off
rem Makes the browser version of Dotburg and puts it in the website's folder: dddsite\games\dotburg\play, served at
rem dontdoubtdusty.com/games/dotburg/play/. It goes live when dddsite is committed and pushed, not before.
rem Needs the browser build tools in D:\Dev\dotnet-web (how they got there: birb-engine\web\README.md).
rem "Build Dotburg Web.bat" play   also opens it in the browser afterwards, from this PC.

rem Read this script's folder before any cd: started by a relative path, %~dp0 is re-resolved against the new folder.
set "HERE=%~dp0"
for %%I in ("%HERE%..") do set "SITE=%%~fI\dddsite"
set "OUT=%SITE%\games\dotburg\play"
if not exist "%SITE%\index.html" (
    echo The website folder is missing: %SITE%
    pause
    exit /b 1
)
cd /d "%HERE%web"

set "DOTNET_ROOT=D:\Dev\dotnet-web"
if not exist "%DOTNET_ROOT%\dotnet.exe" (
    echo The browser build tools are missing: %DOTNET_ROOT%
    pause
    exit /b 1
)
"%DOTNET_ROOT%\dotnet.exe" publish Dotburg.Web.csproj -c Release
if errorlevel 1 (
    echo.
    echo Build failed. See the errors above.
    pause
    exit /b 1
)

robocopy "bin\Release\net10.0\browser-wasm\AppBundle" "%OUT%" /MIR /XF .stamp /NJH /NJS /NDL /NFL /NP >nul
if errorlevel 8 (
    echo Could not copy the game to "%OUT%". Is one of its files open?
    pause
    exit /b 1
)

echo.
echo Done: "%OUT%". Commit and push dddsite to put it live.
if /i "%~1"=="play" node "%HERE%..\birb-engine\web\play.js" "%OUT%"
