@echo off
rem Makes a fast (Release) copy of Dotburg in the "Dotburg Town" folder next to the dotburg-app repo (outside it),
rem then puts a "Dotburg" shortcut on the Desktop and in the Start menu.
rem Run it again after changing the code. Close the app first, or the old copy can't be replaced.

cd /d "%~dp0"
set "APP=%~dp0..\Dotburg Town"

dotnet publish -c Release -r win-x64 --self-contained false -o "%APP%"
if errorlevel 1 (
    echo.
    echo Build failed. See the errors above.
    pause
    exit /b 1
)

rem The wiki as a web page next to the app, made from the same pages as Help > Dotburg Help.
start "" /wait "%APP%\Dotburg.exe" --wiki-html "%APP%\Dotburg Wiki.html"
if exist "%APP%\wiki-problems.txt" (
    echo.
    echo The wiki has broken links:
    type "%APP%\wiki-problems.txt"
)

rem The same page on the website (dddsite, served at dontdoubtdusty.com/games/dotburg/wiki/); commit dddsite to put it live.
if exist "%~dp0..\dddsite\" (
    if not exist "%~dp0..\dddsite\games\dotburg\wiki\" mkdir "%~dp0..\dddsite\games\dotburg\wiki"
    copy /y "%APP%\Dotburg Wiki.html" "%~dp0..\dddsite\games\dotburg\wiki\index.html" >nul
)

powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "$app = (Resolve-Path '%APP%').Path;" ^
  "$exe = Join-Path $app 'Dotburg.exe';" ^
  "$shell = New-Object -ComObject WScript.Shell;" ^
  "foreach ($folder in @([Environment]::GetFolderPath('Desktop'), [Environment]::GetFolderPath('Programs'))) {" ^
  "  $link = $shell.CreateShortcut((Join-Path $folder 'Dotburg.lnk'));" ^
  "  $link.TargetPath = $exe; $link.WorkingDirectory = $app; $link.IconLocation = $exe + ',0'; $link.Save() }"

echo.
echo Done. Start Dotburg from the Desktop or the Start menu.
pause
