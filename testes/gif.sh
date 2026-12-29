#!/bin/bash
# Grava imagens/tinta.gif e dados-teste/tinta.mp4: a tinta de verdade reagindo a um mouse simulado. Precisa do ffmpeg.
set -e; cd "$(dirname "$0")/.."; Q=dados-teste/quadros; rm -rf $Q; mkdir -p $Q
bin/Release/net11.0-windows10.0.22621.0/win-x64/Nanquim.exe --gif "$(cygpath -w "$PWD/$Q")" | cat
ffmpeg -v error -y -framerate 20 -i $Q/%03d.png -vf "fps=12,scale=600:-1:flags=lanczos,split[a][b];[a]palettegen=max_colors=24[p];[b][p]paletteuse=dither=none:diff_mode=rectangle" imagens/tinta.gif &
ffmpeg -v error -y -framerate 20 -i $Q/%03d.png -c:v libx264 -crf 18 -pix_fmt yuv420p dados-teste/tinta.mp4 & wait
rm -rf $Q; ls -la imagens/tinta.gif dados-teste/tinta.mp4
