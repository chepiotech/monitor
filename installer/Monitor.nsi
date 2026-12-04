Unicode true
!include "MUI2.nsh"
!include "LogicLib.nsh"
!include "x64.nsh"
!include "branding\installerBranding.nsh"
!include "${MANIFEST}"

Name "Chepio Monitor"
OutFile "${OUTPUT}"
InstallDir "$LOCALAPPDATA\Programs\Chepio Monitor"
RequestExecutionLevel highest
SetCompressor /SOLID lzma
ManifestDPIAware true
AllowSkipFiles off
ShowInstDetails nevershow
ShowUninstDetails nevershow
BrandingText "Chepio.tech"
VIProductVersion "0.4.1.0"
VIAddVersionKey "ProductName" "Chepio Monitor"
VIAddVersionKey "FileDescription" "Chepio Monitor Setup"
VIAddVersionKey "CompanyName" "Chepio.tech"
VIAddVersionKey "FileVersion" "0.4.1"
VIAddVersionKey "LegalCopyright" "Chepio.tech"
!define ARP "Software\Microsoft\Windows\CurrentVersion\Uninstall\ChepioMonitor"
!define MUI_ICON "${ART}\Monitor.ico"
!define MUI_UNICON "${ART}\Monitor.ico"
!define MUI_HEADERIMAGE
!define MUI_HEADERIMAGE_BITMAP "branding\nsis-header.bmp"
!define MUI_WELCOMEFINISHPAGE_BITMAP "${ART}\sidebar.bmp"
!define MUI_WELCOMEPAGE_TITLE "Chepio Monitor"
!define MUI_WELCOMEPAGE_TEXT "Температуры, нагрузка и игровой FPS в одном окне.$\r$\n$\r$\nПанель будет открываться при входе в Windows. Автозапуск можно отключить в меню приложения."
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
  System::Call 'shell32::IsUserAnAdmin() i.r1'
  ${If} $1 <> 0
    SetShellVarContext all
    StrCpy $INSTDIR "$PROGRAMFILES64\Chepio Monitor"
    ReadRegStr $0 HKCU "${ARP}" "InstallLocation"
    ${If} $0 != ""
      MessageBox MB_OK|MB_ICONINFORMATION "Для перехода на установку в Program Files удалите предыдущую пользовательскую копию через «Установленные приложения». Настройки панели сохранятся." /SD IDOK
      SetErrorLevel 1638
      Abort
    ${EndIf}
    System::Call 'kernel32::GetFileAttributesW(w "$INSTDIR") i.r0'
    ${If} $0 != -1
      IntOp $1 $0 & 0x400
      ${If} $1 != 0
        MessageBox MB_OK|MB_ICONSTOP "Папка приложения в Program Files не должна быть ссылкой." /SD IDOK
        SetErrorLevel 5
        Abort
      ${EndIf}
    ${EndIf}
  ${Else}
    SetShellVarContext current
    ReadRegStr $0 HKLM "${ARP}" "InstallLocation"
    ${If} $0 != ""
      MessageBox MB_OK|MB_ICONINFORMATION "Запустите установщик от имени администратора для обновления копии в Program Files." /SD IDOK
      SetErrorLevel 740
      Abort
    ${EndIf}
  ${EndIf}
  ReadRegDWORD $0 HKLM "SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full" "Release"
  ${If} $0 < 528040
    MessageBox MB_OK|MB_ICONSTOP "Установите .NET Framework 4.8 и запустите установщик снова." /SD IDOK
    Abort
  ${EndIf}
  !insertmacro CheckRunning
FunctionEnd

Function un.onInit
  SetRegView 64
  ${If} $INSTDIR == "$PROGRAMFILES64\Chepio Monitor"
    SetShellVarContext all
  ${Else}
    SetShellVarContext current
  ${EndIf}
  !insertmacro CheckRunning
FunctionEnd

Section
  !insertmacro InstallPayload
  SetOutPath "$INSTDIR"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortcut "$SMPROGRAMS\Chepio Monitor.lnk" "$INSTDIR\ChepioMonitor.exe" "" "$INSTDIR\ChepioMonitor.exe" 0
  System::Call 'shell32::SHChangeNotify(i 0x2000, i 5, w "$SMPROGRAMS\Chepio Monitor.lnk", p 0)'
  WriteRegStr SHCTX "${ARP}" "DisplayName" "Chepio Monitor"
  WriteRegStr SHCTX "${ARP}" "Publisher" "Chepio.tech"
  WriteRegStr SHCTX "${ARP}" "DisplayVersion" "0.4.1"
  WriteRegStr SHCTX "${ARP}" "DisplayIcon" "$INSTDIR\ChepioMonitor.exe"
  WriteRegStr SHCTX "${ARP}" "InstallLocation" "$INSTDIR"
  WriteRegStr SHCTX "${ARP}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegStr SHCTX "${ARP}" "QuietUninstallString" '"$INSTDIR\Uninstall.exe" /S'
  WriteRegDWORD SHCTX "${ARP}" "NoModify" 1
  WriteRegDWORD SHCTX "${ARP}" "NoRepair" 1
  ExecWait '"$INSTDIR\ChepioMonitor.exe" --startup-install' $0
  ${If} $0 != 0
    MessageBox MB_OK|MB_ICONEXCLAMATION "Программа установлена. Windows не удалось настроить автозапуск. Повторите настройку в меню приложения." /SD IDOK
    SetErrorLevel 1
  ${EndIf}
SectionEnd

Section "Uninstall"
  ${If} $INSTDIR == "$PROGRAMFILES64\Chepio Monitor"
    ExecWait '"$INSTDIR\ChepioMonitor.exe" --startup-uninstall' $1
    ${If} $1 != 0
      MessageBox MB_OK|MB_ICONSTOP "Закройте приложение и повторите удаление с правами администратора. Windows не удалось удалить задачу автозапуска." /SD IDOK
      SetErrorLevel 1
      Abort
    ${EndIf}
  ${Else}
    ReadRegStr $1 HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "Chepio Monitor"
    ${If} $1 == '"$INSTDIR\ChepioMonitor.exe" --startup'
      DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "Chepio Monitor"
    ${EndIf}
  ${EndIf}
  !insertmacro UninstallPayload
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
  ReadRegStr $0 SHCTX "${ARP}" "InstallLocation"
  ${If} $0 == $INSTDIR
    Delete "$SMPROGRAMS\Chepio Monitor.lnk"
    DeleteRegKey SHCTX "${ARP}"
  ${EndIf}
SectionEnd
