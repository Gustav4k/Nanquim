Unicode true
!include MUI2.nsh
!include FileFunc.nsh
Name "Nanquim"
OutFile "release\Nanquim-Setup-${VERSAO}.exe"
InstallDir "$LOCALAPPDATA\Programs\Nanquim"
RequestExecutionLevel user
SetCompressor lzma
!define MUI_ICON "nanquim.ico"
!define MUI_UNICON "nanquim.ico"
!define MUI_FINISHPAGE_RUN "$INSTDIR\Nanquim.exe"
!define MUI_FINISHPAGE_RUN_TEXT "Abrir o Nanquim agora"
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "PortugueseBR"
!define CHAVE "Software\Microsoft\Windows\CurrentVersion\Uninstall\Nanquim"

!macro FECHAR
  IfFileExists "$INSTDIR\Nanquim.exe" 0 +3
    ExecWait '"$INSTDIR\Nanquim.exe" --sair'
    Sleep 4500 ; tempo de o Windows voltar ao normal e o vigia terminar
!macroend

Section
  !insertmacro FECHAR
  SetOutPath "$INSTDIR"
  File /r "publicado\*.*"
  WriteUninstaller "$INSTDIR\Desinstalar.exe"
  CreateShortcut "$SMPROGRAMS\Nanquim.lnk" "$INSTDIR\Nanquim.exe"
  WriteRegStr HKCU "${CHAVE}" "DisplayName" "Nanquim"
  WriteRegStr HKCU "${CHAVE}" "DisplayVersion" "${VERSAO}"
  WriteRegStr HKCU "${CHAVE}" "Publisher" "Gustav4k"
  WriteRegStr HKCU "${CHAVE}" "DisplayIcon" "$INSTDIR\Nanquim.exe"
  WriteRegStr HKCU "${CHAVE}" "UninstallString" '"$INSTDIR\Desinstalar.exe"'
  ; Atualização pedida de dentro do app: abre de novo sozinho.
  ${GetParameters} $0
  ClearErrors
  ${GetOptions} $0 "/ABRIR" $1
  IfErrors +2
    Exec '"$INSTDIR\Nanquim.exe"'
SectionEnd

Section Uninstall
  !insertmacro FECHAR
  ExecWait '"$INSTDIR\Nanquim.exe" --restaurar'
  Delete "$SMPROGRAMS\Nanquim.lnk"
  Delete "$SMSTARTUP\Nanquim.lnk"
  Delete "$LOCALAPPDATA\NanquimDados\papel-*.png"
  RMDir /r "$INSTDIR"
  DeleteRegKey HKCU "${CHAVE}"
SectionEnd
