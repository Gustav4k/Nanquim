Unicode true
!include MUI2.nsh
!include FileFunc.nsh
!include LogicLib.nsh
Name "Nanquim"
OutFile "release\Nanquim-Setup-${VERSAO}.exe"
InstallDir "$LOCALAPPDATA\Programs\Nanquim"
RequestExecutionLevel user
SetCompressor lzma
!define MUI_ICON "nanquim.ico"
!define MUI_UNICON "nanquim.ico"
!define MUI_FINISHPAGE_RUN "$INSTDIR\Nanquim.exe"
!define MUI_FINISHPAGE_RUN_TEXT "$(ABRIR)"
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
; O primeiro idioma vale para quem não tem o Windows em nenhum dos dois.
!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "PortugueseBR"
LangString ABRIR ${LANG_ENGLISH} "Open Nanquim now"
LangString ABRIR ${LANG_PORTUGUESEBR} "Abrir o Nanquim agora"
LangString ABERTO ${LANG_ENGLISH} "Nanquim is still open. Close it and try again. Nothing was changed."
LangString ABERTO ${LANG_PORTUGUESEBR} "O Nanquim ainda está aberto. Feche-o e tente de novo. Nada foi alterado."
LangString APAGAR ${LANG_ENGLISH} "Also delete your Nanquim settings, notes and pinned apps?"
LangString APAGAR ${LANG_PORTUGUESEBR} "Apagar também os seus ajustes, notas e apps fixados do Nanquim?"
!define CHAVE "Software\Microsoft\Windows\CurrentVersion\Uninstall\Nanquim"

!macro FECHAR
  ; O app e o vigia rodam o mesmo exe: enquanto um deles vive, o arquivo não abre para escrita e a troca sairia pela metade.
  ${If} ${FileExists} "$INSTDIR\Nanquim.exe"
    ExecWait '"$INSTDIR\Nanquim.exe" --sair'
    StrCpy $2 0
    ${Do}
      Sleep 500
      ClearErrors
      FileOpen $3 "$INSTDIR\Nanquim.exe" a
      ${IfNot} ${Errors}
        FileClose $3
        ${ExitDo}
      ${EndIf}
      IntOp $2 $2 + 1
      ${If} $2 > 80
        MessageBox MB_ICONEXCLAMATION "$(ABERTO)" /SD IDOK
        Quit
      ${EndIf}
    ${Loop}
  ${EndIf}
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
  Delete "$LOCALAPPDATA\NanquimDados\Nanquim-Setup*"
  MessageBox MB_YESNO|MB_ICONQUESTION "$(APAGAR)" /SD IDNO IDNO manter
    Delete "$LOCALAPPDATA\NanquimDados\config.json*"
    Delete "$LOCALAPPDATA\NanquimDados\nanquim.log"
    ; A cópia do papel original fica se ainda for ela que está na tela.
    Delete "$LOCALAPPDATA\NanquimDados\windows-original.json"
  manter:
  RMDir "$LOCALAPPDATA\NanquimDados"
  RMDir /r "$INSTDIR"
  DeleteRegKey HKCU "${CHAVE}"
SectionEnd
