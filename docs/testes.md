# Testes - v2

Data: 28/12/2026. Base: commit 4af4681. Tudo rodou no PC de desenvolvimento
(Windows 11). Nada aqui rodou em Windows 7 nem no PC do clube.

## Resultado

| Item | Resultado |
|---|---|
| `dotnet clean` + `dotnet build -c Release --no-incremental` | 0 erros, 0 avisos |
| Testes antes desta onda | 403 de 403 |
| Testes depois | 429 de 429, nenhum ignorado |
| Partes | Audio 86, Interface 64, demais 279 |
| Repeticoes da suite final | 3 seguidas, todas 429 de 429 |

Para repetir: `dotnet build -c Release` e `dotnet test -c Release --no-build`.

## O que esta onda acrescentou

- Dialogo do bip: em cada escopo, o que esta fora dele fica identico no que esta
  guardado (cadeado, vencimento, minutos proprios); celula de origem travada; e
  cada escopo sobrevivendo a fechar e abrir o programa
- Horario por dia: comeco do dia contra a madrugada da vespera, inclusive segunda
  contra domingo; madrugada so de domingo tocando na segunda; esticar o horario
  que esta em andamento; horario proprio depois de reabrir
- Manha e tarde: 00:00, 11:59, 12:00, 17:59 e 18:00 pelo horario proprio do dia;
  reativar nao mexe em celula travada nem no horario proprio
- Migracao: horario proprio criado em cima de um arquivo vindo da versao 1
- Som: MP3 de 10 MB exatos, MP3 cortado entre dois quadros, nome repetido em MP3

## Defeitos em aberto

1. **"Reativar dia" diz que reativou, mas os bips continuam mudos.** Nos 3
   pontinhos de uma celula, desligar os dois bips com "todos os dias e horarios"
   em Sim. Depois clicar duas vezes em "Desativar dia" na segunda. A tela mostra
   "Segunda, dia inteiro: reativado." e nenhum bip da segunda toca. Reativar so
   limpa a alteracao da celula, e o desligado ficou gravado no horario. Manha e
   tarde usam o mesmo caminho. Para religar hoje: o dialogo do bip, ou "voltar ao
   padrao global" no cadastro. Falta decidir: religar de verdade ou trocar a
   mensagem. Origem: `GradeService.ReativarCelulas` e
   `TelaDeGrade.DescreverMudanca`.
2. **Bip que vence com o app fechado some sem aviso** (continua na v2; decisao
   pendente, pode ser intencional). App fechado as 07:14:50 e reaberto as
   07:15:20: o final das 07:15 nao toca, embora esteja dentro da tolerancia de
   60 s, e o log fica sem nenhuma linha. Importa quando o watchdog existir.
   Origem: `AgendadorService.Iniciar`.

Resolvido na v2: mudar o periodo de um horario agora ajusta o vencimento da
alteracao temporaria. Ha teste para a mudanca no molde e para a de um dia so.

## Ainda nao existe no codigo

Fica para o empacotamento; ate la, os itens marcados com (E) abaixo nao podem ser
testados: arquivos de som de exemplo, inicio com o Windows, watchdog e bloqueio de
segunda copia do programa aberta ao mesmo tempo (com duas copias, o bip sairia em
dobro).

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
| 16 | Abrir com uma copia do `config.json` da primeira versao | horarios, cadeados e volume iguais; aparece `config.json.v1` ao lado |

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
