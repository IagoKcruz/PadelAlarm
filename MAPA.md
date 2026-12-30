# Mapa do código

Para achar onde mexer. Os caminhos omitem o começo `PadelAlarm.`: `Core/Domain/Horario.cs` é
`PadelAlarm.Core/Domain/Horario.cs`. O nome do arquivo é sempre o nome da classe; depois da seta vem o método ou a
constante. **Mudou algo de lugar, atualize a linha aqui.**

## Mudar quando o bip toca

| Assunto | Onde |
|---|---|
| Cálculo da hora de cada bip | `Core/Application/AgendaDeBips.cs` → `Calcular` |
| Relógio que confere e dispara | `Core/Application/AgendadorService.cs` → `Verificar`, `DispararBips` |
| Tolerância de 60 segundos | `Core/Application/AgendadorService.cs` → `ToleranciaDeAtraso` |
| Motivo de um bip não ter tocado | `Core/Application/AgendadorService.cs` → `ObterMotivoDoDescarte` |
| Pausar e retomar | `Core/Application/AgendadorService.cs` → `Pausar`, `Retomar` |
| Quem vence: célula, horário ou padrão global | `Core/Application/CascataDeConfiguracao.cs` → `Resolver` |
| Padrões de fábrica: 10 minutos e som de cada bip | `Core/Domain/ConfiguracaoBip.cs` → `MinutosPreFinalPadrao`, `SomPreFinalPadrao`, `SomFinalPadrao` |

## Mudar uma regra da grade

A entrada de cada ação fica em `Core/Application/GradeService.cs`. A regra que ela aplica fica no arquivo
ao lado, indicado depois de "a regra fica em".

| Assunto | Onde |
|---|---|
| Abrir e fechar o cadeado | `Core/Application/GradeService.cs` → `DefinirCadeado` (a regra fica em `Core/Application/RegraDoCadeado.cs` → `Abrir`, `Fechar`) |
| Ligar e desligar bip em uma célula | `Core/Application/GradeService.cs` → `DefinirBipDaCelula`, `DefinirTodosOsBipsDaCelula` (a regra fica em `Core/Application/BipsDaCelula.cs` → `Definir`, `DefinirTodos`) |
| Diálogo do bip: aplicar em um dia, no horário ou em tudo | `Core/Application/GradeService.cs` → `AplicarBip` (a regra fica em `Core/Application/BipsDosHorarios.cs` → `Aplicar`, e a da célula em `Core/Application/BipsDaCelula.cs` → `Aplicar`) |
| Desativar e reativar dia, manhã ou tarde | `Core/Application/GradeService.cs` → `DesativarDia`, `DesativarPeriodo`, `ReativarDia`, `ReativarPeriodo` |
| Onde acabam a manhã (12:00) e a tarde (18:00) | `Core/Domain/Horario.cs` → `InicioDaTarde`, `InicioDaNoite` |
| Quando a alteração temporária acaba | `Core/Application/ExpiracaoDeCelula.cs` → `Calcular`, `EstaVencida` |
| Limpeza das alterações vencidas | `Core/Application/GradeService.cs` → `AplicarReset` (a regra fica em `Core/Application/RegraDoCadeado.cs` → `AlterarLivres`) |
| Cadastrar, alterar e remover horário | `Core/Application/GradeService.cs` → `AdicionarHorario`, `AtualizarHorario`, `RemoverHorario` (a regra fica em `Core/Application/MoldeDaSemana.cs` → `Adicionar`, `AlterarPeriodo`, `Remover`) |
| "Configurar para os dias da semana" | `Core/Application/GradeService.cs` → `ReplicarParaSemana` (a regra fica em `Core/Application/ReplicacaoDoMolde.cs` → `Aplicar`) |
| Horário próprio de um dia e "voltar ao molde" | `Core/Application/GradeService.cs` → `AlterarHorarioNoDia`, `VoltarAoMolde` (a regra fica em `Core/Application/AjusteDoDia.cs` → `AlterarPeriodo`, `VoltarAoMolde`) |
| Dois horários que se sobrepõem | `Core/Domain/SobreposicaoDaGrade.cs` → `Procurar` (a conferência por dia fica em `Core/Application/ValidacaoDaGrade.cs` → `RecusarConflito`) |
| Horário em andamento e o próximo | `Core/Application/HorarioDoMomento.cs` → `ObterAtual`, `ObterProximo` |

## Mudar o som e o volume

