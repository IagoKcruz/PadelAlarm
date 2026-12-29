# Pesquisa da v3: MVP, desenho da grade e analisadores

Atende ao item 4.1 da ordem de servico (com 4.3 e 4.4 como restricoes) e as
questoes tecnicas do item 5. Data: 29/12/2026.

## Como ler

- **[fonte]**: li na pagina ou no codigo. Parte das citacoes veio por ferramenta
  que resume a pagina; confira no link antes de citar em outro lugar
- **[resumo]**: vi so em resultado de busca
- **[inferencia]**: conclusao minha, precisa de teste
- "arquivo:linha" vale para a copia congelada antes da higiene; as linhas mudam

**Nada foi executado nesta pesquisa.** Nenhum build, nenhuma medicao, nada em
Windows 7. As contas de volume sao aritmetica sobre o codigo, nao medida.

## 1. Resumo

1. A grade ja e um controle so, com double buffering. O ganho que falta esta em
   redesenhar so o que mudou, nao em trocar a arquitetura
2. `Invalidate(retangulo)` sozinho rende pouco: `OnPaint` ignora
   `e.ClipRectangle`. As duas metades precisam entrar juntas
3. Cada clique grava em disco na thread da tela, antes de repintar. Pode pesar
   mais que o desenho. Medir antes de otimizar
4. Se houver MVP: Passive View, com atualizacao em bloco na grade e fabrica de
   telas fora do container. O ganho em teste e menor do que a ordem supoe
5. Analisadores: NetAnalyzers 9.0.0, Roslynator 4.14.1, Sonar 10.38.0.16364

## 2. Situacao dos pontos do 4.3

Caminhos dentro de `PadelAlarm.Desktop/`, salvo indicacao.

| Ponto | Situacao | Onde |
|---|---|---|
| Montar a grade uma vez so | Parcial | `Grade/MatrizDaGrade.cs:15-20`, `Telas/TelaDeGrade.cs:57-65` |
| Repintar por regiao | Falta | `Grade/MatrizDaGrade.cs:61, 78, 102, 252, 259` |
| Lote = uma repintura | Ja existe | `PadelAlarm.Core/Application/GradeService.cs:101-112, 368-401, 558-586` |
| Double buffering | Ja existe | `Grade/MatrizDaGrade.cs:52-55` |
| Reaproveitar pinceis, canetas e fontes | Parcial | fontes: `Grade/MatrizDaGrade.cs:38-40`; falta: `:612, 737, 745` e `Desenho/` |
| Desenhar so o visivel | Parcial | `Grade/MatrizDaGrade.cs:197-204` |
| Sem busca linear no desenho | Parcial | `Grade/MatrizDaGrade.cs:125-132, 323-336` |
| Sem disco no desenho | Ja existe, com ressalva | ver 2.7 |

### 2.1 Montar uma vez so

- existe: nenhum controle por celula, entao nada e recriado na tela
- falta: qualquer mudanca remonta todos os dados. `TelaDeGrade.Atualizar` chama
  `MontadorDaMatriz.Montar` (`Grade/MontadorDaMatriz.cs:20-29`, todos os horarios
  x 7 dias) e `Mostrar` (`MatrizDaGrade.cs:91-103`)
- `JanelaPrincipal.Atualizar` (`Telas/JanelaPrincipal.cs:172-179`) atualiza grade,
  cadastro, configuracao e avisos mesmo com a aba escondida. Roda a cada mudanca
  (531-534), a cada 30 s (20, 128) e a cada bip (536-545)
- preservar: `AtualizarAlvos` (300-321) mantem a mesma lista quando nada muda. O
  leitor de tela e o UI Automation dependem dessa referencia
  (`Grade/AcessoDaMatriz.cs:31`)

### 2.2 Repintar por regiao

- `:252` e o pior caso: cada troca de alvo sob o mouse repinta a grade inteira
- `:61` (rolagem) e `:78` (modo edicao) mudam tudo: ficam como estao
- `Controles/BarraDeRolagem.cs:73` tambem repinta sempre, mesmo sem mudanca

### 2.3 Lote

O servico calcula em memoria e chama `Alterar` uma vez: um evento, um `Mostrar`,
um `Invalidate`. Sobra: `AlternarBloco` (`TelaDeGrade.cs:163-184`) chama
`Montar()` de novo na linha 180, depois de o evento ja ter atualizado `_linhas`.

### 2.4 Double buffering

Tambem em BarraDeRolagem, BarraDeVolume, Botao, Chave, ListaSuspensa e
ListaDeRegistros. `Cartao.cs:12` e `PainelDeAvisos.cs:17` nao ligam
`AllPaintingInWmPaint`; nao mexer sem sinal de cintilacao.

