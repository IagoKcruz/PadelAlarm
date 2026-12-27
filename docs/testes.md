# Testes - Onda 4

Data: 27/12/2026. Base: commit d49b751. Tudo rodou no PC de desenvolvimento
(Windows 11). Nada aqui rodou em Windows 7 nem no PC do clube.

## Resultado

| Item | Resultado |
|---|---|
| `dotnet clean` + `dotnet build -c Release --no-incremental` | 0 erros, 0 avisos |
| Testes antes desta onda | 187 de 187 |
| Testes depois | 237 de 237, nenhum ignorado |
| Repeticoes da suite final | 6 seguidas, todas 237 de 237 |

Para repetir: `dotnet build -c Release` e `dotnet test -c Release --no-build`.

## Defeitos em aberto

1. **Mudar o periodo de um horario nao recalcula o vencimento da alteracao
   temporaria.** Horario 22:00-23:15, bips de segunda desligados sem cadeado;
   mudar o horario para 23:30-00:45. A alteracao ainda vence a 00:00 de terca, e
   os bips de 00:35 e 00:45 tocam. Esperado: continuar mudo ate o horario acabar.
   Origem: `GradeService.AtualizarHorario`. So afeta horario que passa a
   atravessar a meia-noite.
2. **Bip que vence com o app fechado some sem aviso** (decisao pendente, pode ser
   intencional). App fechado as 07:14:50 e reaberto as 07:15:20: o final das
   07:15 nao toca, embora esteja dentro da tolerancia de 60 s, e o log fica sem
   nenhuma linha. Importa quando o watchdog existir.

## Ainda nao existe no codigo

Fica para o empacotamento; ate la, os itens marcados com (E) abaixo nao podem ser
testados: arquivos de som, inicio com o Windows, watchdog e bloqueio de segunda
copia do programa aberta ao mesmo tempo (com duas copias, o bip sairia em dobro).

## Validacao manual no PC do Iago

Usar uma pasta de teste com o conteudo de `PadelAlarm.Desktop\bin\Release\net48`
e uma subpasta `sons` com `bip-simples.wav` e `bip-duplo.wav`. Baixar o volume do
Windows antes.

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
| 10 | Olhar as telas em 100%, 125% e 150% de escala | nenhum texto cortado, cadeados e caixas clicaveis |

## Validacao manual no PC do clube

| # | Passo | Resultado esperado |
|---|---|---|
| 1 | Conferir Windows 7 SP1 e .NET Framework 4.8; abrir o programa de `C:\PadelAlarm` | abre sem erro, icone na bandeja |
| 2 | Comparar o relogio do PC com o celular | mesma hora; se estiver 1 hora adiantado, ver docs/pesquisa.md 6.1 |
| 3 | Fechar e abrir o programa depois de cadastrar a grade | grade e cadeados continuam la |
| 4 | "Testar som" com o Hayonik ligado, uma pessoa em cada quadra | os dois sons sao ouvidos e distinguidos nas 3 quadras, com jogo em andamento |
| 5 | O mesmo com o YouTube tocando | a musica abaixa de forma audivel e volta ao mesmo volume, sem estalo |
| 6 | Desligar o monitor com a musica tocando | a musica continua; se parar, o bip tambem para |
| 7 | "Testar som" com o Gripo aberto no Chrome | o Gripo continua funcionando |
| 8 | Quando houver adaptador USB: escolher em "Saida dos bips" e testar | bip sai so por ele, musica segue na saida atual sem abaixar |
| 9 | Plugar o adaptador com a musica tocando | a musica nao muda de saida sozinha |
| 10 | (E) Reiniciar o Windows e entrar no usuario | o programa abre sozinho |
| 11 | (E) Encerrar o processo no Gerenciador de Tarefas | reabre sozinho, com um so icone na bandeja |
| 12 | (E) "Desligar programa" | fica desligado, o watchdog nao desfaz |
| 13 | Deixar rodando um dia inteiro, passando da meia-noite | registro com todos os bips na hora certa e celulas sem cadeado religadas |
