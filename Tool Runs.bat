@echo off
rem Dotburg's tool runs (ToolRuns.cs, the shared kit format): builds this folder, runs one mode against a throwaway
rem town (never your save), and prints the report's verdict line. Reports stay in bin\Release\net10.0\Reports\<mode>\.
rem   Tool Runs.bat smoke    20 town days without a window, then checks the town and a save round trip (a few seconds)
rem   Tool Runs.bat shots    pictures of fixed scenes into screenshots\check\new, compared with screenshots\check\approved
rem   Tool Runs.bat bench    frame times of three towns, compared with the last bench run (close other heavy programs)
rem   Tool Runs.bat chaos    5 town minutes of random keys and clicks, a new seed each run (a window shows; leave it be)
rem   Tool Runs.bat replay   plays the newest chaos find back and says whether its problem happens again
rem With no mode it runs smoke.

cd /d "%~dp0"
set "MODE=%~1"
if "%MODE%"=="" set "MODE=smoke"
set "OUT=%~dp0bin\Release\net10.0\Reports\%MODE%"

dotnet build -c Release --nologo -v q
if errorlevel 1 (
    echo.
    echo Build failed. See the errors above.
    pause
    exit /b 1
)

set "EXTRA=--seed 1"
if /i "%MODE%"=="chaos" set "EXTRA=--seed %RANDOM%"
if /i "%MODE%"=="shots" set "EXTRA=--seed 1 --out "%~dp0screenshots\check\new""
if exist "%OUT%\last.txt" del /q "%OUT%\last.txt"
pushd "bin\Release\net10.0"
start "" /wait Dotburg.exe --run %MODE% %EXTRA%
popd

if /i "%MODE%"=="shots" (
    node "..\claude\tools\shot-diff.js" "screenshots\check\new" "screenshots\check\approved"
    pause
    exit /b
)
if not exist "%OUT%\last.txt" (
    echo Dotburg wrote no report. Did it crash? See crash.txt in bin\Release\net10.0.
    pause
    exit /b 1
)
rem Any failed check, then the verdict (the last line).
findstr /b /c:"FAIL" "%OUT%\last.txt"
for /f "usebackq delims=" %%L in ("%OUT%\last.txt") do set "LAST=%%L"
echo %LAST%
if /i "%MODE%"=="bench" node "..\claude\tools\bench-compare.js" "%OUT%"
pause
