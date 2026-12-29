# Auditoria antes da v3 (item 1)

Tudo aqui se refere ao commit `4c70bb4`, de antes da v3. Os números de linha são desse commit; o higiene já alterou
parte dos arquivos depois. Nenhum código foi mudado.

## Precisa de decisão

1. **"Configurar para os dias da semana" não sobrescreve nada hoje** (resposta 3). O item 2 da ordem parte do contrário.
   Falta definir o que acontece ao marcar um horário que já está nos 7 dias.
2. **O cadeado não guarda os minutos do pré-final** (resposta 1). O item 3 pede célula travada idêntica.
3. **Config mais novo que o app, ou que não migra, é renomeado e o app abre com a grade vazia** (resposta 8). O item 7.4
   pede o contrário.
4. **O arquivo real já está na versão 2 do esquema** (resposta 8). A ordem manda começar em 1.
5. **A Infrastructure tem 71 linhas de texto visível sem destino previsto** no item 8, e o trecho de `.csproj` da ordem
   não compila aqui (`auditoria-strings.md`).

## 1. O código bate com o CLAUDE.md?

Em quase tudo. Conferidos sem diferença: fades de 400 ms e 1,2 s (`ControleDaMusica.cs:17-18`), tolerância de 60 s
(`AgendadorService.cs`), cortes de 12:00 e 18:00 (`Horario.cs:9-10`), limites de som (`ValidadorDeSom.cs:11-19`),
sobreposição por dia, Modo Edição, pausa com confirmação e volume só por sessão.

| Divergência | Onde |
|---|---|
| O cadeado fechado guarda os bips ligados e desligados, mas não os minutos: mudar os minutos do horário ou do global muda a célula travada | `GradeService.cs:197-216`, `CascataDeConfiguracao.cs:23` |
| "Aplicar a todos" apaga os minutos próprios de um dia, também nas travadas (a regra atual permite; o item 3 inverte) | `GradeService.cs:368-401` |
| "Tudo volta com os bips marcados": volta ao que o horário e o global dizem, que pode ser desligado | `GradeService.cs:437-442` |
| Pede 4 ou 5 sons prontos; há 2 | `empacotamento/sons` |
| Só WAV e MP3; a lista também mostra `.wma` e `.m4a` copiados à mão para a pasta | `AudioService.cs:14` |
| Diz que faltam a pasta pronta, o início com o Windows e o bloqueio de segunda cópia; os três existem. Só o watchdog falta mesmo. `docs/testes.md` repete o erro | `CLAUDE.md:241-247`; `tools/empacotar.ps1`, `empacotamento/`, `Startup/InstanciaUnica.cs` |
| Pasta `C:\PadelAlarm`; o empacotador usa `Documentos\AlarmePadel` | `tools/empacotar.ps1:2` |

Também mudam a célula travada: alterar o horário, alterar ou voltar ao molde só naquele dia, "Voltar ao padrão global"
(os minutos) e remover o horário.

Regras escritas em dois lugares: "o pré-final não cabe" (`AvisosDaConfiguracao.cs:16`, `AgendaDeBips.cs:52`), limites
de 1 a 1439 minutos (`CampoDeMinutos.cs:10-11`, `ConfiguracaoBip.cs`) e descrição de conflito
(`ConflitoDeHorario.cs:32-38`, `DescricaoDeErro.cs:42-52`).

Sem uso no Desktop: `IGradeService.ConfigurarPreFinal` e `IAudioService.ObterVolumeDaMusica`. Só os testes chamam.

## 2. Ordem de serviço v2

O documento (`docs/mudancas-v2.md`, só no git) tem 9 itens. **Todos feitos.** Nenhum ficou parcial.

