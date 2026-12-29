# Textos visíveis no código (resposta 7 do item 1)

Levantado no commit `4c70bb4`, antes da v3. As linhas mudam com os commits do higiene: use o texto para localizar.

São **401 linhas** com texto visível: 297 no Desktop, 33 no Core e 71 na Infrastructure. Uma frase quebrada em duas
linhas conta duas vezes. " … " separa pedaços de texto com um valor no meio: são os que viram `{0}`.

A lista saiu de um script que pega todo literal e descarta nomes técnicos (`Name`, formatos de data, extensões,
arquivos, DllImport). A triagem foi conferida por leitura, mas não substitui a conferência final do `revisor`.

## Cuidados antes de mover

1. **A ordem só prevê `.resx` no Desktop e no Core, mas a Infrastructure tem 71 linhas de texto visível**: motivos de
   recusa de som, falhas do registro e avisos do config.json. Decisão necessária. Sugestão: chaves em `Mensagens.resx`
   do Core, que a Infrastructure já referencia; para isso a classe gerada tem de ser pública.
2. **O trecho de csproj da ordem não funciona pelo `dotnet build`.** Testei: só com
   `<Generator>MSBuild:Compile</Generator>` o build falha com CS0103, "O nome Textos não existe". Este funcionou em
   net48 e em netstandard2.0:

   ```xml
   <EmbeddedResource Update="Textos.resx">
     <Generator>MSBuild:Compile</Generator>
     <StronglyTypedFileName>$(IntermediateOutputPath)Textos.Designer.cs</StronglyTypedFileName>
     <StronglyTypedLanguage>CSharp</StronglyTypedLanguage>
     <StronglyTypedNamespace>PadelAlarm.Desktop</StronglyTypedNamespace>
     <StronglyTypedClassName>Textos</StronglyTypedClassName>
     <PublicClass>true</PublicClass>
   </EmbeddedResource>
   ```

   Sem `PublicClass` a classe sai `internal`. O arquivo gerado fica em `obj`, fora do git. Não testado junto com os
   analisadores que agora quebram o build.
3. **Não mexer em `TOCOU`, `NAO TOCOU` e `FALHA`** (`RegistroDeBipsEmArquivo.cs:31-45`, `LinhaDoLog.cs:8-40`): são o
   formato do arquivo de log, e a tela lê os logs antigos por eles. Só `NÃO TOCOU`, com acento, é texto de tela.
4. **Mudar o texto de um botão muda o identificador dele.** `Aparencia.CriarBotao` (`Aparencia.cs:60-70`) e
   `TelaDeRegras.cs:152` criam o `Name` a partir do texto. O qa-app e o medidor acham os controles por ele. Mover para
   `.resx` sem mudar o texto não afeta nada.
5. **Textos lidos dentro da pintura da grade**, a resolver uma vez e guardar em campo: `NomesDeDias`,
   `MarcacaoDaCelula`, `BotaoDoCabecalho`, `TextoDaCelula.ObterFaixa` e, em `MatrizDaGrade`, "Horário", " · hoje",
   "AGORA", "Fechado", "só 1 dia", "não toca" e "Ainda não toca...".
6. **Frases montadas por pedaços, com singular e plural**, precisam de uma chave por forma: `TelaDeGrade.cs:154-215`,
   `DescricaoDaAlteracaoDeBip`, `AvisosDaConfiguracao`, `TelaDeConfiguracaoGlobal.cs:649-653`, `ItemDoCadastro`.
7. **Sem acento, e podem chegar à tela ou ao registro:** `ConfiguracaoBip.cs:47`, `GradeService.cs:261`,
   `ConversorDeDocumento.cs:170,191`, `MigradorDeConfiguracao.cs:60`, `SerializadorDeConfiguracao.cs:63`.
   `ConflitoDeHorario.cs:38` e `MinutosNaoCabemException.cs:11` escrevem o dia pelo nome do enum ("terca").
   Corrigir muda texto visível: perguntar ao Iago, por causa da regra de ouro.
8. Boa parte do Core é exceção de programação que o app não provoca no uso normal (`GradeSemanal`, `Horario`,
   `ExcecaoDeHorario`), mas `DescricaoDeErro` mostra a mensagem de qualquer exceção sem tratamento próprio. Por isso
   entraram na lista.

