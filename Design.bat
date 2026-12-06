@echo off
rem Opens this game's design page with the local saver, so answers can be edited on the page.
rem Copy this file to the project root. The saver is the shared design page kit (..\claude\kit\mechanics\serve.js, needs Node).
rem Close this window to stop the saver; the page itself also opens read-only by double-click.
cd /d "%~dp0"
node "%~dp0..\claude\kit\mechanics\serve.js" "claude\design-doc.html" || pause