| Item | Onde está | Mudou depois |
|---|---|---|
| 1. Aba Cadastro | `TelaDeCadastro.cs`, `JanelaPrincipal.cs:105` | |
| 2. Botões só no cadastro | `TelaDeCadastro.cs:35-38` | |
| 3. Aba Regras | `TelaDeRegras.cs`, `JanelaPrincipal.cs:108` | |
| 4. Três pontinhos | `MatrizDaGrade.cs:601`, `TelaDeGrade.cs:218-242` | |
| 5. Horário por dia | `ExcecaoDeHorario.cs`, `SobreposicaoDaGrade.cs`, `GradeService.cs:32-87` | |
| 6. Desativar manhã e tarde | `GradeService.cs:228-238`, `BotaoDoCabecalho.cs` | Cortes decididos em `50c4e88`; reativar avisa bips desligados no horário (`2b4454e`) |
| 7. Modo Edição | `ModoEdicao.cs`, `TelaBase.cs:44`, `JanelaPrincipal.cs:407` | Pausa pela bandeja pede confirmação (`7ce2daa`) |
| 8. Som próprio | `CadastroDeSons.cs`, `ValidadorDeSom.cs`, `TelaDeConfiguracaoGlobal.cs:181` | WAV e MP3 decididos em `50c4e88` |
| 9. Diálogo do bip com dois escopos | `DialogoDoBip.cs`, `GradeService.cs:136-155` | Aplica só o que foi alterado (`MontadorDeAlteracaoDeBip.cs:9-13`); cadeado guarda o que a célula mostra (`2ea4608`) |

O item 3 da v3 inverte parte do 9 (ignorar o cadeado), e o item 6 remove a barra do 7.

## 3. O que "Configurar para os dias da semana" faz

**Percorre a grade inteira, mas só cria as células que faltam.** Não toca em bip, cadeado ou horário próprio de célula
que já existe. Sem nada faltando, nem grava.

- Regra: `GradeService.ReplicarParaSemana()`, `PadelAlarm.Core/Application/GradeService.cs:101-112`
- Contrato: `IGradeService.cs:39`, "Preserva as celulas que ja existem"
- Botão: `TelaDeCadastro.ReplicarParaSemana()`, `TelaDeCadastro.cs:103-114`

O efeito já é o de replicar só os novos. Para o item 2, "células travadas puladas" só faz sentido se replicar passar a
sobrescrever; é a decisão 1 do começo.

O aviso amarelo (`AvisosDaConfiguracao.cs:39-48`) e o "Ainda não toca" (`ItemDoCadastro.cs:40-48`,
`MatrizDaGrade.cs:518-536`) são recalculados a cada alteração e somem sozinhos.

## 4. Visual e decisão em `Telas/` e `Grade/`

Conta linhas de código, sem linha vazia, comentário, `using` nem chave sozinha. **Visual:** criar, posicionar,
estilizar, desenhar, geometria, acessibilidade. **Decisão:** condição de regra, validação, chamada de serviço, cálculo,
tratamento do resultado, texto que depende do estado. **Outras:** campos, construtor, assinaturas. A porcentagem é
decisão ÷ (visual + decisão).

As faixas foram classificadas à mão, lendo cada arquivo. Outra pessoa chegaria a números um pouco diferentes: use a
ordem de grandeza.