"Leitor de tela" marca o que não aparece na tela, mas é lido em voz alta e usado pelos testes.

## PadelAlarm.Core

### `PadelAlarm.Core/Application/AgendadorService.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 280 | O PadelAlarm ficou fechado por mais de 24 horas.  |  |
| 281 | O PC ficou suspenso ou o relógio mudou por mais de 24 horas.  |  |
| 282 | Os bips anteriores às últimas 24 horas não tocaram e não estão listados. |  |
| 321 | já tinha tocado antes de o relógio do PC ser atrasado |  |
| 326 | o PadelAlarm estava pausado |  |
| 335 | o PadelAlarm estava fechado |  |
| 336 | passou da hora; o PC estava suspenso ou o relógio foi adiantado |  |
| 353 | A tela não foi avisada do bip:  |  |
| 376 | o áudio não terminou dentro do limite de tempo |  |
| 385 | interrompido porque o programa foi desligado |  |
| 390 | Não tocou o  |  |
| 402 | Erro ao verificar os bips:  |  |

### `PadelAlarm.Core/Application/DescricaoDeBip.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 10 | pré-final de quadra … final de quadra |  |
| 11 |  do horário  |  |

### `PadelAlarm.Core/Application/GradeService.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 261 | So a manha e a tarde podem ser desativadas. |  |
| 342 | O horário  …  ainda não foi replicado para a semana. |  |

### `PadelAlarm.Core/Domain/ConfiguracaoBip.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 47 | Os minutos do pre-final devem estar entre 1 e 1439. |  |

### `PadelAlarm.Core/Domain/ConfiguracaoDeAudio.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 16 | O volume deve estar entre 0 e 100. |  |

### `PadelAlarm.Core/Domain/ConflitoDeHorario.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 32 | O horário  |  |
| 33 |  se sobrepõe ao horário  |  |
| 38 |  de  |  |

### `PadelAlarm.Core/Domain/ExcecaoDeHorario.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 25 | O horário próprio de um dia precisa ter início e fim. |  |
| 30 | A exceção do dia precisa mudar o período ou os minutos do pré-final. |  |

### `PadelAlarm.Core/Domain/GradeSemanal.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 46 | Existe célula para o horário inexistente  |  |
| 66 | Existe horário próprio de  …  para o horário  |  |
| 67 | , que não está nesse dia. |  |
| 100 | Horário  …  não encontrado. |  |
| 139 | Id de horário repetido:  |  |

### `PadelAlarm.Core/Domain/Horario.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 75 | O início deve estar entre 00:00 e 23:59. |  |
| 80 | O fim deve estar entre 00:00 e 23:59. |  |
| 85 | O início e o fim do horário não podem ser iguais. |  |

### `PadelAlarm.Core/Domain/MinutosNaoCabemException.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 10 | Os minutos do pré-final devem ser menores que a duração do horário  |  |
| 11 |  de  |  |

## PadelAlarm.Desktop

### `PadelAlarm.Desktop/Bandeja/AplicativoNaBandeja.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 64 | Abrir |  |
| 70 | Desligar programa |  |
| 138 | Pausar os bips? Nenhum bip toca, em nenhuma quadra, até alguém clicar em \"Retomar os bips\". |  |
| 139 | Pausar os bips |  |
| 151 | Desligar o PadelAlarm? Nenhum bip toca até o programa ser aberto de novo. … Desligar programa |  |
| 170 | Não foi possível gravar a configuração ao desligar:  |  |
| 173 | Falha ao desligar o áudio:  |  |
| 200 | Não foi possível recuperar o volume da música na abertura:  |  |
| 218 | Retomar os bips … Pausar os bips |  |
| 220 | PadelAlarm: PAUSADO, nenhum bip toca … PadelAlarm: rodando |  |

### `PadelAlarm.Desktop/Grade/AcessoDoAlvo.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 46 | Acontecendo agora. | leitor de tela |
| 117 | Abrir | leitor de tela |
| 119 | Alternar | leitor de tela |

### `PadelAlarm.Desktop/Grade/AvisosDaConfiguracao.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 33 | pré-final |  |
| 34 | final |  |
| 45 | 1 horário ainda não toca …  horários ainda não tocam |  |
| 46 | : clique em \"Configurar para os dias da semana\", na aba Cadastro de horários. |  |
| 59 | O bip  …  não vai tocar: nenhum som foi escolhido. |  |
| 63 | O bip  …  não vai tocar: o arquivo  …  não está em  |  |
| 79 | O pré-final não toca em  |  |
| 81 |  horários |  |
| 83 | : os minutos de antecedência são iguais ou maiores que a duração do horário. |  |

