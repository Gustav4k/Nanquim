# Segurança

## Encontrou uma falha?

Conte em particular, pelo [formulário de segurança do GitHub](https://github.com/Gustav4k/Nanquim/security/advisories/new). Só o autor vê. Diga a versão do Nanquim, a build do Windows (tecle Win+R e digite `winver`) e como repetir o problema.

Não abra uma issue pública para falha de segurança. Em qualquer issue, nunca cole senhas, dados pessoais nem uma foto da tela com suas notificações. Antes de anexar o `nanquim.log`, leia o arquivo: ele pode ter nomes de programas e pastas do seu PC.

Só a versão mais nova recebe correções.

## O que a atualização confere

- O instalador só é aceito se vier da página de versões deste repositório.
- Nada é baixado antes de você clicar em **Instalar agora**.
- O SHA-256 do arquivo baixado precisa ser igual ao que o GitHub informa. Se for diferente, o arquivo é apagado e nada é instalado.

## Limites conhecidos

- **O instalador não tem assinatura digital.** O Windows pode mostrar um aviso, e não há como ele confirmar quem fez o arquivo. O SHA-256 de cada versão está nas notas dela. Para conferir no PowerShell: `Get-FileHash .\Nanquim-Setup-X.Y.Z.exe`.
- O SHA-256 garante que o arquivo é o que está no GitHub. Ele não protege se a própria conta do GitHub for invadida.
- O Nanquim roda com as mesmas permissões dos seus outros programas. Ele não pede administrador e não consegue mexer em janelas abertas como administrador.

O que o Nanquim muda no Windows, e como cada coisa volta, está no [README](README.md#o-que-o-nanquim-altera-no-seu-windows).
