# Revisao da v2 - Onda D

Data: 28/12/2026. Diff revisado: `b77df83..4af4681` (core, persistencia, audio, ui).

Resultado: **0 bloqueantes, 2 importantes, 7 detalhes**, mais 1 pergunta para o
Iago. A suite existente passou inteira (403 de 403) no Windows 11. Nada foi
executado em Windows 7.

Cada achado diz como foi confirmado: "executado" quer dizer que um teste
descartavel, fora do repositorio, reproduziu o comportamento; "leitura" quer
dizer que o caminho foi seguido no codigo ate o fim, sem executar.

A escolha de aplicar so o que mudou, em `MontadorDeAlteracaoDeBip`, espera
resposta do Iago e nao foi contada como defeito.

## Situacao depois da revisao

Corrigidos em 28/12/2026: 1, 2, 3, 4, 6 e 7. O 6 foi corrigido sem teste automatico
proprio. O 5 tambem: o Iago decidiu so corrigir a mensagem, sem religar os bips.
Em aberto: 8 e 9.

## Bloqueantes

Nenhum.

## Importantes

### 1. Fechar o cadeado nao congela o que a celula esta mostrando

- Onde: `PadelAlarm.Core/Application/GradeService.cs:206-207` (`DefinirCadeado`)
  e `:407` (`SobreporBip`). Agente: `core`.
- O que esta errado: ao fechar o cadeado, a celula guarda so os valores proprios
  dela. Se ela estava herdando do horario ou do padrao global, guarda `null` e
  continua herdando, mesmo travada.
- Cenario (executado):
  1. dialogo do bip em segunda 06:00, os dois bips desligados, "todos os dias
     deste horario" em Sim;
  2. fechar o cadeado de segunda 06:00, que mostra os dois desligados;
  3. na aba de cadastro, "Voltar ao padrao global" nesse horario.
  Resultado: a celula continua com o cadeado fechado e os bips voltam a tocar.
  O inverso tambem acontece: celula travada com os bips ligados fica muda quando
  o padrao global e desligado.
- Por que importa: a secao 5 diz que o cadeado fechado "nao volta sozinho", e a
  aba Regras promete "Os bips ficam como voce deixou". So "aplicar em todos" pode
  passar por cima. Ninguem reclama quando o bip sai errado.
- Origem: `DefinirCadeado` ja era assim antes da v2. A v2 aumentou o alcance: o
  bip final passou a ter valor por horario, e o escopo grava no horario.
- Correcao sugerida: ao fechar, gravar os dois valores efetivos (resultado de
  `CascataDeConfiguracao.Resolver`). Em `SobreporBip`, a travada sempre guarda o
  valor aplicado, sem a condicao `atual.HasValue`. Decidir o que fazer com as
  travadas que ja estao gravadas com `null` no config.json. Testes: os dois
  cenarios acima.

### 2. Depois de "todos os dias e horarios", a configuracao geral para de valer, sem aviso

- Onde: `PadelAlarm.Core/Application/GradeService.cs:369-374`
  (`AplicarNosHorarios`) e
  `PadelAlarm.Desktop/Telas/TelaDeConfiguracaoGlobal.cs:418-421` e `:554-565`.
  Agente: `ui`.
- O que esta errado: o escopo grava o valor em cada horario, que manda no padrao
  global. A tela de configuracao geral continua aceitando e gravando mudancas
  nesses campos, que nao alteram mais nenhum bip dos horarios ja cadastrados.
- Cenario (executado): aplicar 15 minutos em todos os dias e horarios; depois
  mudar a configuracao geral para 5 minutos. A tela mostra 5 e o bip continua
  saindo 15 minutos antes. Pelo mesmo caminho, "Tocar este bip" do final deixa
  de ter efeito depois que o escopo aplicar o bip final.
- Por que importa: o Iago muda, ve gravado, e o bip sai como antes. Para
  desfazer, precisa clicar em "Voltar ao padrao global" horario por horario.
