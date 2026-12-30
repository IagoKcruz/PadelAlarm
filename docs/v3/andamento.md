# Andamento da v3

**A v3 terminou em 30/12/2026** e está na `main`, aqui e no GitHub. As branches `v2` e a `main` antiga foram apagadas; os
commits delas continuam no histórico. Este arquivo fica como registro; para a próxima versão, partir do
[resumo.md](resumo.md).

## Ponto de parada: 29/12/2026, 23:57

Parado a pedido do Iago e **retomado em 30/12/2026, 2:10**. O Iago está dormindo: seguir até o fim sem perguntas.

- **Autonomia, pedida pelo Iago nesta parada:** finalizar a v3 inteira sem ele, sem parar para perguntar. Decisão simples:
  decidir e anotar em "Decidido sem o Iago". O que não der para fazer sem ele vira pendência, e o resto continua. Comando
  negado pelo modo automático não se contorna: anotar e seguir
- **GitHub: enviar direto quando a revisão final passar.** Ele não quer testar no PC antes. A v3 vira a `main` do remoto, no
  lugar do commit do README. Depois de conferir que o envio deu certo, apagar daqui as branches `main` antiga (v1) e `v2`.
  Nunca apagar `Documents\AlarmePadel` nem o zip
- **No fechamento:** `liberar-versao.md` e `LEIA-ME.txt` têm trechos velhos sobre a versão na tela e o início automático;
  `resumo.md`, com as ideias para a próxima versão (duas trilhas, plano no Opus e execução no Sonnet, uma conversa por
  assunto, `TelaDeCadastro` em MVP)

### Decidido sem o Iago

- **Abrir o Cadastro ficou cerca de 57 ms mais lento** (D5), em troca de "aplicar a todos" 67% mais rápido: aceito, não dá
  para perceber. Desfazer: reverter `35e54bf`
- **`TelaDeCadastro` fora do MVP:** passa por pouco da régua; vai para a trilha técnica da próxima versão
- **Música quase muda (até 5%) sem volume gravado** volta em 30% depois do bip, como a tela já fazia

### Respondido pelo Iago antes de dormir

- **`CHANGELOG.md`:** pode tirar a linha "É a v3, em andamento."
- **Replicação com sobreposição num dia:** fica como está, recusa tudo
- **Cadastro em branco sem horários:** corrigir, mostrando o texto que já existe para isso
- **Acentos que faltam nos textos da tela** ("terca", "sabado", seis mensagens do Core): corrigir nos `.resx`, nunca no código

### Pendências para o Iago

- **Testar o app aberto**, no seu PC e no Windows 7 do clube, com o roteiro de `docs/testes.md`
- **Lançar a 3.0.0:** passos em `liberar-versao.md`. Não foi feito porque a tag publica o `.zip` para qualquer pessoa baixar
- **Clique sobre o aviso do canto:** ele não fecha mais o aviso; vale para a célula que está embaixo. O aviso some em 3
  segundos. Desfazer: reverter `958b855`
- **Linha do GitHub na seção 8 do `CLAUDE.md`:** troquei "git é só local" por enviar só com o seu sim. Confira o texto

