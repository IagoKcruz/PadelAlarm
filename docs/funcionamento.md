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
  Ligado, uma faixa amarela aparece em todas as abas. Fechar a janela desliga
- **Fechar no X:** a janela some e o app continua rodando perto do relogio

Icone na bandeja: clique abre a janela; botao direito mostra "Abrir", "Pausar os
bips" (pede confirmacao) ou "Retomar os bips", e "Desligar programa" (pede
confirmacao e encerra).

## Aba Grade

Horarios nas linhas, segunda a domingo nas colunas.

- **Agora:** o dia de hoje fica verde no cabecalho. O horario em andamento fica com
  o rotulo verde escrito "AGORA", a linha verde e um contorno forte na celula de
  hoje. Ao abrir a janela, a grade rola ate ele ficar no meio; no intervalo entre
  horarios, ate o proximo. Durante o uso a rolagem nao mexe sozinha
- **Checkboxes:** Todos, Final e Pre-final. Marcado, toca
- **Cadeado aberto:** a mudanca vale ate o dia acabar. Celula azul, "so 1 dia"
- **Cadeado fechado:** fica como esta, toda semana, ate ser aberto. Celula laranja,
  "Fechado". Abrir desfaz a mudanca na hora
- **Desativar dia, manha, tarde:** desliga o bloco ate o dia acabar, menos as
  celulas com cadeado fechado, e a tela diz quantas ficaram de fora. Clicar de novo
  reativa. Manha e antes das 12:00, tarde e das 12:00 ate antes das 18:00
- **Faixa violeta:** aquele dia tem horario ou minutos proprios

### 3 pontinhos da celula

| Opcao | O que faz |
|---|---|
| Mudar inicio e fim so neste dia | vale toda semana, ate "Voltar ao molde". Recusa se bater com outro horario do dia |
| Configurar os bips e os minutos | abre o dialogo do bip |
| Voltar ao molde | desfaz horario e minutos proprios; nao mexe nos bips ligados e desligados |

### Dialogo do bip

Liga e desliga o final e o pre-final, e muda os minutos. Antes de salvar, mostra o
que sera aplicado e onde:

| Todos os dias deste horario | Todos os dias e horarios | Muda |
|---|---|---|
| Nao | Nao | so aquela celula |
| Sim | Nao | a linha inteira |
| qualquer | Sim | a grade inteira |

Com "Sim", passa por cima do cadeado, fica gravado e aplica so o que foi mudado no
dialogo. Se nada foi mudado, copia os valores da celula.

## Aba Cadastro de horarios

A lista e o molde da semana.

- **Adicionar horario:** ja sugere o proximo periodo, com a duracao do anterior
- **Configurar para os dias da semana:** leva os horarios para segunda a domingo.
  Ate clicar, o horario novo nao toca, e a tela avisa. Nao mexe no que ja existe
- em cada horario: alterar, "Voltar ao padrao global" e remover. A linha mostra os
  bips e quais dias sao diferentes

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

Um dia por vez: o que tocou, o que nao tocou e por que, e falhas tecnicas. Mudanca
de configuracao nao entra.

## Aba Regras

As regras acima escritas para quem usa o app no clube.

## Arquivos

Tudo ao lado do executavel (no clube, `C:\PadelAlarm\`):

| Arquivo | Conteudo |
|---|---|
| `config.json` | grade, padrao global, cadeados, sons, volume e saidas. Legivel a mao |
| `config.json.v1` | copia do arquivo no formato antigo, guardada na conversao |
| `config.json.bak` | arquivo com defeito que o app guardou antes de recomecar com a grade vazia. Um aviso amarelo diz isso ate os horarios voltarem |
| `sons\` | os sons disponiveis nos seletores |
| `logs\bips-AAAA-MM-DD.txt` | o registro de cada dia |
| `logs\ultima-verificacao.txt` | ate quando os bips foram conferidos; pode ser apagado |

O `config.json` e gravado a cada mudanca, em arquivo temporario que depois troca de
lugar, para uma queda de energia nao estragar a grade.
