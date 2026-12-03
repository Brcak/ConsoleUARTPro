Unicode True
!include "MUI2.nsh"
Name "Console UART Pro"
OutFile "ConsoleUARTPro-Setup.exe"
InstallDir "$LOCALAPPDATA\Programs\ConsoleUARTPro"
RequestExecutionLevel user
!define MUI_ICON "src\ConsoleUARTPro\ConsoleUARTPro.ico"
!define MUI_UNICON "src\ConsoleUARTPro\ConsoleUARTPro.ico"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"
Section "Console UART Pro (required)"
  SectionIn RO
  SetOutPath "$INSTDIR"
  File /r "publish\*.*"
  File "src\ConsoleUARTPro\ConsoleUARTPro.ico"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateDirectory "$SMPROGRAMS\Console UART Pro"
  CreateShortcut "$SMPROGRAMS\Console UART Pro\Console UART Pro.lnk" "$INSTDIR\ConsoleUARTPro.exe" "" "$INSTDIR\ConsoleUARTPro.ico" 0
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\ConsoleUARTPro" "DisplayIcon" "$INSTDIR\ConsoleUARTPro.ico"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\ConsoleUARTPro" "DisplayName" "Console UART Pro"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\ConsoleUARTPro" "UninstallString" '"$INSTDIR\Uninstall.exe"'
SectionEnd
Section /o "Desktop shortcut"
  CreateShortcut "$DESKTOP\Console UART Pro.lnk" "$INSTDIR\ConsoleUARTPro.exe" "" "$INSTDIR\ConsoleUARTPro.ico" 0
SectionEnd
Section "Uninstall"
  Delete "$DESKTOP\Console UART Pro.lnk"
  RMDir /r "$SMPROGRAMS\Console UART Pro"
  RMDir /r "$INSTDIR"
  DeleteRegKey HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\ConsoleUARTPro"
SectionEnd