### `PadelAlarm.Desktop/Grade/BotaoDoCabecalho.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 27 | manhã |  |
| 29 | tarde |  |
| 31 | dia |  |
| 41 | Desativar  |  |
| 46 | Reativar  |  |
| 50 | Dia desativado |  |
| 51 | Manhã … Tarde …  desativada |  |

### `PadelAlarm.Desktop/Grade/MarcacaoDaCelula.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 32 | Final |  |
| 34 | Pré-final |  |
| 36 | Todos |  |

### `PadelAlarm.Desktop/Grade/MatrizDaGrade.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 58 | Grade da semana | leitor de tela |
| 59 | Rolagem da grade | leitor de tela |
| 210 | Nenhum horário cadastrado. Comece pela aba \"Cadastro de horários\". |  |
| 386 | \n |  |
| 387 | Para mudar, ligue o Modo Edição. |  |
| 399 | Clique para mudar este horário só neste dia ou configurar os bips. |  |
| 402 | FECHADO: fica assim toda semana.\nClique para abrir: a alteração é desfeita na hora. |  |
| 403 | ABERTO: o que você mudar volta ao normal quando o dia acabar.\nClique para fechar e manter. |  |
| 405 | Marcado: o bip toca. Desmarcado: não toca. |  |
| 412 | o dia inteiro |  |
| 414 | os horários que começam antes das 12:00 |  |
| 415 | os horários que começam das 12:00 até antes das 18:00 |  |
| 417 | Clique para reativar  |  |
| 418 | Clique para desativar  … . Horários com cadeado fechado não mudam. |  |
| 436 | Horário |  |
| 465 |  · hoje |  |
| 526 | Ainda não toca: falta \"Configurar para os dias da semana\", na aba Cadastro de horários |  |
| 535 | não toca |  |
| 598 | AGORA |  |
| 729 | Fechado … só 1 dia |  |

### `PadelAlarm.Desktop/Grade/NomesDaMatriz.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 13 | , desativar  | leitor de tela |
| 18 | Horário  | leitor de tela |
| 35 | todos os bips | leitor de tela |
| 37 | bip final | leitor de tela |
| 39 | bip pré-final | leitor de tela |
| 41 | cadeado | leitor de tela |
| 43 | opções | leitor de tela |

### `PadelAlarm.Desktop/Grade/NomesDeDias.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 12 | Terça |  |
| 14 | Sábado |  |
| 24 | no  … na  |  |

### `PadelAlarm.Desktop/Grade/TextoDaCelula.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 17 |  min |  |
| 20 | pré-final  … pré  |  |
| 25 |  · pré  |  |
| 35 | Horário próprio deste dia:  |  |
| 36 | Horário:  |  |
| 38 | Pré-final  …  min antes |  |
| 39 | , só neste dia. |  |
| 40 | Cadeado fechado. … Cadeado aberto. |  |
| 43 | Bips mudados só até este dia acabar. |  |
| 48 | O pré-final NÃO toca: os minutos não cabem na duração do horário. |  |

### `PadelAlarm.Desktop/Mensagens/DescricaoDeErro.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 22 | Os minutos do pré-final devem ser menores que a duração do horário  |  |
| 29 | O arquivo \" … \" não está na pasta de sons ( |  |
| 30 | ). Copie o arquivo para lá ou escolha outro som. |  |
| 35 | Não foi possível acessar o arquivo. Se ele estiver aberto em outro programa, feche e tente de novo. |  |
| 44 | O horário  |  |
| 45 |  bate com o horário  |  |
| 46 | , que já está cadastrado. Os horários não podem se sobrepor. |  |
| 51 |  de  |  |

### `PadelAlarm.Desktop/Mensagens/DialogoDeMensagem.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 13 | PadelAlarm |  |
| 36 | Cancelar |  |

### `PadelAlarm.Desktop/Mensagens/Mensageiro.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 12 | OK |  |

