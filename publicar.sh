#!/bin/bash
# Gera release/Nanquim-Setup-<versão>.exe. Precisa do SDK do .NET e do NSIS (usa o que o electron-builder já baixou).
set -e; cd "$(dirname "$0")"
V=${1:-$(sed -n 's|.*<Version>\(.*\)</Version>.*|\1|p' Nanquim.csproj)} # com um número na frente, gera outra versão para testar a atualização
NSIS=$(ls "$LOCALAPPDATA"/electron-builder/Cache/nsis-*/*/makensis.exe | head -1)
rm -rf publicado; mkdir -p release
dotnet publish -c Release --self-contained -p:PublishReadyToRun=true -p:DebugType=none -p:Version=$V -o publicado -v q
"$NSIS" -V2 -INPUTCHARSET UTF8 "-DVERSAO=$V" instalador.nsi
ls -la release
