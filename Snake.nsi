Unicode true
!include "MUI2.nsh"
!include "x64.nsh"
!include "LogicLib.nsh"
!include "WinVer.nsh"
!define KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\SnakeRecorderV2"
Name "Snake V2"
OutFile "dist\Snake-Setup.exe"
RequestExecutionLevel user
InstallDir "$LOCALAPPDATA\Programs\Snake V2"
InstallDirRegKey HKCU "${KEY}" "InstallLocation"
SetCompressor /SOLID zlib
SetDatablockOptimize on
BrandingText "Snake V2  -  Windows x64"
VIProductVersion "2.1.2.0"
VIAddVersionKey "ProductName" "Snake V2"
VIAddVersionKey "FileDescription" "Snake recorder setup"
VIAddVersionKey "FileVersion" "2.1.2.0"
VIAddVersionKey "LegalCopyright" "Snake contributors"
!define MUI_ICON "build\Snake.ico"
!define MUI_UNICON "build\Snake.ico"
!define MUI_ABORTWARNING
!define MUI_WELCOMEPAGE_TITLE "Install Snake V2"
!define MUI_WELCOMEPAGE_TEXT "Record a game, a monitor or a selected region.$\r$\n$\r$\nSnake will choose a 60 fps recording profile for this PC. You can change it under Record Movie.$\r$\n$\r$\nClose other recorders before using the same hotkeys."
!define MUI_COMPONENTSPAGE_TEXT_TOP "Choose which shortcuts to create for your Windows account."
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_RUN "$INSTDIR\Snake.exe"
!define MUI_FINISHPAGE_RUN_TEXT "Launch Snake V2"
!define MUI_FINISHPAGE_SHOWREADME "$INSTDIR\Snake Help.txt"
!define MUI_FINISHPAGE_SHOWREADME_TEXT "Open the recording guide"
!define MUI_FINISHPAGE_SHOWREADME_NOTCHECKED
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_UNPAGE_FINISH
!insertmacro MUI_LANGUAGE "English"

Function .onInit
  ${IfNot} ${RunningX64}
    MessageBox MB_ICONSTOP "Snake needs 64-bit Windows."
    Abort
  ${EndIf}
  ${IfNot} ${AtLeastWin10}
    MessageBox MB_ICONSTOP "Snake requires Windows 10 or Windows 11."
    Abort
  ${EndIf}
  SetRegView 64
  SetShellVarContext current
FunctionEnd
Function un.onInit
  SetRegView 64
  SetShellVarContext current
FunctionEnd

Section "Snake recorder" CORE
  SectionIn RO
  IfFileExists "$INSTDIR\Uninstall Snake V2.exe" ownDir
  IfFileExists "$INSTDIR\ffmpeg.exe" otherDir
  IfFileExists "$INSTDIR\Snake.exe" otherDir
  IfFileExists "$INSTDIR\PresentMon.exe" otherDir
  Goto ownDir
  otherDir:
  MessageBox MB_ICONSTOP "This folder contains another program. Choose a new folder for Snake." /SD IDOK
  Abort
  ownDir:
  SetOutPath "$INSTDIR"
  File "build\Snake.exe"
  File "build\SnakeUI.dll"
  File "build\SnakeAudio.dll"
  File "build\SnakeClock.dll"
  File "build\ffmpeg.exe"
  File "build\PresentMon.exe"
  File "build\FFmpeg-LICENSE.txt"
  File "build\PresentMon-LICENSE.txt"
  File "Snake Help.txt"
  File "THIRD-PARTY-NOTICES.md"
  File "LICENSE"
  SetOutPath "$INSTDIR\licenses"
  File "licenses\*.txt"
  SetOutPath "$INSTDIR"
  WriteUninstaller "$INSTDIR\Uninstall Snake V2.exe"
  WriteRegStr HKCU "${KEY}" "DisplayName" "Snake V2"
  WriteRegStr HKCU "${KEY}" "DisplayVersion" "2.1.2"
  WriteRegStr HKCU "${KEY}" "DisplayIcon" "$INSTDIR\Snake.exe,0"
  WriteRegStr HKCU "${KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${KEY}" "UninstallString" '"$INSTDIR\Uninstall Snake V2.exe"'
  WriteRegDWORD HKCU "${KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${KEY}" "NoRepair" 1
  WriteRegDWORD HKCU "${KEY}" "EstimatedSize" 172400
