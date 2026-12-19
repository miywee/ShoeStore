@echo off
cd /d "%~dp0"
if not exist ShoeStoreMonitor.exe (
 echo Build ShoeStoreMonitor.exe first.
 exit /b 1
)
sc create ShoeStoreMonitor binPath= "\"%~dp0ShoeStoreMonitor.exe\"" start= demand
if errorlevel 1 exit /b 1
sc start ShoeStoreMonitor