- Observacao: gravar no horario segue a cascata da secao 5 e nao esta errado. O
  defeito e a tela nao contar.
- Correcao sugerida: ao lado de cada campo da configuracao geral, mostrar quantos
  horarios tem valor proprio (ex.: "12 de 12 horarios tem minutos proprios e nao
  seguem este valor"). Um botao "voltar todos ao padrao global" seria funcao nova
  e precisa da aprovacao do Iago.

## Detalhes

### 3. Cadastro diz "Igual de segunda a domingo" quando um dia tem minutos proprios

- Onde: `PadelAlarm.Desktop/Telas/ItemDoCadastro.cs:66`. Agente: `ui`.
- Cenario (executado): 25 minutos so na terca. A linha do cadastro mostra
  "pre-final 10 min antes" e "Igual de segunda a domingo."
- Causa: o filtro `excecao.PossuiPeriodo` ignora excecao que so tem minutos.
- Correcao: listar tambem os minutos proprios (ex.: "terca, pre-final 25 min").

### 4. Salvar o horario do dia sem mudar nada anuncia uma alteracao que nao existe

- Onde: `PadelAlarm.Desktop/Telas/DialogoDeHorario.cs:116-117` e
  `PadelAlarm.Desktop/Telas/TelaDeGrade.cs:240-243`. Agente: `ui`.
- Cenario: abrir "Mudar inicio e fim" em um dia que segue o molde e clicar em
  Salvar. `Gravou` fica verdadeiro e nenhuma excecao e criada (executado); a faixa
  entao diz "horario alterado so neste dia, toda semana, ate voce clicar em Voltar
  ao molde", com esse item desabilitado no menu (leitura). O mesmo texto aparece
  quando ele volta o periodo a mao para o do molde.
- Correcao: escolher a mensagem pelo `DifereDoMolde` depois de gravar.

### 5. "Reativado" aparece mesmo quando os bips continuam desligados

- Onde: `PadelAlarm.Desktop/Telas/TelaDeGrade.cs:158-162` e `:180`. Agente: `ui`.
- Cenario: os dois bips desligados em toda a grade pelo dialogo; na terca,
  "Desativar dia" e depois "Reativar dia". A celula volta a herdar "desligado"
  (executado) e a faixa diz "Terca, dia inteiro: reativado." (leitura). Vale
  tambem para manha e tarde.
- Correcao: depois de reativar, conferir o estado e avisar quando os horarios
  estiverem desligados no proprio horario ou no padrao global.

### 6. Lista aberta quando o Modo Edicao desliga fica mostrando um som que nao vale

- Onde: `PadelAlarm.Desktop/Controles/ListaSuspensa.cs:45-48`. Agente: `ui`.
- Cenario (executado, com mensagens do Windows): abrir a lista de som, descer com
  a seta e o modo desligar com ela aberta. A lista mostra `bip-duplo.wav` e a
  configuracao continua `bip-simples.wav`. Nada e gravado. A tela se corrige na
  proxima atualizacao, em ate 30 segundos.
- Correcao: chamar `Atualizar()` na `TelaDeConfiguracaoGlobal` quando o modo
  desligar, depois de aplicar a trava.

### 7. Mensagens de recusa do Core chegam a tela sem acento

- Onde: `PadelAlarm.Core/Application/GradeService.cs:336` e `:354-356`, mostradas
  por `PadelAlarm.Desktop/Mensagens/DescricaoDeErro.cs:32`. Agente: `ui`.
- Cenario (executado): "Os minutos do pre-final devem ser menores que a duracao
  do horario 06:00-06:20 de terca." O resto da tela usa acento.
- Correcao: tipar essa recusa, como ja foi feito com `HorarioSobrepostoException`,
  e montar o texto no Desktop.

### 8. Som anterior guardado em `.entrada` nunca e recuperado sozinho

- Onde: `PadelAlarm.Infrastructure/Audio/CadastroDeSons.cs:161-164` e `:201-205`.
  Agente: `audio`.
- Cenario (leitura): se a energia cair no meio de "Substituir", depois de o som
  antigo sair do lugar e antes de o novo entrar, sobra um `anterior-*` na
  subpasta. O codigo o preserva de proposito, mas nao o devolve nem avisa, e o
  nome original se perde. O bip para de tocar e a tela mostra "arquivo nao
  encontrado". Janela muito curta.
- Correcao: guardar o nome original no nome do arquivo anterior e, na abertura,
  devolver o que estiver faltando em `/sons`.

### 9. Regra "o pre-final nao cabe" escrita duas vezes

- Onde: `PadelAlarm.Desktop/Grade/AvisosDaConfiguracao.cs:14-17` e
  `PadelAlarm.Core/Application/AgendaDeBips.cs`, em `AdicionarBips`
  (`preFinal > inicio`). Agente: `core`.
- As duas dao hoje o mesmo resultado (leitura). Se uma mudar, a tela passa a
  avisar errado.
- Correcao: levar a pergunta para o Core e usar a mesma funcao nos dois lugares.

## Pergunta para o Iago

**Pausar pela bandeja deve funcionar com o Modo Edicao desligado?** Hoje funciona:
um clique em "Pausar os bips" no menu do icone silencia tudo, sem confirmacao
(`PadelAlarm.Desktop/Bandeja/AplicativoNaBandeja.cs:66`; ha um teste que fixa isso).
O item 7 fala em "nenhum clique muda nada em nenhuma tela", e nao cita a bandeja.
A pausa fica visivel em vermelho na janela e no icone.

## Conferido, sem achado

- **Modo Edicao:** clique, teclado, roda do mouse e UI Automation passam pela
  mesma trava, em grade, cadastro, configuracao e pausa. Dialogos e menu da celula
  fecham quando o modo desliga; "Remover" e "Adicionar som" conferem o modo de
  novo depois da pergunta. O que estava pendente e gravado antes de travar. O app
  abre desligado e fechar a janela desliga.
- **Horario por dia:** sobreposicao validada por dia e circular na semana,
  incluindo domingo para segunda. Mudanca no molde que bate em uma excecao e
  recusada. O agendador usa o horario do dia, e a tolerancia de atraso e a
  protecao contra repeticao continuam valendo. O defeito 1 de `docs/testes.md`
  (alteracao temporaria em horario que passa a atravessar a meia-noite) foi
  corrigido por `ExpiracaoDeCelula.AcompanharPeriodo`.
- **Migracao da versao 1:** nao perde dado, guarda o original em `config.json.v1`
  e a gravacao continua atomica.
- **Escopos do dialogo:** cada um muda exatamente o seu conjunto, inclusive
  travadas; o segundo manda no primeiro; sem escopo, so a celula muda.
- **Manha e tarde:** 12:00 em ponto e tarde, 18:00 em ponto e noite, pelo inicio
  daquele dia; celula travada fica de fora e e contada na mensagem.
- **Cadastro de som:** a copia e validada antes de aparecer na lista; som tocando
  nao e substituido; MP3 recusado nao deixa arquivo preso. MP3 com `#`, `%`, `&`,
  acento e caracteres japoneses no nome abre e decodifica pelo caminho do bip
  (executado). Leitor e arquivo sao liberados no `Dispose`.
- **Compatibilidade:** tudo compila contra net48 e netstandard2.0, e nao foi
  encontrada chamada que exija Windows acima do 7. O uso do Media Foundation e do
  UI Automation no Windows 7 ainda precisa ser visto no PC do clube.
- **Convencoes e camadas:** um tipo por arquivo, interfaces com I, chaves em linha
  nova, Core sem referencia a Infrastructure, NAudio ou WinForms. Nenhum
  usuario/senha.
