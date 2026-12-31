# Testes

## Rodam sozinhos

`Nanquim.exe --autoteste` roda no GitHub a cada push. Confere o contraste dos temas, a busca, a ordem da barra, a leitura das versões, a recusa de instalador sem SHA-256, o aviso de Windows não testado e o cálculo da tinta. Devolve o número de falhas.

## Precisam de um PC de verdade

O servidor do GitHub não tem a barra do Windows 11, monitor nem alguém usando. Estes rodam à mão:

| Teste | O que confere | Por que é manual |
| --- | --- | --- |
| `reversao.ps1` | O Windows volta igual ao sair e se o Nanquim for derrubado | Mexe na barra e no papel de parede de verdade |
| `retratos.sh` | Fotos de tudo nos temas, rolagem, altura da barra e arrasto | É preciso olhar as fotos |
| `atualizar.ps1` | Aviso, adiar, instalar e troca de todos os arquivos | Instala no PC |
| `aovivo.ps1` | O app ligado: minimizar, páginas, tema | É preciso olhar as fotos |
| `fechar.ps1` | Fechar, minimizar e restaurar pela barra, com programa de administrador e com pergunta ao fechar; opções do botão direito na lista de apps | Usa o mouse de verdade |
| `teclado.ps1` | O idioma na barra acompanha a janela, e o menu troca sem tirar o foco | Precisa de dois teclados instalados |
| `flutuantes.ps1` | Ilha, mascote e miniplayer não contam como janela na barra | Precisa da barra ligada |
| `menus.ps1` | Todo menu, lista e página da barra fecha com clique fora e com Esc, sem tirar o foco | Usa o mouse de verdade |
| `idioma.ps1` | Trocar o idioma muda a barra na hora, a aba continua aberta e o idioma volta ao que era | Não usa o mouse |
| `lingua.py` | Todo texto do app tem inglês e nenhum ficou sem tradução | Só lê o código |
| `opcoes.ps1` | "Abrir local do arquivo" e "Desinstalar" agem de verdade | Abre janelas do Windows |
| `desinstalar.ps1` | Desinstalar não deixa nada além dos ajustes | Instala e desinstala no PC |
| `arrastar.ps1`, `lista.ps1` | Arrastar apps e clicar nos apps escondidos | Usam o mouse de verdade |
| `memoria.ps1`, `mapa.ps1` | Memória em uso | O número depende do PC |

Os outros arquivos são peças desses testes ou montam imagens. `gif.sh` grava o GIF do README.

## Marcar uma versão do Windows como testada

Rode `reversao.ps1`, `retratos.sh` e `atualizar.ps1` nela. Se tudo passar, ponha a build em `src/sistema/Compativel.cs` e na tabela do README.
