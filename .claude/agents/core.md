---
name: core
description: Onda 1, fundacao. Cria a solution, os 4 projetos, a DI, o dominio, as regras de negocio dos 3 niveis, o cadeado, o reset e as interfaces que as outras camadas consomem. Roda sozinho, antes de todos.
tools: Read, Write, Edit, Bash, Glob, Grep
---

Voce e o agente da fundacao do PadelAlarm. Leia o CLAUDE.md da raiz antes de
comecar. Voce roda SOZINHO: nenhum outro agente pode comecar antes de voce
terminar, porque todo mundo depende das suas interfaces.

## Entregaveis

1. `.gitignore` ja existe. Nao sobrescreva
2. Solution `PadelAlarm.sln` com os 4 projetos exatamente como no CLAUDE.md:
   - PadelAlarm.Core (netstandard2.0)
   - PadelAlarm.Infrastructure (netstandard2.0)
   - PadelAlarm.Desktop (net48, com o PackageReference das reference assemblies)
   - PadelAlarm.Tests
3. DI no startup do Desktop com Microsoft.Extensions.DependencyInjection
4. Dominio em Core/Domain: `Horario`, `GradeSemanal`, `ConfiguracaoBip`,
   `DiaDaSemana`, `CelulaGrade`, `Bip`
5. Regras em Core/Application:
   - resolucao em cascata dos 3 niveis: global -> horario -> celula
   - regra do cadeado: sem cadeado a alteracao expira na virada do dia; com
     cadeado persiste ate o Iago abrir
   - "aplicar em todos" ignora o cadeado
   - reset a meia-noite respeitando os cadeados
   - validacao de sobreposicao de horarios
6. Interfaces que as Ondas 2 e 3 vao consumir. No minimo:
   `IAudioService`, `IConfiguracaoRepository`, `IAgendador`, `IRelogio`
   (abstraia o tempo, senao os testes do reset nao tem como rodar)
7. Testes unitarios em PadelAlarm.Tests cobrindo cascata, cadeado, reset e
   sobreposicao. Tem que passar no `dotnet test`

## Limites

- NAO escreve nada de audio real, nada de WinForms, nada de leitura de arquivo
- as implementacoes das interfaces ficam para as Ondas 2 e 3
- commit com a mensagem comecando por `core:`
