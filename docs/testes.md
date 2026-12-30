# Testes

## Roteiro manual

Nada aqui usa a grade real: tudo e feito em uma copia. Nao abra, mova nem apague nada
em `Documentos\AlarmePadel`. Faca fora do horario de jogo.

### No seu PC

Preparar:

1. "Desligar programa" no PadelAlarm em uso (senao os dois tocam e mexem no Chrome)
2. No PowerShell, dentro do repositorio:
   `powershell -ExecutionPolicy Bypass -File tools\empacotar.ps1 -Destino C:\PadelTeste`
   (sem o `-Destino`, o script atualiza o PadelAlarm em uso)
3. Baixe o volume do Windows. Abra `C:\PadelTeste\PadelAlarm.Desktop.exe`. Nao rode o
   "Iniciar com o Windows.cmd" dessa pasta
4. Ligue o Modo Edicao, cadastre dois horarios, marcados, e clique em "Configurar para
   os dias da semana"

| # | Passo | Resultado esperado |
|---|---|---|
| **Cadeado** | | |
| 1 | Feche o cadeado de hoje no primeiro horario e clique em um checkbox dela | nada muda; aparece a mensagem para abrir o cadeado |
| 2 | Em outra celula da mesma linha: 3 pontinhos, "Configurar os bips", desmarque o final, "Sim" em todos os dias | antes de salvar, diz "1 celula travada nao sera alterada"; a travada fica igual |
| 3 | "Desativar dia" na coluna de hoje | o outro horario desliga; a travada fica igual e o aviso conta 1 |
| 4 | No Cadastro, "Alterar" o primeiro horario em poucos minutos; depois "Remover" | o dia travado mantem o horario antigo; a remocao e recusada |
| 5 | Abra o cadeado | a celula volta a seguir o horario na hora |
| **Aviso rapido** | | |
| 6 | Feche um cadeado e observe o canto inferior direito | o aviso aparece e some em 3 segundos |
| 7 | Desligue e ligue o Modo Edicao | ligado: botao amarelo e borda amarela, sem faixa de texto; nenhum aviso novo aparece |
| **Replicacao** | | |
| 8 | Abra o cadeado que sobrou. De um horario proprio na terca aos dois horarios. No Cadastro, sem marcar nada | o botao de configurar fica apagado |
| 9 | Marque so o primeiro e clique no botao; confirme | o botao mostra "(1)" e a pergunta diz o que sera apagado; so o primeiro volta ao molde, o segundo mantem a terca |
| 10 | Na terca, mude o primeiro para outro periodo e ponha o segundo no periodo do molde do primeiro. Marque so o primeiro e configure | recusa dizendo com qual horario bateu; nada muda |
| **Volume** | | |
| 11 | YouTube tocando, "Volume da musica" em 40, "Testar som" | a musica some, o bip toca, a musica volta em 40 |
| 12 | Desligue o programa, troque o conteudo de `C:\PadelTeste\config.json` por `abc` e abra | a musica continua em 40; aviso amarelo; aparece `config.json.bak` |
| 13 | Desligue, estrague o arquivo de novo, ponha o Chrome em 0 no mixer de volume do Windows e abra | o Chrome vai para 30 |
| **Pasta sem permissao** | | |
| 14 | Confira que `C:\ProgramData\PadelAlarm` nao existe (se existir, pare aqui). Desligue a copia e copie `C:\PadelTeste` para `C:\Program Files\PadelAlarmTeste`. Abra de la, sem ser como administrador | o Registro de bips diz que os arquivos ficam em `C:\ProgramData\PadelAlarm` |
| 15 | Mude algo, "Desligar programa" e abra de novo | a mudanca continua |
| **Dois logins** (precisa de um segundo usuario do Windows) | | |
| 16 | Com a copia de Program Files aberta, troque de usuario sem sair e abra o mesmo exe | mensagem de que o PadelAlarm ja esta aberto em outro usuario |

Terminar: desligue a copia, apague `C:\PadelTeste`, `C:\Program Files\PadelAlarmTeste` e
`C:\ProgramData\PadelAlarm` (so o que este roteiro criou) e abra o PadelAlarm de sempre.

### No PC do clube

Precisa do `.zip` da versao nova. Os testes 3 a 6 usam uma copia da pasta do clube.