### `PadelAlarm.Desktop/Mensagens/SeletorDeArquivo.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 11 | Adicionar som |  |
| 12 | Sons (*.wav; *.mp3)\|*.wav;*.mp3\|Todos os arquivos\|*.* |  |

### `PadelAlarm.Desktop/Program.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 36 | Erro na tela:  |  |
| 40 | Erro que encerrou o programa:  |  |

### `PadelAlarm.Desktop/Telas/CampoDeMinutos.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 21 | Minutos do pré-final | leitor de tela |
| 38 | Tocar |  |
| 40 | minutos antes do fim |  |

### `PadelAlarm.Desktop/Telas/DescricaoDaAlteracaoDeBip.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 17 | bip final  |  |
| 22 | bip pré-final  |  |
| 27 | pré-final  |  |
| 28 |  minuto …  minutos …  antes do fim |  |
| 33 | Nada foi mudado ainda. |  |
| 38 |  e  |  |
| 39 | Vai aplicar:  |  |
| 41 |  O resto fica como está em cada célula. |  |
| 48 | Onde: em TODOS os horários, de segunda a domingo, inclusive nas células com cadeado fechado. |  |
| 53 | Onde: no horário  … , de segunda a domingo, inclusive nas células com cadeado fechado. |  |
| 56 | Onde: só  |  |
| 62 | ligado … desligado |  |
| 71 |  Os bips ficam assim até você abrir o cadeado. |  |
| 72 |  Os bips voltam ao normal quando o dia acabar (cadeado aberto). |  |
| 77 |  Os minutos valem toda semana, até \"Voltar ao molde\". |  |

### `PadelAlarm.Desktop/Telas/DialogoDeHorario.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 26 | Início | leitor de tela |
| 27 | Fim | leitor de tela |
| 47 | Adicionar horário |  |
| 48 | Alterar horário  …  só  |  |
| 56 | Início |  |
| 58 | Fim |  |
| 71 | Adicionar … Salvar |  |
| 72 | Concluir … Cancelar |  |
| 125 | Horário  …  adicionado.  |  |
| 193 | Período livre. Depois do último horário, clique em Concluir e em  |  |
| 194 | \"Configurar para os dias da semana\". |  |
| 198 | Período livre. Vale só  |  |
| 199 | , toda semana, até você clicar em \"Voltar ao molde\". |  |
| 200 | Período livre. Muda todos os dias, menos os que têm horário próprio. |  |

### `PadelAlarm.Desktop/Telas/DialogoDoBip.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 28 | Aplicar a todos os dias deste horário? |  |
| 31 | Aplicar a todos os dias e horários? |  |
| 52 | Bips de  |  |
| 62 | Habilitar bip final de quadra |  |
| 63 | Habilitar bip pré-final de quadra |  |
| 69 | \"Todos os dias e horários\" manda: a grade inteira já inclui os dias deste horário. |  |
| 83 | O que será aplicado | leitor de tela |
| 102 | Salvar |  |
| 103 | Cancelar |  |

### `PadelAlarm.Desktop/Telas/EscolhaSimNao.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 22 | Não …  Não | leitor de tela |
| 23 | Sim …  Sim | leitor de tela |

### `PadelAlarm.Desktop/Telas/FaixaDeEdicao.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 10 | Cada clique muda a configuração. Desligue quando terminar. |  |
| 25 | Aviso do Modo Edição | leitor de tela |
| 30 | MODO EDIÇÃO LIGADO |  |

### `PadelAlarm.Desktop/Telas/ItemDoCadastro.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 44 |   ·  final  … ligado … desligado |  |
| 46 | Ainda não toca: clique em \"Configurar para os dias da semana\". |  |
| 55 | pré-final desligado |  |
| 59 | pré-final não toca (os minutos não cabem) |  |
| 60 | pré-final  …  min antes |  |
| 70 | Igual de segunda a domingo. |  |
| 71 | Dias diferentes:  |  |
| 83 |  (pré-final  …  min antes) |  |

