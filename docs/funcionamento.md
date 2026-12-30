# Como o PadelAlarm funciona

O PadelAlarm fica aberto no PC do clube e toca um bip quando o horario das quadras
esta acabando. As regras de negocio estao resumidas no CLAUDE.md, secao 5; aqui
esta o que se ve e o que acontece em cada tela.

## O que acontece na hora do bip

1. o app confere o relogio a cada segundo
2. na hora do pre-final (padrao: 10 minutos antes) e na hora do final, a musica do
   Chrome abaixa em 400 ms, o som toca inteiro e a musica volta em 1,2 s
3. o que tocou vai para o Registro de bips

Se o bip e a musica saem por dispositivos diferentes, a musica nao abaixa. Se nao
houver musica, o bip toca do mesmo jeito. O volume geral do Windows nunca muda.

Atraso:

| Situacao | O que acontece |
|---|---|
| PC suspenso ou app fechado, voltou ate 1 minuto depois da hora | toca, atrasado |
| voltou depois disso | nao toca; o registro diz o motivo |
| app fechado por mais de 24 horas | o registro lista so as ultimas 24 horas |
| app caiu logo depois do bip e reabriu | o bip nao se repete |
| bips pausados | nao toca; o registro diz que estava pausado |

O pre-final tambem nao toca quando os minutos nao cabem na duracao do horario. A
tela avisa.

## Janela

- **Topo:** abas, situacao ("Rodando" ou "PAUSADO"), "Pausar os bips" e "Modo
  Edicao". Avisos de algo que impede um bip de tocar aparecem logo abaixo
- **Modo Edicao:** o app abre com ele desligado, e assim nenhum clique muda nada.
  Ligado, o botao do topo fica amarelo ("Desligar Modo Edicao") e a janela ganha uma
  borda amarela dos lados e embaixo. Fechar a janela desliga
- **Aviso rapido:** depois de uma acao na grade ou no cadastro, um aviso no canto
  inferior direito diz o que mudou. Some em 3 segundos; clicar nele tambem fecha.
  Ligar ou desligar o Modo Edicao so esconde o que estiver na tela
- **Fechar no X:** a janela some e o app continua rodando perto do relogio

Icone na bandeja: clique abre a janela; botao direito mostra "Abrir (versao ...)",
com o numero da versao instalada, "Pausar os bips" (pede confirmacao) ou "Retomar os
bips", e "Desligar programa" (pede confirmacao e encerra). O numero da versao tambem
vai para o Registro de bips a cada abertura.

## Cadeado

O cadeado e a regra mais forte do app. Celula com cadeado fechado nao muda por
nenhum caminho: nem clique, nem dialogo, nem "aplicar a todos", nem os botoes de
desativar, nem a virada do dia, nem a replicacao, nem mudar o horario ou a
configuracao geral.

Ela guarda os bips ligados e desligados, o inicio, o fim e os minutos do pre-final.
So o som continua seguindo a configuracao geral.

Para mudar, abra o cadeado. A celula volta na hora a seguir o horario, e o que ela
guardava se perde. Se outro horario ja ocupou o lugar dela naquele dia, o app recusa
a abertura e diz qual e.

## Aba Grade

Horarios nas linhas, segunda a domingo nas colunas.

- **Agora:** o dia de hoje fica verde no cabecalho. O horario em andamento fica com
  o rotulo verde escrito "AGORA", a linha verde e um contorno forte na celula de
  hoje. Ao abrir a janela, a grade rola ate ele ficar no meio; no intervalo entre
  horarios, ate o proximo. Durante o uso a rolagem nao mexe sozinha
- **Checkboxes:** Todos, Final e Pre-final. Marcado, toca
- **Cadeado aberto:** a mudanca nos checkboxes vale ate o dia acabar. Celula azul,
  "so 1 dia"
- **Cadeado fechado:** fica como esta, toda semana, ate ser aberto. Celula laranja,
  "Fechado". Clicar nos checkboxes dela mostra que e preciso abrir o cadeado
- **Desativar dia, manha, tarde:** desliga o bloco ate o dia acabar, menos as
  celulas com cadeado fechado, e o aviso diz quantas ficaram de fora. Clicar de novo
  reativa. Manha e antes das 12:00, tarde e das 12:00 ate antes das 18:00
- **Faixa violeta:** aquele dia tem horario ou minutos proprios

### 3 pontinhos da celula

| Opcao | O que faz |
|---|---|
| Mudar inicio e fim so neste dia | vale toda semana, ate "Voltar ao molde". Recusa se bater com outro horario do dia |
| Configurar os bips e os minutos | abre o dialogo do bip |
| Voltar ao molde | desfaz horario e minutos proprios; nao mexe nos bips ligados e desligados |

Na celula travada, mudar o horario e voltar ao molde sao recusados.

### Dialogo do bip

Liga e desliga o final e o pre-final, e muda os minutos. Antes de salvar, mostra o
que sera aplicado, onde, e quantas celulas travadas nao serao alteradas:

| Todos os dias deste horario | Todos os dias e horarios | Muda |
|---|---|---|
| Nao | Nao | so aquela celula |
| Sim | Nao | a linha inteira, menos as travadas |
| qualquer | Sim | a grade inteira, menos as travadas |

- com os dois em "Nao", os bips ligados e desligados valem ate o dia acabar e os
  minutos valem toda semana, ate "Voltar ao molde". Em celula travada nada muda
- com "Sim", a mudanca e permanente, gravada no horario, e aplica so o que foi mudado
  no dialogo. Se nada foi mudado, copia os valores da celula
- se todas as celulas do alcance estiverem travadas, o app avisa que nada mudou

## Aba Cadastro de horarios

A lista e o molde da semana.

