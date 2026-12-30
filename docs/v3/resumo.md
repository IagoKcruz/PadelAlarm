# Resumo da v3

Fechamento da v3, escrito em 30/12/2026. Detalhes em [andamento.md](andamento.md), [pendencias.md](pendencias.md),
[desempenho.md](desempenho.md) e [parecer-atualizacao.md](parecer-atualizacao.md).

## O que mudou para o clube

O texto completo, para quem usa, está no `CHANGELOG.md`.

- Cadeado fechado é a regra máxima.
- "Configurar para os dias da semana" vale só para os horários marcados.
- Sem a faixa amarela do alto; o resultado de cada ação aparece em um aviso no canto.
- Grade mais rápida.
- Avisos quando a grade some, está com defeito ou pode ser antiga; o volume não salta para 100%.
- `atualizar.cmd`, número de versão e início automático que se corrige.
- Funciona em qualquer pasta.

## O que mudou por dentro

- Analisadores de código, com aviso quebrando o build.
- `config.json` com número de formato e conversão automática.
- Textos em `Textos.resx` (tela) e `Mensagens.resx` (regras).
- Grade, diálogo de horário e Configuração geral em MVP; classes grandes divididas.
- Conferência a cada envio e lançamento por tag no GitHub Actions.

## O que ficou de fora, e por quê

| O quê | Por quê |
|---|---|
| Atualização pela internet | Não há confirmação de que o Windows 7 do clube consegue se conectar ao GitHub, a troca do programa não tem solução segura contra queda de energia, e o app é "nada online". Dá para reabrir: ver o parecer |
| `TelaDeCadastro` em MVP | Passa por pouco da régua |
| Bloqueio de duas cópias | Dois usuários do Windows, ou uma cópia da pasta aberta junto, ainda podem tocar em dobro. Já era assim antes |

## O que nunca foi testado

- O app aberto de verdade: a v3 foi conferida por testes automáticos e capturas de tela.
- O `qa-app`, que não rodou por decisão do dono. Alguns roteiros dele estão velhos (lista em `pendencias.md`).
- Windows 7 e o PC do clube, inclusive o `atualizar.cmd` e o início automático (testes T1, T5 e T6 do parecer).
- Áudio e Chrome reais: som no amplificador, música abaixando e voltando, saída separada para os bips.
- O lançamento pelo GitHub de ponta a ponta: tag, Release, baixar o `.zip` e atualizar uma cópia da pasta.

## Pendências

- Fazer a liberação de teste e os testes no PC do clube.
- Atualizar os roteiros do `qa-app`.
- Arquivo da grade preso por outro programa na abertura: o app abre vazio até ser reaberto.
- Dois avisos para a mesma grade sumida no ProgramData, e o aviso de grade antiga dura só uma abertura.
- Abrir o cadeado sem alteração mostra a mensagem de que voltou à configuração.
- Classes acima de cerca de 300 linhas: `AgendadorService`, `ControleDaMusica`, `JanelaPrincipal` e, por pouco, algumas outras.
- Um teste do aviso no canto falhou uma vez, sem causa conhecida.

## Nota sobre o histórico

O texto do commit `d4829d1` diz "aviso rápido ao ligar e desligar" o Modo Edição, mas o aviso mostra o resultado das
ações. Ligar ou desligar o modo só esconde o aviso que estiver na tela.

## Para a próxima versão

Duas trilhas, sem misturar:

- **Funcionalidades:** usuário e senha, bloqueio de duas cópias e, se valer a exceção ao "nada online", atualização pela
  internet.
- **Técnica:** `TelaDeCadastro` em MVP, classes grandes, arquivo preso na abertura e roteiros do `qa-app`.

Como trabalhar:

- plano com o Opus; execução com o Sonnet ou o Haiku
- uma conversa por assunto, cada uma partindo deste resumo
- uma revisão só, no fim
- agentes em paralelo em cópias separadas do repositório (`git worktree`)
