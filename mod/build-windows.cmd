@echo off
rem Builds the VS Cheatsheet Bridge plugin and copies it into the game: double-click this file.
rem Optional: the game folder, e.g. build-windows.cmd "D:\SteamLibrary\steamapps\common\Vampire Survivors"
rem What it does and needs: build-windows.ps1 next to this file.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0build-windows.ps1" %*
echo.
pause
