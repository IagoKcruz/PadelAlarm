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

| Assunto | Onde |
|---|---|
| Abrir e fechar o cadeado | `Core/Application/GradeService.cs` → `DefinirCadeado` |
| Ligar e desligar bip em uma célula | `Core/Application/GradeService.cs` → `DefinirBipDaCelula`, `DefinirTodosOsBipsDaCelula` |
| Diálogo do bip: aplicar em um dia, no horário ou em tudo | `Core/Application/GradeService.cs` → `AplicarBip`, `AplicarNosHorarios` |
| Desativar e reativar dia, manhã ou tarde | `Core/Application/GradeService.cs` → `DesativarDia`, `DesativarPeriodo`, `ReativarDia`, `ReativarPeriodo` |
| Onde acabam a manhã (12:00) e a tarde (18:00) | `Core/Domain/Horario.cs` → `InicioDaTarde`, `InicioDaNoite` |
| Quando a alteração temporária acaba | `Core/Application/ExpiracaoDeCelula.cs` → `Calcular`, `EstaVencida` |
| Limpeza das alterações vencidas | `Core/Application/GradeService.cs` → `AplicarReset` |
| Cadastrar, alterar e remover horário | `Core/Application/GradeService.cs` → `AdicionarHorario`, `AtualizarHorario`, `RemoverHorario` |
| "Configurar para os dias da semana" | `Core/Application/GradeService.cs` → `ReplicarParaSemana` |
| Horário próprio de um dia e "voltar ao molde" | `Core/Application/GradeService.cs` → `AlterarHorarioNoDia`, `VoltarAoMolde` |
| Dois horários que se sobrepõem | `Core/Domain/SobreposicaoDaGrade.cs` → `Procurar` |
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
| Desenho da grade | `Desktop/Grade/MatrizDaGrade.cs` → `OnPaint`, `DesenharCelula`, `DesenharCabecalho` |
| Posição e tamanho de cada parte da grade | `Desktop/Grade/GeometriaDaMatriz.cs` → `AlturaDaCelula`, `ObterCelula` |
| Cadeado, checkbox e ícone do app | `Desktop/Desenho/DesenhoDeCadeado.cs`, `DesenhoDeCheckBox.cs`, `IconeDoApp.cs` → `Desenhar` |
| Botão, chave, barra de volume e lista | `Desktop/Controles/` → um arquivo para cada |
| Tamanho da janela | `Desktop/Telas/JanelaPrincipal.cs` → construtor (`ClientSize`, `MinimumSize`) |

## Mudar uma tela ou um texto dela

| Assunto | Onde |
|---|---|
| Nome e ordem das abas | `Desktop/Telas/JanelaPrincipal.cs` → construtor (`AdicionarTela`) |
| Cabeçalho e botão de pausa | `Desktop/Telas/JanelaPrincipal.cs` → `MontarCabecalho`, `AtualizarEstado` |
| Aba Grade: o que cada clique faz | `Desktop/Telas/TelaDeGrade.cs` → `Acionar` |
| Menu dos 3 pontinhos | `Desktop/Telas/TelaDeGrade.cs` → `AbrirMenu` |
| Dica que aparece com o mouse parado na grade | `Desktop/Grade/MatrizDaGrade.cs` → `ObterDica` |
| Texto da faixa dentro da célula | `Desktop/Grade/TextoDaCelula.cs` → `ObterFaixa` |
| Aba Cadastro e cada linha dela | `Desktop/Telas/TelaDeCadastro.cs`; textos da linha em `ItemDoCadastro.cs` → `Criar` |
| Aba Configuração geral | `Desktop/Telas/TelaDeConfiguracaoGlobal.cs` → `MontarTela` |
| Aba Registro de bips | `Desktop/Telas/TelaDeLog.cs` → `Atualizar` |
| Aba Regras | `Desktop/Telas/TelaDeRegras.cs` → construtor |
| Diálogo do bip e o de início e fim | `Desktop/Telas/DialogoDoBip.cs`, `Desktop/Telas/DialogoDeHorario.cs` |
| Avisos no alto da janela | `Desktop/Grade/AvisosDaConfiguracao.cs` → `Obter` |
| Mensagens de erro | `Desktop/Mensagens/DescricaoDeErro.cs` → `Descrever` |
| Ligar o Modo Edição e travar os controles | `Desktop/Telas/ModoEdicao.cs` → `Alternar`; `TelaBase.cs` → `AplicarTrava` |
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
| Abrir junto com o Windows | `empacotamento/Iniciar com o Windows.cmd` |
| Montar a pasta para levar ao clube | `tools/empacotar.ps1` |
