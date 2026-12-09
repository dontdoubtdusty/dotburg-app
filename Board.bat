@echo off
rem Rebuilds the read-only task board page from claude\board\ and opens it in your browser.
rem The page is made by the shared board kit (..\claude\kit\board\, needs Node). Claude edits the cards; this page only shows them.
cd /d "%~dp0"
node "%~dp0..\claude\kit\board\build-board.js" "claude\board" "claude\board.html" || (pause & exit /b 1)
start "" "claude\board.html"
