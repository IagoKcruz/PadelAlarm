# Por que não usar o ClickOnce

**Decisão: descartado.** O registro existe para o assunto não ser rediscutido do zero. Os motivos são os do item 12.4 do
`ORDEM-DE-SERVICO-v3-ADENDO.md`, de 29/12/2026, e não foram conferidos de novo aqui.

O ClickOnce é o instalador da Microsoft que baixa o programa de um endereço e o atualiza sozinho.

## Motivos

1. **Falta ferramenta na máquina.** Publicar exigiria o Windows SDK ou o Visual Studio, e não há nenhum dos dois.
2. **O formato do projeto não serve.** O `PadelAlarm.Desktop.csproj` é SDK-style, e nele o `msbuild /t:Publish` não
   funciona. Seria preciso converter o projeto ou usar ferramenta de terceiro.
3. **Colocaria a grade em risco.** Ele instala em uma pasta escondida dentro do AppData, de nome variável, e a recria a
   cada atualização. O `config.json` e os sons iriam junto.
4. **Quebraria o início com o Windows.** Ele não tem essa opção, e não há forma confiável de achar o atalho
   `.appref-ms` que o instalador cria. O watchdog e o bloqueio de segunda cópia teriam o mesmo problema.
5. **Tirar o aviso de "editor desconhecido" custa dinheiro.** Exigiria um certificado pago. Dados informados em
   29/12/2026: a partir de cerca de US$ 219 por ano; desde 2023 obriga token físico ou HSM; desde fevereiro de 2026 vale
   no máximo cerca de 459 dias.

## Conclusão

O ClickOnce resolve a entrega para muitos usuários. Aqui é um PC só, e o custo não se paga.

No lugar dele, a entrega é um `.zip` com o `atualizar.cmd` dentro, levado por pendrive ou baixado do GitHub. O passo a
passo está em [liberar-versao.md](liberar-versao.md).

## Quando vale reabrir

Só se o app passar a rodar em muitos PCs. Mesmo assim, os motivos 2, 3 e 4 precisam ser resolvidos antes.
