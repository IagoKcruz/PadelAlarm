# Parecer sobre a pesquisa da v3

**VEREDITO (a), MVP Passive View: APROVADO para tres telas.**
Ordem: `TelaDeGrade`, `DialogoDeHorario`, `TelaDeConfiguracaoGlobal`.

**VEREDITO (b), desempenho do 4.3: APROVADO, com condicoes.** Cinco mudancas, uma por
commit. Vale mesmo que o MVP pare no meio.

- **Motivo de (a):** as tres telas somam 331 linhas de decisao misturadas ao visual
- **Motivo de (b):** cada clique repinta 100% da grade, cerca de 30 ms, e "aplicar a todos"
  gasta 58 ms em uma aba escondida
- **Risco ao visual:** existe em duas mudancas de (b), a D4 e a D5. Pelo item 4.2 da ordem,
  com risco apontado **o Iago precisa responder antes dessas duas**. As outras seguem
- **Antes de tudo:** o modo `comparar` de hoje **nao ve erro de repintura parcial**. Ver
  secao 3

Data: 29/12/2026. Li fontes, codigo, auditoria e o codigo do medidor. Nao compilei, nao medi
e nao abri nada em Windows 7. Linhas citadas sao de antes da v3.

## 1. (a) MVP Passive View

### Regua

A ordem nao diz quanto e "muita logica". Usei: **pelo menos 40 linhas de decisao e 40% de
decisao**. O corte e escolha minha, e a contagem da auditoria foi feita a mao. A
`DialogoDeHorario` e a que passa com menos folga.

| Tela | Decisao | % | Entra? |
|---|---:|---:|---|
| `TelaDeGrade` | 112 | 74% | **1a**, piloto |
| `DialogoDeHorario` | 49 | 52% | **2a**, pequena |
| `TelaDeConfiguracaoGlobal` | 170 | 47% | **3a**, a de maior ganho e maior risco |
| `JanelaPrincipal` | 71 | 25% | nao: a maior parte e montagem da janela |
| `TelaDeCadastro` | 24 | 26% | nao hoje; recontar depois do item 2 |
| `DialogoDoBip` | 23 | 25% | nao: parte da decisao ja esta em classe propria |
| `TelaDeLog`, `TelaDeRegras` | 6 e 0 | 12% e 0% | nao |
| `MatrizDaGrade` | 11 | 2% | nao: e desenho |

`TelaBase` (21 linhas) so muda no que os presenters precisarem de `Tentar` e `SeEditando`.

**Os itens 2, 3, 6 e 8 mudam essas telas antes.** O `tecnologias` reconta as tres e a
`TelaDeCadastro` ao comecar, com a mesma regua:

- quem ficar abaixo sai; a `TelaDeCadastro` entra por ultimo se passar
- a recontagem fica registrada em `docs/v3/desempenho.md`
- para o `novidades`: fazer a selecao, a contagem e a confirmacao do item 2 ja em classe sem
  janela evita refazer depois

### Condicoes de aceite de cada tela

1. um commit por tela
2. `comparar` com 0 pixel de diferenca (linha de base na secao 3)
3. presenter com teste **sem janela e sem thread STA**, cobrindo cada decisao que saiu da tela
4. os testes atuais da tela passam sem mudar o que conferem
5. roteiros do `qa-app` com o mesmo resultado
6. nenhuma medida relativa piora mais de 10%

### Cuidados

- **`TelaDeGrade`:** levar tambem `VoltarAoMolde`, `AbrirHorarioDoDia` e `AbrirDialogoDoBip`,
  que a pesquisa esqueceu. As linhas vao para a view de uma vez, nunca celula a celula
- **`DialogoDeHorario`:** manter a validacao a cada mudanca de hora e o dialogo aberto depois
  de "Adicionar"
- **`TelaDeConfiguracaoGlobal`:** manter a gravacao adiada, a volta do volume se a gravacao
  falhar, a trava `_atualizando` e a volta a thread da tela depois de cada `await`
- as telas continuam fora do container, com fabrica explicita
- **se o piloto nao cumprir as condicoes, parar o MVP ali** e registrar o motivo

