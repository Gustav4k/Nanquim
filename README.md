# Nanquim

Um visual novo para o Windows 11, em preto, branco e transparente. A área de trabalho vira tinta viva, que reage ao mouse, às janelas e ao som. A barra de tarefas vira uma gota de vidro.

![Os quatro temas: Noite, Papel, Fumaça e Mercúrio](imagens/temas.jpg)

## Baixar

[Baixe o instalador mais novo](https://github.com/Gustav4k/Nanquim/releases/latest) e abra. Funciona no Windows 11 de 64 bits, com placa de vídeo compatível com DirectX 11.

O instalador não tem assinatura digital, então o Windows pode mostrar um aviso na primeira vez.

## O que muda

- **Tinta:** um desenho novo por dia, com hora, data, tempo, música e notas escritos na água.
- **Gota:** apps abertos e fixados, que você arrasta para a ordem que quiser, busca, volume, rede, avisos, calendário e ajustes no mesmo lugar.
- **Apps escondidos:** os que ficam perto do relógio, com o menu verdadeiro de cada um no botão direito.
- **Quatro temas:** Noite, Papel, Fumaça e Mercúrio.

Nada do Windows é apagado. Para voltar ao normal, use **Ajustes > Voltar ao Windows original** ou **Ctrl+Alt+Q**. Se o Nanquim travar, um segundo processo devolve a barra, os ícones e o papel de parede.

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