### 2.5 Pinceis, canetas e fontes

- as fontes ja sao campos com `Dispose` (281-298, 344-358)
- criados a cada desenho: `Desenho/Formas.cs:12, 27-28, 43-45`,
  `Desenho/DesenhoDeCheckBox.cs:16-17`, `Desenho/DesenhoDeCadeado.cs:22-24, 50`
- todos estao em `using`: e retrabalho, nao vazamento
- as cores sao um conjunto fixo (`Desenho/Aparencia.cs:12-46`), o que favorece um
  cache por cor. A espessura das canetas depende da escala, entao a chave e
  (cor, espessura)

### 2.6 Visivel e busca linear

- falta filtrar linha e celula por `e.ClipRectangle`
- `EstaDesativado` (333-336) percorre todas as linhas, 28 vezes por desenho
- `Geometria` e recriada a cada acesso (323-331) e `GeometriaDaMatriz.ObterTopo`
  (215-219) conta as linhas anteriores a cada retangulo pedido
- `LocalizarAlvo` (125-132) percorre os alvos a cada movimento do mouse: com 14
  horarios, cerca de 511
- ja indexado: o estado da celula (`LinhaDaMatriz.Estados[dia]`)

### 2.7 Disco

- `OnPaint` nao toca em disco
- a ordem diz que a gravacao "continua adiada, como ja faz o GravacaoAdiada". **Na
  grade isso nao acontece**: `GravacaoAdiada` so e usada em
  `Telas/TelaDeConfiguracaoGlobal.cs:19-20, 85-86`
- o clique na grade grava na thread da tela, antes do evento que repinta:
  `ConfiguracaoService.Alterar` (42-59), `JsonConfiguracaoRepository.Salvar`
  (67-81) e `ArquivoAtomico.Gravar`, com `Flush(true)` (53) e ate 5 tentativas com
  espera de 100 ms (13-16, 72-86)
- depois, `JanelaPrincipal.ObterAvisos` (511-529) lista a pasta de sons
  (`PadelAlarm.Infrastructure/Audio/AudioService.cs:65-72`) a cada mudanca, a cada
  30 s e a cada ativacao da janela

## 3. Aplicavel agora: desempenho

Ordem sugerida [inferencia]; as medicoes 4 e 5 do auditor podem muda-la.

### 3.1 Invalidar so a regiao e respeitar o recorte

- **o que e**: `Invalidate(Rectangle)` no alvo antigo e no novo, e `OnPaint`
  pulando o que nao cruza `e.ClipRectangle`