| Classe | Pasta | Visual | Decisão | Outras | % decisão |
|---|---|---:|---:|---:|---:|
| `CampoDeMinutos` | Telas | 21 | 2 | 1 | 9% |
| `DescricaoDaAlteracaoDeBip` | Telas | 0 | 35 | 1 | 100% |
| `DialogoBase` | Telas | 45 | 0 | 1 | 0% |
| `DialogoDeHorario` | Telas | 46 | 49 | 26 | 52% |
| `DialogoDoBip` | Telas | 69 | 23 | 31 | 25% |
| `EscolhaSimNao` | Telas | 27 | 0 | 1 | 0% |
| `FaixaDeEdicao` | Telas | 30 | 0 | 1 | 0% |
| `GravacaoAdiada` | Telas | 0 | 23 | 1 | 100% |
| `ItemDoCadastro` | Telas | 0 | 35 | 10 | 100% |
| `JanelaPrincipal` | Telas | 211 | 71 | 54 | 25% |
| `LinhaDoCadastro` | Telas | 71 | 0 | 1 | 0% |
| `LinhaDoLog` | Telas | 0 | 21 | 1 | 100% |
| `ModoEdicao` | Telas | 0 | 17 | 1 | 100% |
| `MontadorDeAlteracaoDeBip` | Telas | 0 | 18 | 1 | 100% |
| `OpcaoDeLista` | Telas | 0 | 0 | 8 | - |
| `PainelDeAvisos` | Telas | 24 | 0 | 1 | 0% |
| `TelaBase` | Telas | 14 | 21 | 9 | 60% |
| `TelaDeCadastro` | Telas | 69 | 24 | 16 | 26% |
| `TelaDeConfiguracaoGlobal` | Telas | 193 | 170 | 42 | 47% |
| `TelaDeGrade` | Telas | 40 | 112 | 25 | 74% |
| `TelaDeLog` | Telas | 46 | 6 | 15 | 12% |
| `TelaDeRegras` | Telas | 116 | 0 | 1 | 0% |
| `AcessoDaMatriz` | Grade | 25 | 0 | 0 | 0% |
| `AcessoDoAlvo` | Grade | 64 | 0 | 1 | 0% |
| `AlvoAcionadoEventArgs` | Grade | 0 | 0 | 6 | - |
| `AlvoDaMatriz` | Grade | 0 | 0 | 14 | - |
| `AvisosDaConfiguracao` | Grade | 0 | 57 | 1 | 100% |
| `BotaoDoCabecalho` | Grade | 17 | 8 | 1 | 32% |
| `ElementoDaMatriz` | Grade | 0 | 0 | 10 | - |
| `GeometriaDaMatriz` | Grade | 116 | 0 | 1 | 0% |
| `LinhaDaMatriz` | Grade | 0 | 4 | 6 | 100% |
| `MarcacaoDaCelula` | Grade | 8 | 10 | 1 | 56% |
| `MatrizDaGrade` | Grade | 446 | 11 | 1 | 2% |
| `MontadorDaMatriz` | Grade | 0 | 35 | 1 | 100% |
| `NomesDaMatriz` | Grade | 23 | 0 | 1 | 0% |
| `NomesDeDias` | Grade | 11 | 0 | 1 | 0% |
| `ProvedorDaMatriz` | Grade | 54 | 0 | 0 | 0% |
| `ProvedorDoAlvo` | Grade | 71 | 0 | 0 | 0% |
| `TextoDaCelula` | Grade | 0 | 23 | 1 | 100% |
| **Total** | Telas | 1022 | 627 | 248 | 38% |
| **Total** | Grade | 835 | 148 | 46 | 15% |

Onde a separação rende mais: `TelaDeConfiguracaoGlobal` (170 linhas de decisão no meio de 193 visuais), `TelaDeGrade`
(112), `JanelaPrincipal` (71) e `DialogoDeHorario` (49). As classes com 100% já são decisão separada da tela.
`MatrizDaGrade`, a maior, é quase só desenho: extrair um presenter dela não traria ganho.

## 5. Desempenho da grade

14 horários × 7 dias, janela no tamanho padrão, compilação Debug, Ryzen 7 4800H, Windows 11 a 125%. Mediana de cada uma
de três execuções seguidas.

| Ação | ms (3 execuções) | Relativo | Invalidate na matriz | Pinturas da matriz | Área pintada |
|---|---|---|---:|---:|---:|
| Abrir, processo novo | 644 / 507 / 525 | - | - | - | - |
| Abrir, processo já aquecido (janela inteira) | 265 / 234 / 234 | 10,3 / 10,1 / 10,1 | - | - | - |
| Checkbox | 42 / 35 / 34 | 1,75 / 1,75 / 1,76 | 2 | 1 | 100% |
| Checkbox, gravando o config.json de verdade | 46 / 46 / 47 | 2,32 / 2,33 / 2,24 | 1 | 1 | 100% |
| Cadeado | 41 / 35 / 34 | 1,75 / 1,69 / 1,76 | 2 | 1 | 100% |
| Desativar ou reativar manhã | 42 / 39 / 35 | 1,85 / 1,89 / 1,79 | 2 | 1 | 100% |
| Desativar ou reativar dia | 43 / 37 / 35 | 1,81 / 1,77 / 1,73 | 2 | 1 | 100% |
| Aplicar a todos os dias e horários, pelo serviço | 101 / 94 / 90 | 4,53 / 4,58 / 4,71 | 1 | 1 | 100% |
| O mesmo pelo diálogo, de Salvar até pintar | 109 / 107 / 110 | 5,13 / 5,20 / 5,17 | 1 | 1 | 100% |
| Mouse de uma célula a outra | 34 / 31 / 28 | 1,47 / 1,50 / 1,48 | 2 | 1 | 100% |
| Rolar uma linha | 35 / 30 / 29 | 1,47 / 1,45 / 1,44 | 1 | 1 | 100% |
| Atualização periódica, sem mudança | 41 / 36 / 31 | 1,63 / 1,66 / 1,58 | 1 | 1 | 100% |
| Pintar a grade, sozinho | 35 / 32 / 29 | 1,50 / 1,44 / 1,52 | 1 | 1 | 100% |