## 2. (b) Desempenho

Situacao medida, em tempo relativo: checkbox 1,75; mouse 1,5; atualizacao sem mudanca 1,6;
"aplicar a todos" pelo servico 4,5 a 4,7. Todas pintam 100% da area.

| | Mudanca | Risco ao visual | Aceite proprio |
|---|---|---|---|
| D1 | **Mouse:** repintar so quando muda o realce, que so existe no menu e nos botoes do cabecalho, com a edicao ligada | baixo | medida do mouse, de um checkbox a outro: **0 pinturas**; as 4 imagens `grade-mouse-*` iguais |
| D2 | **Calcular uma vez:** geometria, topos das linhas e estados do cabecalho | baixo | igual depois de rolar, redimensionar, trocar fonte e mudar dados |
| D3 | **Reaproveitar pinceis e canetas** | baixo | objetos GDI estaveis depois de 200 pinturas; nada estatico dividido entre threads |
| D4 | **Repintura por regiao:** `Mostrar` compara o antes e o depois, e `OnPaint` respeita o recorte | **medio** | parcial igual a completa; checkbox, cadeado, manha e dia com **area pintada de ate 25%**; atualizacao sem mudanca com **0 pinturas** |
| D5 | **So a aba visivel e atualizada;** a escondida fica marcada e atualiza antes de aparecer | **medio** | "aplicar a todos" cai mais de 10%; aba Cadastro aberta depois igual a de um app recem-aberto |

O limite de 25% e meu: uma coluna de dia ocupa cerca de um setimo da largura, com folga.

**Aceite comum:** 0 pixel de diferenca, no maximo 1 pintura por acao, nenhuma medida relativa
mais de 10% pior e testes verdes. D2 e D3 podem nao mostrar ganho acima do ruido; entram porque
o 4.3 pede, desde que nada piore.

### Cuidados da D4

- **um `Invalidate` por mudanca**, com o retangulo que une tudo o que mudou. Um por celula
  aumentaria a contagem de chamadas, que a ordem proibe piorar
- comparar **tudo o que a celula desenha**: cadeado, alteracao temporaria, bips, minutos,
  horario e excecao. Um campo esquecido deixa a celula velha na tela
- incluir o cabecalho do dia e o alvo que estava com realce
- folga de 2 pixels: a borda do horario em andamento pode passar da celula [inferencia]
- repintar tudo se mudar o horario em andamento, o dia de hoje, a quantidade ou a altura das
  linhas, a rolagem, o tamanho, a fonte ou o Modo Edicao
- manter a referencia de `Alvos` quando nada muda, por causa do leitor de tela

### Cuidados da D5

- hoje `MostrarTela` mostra a aba antes de prepara-la: inverter para a que estiver marcada
- o custo da aba Cadastro passa para a hora de abri-la. O medidor nao mede isso; anotar em
  `docs/v3/desempenho.md`
- a marcacao dos horarios do item 2 nao pode se perder

### Fica de fora

- **Gravacao em disco no clique:** continua imediata, por decisao do orquestrador. Custa cerca
  de 10 ms e protege a ultima mudanca em queda de energia
- **Montar so a celula alterada:** regra, dados e avisos somam cerca de 1 ms. Nao compensa
- **Guardar a lista de sons:** essa leitura nao foi medida. So com numero que justifique
- **Rolagem:** muda a tela toda, continua em 100%

## 3. O comparador precisa ser completado antes

1. **Repintura parcial.** `Fotografar`, em `Capturas.cs`, chama `Refresh()` e `DrawToBitmap`:
   a imagem e sempre de uma pintura completa. Uma sobra na tela passaria como igual. **Criar
   um modo novo antes da D4**, para cada acao:
   - guardar a imagem completa de antes e a regiao invalidada pela acao
   - pintar em outra imagem com esse recorte e copiar **so a regiao** sobre a de antes. Pintar
     direto por cima daria erro falso, porque o texto nao obedece ao recorte
   - comparar com a pintura completa de depois
   - cobrir checkbox, cadeado, manha, dia, dialogo, realce do mouse, celula vizinha a do
     horario em andamento, linha cortada pela rolagem e virada de horario
   - provar que o modo funciona: com um campo tirado de proposito da comparacao, ele tem de
     acusar
