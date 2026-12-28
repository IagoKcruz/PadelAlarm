# Mudancas v2 - ordem de servico

Pedidas pelo Iago em 27/12/2026, depois de rodar a primeira versao. Cada item
tem o que muda e como saber que ficou pronto. O agente responsavel esta no fim
de cada item.

## 1. Aba de cadastro de horarios

A coluna "Horario" da tela de grade (as faixas 06:00-07:15 etc. com o texto
"pre-final 10 min antes") sai da grade e vira uma aba propria nas abas de cima,
ao lado de Grade, Configuracao geral e Registro de bips.

Pronto quando:
- a aba existe e lista os horarios cadastrados
- a tela de grade nao mostra mais essa coluna como area de cadastro
- a grade continua identificando a que horario pertence cada linha

Agente: `ui`

## 2. Botoes de cadastro so na aba nova

"Adicionar horario" e "Configurar para os dias da semana" saem da tela principal
e ficam so na aba de cadastro de horarios.

Pronto quando:
- a tela de grade nao tem mais esses dois botoes
- os dois funcionam normalmente dentro da aba nova

Agente: `ui`

## 3. Rodape da grade removido, vira aba de regras

A barra de baixo (legenda "Fechado: fica assim ate voce clicar no cadeado de
novo" / "Aberto: a alteracao some quando o dia acaba" e o aviso de que fechar a
janela nao desliga o PadelAlarm) sai da grade.

Cria uma aba "Regras" com esse conteudo, escrito por extenso:
- cadeado aberto x fechado, e o que acontece na virada do dia
- o que e alteracao temporaria e o que persiste
- "aplicar em todos" passando por cima de celula travada
- fechar a janela nao desliga o app; so "desligar programa" encerra
- sobreposicao de horarios dentro do mesmo dia nao e permitida

Pronto quando:
- a grade ganha espaco vertical, sem a barra
- a aba Regras existe e cobre os pontos acima

Agente: `ui`

## 4. Tres pontinhos na celula

Hoje os 3 pontinhos ficam so na linha do horario. Cada celula (cruzamento
horario x dia, o bloco com Todos / Final / Pre-final e o cadeado) passa a ter o
proprio icone de 3 pontinhos na vertical.

O menu da celula permite alterar AQUELE horario NAQUELE dia:
- mudar o inicio e o fim daquele horario so naquele dia
- mudar a minutagem do pre-final so naquele dia
- voltar a celula para o molde da semana

Pronto quando:
- o menu abre em qualquer celula e so afeta aquele dia
- a celula alterada aparece visualmente diferente do molde
- "voltar ao molde" desfaz

Agentes: `ui` + `core` (a regra de horario por dia e do dominio)

## 5. Horario por dia e sobreposicao por dia

Regra de negocio alterada. A lista de horarios e o MOLDE da semana; cada dia
pode ter horarios proprios. Substitui a regra antiga "por dia nunca muda
horario".

A validacao de sobreposicao passa a valer dentro de cada dia: um horario
alterado na terca nao pode cair em cima de outro horario da terca. Os outros
dias nao sao afetados.

Decidido pelo Iago em 27/12/2026: o horario proprio de um dia vale toda semana,
com cadeado aberto ou fechado, ate clicar em "voltar ao molde". A virada do dia
nao desfaz. O cadeado continua valendo so para ligar e desligar bips.

Pronto quando:
- o dominio guarda o molde e as excecoes por dia, sem duplicar a grade inteira
- a validacao roda por dia e recusa a alteracao com mensagem clara
- testes cobrem: inicio dentro de outro, fim dentro de outro, horario contendo
  outro, horarios identicos, horario atravessando a meia-noite, e alteracao num
  dia que nao afeta os demais
- o config.json guarda as excecoes por dia e migra o arquivo da versao anterior

Agentes: `core` (regra e testes), `persistencia` (schema e migracao),
`ui` (tela), `agendador` (disparar pelo horario do dia, nao pelo molde)

## 6. Desativar manha e desativar tarde

No cabecalho de cada dia, alem de "Desativar dia", dois botoes: desativar manha
e desativar tarde.

Decidido pelo Iago em 27/12/2026: manha ate 12:00, tarde das 12:00 as 18:00,
noite das 18:00 em diante. Conta pelo inicio do horario naquele dia: o que comeca
as 12:00 em ponto e tarde, o que comeca as 18:00 em ponto e noite. Os botoes
continuam sendo dois (manha e tarde); nenhum deles mexe na noite.

Pronto quando:
- os dois botoes aparecem no cabecalho do dia
- respeitam cadeado do mesmo jeito que "Desativar dia"
- da para reativar

