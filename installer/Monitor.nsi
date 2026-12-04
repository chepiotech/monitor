Unicode true
!include "MUI2.nsh"
!include "LogicLib.nsh"
!include "x64.nsh"
!include "branding\installerBranding.nsh"
!include "${MANIFEST}"

Name "Chepio Monitor"
OutFile "${OUTPUT}"
InstallDir "$LOCALAPPDATA\Programs\Chepio Monitor"
RequestExecutionLevel user
SetCompressor /SOLID lzma
ManifestDPIAware true
AllowSkipFiles off
ShowInstDetails nevershow
ShowUninstDetails nevershow
BrandingText "Chepio.tech"
VIProductVersion "0.1.0.0"
VIAddVersionKey "ProductName" "Chepio Monitor"
VIAddVersionKey "FileDescription" "Chepio Monitor Setup"
VIAddVersionKey "CompanyName" "Chepio.tech"
VIAddVersionKey "FileVersion" "0.1.0"
VIAddVersionKey "LegalCopyright" "Chepio.tech"
!define ARP "Software\Microsoft\Windows\CurrentVersion\Uninstall\ChepioMonitor"
!define MUI_ICON "${ART}\Monitor.ico"
!define MUI_UNICON "${ART}\Monitor.ico"
!define MUI_HEADERIMAGE
!define MUI_HEADERIMAGE_BITMAP "branding\nsis-header.bmp"
!define MUI_WELCOMEFINISHPAGE_BITMAP "${ART}\sidebar.bmp"
!define MUI_WELCOMEPAGE_TITLE "Chepio Monitor"
!define MUI_WELCOMEPAGE_TEXT "Температуры, нагрузка и игровой FPS в одном окне.$\r$\n$\r$\nПанель можно закрепить на верхнем мониторе. Для установки в ваш профиль нажмите «Установить»."
!define MUI_WELCOMEPAGE_TITLE_3LINES
!define MUI_PAGE_CUSTOMFUNCTION_SHOW WelcomeShow
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_TITLE "Всё готово"
!define MUI_FINISHPAGE_TEXT "Chepio Monitor установлен. Приложение также доступно в меню «Пуск»."
!define MUI_FINISHPAGE_RUN "$INSTDIR\ChepioMonitor.exe"
!define MUI_FINISHPAGE_RUN_TEXT "Открыть Chepio Monitor"
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "Russian"

Function WelcomeShow
  GetDlgItem $0 $HWNDPARENT 1
  SendMessage $0 ${WM_SETTEXT} 0 "STR:Установить"
FunctionEnd

!macro CheckRunning
  System::Call 'kernel32::OpenMutexW(i 0x100000, i 0, w "Local\ChepioMonitor.Dashboard") p.r0'
  ${If} $0 P<> 0
    System::Call 'kernel32::CloseHandle(p r0)'
    MessageBox MB_OK|MB_ICONEXCLAMATION "Закройте Chepio Monitor и повторите операцию." /SD IDOK
    SetErrorLevel 32
    Abort
  ${EndIf}
!macroend

Function .onInit
  ${IfNot} ${RunningX64}
    MessageBox MB_OK|MB_ICONSTOP "Для Chepio Monitor требуется Windows x64." /SD IDOK
    Abort
  ${EndIf}
  SetRegView 64
  ReadRegDWORD $0 HKLM "SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full" "Release"
  ${If} $0 < 528040
    MessageBox MB_OK|MB_ICONSTOP "Установите .NET Framework 4.8 и запустите установщик снова." /SD IDOK
    Abort
  ${EndIf}
  !insertmacro CheckRunning
FunctionEnd

Function un.onInit
  SetRegView 64
  !insertmacro CheckRunning
FunctionEnd

Section
  SetShellVarContext current
  !insertmacro InstallPayload
  SetOutPath "$INSTDIR"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortcut "$SMPROGRAMS\Chepio Monitor.lnk" "$INSTDIR\ChepioMonitor.exe"
  WriteRegStr HKCU "${ARP}" "DisplayName" "Chepio Monitor"
  WriteRegStr HKCU "${ARP}" "Publisher" "Chepio.tech"
  WriteRegStr HKCU "${ARP}" "DisplayVersion" "0.1.0"
  WriteRegStr HKCU "${ARP}" "DisplayIcon" "$INSTDIR\ChepioMonitor.exe"
  WriteRegStr HKCU "${ARP}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${ARP}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegStr HKCU "${ARP}" "QuietUninstallString" '"$INSTDIR\Uninstall.exe" /S'
  WriteRegDWORD HKCU "${ARP}" "NoModify" 1
  WriteRegDWORD HKCU "${ARP}" "NoRepair" 1
SectionEnd

Section "Uninstall"
  SetShellVarContext current
  !insertmacro UninstallPayload
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
  ReadRegStr $0 HKCU "${ARP}" "InstallLocation"
  ${If} $0 == $INSTDIR
    Delete "$SMPROGRAMS\Chepio Monitor.lnk"
    DeleteRegKey HKCU "${ARP}"
  ${EndIf}
SectionEnd