**Controles filhos:** a matriz tem 1 (a barra de rolagem) e desenha 525 partes clicáveis. A janela inteira tem 265
controles e 23 janelas do Windows. 200 pinturas seguidas não deixaram objeto GDI preso (93 antes e depois).

### Para onde vai o tempo

- **Checkbox e desativar dia: quase tudo é pintura.** Regra, montagem dos dados e avisos somam cerca de 1 ms; pintar,
  cerca de 30 ms. Um clique em uma célula repinta a tela toda.
- **Aplicar a todos: 58 ms são da aba Cadastro, que está escondida.** `TelaDeCadastro.Atualizar` refaz as linhas dela
  porque o texto de todos os horários muda. A pintura da grade fica com cerca de 29 ms.
- **Mover o mouse** repinta a grade inteira a cada troca de célula, cerca de 30 ms (`MatrizDaGrade.cs:240-261`).
- Gravar o arquivo acrescenta cerca de 10 ms, na thread da tela (`ConfiguracaoService.cs:72-89`).

Por leitura, sem medir cada um: todo `Invalidate()` é da área toda (`MatrizDaGrade.cs:61,78,102,252,259`); pincéis,
canetas e caminhos são criados a cada pintura; cada alteração lê a pasta de sons do disco (`JanelaPrincipal.cs`,
`MostrarAvisos`). O medidor usa uma lista de sons falsa, então essa leitura **não está nos números**.

Já está certo: um controle só, double buffer, linhas fora da tela não são desenhadas, e o lote grava e avisa uma vez.

### Ruído, e o que os números não dizem

- Os ms variaram até 31% entre execuções iguais, porque o PC estava em uso. **Compare pela coluna Relativo**: é o tempo
  dividido por um desenho fixo feito logo antes, e variou até 6%. Diferença abaixo de 10% não quer dizer nada.
- A abertura com processo novo não tem valor relativo e variou 27%. Só serve para mudança grande.
- São tempos deste PC. O do clube é mais fraco e tem Windows 7: não verificado lá.

### Como rodar o medidor

Fica em `C:\Users\Iago\AppData\Local\Temp\claude\s\931754867568\scratchpad\medidor`, pasta temporária. Se for útil depois da v3, precisa ir para `tools/`.
No PowerShell:

```powershell
cd C:\Users\Iago\AppData\Local\Temp\claude\s\931754867568\scratchpad\medidor
dotnet build medidor.csproj -c Debug -p:Raiz=C:\caminho\do\repositorio -p:Rotulo=v3
.\bin\v3\PadelAlarm.Tests.exe tempos saida.csv                  # cerca de 40 s
.\bin\v3\PadelAlarm.Tests.exe capturas C:\pasta\capturas-v3      # cerca de 20 s
.\bin\v3\PadelAlarm.Tests.exe comparar ..\capturas-base C:\pasta\capturas-v3 C:\pasta\diferencas
```

- `Raiz` é o repositório a medir. `Rotulo` separa as compilações; a da base está em `bin\base`. O build também compila
  os projetos de `Raiz`.
- Meça base e v3 em seguida, na mesma sessão. Não use os CSV antigos como "antes" se o PC mudou de estado.
- `comparar` sai com código 0 só se as 76 imagens forem iguais, e grava as diferenças em vermelho.
- A linha de base está em `scratchpad\capturas-base`: abas, tamanho mínimo, grade em vários estados, diálogos e menus.
  Cinco execuções seguidas deram 0 pixel de diferença. Só vale nesta máquina e nesta escala de tela.
- Mudança pedida pela própria v3 (a faixa amarela, por exemplo) vai aparecer como diferença: confira imagem a imagem.
- Janelas são desenhadas com `DrawToBitmap`, então a moldura não é a do Windows 11 real. O ícone da bandeja não é
  coberto.
