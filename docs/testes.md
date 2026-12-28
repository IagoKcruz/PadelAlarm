# Testes

## Como rodar

Compilar em Debug: `PadelAlarm.Desktop\bin\Release\net48` tem o `config.json` de
uso real do Iago, e abrir o app ali mexe nele.

```
dotnet build -c Debug
dotnet test -c Debug --no-build
```

Tem que dar 0 avisos e todos os testes aprovados. Mais rapido, com a dll ja
compilada: `dotnet vstest` em partes paralelas, com `--TestCaseFilter` por
`FullyQualifiedName~Tests.Audio.`, `~Tests.Interface.` e o resto.

| Pasta em PadelAlarm.Tests | O que cobre |
|---|---|
| Core | cascata, cadeado, reset, sobreposicao, horario por dia, periodos, escopos do dialogo, horario em andamento |
| Agendador | disparo, tolerancia, app fechado, pausa, relogio alterado, meia-noite, registro |
| Audio | ducking, duas saidas, falhas de dispositivo, validacao de WAV e MP3 |
| Persistencia | ida e volta do config.json, arquivo corrompido, migracao |
| Integracao | as partes reais juntas, fechando e reabrindo o app |
| Interface | telas, dialogos, Modo Edicao, UI Automation e bandeja, com audio simulado |

### No app aberto

`tools/PadelAlarm.UiTests` abre copias isoladas do app em uma area de trabalho
escondida e clica nas telas de verdade. Fica fora da solution. As partes `bip` e
`sons` tocam som.

Sem parametros, roda so as partes ligadas aos arquivos mudados desde o ultimo commit
(a tabela arquivo x parte esta no proprio script; tela nova entra nela):

```
powershell -ExecutionPolicy Bypass -File tools\PadelAlarm.UiTests\rodar.ps1
```

| Parametro | O que faz |
|---|---|
| `-Partes grade,cadastro` | roda so estas |
| `-Desde main` | conta o que mudou desde outro ponto do git |
| `-Tudo` | roda todas, uns 4 minutos. Use antes de levar uma versao ao clube |
| `-Listar` | so mostra o que rodaria |
| `-Bandeja` | inclui o icone; o app aparece na tela por alguns segundos |

| Parte | O que testa | Tempo |
|---|---|---|
| `grade` | checkboxes, cadeado, dia/manha/tarde, menu, pausa | 35 s |
| `dialogo-do-bip` | os 3 escopos do dialogo | 1 min |
| `horario-do-dia` | inicio e fim so de um dia, voltar ao molde | 35 s |
| `cadastro` | adicionar, replicar, alterar, remover | 40 s |
| `sons`, `sons-recusados` | adicionar, substituir, testar; arquivos invalidos | 1min20 |
| `travado-grade`, `travado-configuracao` | Modo Edicao desligado: nada muda | 1min15 |
| `persistencia` | fechar, desligar, reabrir, virada do dia | 40 s |
| `migracao` | arquivo de versao antiga e arquivo com defeito | 20 s |
| `bip` | pre-final e final na hora certa | 2 min |
| `capturas` | imagens de todas as telas | 30 s |

O script diz no fim onde ficaram os resultados e as imagens.

Os testes rodam no Windows 11 do PC de desenvolvimento. Windows 7, som no amplificador
e uso real so na validacao manual abaixo.

## Em aberto

- **Som anterior preso em `.entrada`.** Se a energia cair no meio de "Substituir" um
  som, o antigo fica em uma subpasta e some da lista, sem aviso. Janela muito curta.
  Origem: `CadastroDeSons`
- **"O pre-final nao cabe" escrito duas vezes**, em `AvisosDaConfiguracao` e em
  `AgendaDeBips`. Hoje dao o mesmo resultado; se uma mudar, a tela avisa errado
- **Lista de som aberta quando o Modo Edicao desliga:** corrigido, sem teste
  automatico proprio
- **Empacotamento (E):** sons de exemplo, inicio com o Windows, watchdog e bloqueio de
  segunda copia ainda nao existem. Os itens marcados com (E) dependem disso

## Validacao manual no PC do Iago

Usar uma pasta de teste com o conteudo de `PadelAlarm.Desktop\bin\Release\net48`,
sem o `config.json` de uso real, e uma subpasta `sons` com `bip-simples.wav` e
`bip-duplo.wav`. Baixar o volume do Windows antes. Para alterar qualquer coisa,
ligar o "Modo Edicao".