| Assunto | Onde |
|---|---|
| Tocar o bip, do começo ao fim | `Infrastructure/Audio/AudioService.cs` → `TocarBipAsync`, `TocarNoDispositivoAsync` |
| Abaixar e devolver a música | `Infrastructure/Audio/ControleDaMusica.cs` → `AbaixarAsync`, `RestaurarAsync` |
| Duração do abaixar (400 ms) e do voltar (1,2 s) | `Infrastructure/Audio/ControleDaMusica.cs` → `DuracaoFadeOut`, `DuracaoFadeIn` |
| Volume do Chrome | `Infrastructure/Audio/ControleDaMusica.cs` → `DefinirVolume` |
| Qual programa é "a música" | `Infrastructure/Audio/ControleDaMusica.cs` → `NomeDoProcesso` |
| Volume quando o config.json não pode ser aproveitado | `Desktop/Telas/VolumeSemConfiguracao.cs` → `AdotarDoChrome` |
| "Adicionar som": copiar para a pasta | `Infrastructure/Audio/CadastroDeSons.cs` → `AdicionarAsync` |
| Limites do som: 30 segundos, 10 MB | `Infrastructure/Audio/ValidadorDeSom.cs` → `SegundosMaximos`, `TamanhoMaximo` |
| Sons que vêm com o app | `empacotamento/sons/` (som novo entra também em `fabrica.txt`) |

## Mudar uma cor, um desenho ou um tamanho

| Assunto | Onde |
|---|---|
| Todas as cores, a fonte e o estilo de botão | `Desktop/Desenho/Aparencia.cs` → as cores, `CriarFonte`, `CriarBotao` |
| Desenho da grade inteira | `Desktop/Grade/PintorDaMatriz.cs` → `Pintar` (o `MatrizDaGrade.cs` → `OnPaint` só chama o pintor) |
| Desenho de uma célula | `Desktop/Grade/PintorDaCelula.cs` → `Desenhar` |
| Desenho do cabeçalho dos dias | `Desktop/Grade/PintorDoCabecalho.cs` → `Desenhar` |
| Campo novo desenhado na célula: ele tem que entrar aqui também | `Desktop/Grade/AreaAlterada.cs` → `Obter`, `MudaTudo` |
| Marcação (checkbox) de uma célula | `Desktop/Grade/ConteudoDaMatriz.cs` → `ObterMarcacao` |
| Quais partes da grade recebem clique | `Desktop/Grade/AlvosDaMatriz.cs` → `Localizar`, `Atualizar` |
| Posição e tamanho de cada parte da grade | `Desktop/Grade/GeometriaDaMatriz.cs` → `AlturaDaCelula`, `ObterCelula` |
| Cadeado, checkbox e ícone do app | `Desktop/Desenho/DesenhoDeCadeado.cs`, `DesenhoDeCheckBox.cs`, `IconeDoApp.cs` → `Desenhar` |
| Botão, chave, barra de volume e lista | `Desktop/Controles/` → um arquivo para cada |
| Aviso rápido que some sozinho | `Desktop/Controles/Toast.cs` → `Mostrar` |
| Tamanho da janela | `Desktop/Telas/JanelaPrincipal.cs` → construtor (`ClientSize`, `MinimumSize`) |

## Mudar uma tela ou um texto dela

