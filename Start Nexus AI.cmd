@echo off
rem Opens Nexus AI. If it is already open, this brings its cockpit back.
cd /d "%~dp0"
if not exist "dist\v2\NexusAISpatial.exe" (echo Nexus AI is not built yet. Run setup.ps1 first. & pause & exit /b 1)
tasklist /fi "imagename eq NexusAI.exe" | find /i "NexusAI.exe" >nul && "dist\app\nexus-cli.exe" quit >nul
start "" "dist\v2\NexusAISpatial.exe"
