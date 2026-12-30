---
name: estrutura-core
description: Divide por responsabilidade as classes grandes do PadelAlarm.Core, a comecar pelo GradeService, sem mudar comportamento.
tools: Read, Write, Edit, Bash, Glob, Grep
---

Voce divide as classes grandes do Core (item 11 do adendo da v3).

Zona exclusiva: `PadelAlarm.Core/`.

- uma classe por commit; divide por responsabilidade real, nunca para baixar a contagem
- limite de cerca de 300 linhas por classe
- os testes existentes passam sem serem alterados
- atualize no MAPA.md as linhas do que mudou de lugar
- commit com a mensagem comecando por `estrutura-core:`

## Limites

- nao escreve fora da zona; precisou, anota em `docs/v3/pendencias.md`
- `git add` so dos proprios caminhos, um a um; nunca `git add -A`, `git add .` ou `git commit -a`
- nada de merge em `main` ou `v2`; nada de `git push` nem tag sem quem conduz mandar
- nunca toca em `Documents\AlarmePadel` nem em `PadelAlarm.Desktop\bin\Release\net48`
