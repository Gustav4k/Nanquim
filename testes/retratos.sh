#!/bin/bash
# Compila e fotografa tudo fora da tela. Uso: retratos.sh [tema:letra...] (sem nada: os quatro temas)
cd "$(dirname "$0")/.."
dotnet build -c Release -v q > dados-teste/build.txt 2>&1 || { grep error dados-teste/build.txt | sort -u; exit 1; }
export NANQUIM_DADOS="$(cygpath -w "$PWD/dados-teste")"; E=bin/Release/net11.0-windows10.0.22621.0/win-x64/Nanquim.exe
rm -rf dados-teste/fotos; mkdir -p dados-teste/fotos; rm -f dados-teste/nanquim.log
for x in ${@:-noite:bloco papel:livro fumaca:linha mercurio:pontos}; do timeout 50 $E --retratos "$NANQUIM_DADOS\\fotos" ${x%:*} ${x#*:} | cat & sleep .5; done; $E --autoteste | grep -v "^ok" & timeout 30 $E --icones "$NANQUIM_DADOS\\icones.png" & wait
cat dados-teste/nanquim.log 2>/dev/null | tail -20
