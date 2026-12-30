> ANTES DE SEGUIR: ler docs/v3/LEIA-AO-RETOMAR.md e
> ORDEM-DE-SERVICO-v3-ADENDO.md na raiz. — Iago, 29/12 18:07

# Andamento da v3

Para retomar de onde parou. Conferir sempre com `git log --oneline v2..v3` e `git status`:
mudança sem commit é de um agente interrompido no meio da etapa.

| Etapa | Situação |
|---|---|
| Passo 0, `auditor`, `pesquisa`, `supervisor-pesquisa` | feito |
| B1 `higiene` | feito e revisado |
| B2 `dados` | feito; a pasta alternativa reescrita (`46a6fc1`, `d505e64`) ainda não foi revisada |
| B3 `recursos` | **parado no meio em 29/12/2026**, ver abaixo |
| B4 `mudancas` | falta; inclui o volume com config corrompido (`pendencias.md`) |
| B5 `novidades` | falta |
| B6 `tecnologias` | falta; seguir `parecer-pesquisa.md`, D4 e D5 autorizadas |
| Fechamento | falta |

Combinados com o Iago, que valem sobre a ordem de serviço: revisão de código uma vez só, no
final e depois dos itens novos que ele vai mandar; etapas `testes` e `qa-app` não rodam;
entre etapas, só build e testes unitários; nada de merge em `main` ou `v2`.

O medidor (tempos e capturas) está fora do repositório, em pasta temporária. O caminho e o
modo de usar estão em `auditoria.md`. Copiar para `tools/` na B6.

## Ponto exato da parada

O `recursos` foi interrompido a pedido do Iago. Os arquivos alterados estão na árvore, sem
commit, e NÃO compilam: o código já chama `Mensagens`, mas os `.resx` ainda não foram
criados. Há cópia na branch `v3-recursos-parcial` (só segurança, apagar ao concluir a B3).
Retomar: ler `git diff`, criar `Mensagens.resx` e `Textos.resx` e ligá-los no `.csproj`, usando
os textos originais de `git show HEAD:<arquivo>`, e seguir o item 8. O último estado que
compila é o topo da `v3`.

O Iago vai mandar mais um .md de itens: ler antes de começar a B4.
