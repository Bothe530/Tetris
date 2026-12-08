@echo off
cd /d "%~dp0publish"
echo Open http://127.0.0.1:5180 in your browser.
dotnet Desktop.dll --urls http://127.0.0.1:5180
pause
