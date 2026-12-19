@echo off
cd /d "%~dp0"
cl /nologo /EHsc /std:c++17 ShoeStoreMonitor.cpp /link advapi32.lib /OUT:ShoeStoreMonitor.exe