### `PadelAlarm.Desktop/Telas/JanelaPrincipal.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 44 | Pausar os bips … Pausar ou retomar os bips |  |
| 47 | Modo Edição: desligado … Modo Edição |  |
| 87 | PadelAlarm |  |
| 102 | Abas | leitor de tela |
| 104 | Grade |  |
| 105 | Cadastro de horários |  |
| 106 | Configuração geral |  |
| 107 | Registro de bips |  |
| 108 | Regras |  |
| 121 | Avisos | leitor de tela |
| 185 | Retomar os bips … Pausar os bips |  |
| 189 | PAUSADO: nenhum bip toca |  |
| 193 | Rodando |  |
| 360 | PadelAlarm |  |
| 387 | , conteúdo | leitor de tela |
| 411 | Desligar Modo Edição … Modo Edição: desligado |  |
| 520 | Não foi possível ler a pasta de sons:  |  |
| 540 |   ·  último bip  … HH:mm |  |

### `PadelAlarm.Desktop/Telas/LinhaDoCadastro.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 22 | Alterar |  |
| 23 | Voltar ao padrão global |  |
| 24 | Remover |  |
| 85 | Horário  | leitor de tela |
| 92 | , alterar | leitor de tela |
| 93 | , voltar ao padrão global | leitor de tela |
| 94 | , remover | leitor de tela |

### `PadelAlarm.Desktop/Telas/LinhaDoLog.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 40 | NAO TOCOU … NÃO TOCOU |  |

### `PadelAlarm.Desktop/Telas/PainelDeAvisos.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 26 | •   |  |

### `PadelAlarm.Desktop/Telas/TelaDeCadastro.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 35 | Adicionar horário |  |
| 37 | Configurar para os dias da semana |  |
| 50 | Esta lista é o molde da semana. Para mudar um dia só, use os 3 pontinhos na aba Grade. |  |
| 58 | Horários cadastrados | leitor de tela |
| 62 | Nenhum horário cadastrado. Ligue o Modo Edição e clique em \"Adicionar horário\". |  |
| 110 | Cadastre os horários primeiro. |  |
| 111 | Horários configurados de segunda a domingo. |  |
| 122 | Horário  …  segue o padrão global. |  |
| 132 | Remover o horário  …  de todos os dias? Os bips dele deixam de tocar. … Remover |  |
| 137 | Horário  …  removido. |  |
| 209 | Horários adicionados. Falta clicar em \"Configurar para os dias da semana\". |  |
| 210 | Horário alterado. |  |

### `PadelAlarm.Desktop/Telas/TelaDeConfiguracaoGlobal.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 21 | Adicionar som |  |
| 30 | Tocar este bip … Tocar o bip pré-final | leitor de tela |
| 32 | Tocar este bip … Tocar o bip final | leitor de tela |
| 34 | Som do pré-final | leitor de tela |
| 35 | Som do final | leitor de tela |
| 37 | Testar som … Testar som do pré-final |  |
| 39 | Testar som … Testar som do final |  |
| 46 | Volume da música | leitor de tela |
| 60 | Saída da música | leitor de tela |
| 61 | Saída dos bips | leitor de tela |
| 193 | Conferindo o arquivo... |  |
| 212 | O som não foi adicionado.  |  |
| 251 | O som não tocou.  |  |
| 381 | Procurar sons e saídas de novo |  |
| 397 | Pré-final de quadra |  |
| 398 | Aviso antecipado, alguns minutos antes de o horário acabar. |  |
| 404 | Final de quadra |  |
| 405 | Toca na hora exata em que o horário acaba. |  |
| 410 | Seus sons |  |
| 411 | Escolha um arquivo WAV ou MP3 de até 30 segundos e 10 MB. Ele é copiado para  |  |
| 412 | , então o pendrive pode sair depois. |  |
| 417 | Volume da música |  |
| 418 | Controla só o Chrome; o volume geral do Windows não muda. |  |
| 422 | Saídas de som |  |
| 423 | Por onde sai a música e por onde saem os bips. |  |
| 424 | Saída em que a música do Chrome está tocando: |  |
| 427 | Esta opção NÃO muda a música de saída: só diz ao PadelAlarm onde procurar o Chrome.  |  |
| 428 | O Chrome toca na saída padrão do Windows. |  |
| 429 | Saída dos bips: |  |
| 433 | O teste de som abaixa a música e toca de verdade, igual ao bip. As alterações desta tela são  |  |
| 434 | salvas sozinhas. |  |
| 521 | Guardar como  … Substituir |  |
| 540 | Som  |  |
| 541 |  adicionado. Ele já está nas listas: escolha e clique em \"Testar som\". |  |
| 573 | O Chrome não está tocando nesta saída agora. O volume entra quando a música começar. |  |
| 613 | (escolha um som) …  (arquivo não encontrado) |  |
| 621 | Padrão do Windows |  |
| 624 | Saída desconectada (usando a padrão do Windows) |  |
| 651 |  de  …  horário tem …  horários têm |  |
| 652 |  ajuste próprio deste bip e não seguem tudo o que está aqui. Para seguir, clique em  |  |
| 653 | \"Voltar ao padrão global\" na aba Cadastro de horários. |  |
| 663 | Mesma saída nos dois: a música abaixa sozinha na hora do bip. |  |
| 664 | Saídas diferentes: a música NÃO abaixa na hora do bip. |  |
| 679 | Testar som … Tocando... |  |