| # | Passo | Resultado esperado |
|---|---|---|
| 1 | Rode `winver` e confira o .NET Framework 4.8 | Windows 7 com "Service Pack 1" |
| 2 | "Desligar programa" e copie a pasta do PadelAlarm para `C:\PadelTeste` | a copia tem `config.json`, `sons` e `logs` |
| 3 | Extraia o `.zip` para uma pasta nova, rode o `atualizar.cmd` de la e escreva `C:\PadelTeste` | "PRONTO, ATUALIZADO", com as duas versoes; aparece `config.antes-de-atualizar-1.json` em `C:\PadelTeste` |
| 4 | Abra o programa de `C:\PadelTeste` | grade e cadeados iguais; a versao aparece no menu do icone e no Registro de bips |
| 5 | (T5) Rode o "Iniciar com o Windows.cmd" de `C:\PadelTeste`, desligue, renomeie a pasta para `C:\PadelTeste2` e abra o programa de la | o Registro de bips diz que o inicio automatico foi corrigido |
| 6 | (T5) "Desligar programa" e reinicie o Windows | o programa de `C:\PadelTeste2` abre sozinho |

Terminar: desligue a copia. Se o clube usa o inicio automatico, rode o "Iniciar com o
Windows.cmd" da pasta verdadeira; se nao usa, o "Nao iniciar com o Windows.cmd". Apague
`C:\PadelTeste2` e a pasta extraida e abra o programa pela pasta de sempre.

### Outras conferencias no clube

| # | Passo | Resultado esperado |
|---|---|---|
| 1 | Comparar o relogio do PC com o celular | mesma hora; se estiver 1 hora adiantado, ver docs/pesquisa.md 6.1 |
| 2 | "Testar som" com o Hayonik ligado e a musica tocando, uma pessoa em cada quadra | os dois sons sao ouvidos e distinguidos; a musica abaixa e volta sem estalo |
| 3 | "Adicionar som" com um MP3 de 30 segundos exatos e "Testar som" | aceito e toca inteiro. Se disser que o Windows nao tem suporte a MP3, usar WAV |
| 4 | "Adicionar som" com um WAV do pendrive, tirar o pendrive e testar | toca |
| 5 | Olhar a grade na tela do clube com o Modo Edicao desligado | bips e cadeado legiveis de longe |
| 6 | Desligar o monitor com a musica tocando | a musica continua; se parar, o bip tambem para |
| 7 | "Testar som" com o Gripo aberto no Chrome | o Gripo continua funcionando |
| 8 | Quando houver adaptador USB: plugar e escolher em "Saida dos bips" | a musica nao muda de saida sozinha; o bip sai so pelo adaptador |
| 9 | Deixar rodando um dia inteiro, passando da meia-noite | bips na hora certa e celulas sem cadeado religadas |

## Como rodar os testes automaticos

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
| Core | cascata, cadeado, reset, sobreposicao, horario por dia, periodos, escopos do dialogo, replicacao, horario em andamento |
| Agendador | disparo, tolerancia, app fechado, pausa, relogio alterado, meia-noite, registro |
| Audio | ducking, duas saidas, falhas de dispositivo, validacao de WAV e MP3 |
| Persistencia | ida e volta do config.json, arquivo corrompido, migracoes, backups, pasta de dados |
| configs | um `config.json` de exemplo de cada formato, lido pelos testes de persistencia |
| Atualizacao | correcao do inicio automatico, em uma chave de teste do registro |
| Desktop | copia unica, trava da pasta compartilhada, ligacao dos servicos |
| Integracao | as partes reais juntas, fechando e reabrindo o app |
| Interface | telas, dialogos, Modo Edicao, aviso rapido, UI Automation e bandeja, com audio simulado |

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
e uso real so no roteiro manual.

## Em aberto

- **Roteiros do app aberto desatualizados:** `RoteiroDaGrade` ainda procura a faixa de
  texto do Modo Edicao e le o aviso que agora some em 3 segundos; `RoteiroDosDialogos`
  espera que "aplicar a todos" mude celula travada; `RoteiroDoCadastro` e
  `RoteiroTravado` nao conhecem a pergunta e as caixas de marcar da replicacao
- **Duas copias em dobro:** com o programa em uma pasta que aceita gravacao, outro
  usuario do Windows (ou uma copia em outra pasta) consegue abrir ao mesmo tempo, e o
  bip toca em dobro
- **Som anterior preso em `.entrada`.** Se a energia cair no meio de "Substituir" um
  som, o antigo fica em uma subpasta e some da lista, sem aviso. Janela muito curta.
  Origem: `CadastroDeSons`
- **"O pre-final nao cabe" escrito duas vezes**, em `AvisosDaConfiguracao` e em
  `AgendaDeBips`. Hoje dao o mesmo resultado; se uma mudar, a tela avisa errado
- **Cadastro com a grade vazia** abre em branco; o texto "Nenhum horario cadastrado" so
  aparece depois de remover o ultimo
- **Lista de som aberta quando o Modo Edicao desliga:** corrigido, sem teste
  automatico proprio
- **Ainda nao existem:** watchdog (reabrir sozinho se o processo for encerrado) e 4 ou
  5 sons de fabrica (hoje ha 2)
- **Nunca testado no Windows 7:** o programa e o `atualizar.cmd`
