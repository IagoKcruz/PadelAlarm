# Andamento da v3

Para retomar de onde parou. Conferir sempre com `git log --oneline v2..v3` e `git status`:
mudança sem commit é de um agente interrompido no meio da etapa.

| Etapa | Situação |
|---|---|
| Passo 0, `auditor`, `pesquisa`, `supervisor-pesquisa` | feito |
| B1 `higiene` | feito e revisado |
| B2 `dados` | feito; a pasta alternativa reescrita (`46a6fc1`, `d505e64`) ainda não foi revisada |
| B3 `recursos` | em andamento |
| B4 `mudancas` | falta; inclui o volume com config corrompido (`pendencias.md`) |
| B5 `novidades` | falta |
| B6 `tecnologias` | falta; seguir `parecer-pesquisa.md`, D4 e D5 autorizadas |
| Fechamento | falta |

Combinados com o Iago, que valem sobre a ordem de serviço: revisão de código uma vez só, no
final e depois dos itens novos que ele vai mandar; etapas `testes` e `qa-app` não rodam;
entre etapas, só build e testes unitários; nada de merge em `main` ou `v2`.

O medidor (tempos e capturas) está fora do repositório, em pasta temporária. O caminho e o
modo de usar estão em `auditoria.md`. Copiar para `tools/` na B6.
