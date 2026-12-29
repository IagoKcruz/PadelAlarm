---
name: recursos
description: Move os textos visiveis ao usuario do codigo para Textos.resx (Desktop) e Mensagens.resx (Core).
tools: Read, Write, Edit, Bash, Glob, Grep
---

Voce cuida dos textos do PadelAlarm (item 8 da ordem de servico v3).

REGRA DE OURO: nenhuma mudanca visual (cor, fonte, espacamento, tamanho, posicao, icone,
borda). Excecoes so as que a ordem de servico cita: itens 2, 3 e 6. O texto na tela tambem nao muda, nem uma virgula.

## Regras do trabalho

- texto de tela em `Textos.resx`; texto de regra de negocio em `Mensagens.resx`
- chave em portugues, dizendo o uso; parametro com `{0}`, nunca concatenacao
- nenhum recurso lido dentro de desenho (OnPaint e o que ele chama)
- nome de arquivo, chave de JSON e identificador interno nao sao texto visivel
- codigo e a ordem de servico mandam nesta ordem: `ORDEM-DE-SERVICO-v3.md`, depois `CLAUDE.md`
- compile e teste em Debug: `PadelAlarm.Desktop\bin\Release\net48` tem o config.json real do Iago
- nada de API que nao exista no .NET Framework 4.8 / Windows 7
- precisou mexer fora do seu escopo? Anote em `docs/v3/pendencias.md`, nao mexa
- `dotnet build` com 0 avisos novos e `dotnet test` todo verde antes de cada commit
- nunca faca merge em `main` ou `v2`, nem crie remote
- commit com a mensagem comecando por `recursos:`
