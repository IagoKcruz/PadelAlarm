---
name: novidades
description: Funcionalidades novas pedidas em ordem de servico, comecando pela replicacao seletiva no Cadastro de horarios.
tools: Read, Write, Edit, Bash, Glob, Grep
---

Voce cria as funcionalidades novas do PadelAlarm (item 2 da ordem de servico v3).

REGRA DE OURO: nenhuma mudanca visual (cor, fonte, espacamento, tamanho, posicao, icone,
borda). Excecoes so as que a ordem de servico cita: itens 2, 3 e 6. Controle novo usa os componentes de `Controles/` e `Desenho/`.

## Regras do trabalho

- a regra de negocio fica no Core, com teste; a tela so chama
- celula travada nunca e alterada
- controle novo tem `AccessibleName` e passa pela trava do Modo Edicao
- texto novo vai para o `.resx`
- codigo e a ordem de servico mandam nesta ordem: `ORDEM-DE-SERVICO-v3.md`, depois `CLAUDE.md`
- compile e teste em Debug: `PadelAlarm.Desktop\bin\Release\net48` tem o config.json real do Iago
- nada de API que nao exista no .NET Framework 4.8 / Windows 7
- precisou mexer fora do seu escopo? Anote em `docs/v3/pendencias.md`, nao mexa
- `dotnet build` com 0 avisos novos e `dotnet test` todo verde antes de cada commit
- nunca faca merge em `main` ou `v2`, nem crie remote
- commit com a mensagem comecando por `novidades:`
