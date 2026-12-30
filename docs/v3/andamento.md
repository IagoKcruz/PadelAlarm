# Andamento da v3

Para retomar de onde parou. Conferir sempre com `git log --oneline v2..v3` e `git status`:
mudança sem commit é de um agente interrompido no meio da etapa. Valem, nesta ordem:
`docs/v3/LEIA-AO-RETOMAR.md`, `ORDEM-DE-SERVICO-v3-ADENDO.md` e `ORDEM-DE-SERVICO-v3.md`.

| Etapa | Situação |
|---|---|
| Passo 0, `auditor`, `pesquisa`, `supervisor-pesquisa` | feito |
| B1 `higiene` | feito e revisado |
| B2 `dados` | feito; a pasta alternativa reescrita (`46a6fc1`, `d505e64`) ainda não foi revisada |
| B3 `recursos` | feito (`0424372` a `01ce62d`) |
| `release` (item 10) | em andamento, em paralelo |
| `documentacao` (13.1, 12.4, 12.5) | feito; faltam os 7 pontos CONFERIR de `liberar-versao.md` e o LEIA-ME, depois do `release` |
| `pesquisa` do item 12.3, depois `supervisor-pesquisa` | em andamento, em `pesquisa-atualizacao.md` |
| B4 `mudancas` | em andamento; inclui o volume com config corrompido (`pendencias.md`) |
| B5 `novidades` | falta |
| B6 `tecnologias` ∥ B7 `estrutura-core` | falta; B6 só com o desempenho (D1 a D5) |
| B8 `estrutura-ui` | falta; comparar capturas a cada divisão |
| B9 `atualizacao` | falta; depende do parecer do 12.3 |
| Fechamento do adendo | falta |

## Combinados com o Iago

- revisão de código uma vez só, no final; `testes` e `qa-app` não rodam; entre etapas, só
  build, testes unitários e, onde houver desenho, comparação de capturas
- D4 e D5 autorizadas, com 0 pixel de diferença
- nada de merge em `main` ou `v2`
- `git add` só dos caminhos de cada agente

## Esperando o Iago

- **Enviar para o GitHub.** Nada foi enviado. O repositório público já tem um commit
  próprio (README) sem história em comum com a `main` daqui: um push normal é recusado, e
  resolver exige sobrescrever aquele commit ou juntar as histórias. Além disso, todos os
  commits daqui levam o e-mail pessoal dele, que ficaria público; o commit de lá usa outro.
- **MVP** (item 4 da ordem): aprovar ou não. Sem resposta, fica de fora.
- **`csharp-lsp`**: ativar antes da B7. Sem ele, a B7 segue do mesmo jeito.

O medidor que funciona desde a B2 está em `scratchpad\rec\medidor` (tempos e capturas), com o caminho em `auditoria.md`, e tem
cópia do código em `.git/medidor-v3`.
