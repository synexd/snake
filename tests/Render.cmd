@echo off
setlocal
call "%VSROOT%\VC\Auxiliary\Build\vcvars64.bat" >nul
if errorlevel 1 exit /b 1
cl /nologo /std:c++17 /O2 /MT /EHsc /D_CRT_SECURE_NO_WARNINGS tests\Render.cpp /Fobuild\Render.obj /Febuild\Render.exe /link d3d11.lib dxgi.lib user32.lib /SUBSYSTEM:WINDOWS

