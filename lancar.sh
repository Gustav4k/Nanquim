#!/bin/bash
# Publica a versão do Nanquim.csproj no GitHub. As notas vêm do topo do NOVIDADES.md e são o que o aviso mostra a quem já tem o app.
set -e; cd "$(dirname "$0")"
GH=$(command -v gh || echo "$HOME/Tools/gh/bin/gh.exe"); V=$(sed -n 's|.*<Version>\(.*\)</Version>.*|\1|p' Nanquim.csproj)
[ "$(head -1 NOVIDADES.md | tr -d '\r')" = "# $V" ] || { echo "O NOVIDADES.md precisa começar com: # $V"; exit 1; }
[ -z "$(git status --porcelain)" ] || { echo "Há mudanças sem commit"; exit 1; }
"$GH" release view "v$V" >/dev/null 2>&1 && { echo "A v$V já foi publicada"; exit 1; }
./publicar.sh; publicado/Nanquim.exe --autoteste | tail -1 | grep -q "tudo certo" || { echo "O autoteste falhou"; exit 1; }
git push -u origin HEAD
awk 'NR>1 && /^# /{exit} NR>1' NOVIDADES.md > obj/notas.md
# Sem traço no começo: o aviso do app só mostra os itens da lista.
printf '\nSHA-256 do instalador: `%s`\n' "$(sha256sum "release/Nanquim-Setup-$V.exe" | cut -c1-64)" >> obj/notas.md
"$GH" release create "v$V" "release/Nanquim-Setup-$V.exe" --title "Nanquim $V" --notes-file obj/notas.md --target "$(git rev-parse HEAD)"