### `PadelAlarm.Desktop/Telas/TelaDeGrade.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 37 | Opções da célula | leitor de tela |
| 156 | Cadeado fechado:  …  fica assim até você abrir. |  |
| 157 | Cadeado aberto:  |  |
| 158 |  voltou à configuração do horário. |  |
| 159 |  segue a configuração do horário. |  |
| 167 |  de  |  |
| 168 | , dia inteiro |  |
| 171 | : não há horário para desativar. |  |
| 200 | : reativado. … : desativado até o dia acabar. |  |
| 203 | : não está mais desativado, mas  |  |
| 204 | 1 horário continua …  horários continuam |  |
| 205 |  com bip desligado no próprio horário ou na configuração geral. |  |
| 214 |  ATENÇÃO: 1 horário com cadeado fechado não mudou. |  |
| 215 |  ATENÇÃO:  …  horários com cadeado fechado não mudaram. |  |
| 229 | Mudar início e fim só  |  |
| 230 | Mudar início e fim neste dia |  |
| 233 | Configurar os bips e os minutos... |  |
| 234 | Configurar os bips |  |
| 238 | Voltar ao molde ( |  |
| 239 | Voltar ao molde |  |
| 256 |  voltou ao molde:  |  |
| 257 | . Os bips ligados e desligados não mudaram. |  |
| 280 | : o horário continua  |  |
| 284 | : horário alterado só neste dia, toda semana, até você clicar em \"Voltar ao molde\". |  |
| 285 | : o horário voltou a ser o do molde,  |  |
| 296 | Bips gravados.  |  |

### `PadelAlarm.Desktop/Telas/TelaDeLog.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 33 | Data do registro | leitor de tela |
| 34 | Registro de bips do dia | leitor de tela |
| 36 | Hora |  |
| 37 | Situação |  |
| 38 | O que aconteceu |  |
| 44 | Dia anterior |  |
| 47 | Próximo dia |  |
| 48 | Hoje |  |
| 69 | Nenhum registro neste dia. |  |

### `PadelAlarm.Desktop/Telas/TelaDeRegras.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 26 | Cadeado aberto |  |
| 28 | O que você ligar ou desligar vale só até o dia acabar. Na virada do dia, tudo volta ao normal  |  |
| 29 | sozinho, com os bips marcados de novo. A célula fica azul e mostra \"só 1 dia\". |  |
| 31 | Cadeado fechado |  |
| 33 | Os bips ficam como você deixou, toda semana, até você clicar no cadeado de novo. A virada do dia não  |  |
| 34 | mexe. \"Desativar dia\", \"Desativar manhã\" e \"Desativar tarde\" também não mexem em célula  |  |
| 35 | com cadeado fechado. Ao abrir o cadeado, a alteração é desfeita na hora. |  |
| 37 | O que é temporário |  |
| 39 | •  Ligar ou desligar bips em uma célula com o cadeado aberto.\n |  |
| 40 | •  Desativar o dia, a manhã ou a tarde: volta quando o dia acaba.\n |  |
| 41 | •  Pausar os bips: volta a tocar se o programa for aberto de novo. |  |
| 43 | O que fica gravado |  |
| 45 | •  A lista de horários e a configuração geral.\n |  |
| 46 | •  Bips de célula com cadeado fechado.\n |  |
| 47 | •  Horário ou minutos próprios de um dia (faixa violeta): valem toda semana, com cadeado aberto  |  |
| 48 | ou fechado, até você clicar em \"Voltar ao molde\".\n |  |
| 49 | •  Tudo o que for aplicado com \"Sim\" em \"aplicar a todos\". |  |
| 52 | \"Aplicar a todos\" passa por cima do cadeado |  |
| 54 | Nos 3 pontinhos da célula, \"aplicar a todos os dias deste horário\" muda a linha inteira, e  |  |
| 55 | \"aplicar a todos os dias e horários\" muda a grade inteira. Os dois mudam também as células com  |  |
| 56 | cadeado fechado. O cadeado continua fechado, mas com o valor novo. |  |
| 58 | Horários do mesmo dia não podem se sobrepor |  |
| 60 | Dentro de um dia, um horário não pode começar antes de o outro acabar. O programa recusa e diz com  |  |
| 61 | qual horário bateu. Mudar a terça não afeta os outros dias. |  |
| 63 | Manhã, tarde e noite |  |
| 65 | Vale a hora em que o horário começa naquele dia. Manhã é antes das 12:00, tarde é das 12:00 até  |  |
| 66 | antes das 18:00 e noite é das 18:00 em diante. Nem \"Desativar manhã\" nem \"Desativar tarde\"  |  |
| 67 | mexem na noite. |  |
| 69 | Modo Edição |  |
| 71 | Desligado, nenhum clique muda nada. O programa sempre abre com ele desligado, e ele se desliga  |  |
| 72 | quando a janela é fechada. Ligado, uma faixa amarela aparece em todas as abas. |  |
| 74 | Fechar a janela não desliga o PadelAlarm |  |
| 76 | Ele continua rodando e tocando os bips, com o ícone perto do relógio do Windows. Clique no ícone  |  |
| 77 | para abrir a janela de novo. Para encerrar de verdade, clique no ícone com o botão direito e  |  |
| 78 | escolha \"Desligar programa\": aí nenhum bip toca até ele ser aberto de novo. |  |
| 80 | Bip que venceu com o programa fechado |  |
| 82 | Ao abrir, ele ainda toca se o atraso for de até 1 minuto. Passou disso, não toca: só fica anotado  |  |
| 83 | em \"Registro de bips\". |  |

## PadelAlarm.Infrastructure

### `PadelAlarm.Infrastructure/Audio/AudioService.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 60 | Não foi possível listar os dispositivos de áudio:  |  |
| 90 | O volume deve estar entre 0 e 100. |  |
| 157 | dos bips |  |
| 166 | O dispositivo dos bips sumiu durante o toque; tocando de novo no dispositivo padrão. |  |
| 183 | O Windows não tem nenhum dispositivo de saída de áudio ativo. |  |
| 186 | da música |  |
| 211 | Nenhum som foi escolhido. |  |
| 216 | O som deve ser um arquivo da pasta de sons:  |  |
| 222 | O arquivo de som não existe:  |  |
| 235 | O dispositivo  …  não está disponível; usando o padrão do Windows. Id:  |  |
| 259 | Não foi possível pôr o bip em 100%:  |  |

### `PadelAlarm.Infrastructure/Audio/CadastroDeSons.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 67 | Não foi possível copiar o arquivo para a pasta de sons. Se ele estiver aberto em outro programa,  |  |
| 68 | feche e tente de novo. Detalhe do Windows:  |  |
| 78 | O arquivo escolhido não foi encontrado. Se ele estava em um pendrive, confira se o pendrive  |  |
| 79 | continua conectado. |  |
| 131 | Já existe um som chamado \" … \". Você pode substituir o som atual ou guardar o  |  |
| 132 | novo com o nome \" … \". |  |
| 155 | O som \" … \" está em uso agora e não pôde ser substituído. O som antigo continua  |  |
| 156 | valendo. Espere ele terminar de tocar e tente de novo. |  |

### `PadelAlarm.Infrastructure/Audio/ControleDaMusica.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 67 | Não foi possível ler o volume da música:  |  |
| 94 | Não foi possível ajustar o volume da música:  |  |
| 126 | Não foi possível abaixar a música:  |  |
| 155 | Falha no fade in da música:  |  |
| 298 | Uma sessão do Chrome não informou o volume:  |  |
| 313 | Uma sessão do Chrome não aceitou o volume:  |  |

### `PadelAlarm.Infrastructure/Audio/FonteDeSom.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 98 | O arquivo de som está vazio:  |  |

### `PadelAlarm.Infrastructure/Audio/InspecaoDeMp3.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 34 | O arquivo \" … \" termina em .mp3, mas o conteúdo não é um som MP3.  |  |
| 35 | Mudar só o nome do arquivo não converte o som. |  |

### `PadelAlarm.Infrastructure/Audio/InspecaoDeWav.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 51 | O arquivo \" … \" termina em .wav, mas o conteúdo não é um som WAV.  |  |
| 52 | Mudar só o nome do arquivo não converte o som. |  |
| 62 | O arquivo \" … \" é um WAV de um tipo que o programa não aceita.  |  |
| 63 | Salve o som de novo como WAV PCM de 16 bits. |  |
| 70 | O arquivo \" … \" é um WAV de  |  |
| 71 |  bits, e o programa só aceita 8 ou 16 bits. Salve o som de novo em 16 bits. |  |
| 78 | O arquivo \" … \" tem  |  |
| 79 |  canais de som, e o programa só aceita mono ou estéreo (1 ou 2 canais). |  |
| 86 | O arquivo \" … \" tem taxa de  |  |
| 87 |  Hz, e o programa só aceita de 8000 a 48000 Hz. Salve o som de novo em 44100 Hz. |  |

### `PadelAlarm.Infrastructure/Audio/ReproducaoWasapi.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 72 | O dispositivo de áudio parou de responder durante o bip. |  |

### `PadelAlarm.Infrastructure/Audio/ValidadorDeSom.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 32 | O arquivo \" … \" não é de um tipo aceito. Escolha um arquivo .wav ou .mp3. |  |
| 47 | O arquivo \" … \" é grande demais: tem  |  |
| 48 |  MB e o limite é 10 MB. |  |
| 81 | O som \" … \" é comprido demais: tem  |  |
| 83 |  segundos e o limite é 30 segundos. |  |
| 91 | O arquivo \" … \" está vazio, não tem nenhum som dentro. |  |
| 98 | O arquivo \" … \" está com defeito ou incompleto e não toca até o fim.  |  |
| 99 | Copie ou baixe o arquivo de novo. |  |
| 114 | Este Windows não tem suporte a MP3. Use um arquivo WAV. |  |
| 122 | O som \" … \" é comprido demais: tem mais de 30 segundos, que é o limite. |  |

### `PadelAlarm.Infrastructure/Registro/RegistroDeBipsEmArquivo.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 40 | , previsto para  |  |

### `PadelAlarm.Infrastructure/Storage/ConversorDeDocumento.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 170 | Hora invalida: \" … \". Use o formato 07:15. |  |
| 191 | Data invalida: \" … \". Use o formato 2027-01-31 00:00:00. |  |

### `PadelAlarm.Infrastructure/Storage/JsonConfiguracaoRepository.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 56 | A grade não foi carregada: outro programa está usando o config.json ou ele não pode ser  |  |
| 57 | lido. Desligue o PadelAlarm e abra de novo antes de mudar qualquer coisa. |  |
| 59 | Não foi possível ler  |  |
| 60 | ). O app está com a configuração padrão, sem a grade. |  |
| 105 | A grade está vazia, e existe uma cópia anterior em  |  |
| 106 | . Cadastre os horários de novo ou recupere essa cópia. |  |
| 115 | A grade não foi carregada: o config.json está com defeito. Nenhum bip toca até os horários  |  |
| 116 | serem cadastrados de novo. |  |
| 118 | O config.json está com defeito e a grade não foi carregada. O app começou com a configuração padrão.  |  |
| 119 | Detalhe:  |  |
| 123 |  O arquivo antigo foi guardado em  |  |
| 127 | Não foi possível renomear o arquivo inválido:  |  |
| 141 | O arquivo de configuração anterior foi preservado em  |  |
| 173 | Não foi possível criar  |  |
| 191 | Não foi possível gravar a configuração migrada:  |  |

### `PadelAlarm.Infrastructure/Storage/MigradorDeConfiguracao.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 36 | O arquivo é da versão  …  e este app só conhece até a  |  |
| 42 | Não há migração a partir da versão  |  |
| 60 | Falta o campo \" … \" com um numero inteiro. |  |

### `PadelAlarm.Infrastructure/Storage/SerializadorDeConfiguracao.cs`

| Linha | Texto | Obs. |
|---|---|---|
| 63 | Ha conteudo sobrando depois do fim do JSON. |  |
