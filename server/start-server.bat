@echo off
cd /d "%~dp0"
title Bay Bay Server (Go + MongoDB)
echo Starting Bay Bay server...
.\baybay-server.exe
echo.
echo Server exited with code %ERRORLEVEL%.
pause