- **Adicionar horario:** ja sugere o proximo periodo, com a duracao do anterior
- **Caixa de marcar em cada linha:** diz quais horarios vao para a semana. Vem
  marcada so no horario que ainda nao foi para todos os dias. Desligar o Modo Edicao
  volta as marcas ao inicial
- **Configurar para os dias da semana (N):** age so nos marcados, e fica apagado sem
  nenhum. Antes, pergunta dizendo quantos horarios e dias serao afetados e quantas
  celulas travadas ficam de fora
  - cada dia livre volta a ser igual ao molde: o que ele tinha de proprio (inicio,
    fim, minutos e bips ligados ou desligados) e apagado
  - horario nao marcado e celula travada ficam como estao
  - se em algum dia o lugar do molde estiver ocupado, recusa tudo e nada muda
  - horario novo so toca depois disto, e a tela avisa
- **Alterar:** muda o molde. Dias com horario proprio ou cadeado fechado continuam
  como estao
- **Voltar ao padrao global:** o horario volta a seguir a configuracao geral;
  celulas travadas nao mudam
- **Remover:** recusado enquanto algum dia do horario estiver com cadeado fechado

Cada linha mostra os bips e quais dias sao diferentes.

## Aba Configuracao geral

Tudo e salvo sozinho.

- **Pre-final e Final de quadra:** ligar, minutos, som e "Testar som" (toca de
  verdade, abaixando a musica). Se algum horario tem ajuste proprio e nao segue
  estes valores, a tela diz quantos
- **Seus sons:** "Adicionar som" confere o arquivo e copia para a pasta `sons`,
  entao o pendrive pode sair. Se o nome ja existir, pergunta se substitui ou guarda
  com outro nome. Recusa sempre com o motivo

  | | WAV | MP3 |
  |---|---|---|
  | Duracao | ate 30 s | ate 30,5 s |
  | Tamanho | ate 10 MB | ate 10 MB |
  | Formato | PCM 8 ou 16 bits, mono ou estereo, 8 a 48 kHz | o que o Windows decodificar |

  WAV funciona em qualquer Windows. MP3 nao funciona no Windows 7 N ou KN
- **Volume da musica:** controla so o Chrome
- **Saidas de som:** onde o Chrome esta tocando e por onde saem os bips. Escolher a
  saida da musica nao muda a musica de lugar

## Aba Registro de bips

Um dia por vez: o que tocou, o que nao tocou e por que, avisos e falhas tecnicas.
Mudanca de configuracao nao entra.

## Aba Regras

As regras acima escritas para quem usa o app no clube.

## Abrir e fechar o programa

- **Abrir junto com o Windows:** liga com "Iniciar com o Windows.cmd" e desliga com
  "Nao iniciar com o Windows.cmd". Se a pasta mudar de lugar, basta abrir o programa
  uma vez pela pasta nova: ele corrige sozinho e anota no registro. So corrige quando
  o programa apontado nao existe mais, e nunca liga o que estava desligado
- **Abrir duas vezes:** no mesmo usuario e na mesma pasta, a segunda so mostra a
  janela da primeira. De outro usuario do Windows ou de outra pasta, o app so barra
  quando as duas usariam a grade em `C:\ProgramData\PadelAlarm`

## Arquivos

Ficam na pasta do programa, seja ela qual for. No clube, a pasta recomendada e
`C:\PadelAlarm\`.

| Arquivo | Conteudo |
|---|---|
| `config.json` | grade, padrao global, cadeados, sons, volume e saidas. Legivel a mao |
| `config.v2.bak.json` | copia feita antes de converter o formato antigo; o numero e o do formato. Ficam as 3 mais recentes |
| `config.json.bak` | arquivo com defeito que o app guardou antes de recomecar com a grade vazia (os seguintes ganham `.1`, `.2`) |
| `config.antes-de-atualizar-1.json` | copia da grade feita pelo `atualizar.cmd` |
| `sons\` | os sons disponiveis nos seletores |
| `logs\bips-AAAA-MM-DD.txt` | o registro de cada dia |
| `logs\ultima-verificacao.txt` | ate quando os bips foram conferidos; pode ser apagado |

**Se o Windows nao deixar gravar na pasta do programa** (caso de Program Files), a
grade, os sons e o registro ficam em `C:\ProgramData\PadelAlarm`. A grade da pasta do
programa e copiada para la so na primeira vez. O Registro de bips diz qual pasta esta
em uso, e um aviso aparece quando ha duas grades diferentes ou quando a grade sumiu.

O `config.json` e gravado a cada mudanca, em arquivo temporario que depois troca de
lugar, para uma queda de energia nao estragar a grade.

### Quando o config.json tem problema

O formato do arquivo tem um numero proprio (`versaoDoEsquema`), que nao e a versao do
programa.

| Situacao | O que acontece |
|---|---|
| formato antigo | guarda a copia, converte sozinho e anota no registro |
| formato mais novo que o programa, ou que nao converte | avisa, nenhum bip toca, o arquivo nao e alterado e nada e gravado |
| arquivo com defeito | vira `config.json.bak` e o app comeca com a grade vazia, com aviso amarelo |
| arquivo preso por outro programa | avisa para desligar e abrir de novo |

Nos tres ultimos casos o app nao sabe o volume escolhido e **nao leva a musica a
100%**: ela fica como esta. So se o Chrome estiver mudo ou quase (ate 5%), vai para
30%. Com o Chrome fechado, nada muda.

## Atualizar

O `atualizar.cmd`, que vem no `.zip` da versao nova, troca so o programa: grade,
cadeados, sons e registro ficam como estao. O passo a passo esta em
`docs/v3/liberar-versao.md`. O programa nao acessa a internet.
