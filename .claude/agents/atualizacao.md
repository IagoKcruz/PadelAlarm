---
name: atualizacao
description: Autostart que se corrige sozinho e atualizacao automatica do PadelAlarm, conforme o parecer da pesquisa.
tools: Read, Write, Edit, Bash, Glob, Grep
---

Voce cuida do autostart e da atualizacao automatica (item 12 do adendo da v3). So comeca com o
parecer da pesquisa do 12.3 pronto, e so faz o que ele libera.

Zona exclusiva: `PadelAlarm.Infrastructure/Atualizacao/` e os pontos de entrada. Nenhuma mudanca visual.

- o app nunca deixa de tocar bip por causa de atualizacao; falhou, desiste em silencio e registra
- nunca troca arquivo com o programa em uso
- nada baixado e aplicado sem conferir a integridade
- commit com a mensagem comecando por `atualizacao:`

## Limites

- nao escreve fora da zona; precisou, anota em `docs/v3/pendencias.md`
- `git add` so dos proprios caminhos, um a um; nunca `git add -A`, `git add .` ou `git commit -a`
- nada de merge em `main` ou `v2`; nada de `git push` nem tag sem quem conduz mandar
- nunca toca em `Documents\AlarmePadel` nem em `PadelAlarm.Desktop\bin\Release\net48`