SectionEnd

Section "Show shortcut on desktop" DESKTOP_LINK
  CreateShortcut "$DESKTOP\Snake V2.lnk" "$INSTDIR\Snake.exe" "" "$INSTDIR\Snake.exe"
  WriteRegDWORD HKCU "${KEY}" "Desktop" 1
SectionEnd
Section "Add Start menu shortcuts" START_LINK
  CreateDirectory "$SMPROGRAMS\Snake V2"
  CreateShortcut "$SMPROGRAMS\Snake V2\Snake V2.lnk" "$INSTDIR\Snake.exe"
  CreateShortcut "$SMPROGRAMS\Snake V2\Snake Help.lnk" "$INSTDIR\Snake Help.txt"
  CreateShortcut "$SMPROGRAMS\Snake V2\Uninstall Snake.lnk" "$INSTDIR\Uninstall Snake V2.exe"
  WriteRegDWORD HKCU "${KEY}" "StartMenu" 1
SectionEnd
!insertmacro MUI_FUNCTION_DESCRIPTION_BEGIN
  !insertmacro MUI_DESCRIPTION_TEXT ${CORE} "Snake with hardware encoding, WASAPI audio and the optional PresentMon frame counter."
  !insertmacro MUI_DESCRIPTION_TEXT ${DESKTOP_LINK} "Show a green snake icon on your desktop."
  !insertmacro MUI_DESCRIPTION_TEXT ${START_LINK} "Add Snake, help and the uninstaller to the Start menu."
!insertmacro MUI_FUNCTION_DESCRIPTION_END

Section "Uninstall"
  ReadRegDWORD $0 HKCU "${KEY}" "Desktop"
  ${If} $0 == 1
    Delete "$DESKTOP\Snake V2.lnk"
  ${EndIf}
  ReadRegDWORD $0 HKCU "${KEY}" "StartMenu"
  ${If} $0 == 1
    Delete "$SMPROGRAMS\Snake V2\Snake V2.lnk"
    Delete "$SMPROGRAMS\Snake V2\Snake Help.lnk"
    Delete "$SMPROGRAMS\Snake V2\Uninstall Snake.lnk"
    RMDir "$SMPROGRAMS\Snake V2"
  ${EndIf}
  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "SnakeRecorderV2"
  DeleteRegKey HKCU "${KEY}"
  Delete "$INSTDIR\Snake.exe"
  Delete "$INSTDIR\SnakeUI.dll"
  Delete "$INSTDIR\SnakeAudio.dll"
  Delete "$INSTDIR\SnakeClock.dll"
  Delete "$INSTDIR\ffmpeg.exe"
  Delete "$INSTDIR\PresentMon.exe"
  Delete "$INSTDIR\FFmpeg-LICENSE.txt"
  Delete "$INSTDIR\PresentMon-LICENSE.txt"
  Delete "$INSTDIR\Snake Help.txt"
  Delete "$INSTDIR\THIRD-PARTY-NOTICES.md"
  Delete "$INSTDIR\LICENSE"
  Delete "$INSTDIR\licenses\FFmpeg-GPL-3.0.txt"
  Delete "$INSTDIR\licenses\NSIS-COPYING.txt"
  Delete "$INSTDIR\licenses\PresentMon-MIT.txt"
  Delete "$INSTDIR\licenses\Rust-MIT.txt"
  RMDir "$INSTDIR\licenses"
  Delete "$INSTDIR\Uninstall Snake V2.exe"
  RMDir "$INSTDIR"
SectionEnd
