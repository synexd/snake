@echo off
setlocal
call "%VSROOT%\VC\Auxiliary\Build\vcvars64.bat" >nul
if errorlevel 1 exit /b 1
cl /nologo /EHsc /std:c++17 /O2 /MT /LD /DUNICODE /D_UNICODE src\Audio.cpp /Fobuild\Audio.obj /Febuild\SnakeAudio.dll /link /DYNAMICBASE /NXCOMPAT ole32.lib mmdevapi.lib uuid.lib propsys.lib

if errorlevel 1 exit /b 1
cl /nologo /EHsc /std:c++17 /O2 /MT /LD src\Clock.cpp /Fobuild\Clock.obj /Febuild\SnakeClock.dll /link /DYNAMICBASE /NXCOMPAT winmm.lib
