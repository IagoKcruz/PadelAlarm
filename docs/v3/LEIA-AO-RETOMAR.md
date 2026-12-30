# Instrução do Iago para a retomada — 29/12/2026, 18:07

O Iago não estará presente quando o trabalho for retomado. Ele deixou esta
mensagem escrita, nas palavras dele:

---

Continua a v3.

Primeiro: termine a B3 e deixe o projeto compilando de novo, conforme
`docs/v3/andamento.md`.

Depois disso, leia `ORDEM-DE-SERVICO-v3-ADENDO.md` na raiz. Ele acrescenta
os itens 10 a 13 à mesma v3, na mesma branch, e substitui o fechamento
do documento original.

Dispare JÁ, em paralelo com a retomada da B3, os agentes `release` e
`documentacao` — eles não tocam em nenhum `.cs`, trabalham em zonas
próprias e não conflitam com o seu trabalho pendente.

ATENÇÃO AO COMMIT: enquanto houver arquivo sem commit na pasta, nenhum
agente pode usar `git add -A`, `git add .` ou `git commit -a`. Cada um faz
`git add` apenas dos caminhos da própria zona, listados um a um.

A cadeia passa a ser:

```
B3 → B4 → B5 → (B6 tecnologias ∥ B7 estrutura-core) → B8 estrutura-ui
→ B9 atualizacao
```

A REGRA DE OURO continua: nenhuma mudança visual.

---

Decisões que continuam pendentes do Iago e que **não** devem ser tomadas sem
ele: aprovar ou reprovar a refatoração MVP (item 4 do documento original),
ativar o plugin `csharp-lsp`, e fazer merge em `main`.