| Assunto | Onde |
|---|---|
| Nome e ordem das abas | `Desktop/Telas/TelasDaJanela.cs` → `AdicionarAsAbas` (chamado pelo construtor de `JanelaPrincipal.cs`) |
| Cabeçalho e botão de pausa | `Desktop/Telas/CabecalhoDaJanela.cs` → construtor, `MostrarEstado`, `PausaClicada`; o estado é atualizado por `Desktop/Telas/JanelaPrincipal.cs` → `AtualizarEstado` |
| Aba Grade: o que cada clique faz | `Desktop/Telas/TelaDeGradePresenter.cs` → `Acionar` (a `TelaDeGrade.cs` só repassa) |
| Menu dos 3 pontinhos | `Desktop/Telas/TelaDeGradePresenter.cs` → `AbrirMenu` |
| Dica que aparece com o mouse parado na grade | `Desktop/Grade/RealceDaMatriz.cs` → `ObterDica` |
| Texto da faixa dentro da célula | `Desktop/Grade/TextoDaCelula.cs` → `ObterFaixa` |
| Aba Cadastro e cada linha dela | `Desktop/Telas/TelaDeCadastro.cs`; textos da linha em `ItemDoCadastro.cs` → `Criar` |
| Aba Configuração geral | `Desktop/Telas/TelaDeConfiguracaoGlobal.cs` → `MontarTela`; regras em `TelaDeConfiguracaoGlobalPresenter.cs` |
| Sons na aba de configuração (lista e "Adicionar som") | `Desktop/Telas/SonsPresenter.cs` |
| Minutos do pré-final na tela | `Desktop/Telas/MinutagemPresenter.cs` |
| Barra de volume na tela | `Desktop/Telas/VolumePresenter.cs` (a tela é `CartaoDoVolume.cs`) |
| Escolha da saída de áudio na tela | `Desktop/Telas/DispositivosPresenter.cs` (a tela é `CartaoDasSaidas.cs`) |
| Navegação das abas: botões e conteúdo de cada aba | `Desktop/Telas/AbasDaJanela.cs` |
| Aba Registro de bips | `Desktop/Telas/TelaDeLog.cs` → `Atualizar` |
| Aba Regras | `Desktop/Telas/TelaDeRegras.cs` → construtor |
| Diálogo do bip | `Desktop/Telas/DialogoDoBip.cs` |
| Diálogo de início e fim de horário | `Desktop/Telas/DialogoDeHorario.cs`; regras em `DialogoDeHorarioPresenter.cs` |
| Avisos no alto da janela | `Desktop/Grade/AvisosDaConfiguracao.cs` → `Obter`; de onde vem o texto: `Desktop/Telas/FonteDosAvisos.cs` → `Obter` |
| Textos das telas e dos avisos | `Desktop/Textos.resx` |
| Textos das mensagens do Core | `Core/Mensagens.resx` |
| Mensagens de erro | `Desktop/Mensagens/DescricaoDeErro.cs` → `Descrever` |
| Ligar o Modo Edição e travar os controles | `Desktop/Telas/ModoEdicao.cs` → `Alternar`; `TelaBase.cs` → `AplicarTrava` |
| Borda amarela do Modo Edição | `Desktop/Telas/MolduraDaEdicao.cs` |
| Menu do ícone perto do relógio | `Desktop/Bandeja/AplicativoNaBandeja.cs` → construtor |

## Mudar o que fica gravado

| Assunto | Onde |
|---|---|
| Ler e gravar o config.json | `Infrastructure/Storage/JsonConfiguracaoRepository.cs` → `Carregar`, `Salvar` |
| Campos do config.json | `Infrastructure/Storage/Documentos/`; conversão em `ConversorDeDocumento.cs` → `ParaDocumento`, `ParaDominio` |
| Migrar um config.json antigo | `Infrastructure/Storage/MigradorDeConfiguracao.cs` → `CriarPadrao` |
| Número do formato do config.json | `Infrastructure/Storage/Documentos/ConfiguracaoDocumento.cs` → `VersaoAtual` |
| Pasta em uso: a do programa ou a ProgramData | `Infrastructure/Storage/PastaDeDados.cs` → `Localizar`, `Preparar` |
| Nomes dos arquivos e das pastas | `Core/Application/CaminhosDoApp.cs` |
| Registro do que tocou | `Infrastructure/Registro/RegistroDeBipsEmArquivo.cs` → `RegistrarBipTocado`, `RegistrarBipDescartado` |

## Mudar como o programa abre e é entregue

| Assunto | Onde |
|---|---|
| Ordem de abertura do programa | `Desktop/Program.cs` → `Abrir`, `Executar` |
| Impedir duas cópias abertas | `Desktop/Startup/InstanciaUnica.cs` → `Assumir` |
| Ligar cada interface à sua classe | `Desktop/Startup/ConfiguradorDeServicos.cs` → `Registrar` |
| Versão do programa | `Desktop/Startup/VersaoDoPrograma.cs` |
| Abrir junto com o Windows | `empacotamento/Iniciar com o Windows.cmd`; registro em `Desktop/Startup/ChaveDeInicioDoWindows.cs` |
| Corrigir o início automático se a pasta do programa mudou de lugar | `Infrastructure/Atualizacao/CorretorDoInicioAutomatico.cs` |
| Montar a pasta para levar ao clube | `tools/empacotar.ps1` |
| Lançar versão pelo GitHub (patch, minor, major) | `.github/workflows/release.yml`; número e `CHANGELOG.md` em `tools/preparar-versao.ps1` |
| Ferramenta de medição (tempos da grade e comparação) | `tools/PadelAlarm.Medidor/Program.cs` → `Main` |
