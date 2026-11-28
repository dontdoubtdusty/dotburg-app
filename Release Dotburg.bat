@echo off
rem Makes the shareable zip in release\ (Dotburg-<version>-win-x64.zip, self-contained: no .NET install needed) through
rem the shared release kit, GitHub\claude\kit\release\make-release.ps1. The in-app updater (Updates.cs) installs from it.
rem To publish it as a GitHub release (only when the owner asks), run the kit with -Upload -Notes "what changed":
rem   Release Dotburg.bat -Upload -Notes "what changed"
rem Not the same as Build Dotburg.bat, which makes the owner's own copy in "Dotburg Town".

cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0..\claude\kit\release\make-release.ps1" -Project "%~dp0." -Name Dotburg -VersionFile Program.cs -VersionPattern "const string Version = .Dotburg ([0-9.]+)" %*
pause