- Tudo roda em uma área de trabalho escondida. Áudio, agendador e registro são falsos, e o relógio fica parado em
  04/01/2027 10:00.
- O modo `decompor` usa nomes privados da base e pode quebrar na v3. Os outros dependem dos `Name` dos controles, dos
  construtores do domínio e de `IGradeService.AplicarBip`. **Ainda não foi testado contra a v3.**

## 6. Interfaces e camadas

| Camada | Interfaces |
|---|---|
| Core, públicas | `IAgendador`, `IAudioService`, `ICadastroDeSons`, `IConfiguracaoRepository`, `IConfiguracaoService`, `IGradeService`, `IMarcadorDeVerificacao`, `IRegistroDeBips`, `IRelogio` |
| Infrastructure, internas | `ICoreAudio`, `ICronometro`, `ISessaoDeAudio`, `IReprodutorDeSom`, `IReproducaoDeSom` (Audio), `IMigracaoDeConfiguracao` (Storage) e seis do Windows em `Audio/Interop` |
| Desktop, internas | `IMensageiro`, `ISeletorDeArquivo`, `ITravavel`, `IValorAjustavel` |

**As cinco de `Infrastructure/Audio` devem ficar onde estão.** São `internal`, só `AudioService`, `ControleDaMusica` e
os testes as usam, e falam de sessão, dispositivo e processo do Chrome. O contrato que o Core precisa já é
`IAudioService`. Levá-las ao Core obrigaria a torná-las públicas e passaria detalhe do Windows para o domínio.
`ICronometro` não repete `IRelogio`: mede intervalo para o fade, sem sofrer com mudança de hora.

Não encontrei interface na camada errada.

## 7. Textos visíveis no código

Lista completa, com arquivo e linha, em [auditoria-strings.md](auditoria-strings.md): 401 linhas, com os cuidados para o
`recursos`.

## 8. Versão e migração do config.json

**Tem as duas.** O campo é `versao` (`MigradorDeConfiguracao.cs:12`), obrigatório, e o atual é 2
(`ConfiguracaoDocumento.cs:13`). As migrações rodam em sequência sobre o JSON (`MigradorDeConfiguracao.cs:30-48`), com um
passo por classe; existe um, `MigracaoDaVersao1`. A gravação é atômica, e há amostra e teste da versão 1.

| O item 7 pede | Hoje |
|---|---|
| `versaoDoEsquema`, começando em 1 | `versao`, já em 2. Ler o campo antigo e seguir para 3, sem voltar a numeração |
| Arquivo de versão mais nova: não mexer | Renomeia para `config.json.bak` e começa vazio (`JsonConfiguracaoRepository.cs:112-132`) |
| Migração que falha: não mexer | Igual ao de cima |
| Cópia `config.v{N}.bak.json`, até três | `config.json.v{N}`, sem limite (`JsonConfiguracaoRepository.cs:179-205`) |
| Registrar a migração | Só registra quando falha |
| Tolerar campo desconhecido ou ausente | Recusa campo desconhecido em célula e horário próprio, e exige várias seções |
| Migrar antes de montar os serviços | Lê na primeira vez que alguém pede a configuração |
| Testar escrita e cair para ProgramData | Não existe |

## 9. Ocorrências de `C:\PadelAlarm`

**Nenhuma em código de produção.** O app já usa a pasta do executável (`Program.cs`, `CaminhosDoApp.cs`).

- Documentos: `CLAUDE.md:38,243`, `docs/funcionamento.md:124`, `docs/testes.md:110`, `.claude/agents/persistencia.md:31`,
  e `ORDEM-DE-SERVICO-v3.md:148,357,363,370`.
- Testes, só como texto de exemplo: `RegistroDeAudioTests.cs:15`, `ConfiguradorDeServicosTests.cs:16,24`,
  `AplicativoNaBandejaTests.cs:117`, `AvisosDaConfiguracaoTests.cs:74`, `CenarioDaInterface.cs:43`,
  `TelaDeConfiguracaoGlobalTests.cs:66`.
- Nomes de arquivo fora de `CaminhosDoApp`: `ultima-verificacao.txt` (`MarcadorDeVerificacaoEmArquivo.cs:18`),
  `bips-{dia}.txt` (`RegistroDeBipsEmArquivo.cs:90`) e `.entrada` (`CadastroDeSons.cs:17`).