| # | Passo | Resultado esperado |
|---|---|---|
| 1 | YouTube tocando no Chrome, "Volume da musica" em 60, clicar "Testar som" | musica some em menos de meio segundo, o som toca inteiro, a musica volta aos poucos ao mesmo volume |
| 2 | Mover a barrinha com a musica tocando | so o Chrome muda; o volume geral do Windows fica igual |
| 3 | Cadastrar um horario que termine em 12 minutos, "Configurar para os dias da semana", esperar | pre-final 10 minutos antes e final na hora, os dois em "Registro de bips" |
| 4 | Desligar um bip da celula de hoje sem cadeado, e em outra com cadeado; olhar no dia seguinte | a primeira voltou ligada, a segunda continua desligada |
| 5 | Fechar a janela no X | icone continua na bandeja e o proximo bip toca |
| 6 | "Desligar programa" durante um "Testar som" | som para, musica volta ao volume, processo sai do Gerenciador de Tarefas |
| 7 | Suspender o PC antes de um bip e acordar mais de 1 minuto depois dele | nao toca; o registro mostra "NAO TOCOU" com o motivo |
| 8 | Fone ou adaptador USB em "Saida dos bips", musica na outra | bip so no USB; a musica nao abaixa |
| 9 | Desconectar esse USB e clicar "Testar som" | toca na saida padrao, com aviso no registro |
| 10 | Olhar todas as abas em 100%, 125% e 150% de escala | nenhum texto cortado; cadeados, caixas e 3 pontinhos clicaveis |
| 11 | Abrir o programa e clicar em tudo sem ligar o Modo Edicao | nada muda, e da para ler os bips de longe |
| 12 | Ligar o Modo Edicao, fechar a janela e abrir de novo | a faixa amarela aparece em todas as abas; ao reabrir, desligado |
| 13 | 3 pontinhos de hoje, mudar o fim para daqui a 12 minutos | so hoje muda de aparencia; os bips tocam pelo horario novo |
| 14 | "Adicionar som" com um WAV e um MP3 reais, escolher e "Testar som"; fechar e abrir | os dois tocam inteiros e continuam na lista |
| 15 | "Adicionar som" com uma musica comprida e com uma foto renomeada para .mp3 | recusados, com o motivo na tela |
| 16 | Abrir com uma copia de um `config.json` com `"versao": 1` | horarios, cadeados e volume iguais; aparece `config.json.v1` ao lado |
| 17 | Abrir o programa no meio de um horario, com a lista maior que a tela | o horario atual aparece no meio, em verde, escrito "AGORA" |
| 18 | "Desligar programa" pouco antes de um bip e abrir ate 1 minuto depois; repetir abrindo mais tarde | na primeira toca atrasado; na segunda so aparece no registro |
| 19 | Icone da bandeja, "Pausar os bips" | pergunta antes de pausar; "Retomar os bips" nao pergunta |

## Validacao manual no PC do clube

| # | Passo | Resultado esperado |
|---|---|---|
| 1 | Conferir Windows 7 SP1 e .NET Framework 4.8; abrir o programa de `C:\PadelAlarm` | abre sem erro, icone na bandeja |
| 2 | Comparar o relogio do PC com o celular | mesma hora; se estiver 1 hora adiantado, ver docs/pesquisa.md 6.1 |
| 3 | Fechar e abrir o programa depois de cadastrar a grade | grade, horarios proprios e cadeados continuam la |
| 4 | "Testar som" com o Hayonik ligado, uma pessoa em cada quadra | os dois sons sao ouvidos e distinguidos nas 3 quadras, com jogo em andamento |
| 5 | O mesmo com o YouTube tocando | a musica abaixa de forma audivel e volta ao mesmo volume, sem estalo |
| 6 | "Adicionar som" com um MP3 e "Testar som" | aceito e toca inteiro. Se aparecer "Este Windows nao tem suporte a MP3" (Windows 7 N ou KN), usar WAV |
| 7 | Repetir o MP3 com um exportado de 30 segundos exatos | aceito; os testes so exercitaram o decodificador do Windows 11 |
| 8 | "Adicionar som" com um WAV direto do pendrive, tirar o pendrive e testar | toca, porque foi copiado para `sons` |
| 9 | Olhar a grade na tela do clube, com o Modo Edicao desligado | da para ler os bips e o cadeado de longe; os botoes de manha e tarde cabem |
| 10 | Desligar o monitor com a musica tocando | a musica continua; se parar, o bip tambem para |
| 11 | "Testar som" com o Gripo aberto no Chrome | o Gripo continua funcionando |
| 12 | Quando houver adaptador USB: escolher em "Saida dos bips" e testar | bip sai so por ele, musica segue na saida atual sem abaixar |
| 13 | Plugar o adaptador com a musica tocando | a musica nao muda de saida sozinha |
| 14 | (E) Reiniciar o Windows e entrar no usuario | o programa abre sozinho |
| 15 | (E) Encerrar o processo no Gerenciador de Tarefas | reabre sozinho, com um so icone na bandeja |
| 16 | (E) "Desligar programa" | fica desligado, o watchdog nao desfaz |
| 17 | Deixar rodando um dia inteiro, passando da meia-noite | registro com todos os bips na hora certa e celulas sem cadeado religadas |