2. **Aba escondida.** Falta uma imagem da aba Cadastro aberta depois de "aplicar a todos" na
   grade. Criar antes da D5
3. **Linha de base nova.** `capturas-base` e de antes da v3, e os itens 2, 3 e 6 mudam a tela
   de proposito. Gerar outra no commit aprovado do `novidades`, conferida pelo `qa-app`
4. **Tempos.** Medir o commit original, o anterior ao `tecnologias` e o final na mesma sessao,
   pela coluna Relativo
5. **Lugar.** O medidor esta em pasta temporaria e, segundo a auditoria, ainda nao rodou contra
   a v3. Copiar para `tools/` antes de depender dele

As imagens so valem nesta maquina e nesta escala. O Windows 7 do clube continua sem
verificacao: conferir a grade a olho na instalacao.

## 4. Ordem de execucao

1. completar o comparador e gerar a linha de base
2. D1, D2 e D3
3. D4 e D5, **depois da resposta do Iago**
4. MVP: `TelaDeGrade`, `DialogoDeHorario`, `TelaDeConfiguracaoGlobal`

Se a resposta demorar, o MVP pode passar na frente da D4 e da D5.

## 5. Conferencia da pesquisa

### Fontes que dizem o que o relatorio diz

| Fonte | Sustenta |
|---|---|
| Control.Invalidate | sem parametro, invalida a area toda; existe no net48 |
| MSDN Magazine, mar/2006 | area no `Invalidate`, `Paint` leve, cache de pincel, limite de 200 controles |
| BeginPaint; Update region | recorte pela regiao invalida; mudancas acumuladas |
| TextFormatFlags | `PreserveGraphicsClipping` |
| Double buffering; SuspendLayout | descartes da secao 7 |
| Russinovich | 10.000 objetos USER por processo |
| Fowler, Passive View e Supervising Controller (*) | escolha do padrao |
| DI guidelines | fabrica no lugar de `IDisposable` transitorio |
| Code analysis overview; CA2000; CA2007; CA2213; IDE0005 | secoes 5.2 e 5.3 |
| Versoes do Roslyn; versoes do SDK | 4.14 e VS 17.14; fim do 9.0.3xx |
| NuGet dos tres analisadores (*) | as tres versoes existem |
| csproj do Sonar; S110; issue do CS9057; changelog do Roslynator, em parte (*) | secoes 5 e 6 |

(*) lida por ferramenta que resume a pagina.

**Nao conferidas:** CA1031, CA1303, S107 e S1172. Nenhuma sustenta os vereditos.

### Ressalvas

1. **So a aba visivel:** o artigo fala da abertura. Usar nas atualizacoes seguintes era
   inferencia; quem sustenta a D5 e a medicao da auditoria
2. **`ClipRectangle`:** o artigo avisa que a tecnica "frequently requires careful calculations
   (such as if scrolling or scaling is involved)", e o relatorio nao cita isso
3. **"Unica estavel da linha 9"** (NetAnalyzers 9.0.0): nao confirmado
4. **SDK 9.0.3xx:** o suporte acabou em nov/2026, ja passou. Nao afeta o app no clube
5. **`JanelaPrincipal.Atualizar` nao roda a cada bip**, ao contrario do relatorio: `AoTocarBip`
   atualiza so estado, grade e registro

### net48 e Windows 7

Tudo o que foi aprovado vale: sao APIs do WinForms presentes no net48 e padroes de codigo, sem
pacote novo. `DependencyInjection` 8.0.1 atende .NET Framework 4.6.2 em diante. Os analisadores
so rodam no build.

O .NET Framework 4.8 pode ser instalado no **Windows 7 SP1**
([requisitos](https://learn.microsoft.com/en-us/dotnet/framework/get-started/system-requirements)).
Falta confirmar que o PC do clube tem o SP1.