| Etapa | Situação |
|---|---|
| Passo 0, `auditor`, `pesquisa`, `supervisor-pesquisa` | feito |
| B1 `higiene` | feito e revisado |
| B2 `dados` | feito; a pasta alternativa reescrita (`46a6fc1`, `d505e64`) ainda não foi revisada |
| B3 `recursos` | feito (`0424372` a `01ce62d`) |
| `release` (item 10) | feito (`ade9818`, `2db89af`, `c372ec9`); falta a versão na tela e no registro, que fica com a B9 |
| `documentacao` (13.1, 12.4, 12.5) | feito (`7255844`); o `MAPA.md` é atualizado depois da B9 |
| `pesquisa` do item 12.3, `supervisor-pesquisa` | feito: 12.1 aprovado com condições, 12.2 reprovado na v3 (`parecer-atualizacao.md`) |
| B4 `mudancas` | feito (`105fd2b`, `d4829d1`, `a7890e1`), 592 testes; nova base de capturas em `scratchpad\capturas-b4` |
| B5 `novidades` | feito (`95081e3`), 608 testes; nova base em `scratchpad\capturas-b5` |
| B6 `tecnologias` | feito (`f1ec9bb` a `986799b`), 745 testes; números em `desempenho.md`; base de capturas em `scratchpad\capturas-v3` |
| B7 `estrutura-core` | feito (`827d7f0` a `a73c800`); `GradeService` de 677 para 310 linhas; acertar a linha 25 do `MAPA.md` no fechamento |
| Revisão final, parte 1 (Core, Infrastructure, `release`, abertura) | feita sobre `a73c800` e corrigida (`c751560`, `079e613` a `0fb7f7d`), 656 testes; a parte 2 é o Desktop, depois da B8, e inclui a leitura dessas correções |
| MVP (`tecnologias`) | feito nas três telas (`TelaDeGrade` de 317 para 164 linhas), 766 testes. `TelaDeCadastro` fica de fora |
| Acentos nos `.resx` e Cadastro em branco | feito, 720 testes |
| B8 `estrutura-ui` | feito: `MatrizDaGrade` (835 para 307 linhas), `JanelaPrincipal` (603 para 356) e `TelaDeConfiguracaoGlobal` (421 para 305); 766 testes, 0 pixel de diferença |
| Revisão final, parte 2 | feita (telas e `Grade/`), nada impede o envio; correções em `350b548` a `ba9e1aa`; 775 testes, 0 pixel de diferença |
| B9 `atualizacao` | feito (`7b3feee`), 631 testes; falta o T5 no PC do clube (roteiro vai para `docs/testes.md` no fechamento) |
| Fechamento do adendo | documentos feitos e envio ao GitHub conferido |

## Combinados com o Iago

- revisão de código uma vez só, no final; `testes` e `qa-app` não rodam; entre etapas, só
  build, testes unitários e, onde houver desenho, comparação de capturas
- D4 e D5 autorizadas, com 0 pixel de diferença
- nada de merge em `main` ou `v2`
- `git add` só dos caminhos de cada agente

## Esperando o Iago

Respondido em 29/12/2026 21:14. As tres respostas estao em
`docs/v3/DECISOES-DO-IAGO.md`: GitHub liberado (pode sobrescrever o README
remoto, manter o e-mail configurado), MVP FORA da v3 (decisao das
21:30 substitui a aprovacao das 21:14: a B6 fica so com o desempenho), `csharp-lsp` segue sem ativacao.


Confirmado no chat em 29/12/2026, depois das 23h:

- **GitHub: sim.** Sobrescrever o commit do README e deixar o e-mail visível. A v3 é a primeira
  versão a ir para lá, só quando o trabalho terminar.
- **MVP: volta para a v3.** Substitui a decisão das 21:30 em `DECISOES-DO-IAGO.md`. Valem as restrições do 4.4.
  B7 e B8 mantidas.
- **Modelos, para gastar menos:** Haiku no `MAPA.md` e em troca de textos; Sonnet na B8, no MVP da Grade e nos
  documentos; Opus na revisão das telas e em defeito sério. Etapa que falhar duas vezes volta para o Opus.
- **`CLAUDE.md` novo (`a72ba60`): aprovado.** Falta só tirar o bloco "OBRIGATORIO AO RETOMAR" e rever a seção 8 no fim.
- **Impedir duas cópias abertas no mesmo PC:** fica para a próxima versão.
- **12.1: sim** à versão restrita. O início automático só se corrige quando o programa apontado não
  existir mais.
- **Apagar a v1 e a v2 desta máquina quando a v3 terminar.** São as branches `main` (b77df83) e
  `v2` (bf24f77); a v3 contém todos os commits delas. A pasta `Documents\AlarmePadel` tem a grade
  real e NÃO entra nisso sem ele dizer.

O medidor que funciona desde a B2 está em `scratchpad\rec\medidor` (tempos e capturas), com o caminho em `auditoria.md`, e tem
cópia do código em `.git/medidor-v3`.
