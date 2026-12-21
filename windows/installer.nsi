Unicode true
!include "MUI2.nsh"

!define APP_NAME "铸星 Orbit"
!define APP_EXE "铸星 Orbit.exe"
!define APP_VERSION "1.1.0"
!define APP_PUBLISHER "Orbit"
!define APP_URL "https://github.com/Apollo465/orbit-stars"
!define UNINSTALL_KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\OrbitStars"

Name "${APP_NAME} ${APP_VERSION}"
OutFile "..\dist-win\铸星-Orbit-v${APP_VERSION}-Windows-Setup.exe"
InstallDir "$LOCALAPPDATA\Programs\OrbitStars"
InstallDirRegKey HKCU "${UNINSTALL_KEY}" "InstallLocation"
RequestExecutionLevel user
SetCompressor /SOLID lzma
SetCompressorDictSize 32

VIProductVersion "${APP_VERSION}.0"
VIAddVersionKey /LANG=2052 "ProductName" "${APP_NAME}"
VIAddVersionKey /LANG=2052 "CompanyName" "${APP_PUBLISHER}"
VIAddVersionKey /LANG=2052 "FileDescription" "铸星 · Orbit 安装程序（轻量原生版）"
VIAddVersionKey /LANG=2052 "FileVersion" "${APP_VERSION}"
VIAddVersionKey /LANG=2052 "ProductVersion" "${APP_VERSION}"
VIAddVersionKey /LANG=2052 "LegalCopyright" "Copyright © 2026 Orbit"

!define MUI_ICON "..\desktop\build\icon.ico"
!define MUI_UNICON "..\desktop\build\icon.ico"
!define MUI_ABORTWARNING
!define MUI_FINISHPAGE_RUN "$INSTDIR\${APP_EXE}"
!define MUI_FINISHPAGE_RUN_TEXT "立即启动 ${APP_NAME}"

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH

!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES

!insertmacro MUI_LANGUAGE "SimpChinese"
!insertmacro MUI_LANGUAGE "English"

Section "MainSection" SEC01
  SetOutPath "$INSTDIR"
  File "..\dist-win\native-unpacked\${APP_EXE}"
  File "..\dist-win\native-unpacked\Microsoft.Web.WebView2.Core.dll"
  File "..\dist-win\native-unpacked\Microsoft.Web.WebView2.WinForms.dll"
  File "..\dist-win\native-unpacked\WebView2Loader.dll"

  SetOutPath "$INSTDIR\assets"
  File "..\dist-win\native-unpacked\assets\index.html"

  SetOutPath "$INSTDIR\assets\fonts"
  File "..\dist-win\native-unpacked\assets\fonts\dm-serif-display.woff2"
  File "..\dist-win\native-unpacked\assets\fonts\noto-serif-sc-600.woff2"
  File "..\dist-win\native-unpacked\assets\fonts\space-grotesk-500.woff2"

  SetOutPath "$INSTDIR"
  WriteUninstaller "$INSTDIR\Uninstall.exe"

  ; Start Menu & Desktop Shortcuts
  CreateDirectory "$SMPROGRAMS\${APP_NAME}"
  CreateShortCut "$SMPROGRAMS\${APP_NAME}\${APP_NAME}.lnk" "$INSTDIR\${APP_EXE}"
  CreateShortCut "$SMPROGRAMS\${APP_NAME}\卸载 ${APP_NAME}.lnk" "$INSTDIR\Uninstall.exe"
  CreateShortCut "$DESKTOP\${APP_NAME}.lnk" "$INSTDIR\${APP_EXE}"

  ; Windows Add/Remove Programs Registration
  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayName" "${APP_NAME}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayVersion" "${APP_VERSION}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "Publisher" "${APP_PUBLISHER}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "URLInfoAbout" "${APP_URL}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayIcon" "$INSTDIR\${APP_EXE}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "NoRepair" 1
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "EstimatedSize" 3200
SectionEnd

Section "Uninstall"
  ; Note: User check-in data & photos in %LOCALAPPDATA%\OrbitStars are intentionally preserved!
  Delete "$DESKTOP\${APP_NAME}.lnk"
  Delete "$SMPROGRAMS\${APP_NAME}\${APP_NAME}.lnk"
  Delete "$SMPROGRAMS\${APP_NAME}\卸载 ${APP_NAME}.lnk"
  RMDir "$SMPROGRAMS\${APP_NAME}"

  Delete "$INSTDIR\assets\fonts\dm-serif-display.woff2"
  Delete "$INSTDIR\assets\fonts\noto-serif-sc-600.woff2"
  Delete "$INSTDIR\assets\fonts\space-grotesk-500.woff2"
  RMDir "$INSTDIR\assets\fonts"
  Delete "$INSTDIR\assets\index.html"
  RMDir "$INSTDIR\assets"

  Delete "$INSTDIR\${APP_EXE}"
  Delete "$INSTDIR\Microsoft.Web.WebView2.Core.dll"
  Delete "$INSTDIR\Microsoft.Web.WebView2.WinForms.dll"
  Delete "$INSTDIR\WebView2Loader.dll"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"

  DeleteRegKey HKCU "${UNINSTALL_KEY}"
SectionEnd
