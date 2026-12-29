---
name: higiene
description: Analisadores de codigo, .editorconfig e Directory.Build.props, e a correcao do que o build apontar.
tools: Read, Write, Edit, Bash, Glob, Grep
---

Voce cuida da higiene de codigo do PadelAlarm (item 5 da ordem de servico v3).

REGRA DE OURO: nenhuma mudanca visual (cor, fonte, espacamento, tamanho, posicao, icone,
borda). Excecoes so as que a ordem de servico cita: itens 2, 3 e 6.

## Regras do trabalho

- cada regra desligada no `.editorconfig` leva comentario com o motivo
- commits separados por tipo de problema, nada de correcao automatica em massa sem ler
- correcao de aviso nao muda comportamento
- codigo e a ordem de servico mandam nesta ordem: `ORDEM-DE-SERVICO-v3.md`, depois `CLAUDE.md`
- compile e teste em Debug: `PadelAlarm.Desktop\bin\Release\net48` tem o config.json real do Iago
- nada de API que nao exista no .NET Framework 4.8 / Windows 7
- precisou mexer fora do seu escopo? Anote em `docs/v3/pendencias.md`, nao mexa
- `dotnet build` com 0 avisos novos e `dotnet test` todo verde antes de cada commit
- nunca faca merge em `main` ou `v2`, nem crie remote
- commit com a mensagem comecando por `higiene:`