- **por que importa**: hoje mover o mouse redesenha a grade toda
- **net48 + Windows 7**: sim, API do WinForms desde o inicio
- **fontes** [fonte]:
  - [Control.Invalidate](https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.control.invalidate?view=netframework-4.8):
    "When this method is called with no parameters, the entire client area is added
    to the update region."
  - [MSDN Magazine, mar/2006](https://learn.microsoft.com/en-us/archive/msdn-magazine/2006/march/practical-tips-for-boosting-the-performance-of-windows-forms-apps):
    "you can optimize drawing performance by carefully calculating the area that
    needs to be repainted and passing that area as an argument to Invalidate"
  - [BeginPaint](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-beginpaint):
    "automatically sets the clipping region of the device context to exclude any
    area outside the update region". O Windows recorta o resultado, mas o codigo
    de `OnPaint` roda inteiro [inferencia]
  - [Update region](https://learn.microsoft.com/en-us/windows/win32/gdi/invalidating-and-validating-the-update-region):
    "By accumulating changes, a window processes all changes at once"

Armadilhas, todas [inferencia]:

- `ClipRectangle` e um retangulo so: duas celulas distantes viram um retangulo que
  cobre as duas. Continua correto, so rende menos
- texto: `TextRenderer` so respeita o recorte do `Graphics` com
  `PreserveGraphicsClipping`
  ([TextFormatFlags](https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.textformatflags?view=netframework-4.8):
  "Preserves the clipping specified by a Graphics object."). Redesenhar sempre a
  celula inteira, fundo e texto juntos, e nao acrescentar essa opcao
- o cabecalho e desenhado por ultimo para cobrir a linha que passa por baixo
  (217-218): manter essa ordem
- marcar um bip pode mudar o "desativado" do cabecalho daquele dia: invalidar os
  dois
- horario proprio muda a altura da linha e desloca as de baixo: invalidar tudo

### 3.2 Calcular uma vez em vez de a cada desenho

- **o que e**: guardar geometria, topos das linhas e os 28 estados do cabecalho;
  refazer em `Mostrar`, na mudanca de tamanho e na de fonte
- **por que importa**: tira o trabalho repetido descrito em 2.6
- **net48 + Windows 7**: sim, so C#
- **fonte** [fonte]: mesmo artigo da MSDN Magazine, "Make your Paint event handler
  as lightweight as possible by moving any expensive operations out of it."

### 3.3 Reaproveitar pinceis e canetas

- **o que e**: cache por cor e por (cor, espessura), usado so na thread da tela
- **net48 + Windows 7**: sim
- **fonte** [fonte]: mesmo artigo, "If you need to create a Brush for drawing, you
  could cache it instead of recreating it repeatedly."
- cuidados [inferencia]: nunca alterar nem dar `Dispose` em objeto do cache
  durante o uso; descartar as canetas quando a escala mudar

### 3.4 Trabalho fora do desenho

- **o que e**: atualizar so a aba visivel, e guardar a lista de sons em vez de ler
  a pasta a cada clique, renovando ao ativar a janela, trocar de aba e no timer
- **por que importa**: e trabalho por clique que nenhuma melhoria de desenho tira
- **net48 + Windows 7**: sim
- **fonte** [fonte]: mesmo artigo, que recomenda preencher so a aba visivel:
  "populate only the topmost page on startup and retrieve the information for
  other pages when required"
- cuidado: a aba escondida precisa ser atualizada ao aparecer, e os avisos da
  janela valem para todas as abas

### 3.5 Como provar que nada mudou na tela

- desenhar a mesma situacao pelo codigo antigo e pelo novo, comparar pixel a pixel
- comparar tambem a repintura parcial com a completa: e onde o texto pode falhar
- cobrir mouse sobre celula, cadeado e menu; rolagem no meio de uma linha; linha
  em andamento; dia desativado; horario proprio; edicao ligada e desligada
- repetir em Windows 7, onde fonte e suavizacao podem diferir da maquina de
  desenvolvimento [inferencia]

## 4. Aplicavel agora, se o supervisor aprovar: MVP

### 4.1 Passive View ou Supervising Controller

- **recomendacao**: Passive View
- **net48 + Windows 7**: sim, e padrao de codigo, sem biblioteca
- **fontes** [fonte]:
  - [Passive View](https://martinfowler.com/eaaDev/PassiveScreen.html): "The primary
    driver for Passive View is testing."
  - [Supervising Controller](https://martinfowler.com/eaaDev/SupervisingPresenter.html):
    "Many UI frameworks provide the ability to easily map between the view and
    model, often using some kind of Data Binding."
- **por que** [inferencia]: o app nao usa data binding e desenha a grade a mao, e
  a vantagem do Supervising vem do binding
- **limite**: na grade, o presenter entrega as linhas prontas de uma vez. Mandar
  propriedade por celula traria de volta varias repinturas por mudanca

### 4.2 O corte em TelaDeGrade

`MatrizDaGrade` ja se comporta como view passiva: nao decide nada, so avisa onde
clicaram.

| Vai para o presenter | Linhas em `TelaDeGrade.cs` |
|---|---|
| Acionar | 85-108 |
| AlternarBip e AlternarCadeado | 129-161 |
| AlternarBloco e Alternar | 163-196 |
| DescreverMudanca | 198-216 |
| Regra do que o menu habilita | 218-242 |
| DescreverHorarioDoDia | 275-286 |

Ficam na view: desenho, geometria, rolagem, dica, acessibilidade, posicao do menu.

### 4.3 Injecao de dependencia

- **recomendacao**: fabrica de telas explicita, que recebe as dependencias no
  construtor e cria as telas fora do container
- **por que**: `Startup/RegistroDaInterface.cs:6-9` mantem as janelas fora de
  proposito. O container e descartado antes delas para devolver o volume da musica
  enquanto o Windows desliga. Registrar as telas nele quebraria essa ordem
- **net48 + Windows 7**: sim, com o `DependencyInjection` 8.0.1 ja usado
- **fonte** [fonte]:
  [DI guidelines](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection/guidelines):
  "Don't register IDisposable instances with a transient lifetime. Use the factory
  pattern instead". A mesma pagina desaconselha fabrica que resolve dependencias em
  tempo de execucao
- ganho pratico: `JanelaPrincipal` recebe 10 parametros (77-81, 108) e
  `AplicativoNaBandeja` recebe 11 (30-41), em boa parte so para repassar

### 4.4 Mensagens e excecoes

- ja existe: `IMensageiro` e `ISeletorDeArquivo`; nenhum `MessageBox` no codigo
- ja existe: tratamento em `TelaBase.Tentar` (56-69), com rede em `Program.cs:34-40`
- o que mudaria: o presenter recebe `IMensageiro`; `Tentar` e `SeEditando` vao para
  uma base comum; dialogos ficam atras de uma interface que devolve o resultado
- cuidado: conferir o Modo Edicao de novo depois de um dialogo, como ja faz
  `TelaDeCadastro.cs:134-135`

### 4.5 Custo e ganho reais

- a ordem supoe que essa logica so era testavel por UI Automation. **Nao e o
  caso**: `PadelAlarm.Tests/Interface/TelaDeGradeTests.cs` ja cria a tela real em
  thread STA, com servicos falsos, e confere o resultado
- o ganho e tirar a janela e a thread STA desses testes e separar decisao de
  desenho. Bom, mas nao abre cobertura que hoje seja impossivel
- MVP nao melhora desempenho por si
- maior concentracao de logica: `TelaDeConfiguracaoGlobal` (683 linhas), com
  gravacao pendente, volume ao vivo e som assincrono. E tambem o maior risco
- sugestao: desempenho da grade primeiro, em commits proprios; depois `TelaDeGrade`
  como piloto; so seguir se o piloto se pagar

## 5. Aplicavel agora: analisadores

Rodam so na maquina de desenvolvimento. Nada vai para o PC do clube, entao Windows 7
nao e afetado.

### 5.1 Versoes

O SDK 9.0.321 instalado traz o Roslyn 4.14 [fonte: `csc.deps.json` local].

| Pacote | Versao | Por que |
|---|---|---|
| [NetAnalyzers](https://www.nuget.org/packages/Microsoft.CodeAnalysis.NetAnalyzers) | 9.0.0 | unica estavel da linha 9; mesma versao de assembly do SDK |
| [Roslynator.Analyzers](https://www.nuget.org/packages/Roslynator.Analyzers) | 4.14.1 | traz pastas `roslyn3.8` e `roslyn4.7`, ambas abaixo de 4.14 |
| [SonarAnalyzer.CSharp](https://www.nuget.org/packages/SonarAnalyzer.CSharp) | 10.38.0.16364 | o [csproj](https://github.com/SonarSource/sonar-dotnet/blob/master/analyzers/src/SonarAnalyzer.CSharp/SonarAnalyzer.CSharp.csproj) compila contra `Workspaces` 1.3.2, bem antigo |

- sao as versoes que ja estao no `Directory.Build.props` da higiene
- valem para net48 e netstandard2.0: o que importa e o compilador do SDK, nao o
  alvo [inferencia]
- risco de pacote novo demais: erro CS9057, "references version '4.14.0.0' of the
  compiler, which is newer than the currently running version"
  ([exemplo](https://github.com/dotnet/BenchmarkDotNet/issues/2863)) [fonte]
- [versoes do Roslyn](https://learn.microsoft.com/en-us/visualstudio/extensibility/roslyn-version-support)
  [fonte]: "4.14.0 | Visual Studio 2022 version 17.14"
- **falta confirmar com um build** que os tres carregam sem CS9057 nem CS8032

### 5.2 Propriedades

- net48 e netstandard2.0 nao ligam a analise sozinhos
  ([visao geral](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/overview))
  [fonte]: "If your project targets .NET Standard or .NET Framework, you must
  manually enable code analysis"
- com o pacote NuGet, **nao** usar `EnableNETAnalyzers=true` [fonte]: "When the
  NuGet package is installed and the EnableNETAnalyzers property is set to true, a
  build warning is generated." O `false` atual e redundante e inofensivo
- `EnforceCodeStyleInBuild=true` e necessario [fonte]: "Code-style analysis is
  disabled, by default, for all .NET projects on command-line builds."
- [IDE0005](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/ide0005)
  (using sobrando) so funciona no build com documentacao XML ligada [fonte]: "you
  need to enable XML documentation comments for the project"

### 5.3 Regras com ruido em WinForms

| Regra | Sugestao | Motivo |
|---|---|---|
| [CA2007](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/ca2007) | desligar no Desktop | [fonte] em clique de WinForms "is likely to lead to the wrong actions being taken". Seguir a regra quebraria metodos assincronos que mexem na tela |
| RCS1090 (ConfigureAwait) | desligar no Desktop | mesmo motivo [inferencia] |
| [CA2000](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/ca2000) | desligar, ou rodar uma vez | controle entregue a `Controls.Add` tem outro dono [inferencia] |
| [CA2213](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/ca2213) | rodar uma vez e ler | [fonte] so acha `Dispose` um nivel abaixo; controle filho pode acusar a toa [inferencia]. Util para fontes |
| [CA1031](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/ca1031) | desligar no Desktop | captura ampla e proposital: erro de tela nao pode derrubar os bips |
| [CA1303](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/ca1303) | so durante o item 8 | ajuda a achar texto fixo; depois vira ruido |
| CA1822 | sugestao | pede `static` em metodo de tela |
| CA1707 | desligar nos testes | so se os nomes de teste usarem sublinhado |
| IDE0060, RCS1163, [S1172](https://raw.githubusercontent.com/SonarSource/sonar-dotnet/master/analyzers/rspec/cs/S1172.html) | sugestao no Desktop | manipulador de evento tem assinatura fixa [inferencia] |
| [S107](https://raw.githubusercontent.com/SonarSource/sonar-dotnet/master/analyzers/rspec/cs/S107.html) | sugestao | muitos parametros. Aqui aponta algo real: ver 4.3 |
| [S110](https://raw.githubusercontent.com/SonarSource/sonar-dotnet/master/analyzers/rspec/cs/S110.html) | desligar no Desktop | [fonte] conta a heranca desde `Object`, e `Form` ja nasce fundo [inferencia] |

- CA2000, CA2007, CA2213, CA1031 e CA1303 nao entram no modo `Recommended`: so
  aparecem se alguem as ligar. CA1822 e CA1707 entram [fonte: globalconfig do SDK]
- os limites padrao de S107 (7) e S110 (5) sao de memoria, nao confirmados
- nao aplicar correcao automatica em massa: CA1305 e CA1304 podem mudar texto de
  hora e numero na tela, o que fere a regra de ouro [inferencia]

## 6. Aplicavel depois

- **SDK novo**: a [tabela da Microsoft](https://learn.microsoft.com/en-us/dotnet/core/porting/versioning-sdk-msbuild-vs)
  da nov/2026 como fim do ciclo do 9.0.3xx [fonte]. Nao afeta o app, que roda em
  net48. Ao trocar o SDK, rever os tres pacotes juntos
- **Roslynator 5.x**: o
  [changelog](https://raw.githubusercontent.com/dotnet/roslynator/main/CHANGELOG.md)
  cita uma variante `roslyn5.0`. Deve funcionar no 4.14, mas nao ha ganho agora
- **MVP nas demais telas**: depois do resultado do piloto

## 7. Descartado, e por que

- **um controle por celula**: o artigo da MSDN Magazine alerta: "If your form has
  more than 200 child controls, you might think of ways to design it more
  efficiently." A grade passaria disso. O limite do Windows nao seria o problema:
  "no process can create more than 10,000 USER objects"
  ([Russinovich](https://learn.microsoft.com/en-us/archive/blogs/markrussinovich/pushing-the-limits-of-windows-user-and-gdi-objects-part-1)) [fonte]
- **`SuspendLayout` e `BeginUpdate` na grade**: o primeiro evita
  [eventos de Layout](https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.control.suspendlayout?view=netframework-4.8),
  o segundo serve a listas. A grade nao tem filhos a organizar nem lista. Ja sao
  usados onde cabem (`TelaDeCadastro`, `TelaDeLog`)
- **buffer manual**: "For most applications, the default double buffering provided
  by the .NET Framework will provide the best results."
  ([Microsoft](https://learn.microsoft.com/en-us/dotnet/desktop/winforms/advanced/how-to-reduce-graphics-flicker-with-double-buffering-for-forms-and-controls)) [fonte]
- **telas registradas no container**: ver 4.3
- **MVVM com data binding**: nao ha binding no app, e a grade e desenhada a mao
- **NetAnalyzers 10.0.2xx em diante e 11**: feitos para Roslyn mais novo que o 4.14
  [inferencia]. O 10.0.1xx talvez carregue; nao confirmado

## 8. Perguntar ao Iago

1. **Gravacao no clique da grade.** Hoje cada clique grava em disco na hora. Isso
   garante que a mudanca sobrevive a queda de energia e que, se a gravacao falhar, a
   tela mostra o estado anterior (teste `FalhaAoGravarMostraMensagemEMantemOEstado`).
   Adiar deixaria o clique mais rapido num HD antigo, com o risco de perder a ultima
   mudanca. Sugestao: manter, e so perguntar se a medicao mostrar que pesa

## 9. Nao confirmado

- quanto tempo levam o desenho, a gravacao e a leitura da pasta de sons
- se os tres analisadores carregam sem aviso no SDK 9.0.321
- quantos avisos cada regra gera neste codigo
- se a repintura parcial sai identica a completa, no Windows 11 e no 7
- pagina oficial do CS9057: nao encontrei