Agentes: `ui` + `core`

## 7. Modo Edicao

Botao "Modo Edicao" ligando e desligando a edicao da tela inteira. O problema
real: o PC fica numa copa de clube e qualquer um encosta no mouse.

Comportamento:
- o app ABRE com o Modo Edicao DESLIGADO
- desligado, nada responde a clique: checkbox, cadeado, 3 pontinhos, desativar
  dia / manha / tarde, adicionar horario, configuracao geral
- desligado, a tela continua legivel: nao deixe tudo cinza a ponto de nao dar
  para enxergar o estado dos bips de longe
- o estado precisa ser obvio: quando ligado, algo visivel na tela inteira avisa
  que esta editavel
- ao desligar, volta a travar. Nao persiste ligado entre execucoes
- decidido pelo Iago em 28/12/2026: "Pausar os bips" no menu da bandeja funciona
  com o modo desligado, mas pede confirmacao. Retomar nao pede

Pronto quando:
- com o modo desligado, nenhum clique muda nada em nenhuma tela
- o estado de ligado e inconfundivel
- o app sempre inicia desligado

Agente: `ui`

## 8. Colocar o proprio som

Hoje o seletor so lista o que ja esta em /sons. O Iago precisa poder adicionar
um arquivo pela tela.

Comportamento:
- botao "Adicionar som" abre o seletor de arquivo
- o arquivo escolhido e COPIADO para a pasta /sons; o app nunca aponta para um
  caminho de fora, senao o som some quando ele mexer no pendrive
- depois de copiar, o som aparece no seletor e da para testar

Criterio de aceite do arquivo (WAV e MP3 confirmados pelo Iago em 27/12/2026):
- extensao .wav ou .mp3. MP3 so entra se o agente `pesquisa` confirmar que o NAudio no net48
  decodifica sem dependencia extra
- WAV: PCM 8 ou 16 bits, mono ou estereo, taxa de 8 kHz a 48 kHz
- duracao de no maximo 30 segundos: o bip nao pode atropelar o horario seguinte.
  No MP3 ha meio segundo de tolerancia (Iago, 28/12/2026), porque a exportacao
  acrescenta um pouco de silencio
- tamanho de no maximo 10 MB
- o arquivo tem que abrir e tocar de verdade na validacao; arquivo corrompido ou
  renomeado para .wav e recusado
- nome ja existente em /sons: pergunta se substitui ou renomeia
- recusa sempre com mensagem dizendo o motivo, nunca em silencio

Pronto quando:
- da para adicionar, testar e selecionar um som novo sem sair do app
- arquivo invalido e recusado com mensagem clara
- o som adicionado sobrevive a fechar e reabrir o app

Agentes: `audio` (validacao e copia) + `ui` (botao e mensagens)

## 9. Dialogo do bip refeito

Hoje o dialogo chama "Bip pre-final do horario 06:00-07:15", tem um toggle so,
o campo de minutos e um "Aplicar em todos? Nao / Sim". Muda para:

- o dialogo existe em TODAS as celulas, aberto pelos 3 pontinhos da celula
  (item 4), nao so na linha do horario
- dois toggles no lugar de um:
  - habilitar bip final de quadra
  - habilitar bip pre-final de quadra
- o campo "Tocar N minutos antes do fim" continua, valendo para o pre-final
- o "Aplicar em todos" vira DOIS escopos separados, cada um com Sim / Nao:
  - aplicar a todos os dias deste horario (a linha inteira, ex.: 06:00-07:15 de
    segunda a domingo)
  - aplicar a todos os dias e horarios (a grade inteira)

Comportamento dos escopos:
- os dois em Nao: muda so aquela celula, aquele dia
- so o primeiro em Sim: muda aquele horario em todos os dias
- o segundo em Sim: muda a grade inteira, e manda no primeiro
- os dois escopos IGNORAM o cadeado, igual a regra ja existente de "aplicar em
  todos"
- decidido pelo Iago em 28/12/2026: com escopo em Sim, vai so o que foi alterado no
  dialogo; o que ele nao mexeu fica como estava em cada celula
- o titulo do dialogo precisa dizer de que celula ele veio (dia + horario),
  senao o Iago nao sabe o que vai alterar

Pronto quando:
- abre pelos 3 pontinhos de qualquer celula
- os dois toggles gravam separado, e desligar o pre-final nao desliga o final
- cada escopo altera exatamente o conjunto descrito acima, inclusive celulas
  travadas no cadeado
- com os dois escopos em Nao, nenhuma outra celula e tocada

Agentes: `ui` (dialogo) + `core` (aplicacao dos escopos e interacao com o
cadeado) + `testes` (um caso por escopo)
