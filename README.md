# Nanquim

[![CI](https://github.com/Gustav4k/Nanquim/actions/workflows/ci.yml/badge.svg)](https://github.com/Gustav4k/Nanquim/actions/workflows/ci.yml)
[![Versão](https://img.shields.io/github/v/release/Gustav4k/Nanquim?label=vers%C3%A3o&color=black)](https://github.com/Gustav4k/Nanquim/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/Gustav4k/Nanquim/total?label=downloads&color=black)](https://github.com/Gustav4k/Nanquim/releases)
[![Licença](https://img.shields.io/badge/licen%C3%A7a-todos%20os%20direitos%20reservados-black)](LICENSE)

*Nanquim is a black and white look for Windows 11: a living ink desktop and a glass drop instead of the taskbar. The app speaks English and Portuguese (Settings > Language). [Download](https://github.com/Gustav4k/Nanquim/releases/latest).*

Um visual novo para o Windows 11, em preto e branco. A área de trabalho vira tinta viva, que reage ao mouse, às janelas e ao som. A barra de tarefas vira uma gota de vidro.

![A tinta reagindo ao mouse](imagens/tinta.gif)

![Os quatro temas: Noite, Papel, Fumaça e Mercúrio](imagens/temas.jpg)

## Baixar

[Baixe o instalador mais novo](https://github.com/Gustav4k/Nanquim/releases/latest) e abra. Funciona no Windows 11 de 64 bits, com placa de vídeo compatível com DirectX 11.

O instalador não tem assinatura digital, então o Windows pode mostrar um aviso na primeira vez. O SHA-256 de cada versão está nas notas dela, para você conferir o arquivo.

## O que muda

- **Tinta:** um desenho novo por dia, com hora, data, tempo, música e notas escritos na água.
- **Gota:** apps abertos e fixados, que você arrasta para a ordem que quiser, busca, volume, rede, idioma do teclado, avisos, calendário, ajustes e o botão de desligar no mesmo lugar.
- **Apps escondidos:** os que ficam perto do relógio, com o menu verdadeiro de cada um no botão direito.
- **Lista de apps:** separada em Jogos, Windows e criação, e Utilidades, com os jogos que não aparecem no menu Iniciar.
- **Quatro temas:** Noite, Papel, Fumaça e Mercúrio, que podem acompanhar o dia.
- **Personalização:** quatro desenhos de tinta, uma palavra que vira desenho, temperamento da água, mouse que pinta e forma da barra.
- **Idioma:** português, inglês ou o mesmo do seu Windows.

## O que o Nanquim altera no seu Windows

Ele não pede administrador, não instala serviço nem driver, não troca arquivo do sistema e não injeta código em outros programas.

| O que muda | Onde | Como volta |
| --- | --- | --- |
| A barra de tarefas some | A janela dela fica escondida enquanto o Nanquim está aberto | Ao sair |
| Os ícones da área de trabalho somem | A lista deles fica escondida; nenhum arquivo é tocado | Ao sair, ou nos Ajustes |
| Papel de parede | `WallPaper`, `WallpaperStyle` e `TileWallpaper` em `HKCU\Control Panel\Desktop` | Ao sair, ou nos Ajustes |
| Animação de minimizar | Desligada só nesta sessão do Windows, sem gravar | Ao sair, ou nos Ajustes |
| Contorno das janelas | Cor da borda de cada janela aberta | Ao sair, ou nos Ajustes |
| 48 pontos no pé da tela | Espaço reservado, como o de uma barra comum | Ao sair |
| Alt+Espaço e Ctrl+Alt+Q | Passam a ser do Nanquim enquanto ele está aberto | Ao sair |
| Abrir junto com o Windows | Um atalho na pasta Inicializar, só se você ligar | Desligue nos Ajustes, ou desinstale |
| Programa instalado | `%LOCALAPPDATA%\Programs\Nanquim`, um atalho no menu Iniciar e a chave de desinstalação em `HKCU` | Ao desinstalar |
| Seus ajustes | `%LOCALAPPDATA%\NanquimDados` | O desinstalador pergunta se você quer apagar |

**Sair** é qualquer um destes: **Ajustes > Voltar ao Windows original**, **Ctrl+Alt+Q** ou o botão direito na barra. O Nanquim guarda como o Windows estava antes de mudar qualquer coisa e devolve igual.

**Se ele travar ou for encerrado**, um segundo processo do próprio `Nanquim.exe`, o vigia, faz a mesma devolução. Se os dois forem encerrados juntos, abra o Nanquim de novo e saia, ou rode `Nanquim.exe --restaurar`.

**Papel de parede que muda sozinho:** se você usa apresentação de slides, Destaque do Windows ou uma imagem em cada monitor, o Nanquim não troca o papel, porque não teria como devolver essa escolha. A tinta aparece por cima do mesmo jeito.

**O que ele acompanha:** as janelas abertas, a posição do mouse, o volume do som, o idioma do teclado, a música tocando, suas notificações e os ícones perto do relógio. Para montar a lista de apps, lê o menu Iniciar, os atalhos da área de trabalho, os programas instalados e a lista de jogos do Windows. É isso que faz a barra e a tinta funcionarem. Ele não lê o que você digita em outros programas e não envia nada disso. No PC ficam só os seus ajustes, quantas vezes você abriu cada app por ele, para ordenar a busca, os apps que você mudou de aba, e um registro de erros, o `nanquim.log`.

## Versões do Windows

| Windows | Situação |
| --- | --- |
| Windows 11 26H2, build 26300 | Testado |
| Windows 11 25H2, 24H2, 23H2 e 22H2 | Ainda não testado |
| Windows 10 | Não é o alvo |

Numa versão ainda não testada, o Nanquim avisa ao abrir, uma vez, e oferece voltar ao Windows original. Se ele funcionar ou falhar na sua, [conte numa issue](https://github.com/Gustav4k/Nanquim/issues).

## Atualizações

O Nanquim pergunta ao GitHub se saiu versão nova ao abrir e a cada meia hora. Quando sai, mostra o que há de novo, o que foi corrigido e os botões **Instalar agora** e **Deixar para depois**. Só baixa se você mandar, e confere o SHA-256 do arquivo antes de instalar.

![O aviso de atualização](imagens/aviso.png)

## Internet

Além das atualizações, o Nanquim consulta a previsão do [Open-Meteo](https://open-meteo.com) para a cidade escolhida nos Ajustes. "Buscar na web" abre o Google no navegador. Mais nada sai do computador.

## Compilar

Precisa do SDK do .NET 11 e do NSIS.

```bash
dotnet build -c Release   # compila
./publicar.sh             # gera release/Nanquim-Setup-<versão>.exe
./lancar.sh               # publica no GitHub a versão do Nanquim.csproj, com as notas do NOVIDADES.md
```

O código fica em `src/`: `barra`, `paginas`, `tinta`, `tema` e `sistema`, onde está tudo que mexe no Windows. Os testes estão explicados em [testes](testes/README.md).

## Segurança e licença

Para contar uma falha em particular, veja o [SECURITY.md](SECURITY.md).

Todos os direitos reservados. Você pode baixar e usar de graça e ler o código, mas não copiar, modificar nem redistribuir. Os detalhes estão na [LICENSE](LICENSE).
