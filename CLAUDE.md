# PadelAlarm

## OBRIGATORIO AO RETOMAR A v3

Antes de seguir para a B4, ler `ORDEM-DE-SERVICO-v3-ADENDO.md` na raiz.
Ele acrescenta os itens 10 a 13 a MESMA v3, muda a ordem das levas,
define zonas de arquivo com dono exclusivo e traz uma regra critica de
commit (nunca `git add -A`, `git add .` nem `git commit -a` enquanto
houver trabalho de outro agente sem commit na pasta). Tambem manda
disparar os agentes `release` e `documentacao` em paralelo, assim que a
B3 for retomada. O adendo substitui o fechamento do documento original.
A instrucao que o Iago deixou por escrito para a retomada esta em
`docs/v3/LEIA-AO-RETOMAR.md`.

(Bloco colocado pelo Iago em 29/12/2026. Remover quando a v3 terminar.)

App desktop Windows que toca um bip avisando o fim do horario das quadras de
padel de um clube, abaixando a musica automaticamente. Escopo fechado. Este
arquivo e a fonte da verdade: nao mude nada daqui sem o Iago aprovar.

Outros documentos:

- `docs/funcionamento.md`: tela por tela, o que o app faz hoje
- `docs/testes.md`: como testar, validacao manual e o que esta em aberto
- `docs/pesquisa.md`: referencias de audio, Windows 7 e watchdog
- `MAPA.md`: de assunto para arquivo e metodo
- `docs/v3/liberar-versao.md`: como lancar uma versao e atualizar o PC do clube

## 1. Problema

Sem o app nao existe aviso nenhum. O horario acaba e quem esta esperando do lado de
fora conversa com quem esta jogando ("ja ta acabando, ja to indo"). Quando nao
tem proximo horario marcado, fica por conta de quem esta na copa e do
organizador do clube.

## 2. O clube

- 3 quadras, as 3 viram no mesmo horario: uma grade unica serve o complexo
  inteiro, um bip so para todas
- horarios de 1h15 em 1h15
- de manha e de tarde ate as 17h sao aulas, com os professores coordenando os
  horarios entre si; nesses periodos muitas vezes nao precisa do bip antecipado

## 3. Ambiente

### PC do clube (producao)

- Windows 7, nao vai ser atualizado
- musica tocada pelo YouTube dentro do Chrome
- saida por cabo P2 atras do monitor Bematech, indo para o amplificador
- amplificador Hayonik MS-4000, multi-setor (SETOR 1 a 4), entrada em LINE;
  painel tem VOLUME MIC, VOLUME AUX/USB, VOLUME MASTER, MIC 1 e 2 e GONGO
- no mesmo PC roda o Gripo (gestao.gripo.com.br), sistema de gestao do clube
- instalacao pelo .zip da versao, baixado do GitHub ou levado em pendrive. Exe,
  config.json, /sons e /logs ficam juntos; C:\PadelAlarm\ e a pasta recomendada

### Maquina de desenvolvimento (verificado em 27/12/2026)

- Windows 11, PC desktop
- repositorio local: C:\Users\Iago\repos\alamrPadel
- .NET SDK 9.0.321 instalado
- .NET Framework Developer Pack 4.8.1 instalado, mas 4.8.1 NAO roda no Windows 7
- git 2.55, node 26
- SEM Visual Studio: WinForms escrito 100% em codigo, sem designer, sem .resx
  visual, sem .Designer.cs gerado por ferramenta
- build e teste por linha de comando: dotnet build / dotnet test

### Consequencia pratica do targeting pack

Como so existe o Developer Pack 4.8.1 na maquina e o alvo e Windows 7, o projeto
PadelAlarm.Desktop (net48) deve trazer as reference assemblies pelo NuGet:

```xml
<PackageReference Include="Microsoft.NETFramework.ReferenceAssemblies.net48"
                  Version="1.0.3" PrivateAssets="all" />
```

Sem isso o build quebra com "could not resolve mscorlib".

## 4. Estrategia de audio

- o Hayonik fica sempre no maximo e o YouTube no site em 100%; quem regula a
  musica e a barrinha do app, que controla a sessao de audio do Chrome
- na hora do bip: derruba a sessao do Chrome a 0 (ou o minimo) e toca o bip a
  100% da sessao do app
- o app NAO mexe no volume master do Windows; o teto e o que estiver no Hayonik
- o bip toca sempre que estiver configurado, com musica ou sem musica
- fade out de 400 ms, fade in de 1,2 s
- cabo P2 e analogico e nao transporta comando de volume: por isso tudo e por
  sessao de audio do Windows (Core Audio / WASAPI por aplicativo)

### Saida de audio selecionavel (no escopo)

O Iago quer poder comprar um adaptador USB-audio ou uma caixa separada e mandar
so os bips por ela, mantendo a musica na saida atual.

- seletor de dispositivo de saida para a musica e outro para os bips
- mesmo dispositivo nos dois: mantem o ducking por software descrito acima
- dispositivos diferentes: nao mexe no volume do Chrome, so toca o bip na outra
  saida (abre caminho para o ducking por hardware na entrada MIC do Hayonik)
- a escolha fica no config.json e na tela de configuracao
- o app nao troca a saida do Chrome, que segue a padrao do Windows: o seletor da
  musica so diz onde procurar a sessao dele

## 5. Regras de negocio

Dois bips por horario, e esses sao os nomes a usar no codigo e na tela:
**pre-final de quadra** (antecipado) e **final de quadra**.

### Cascata

O valor mais especifico vence: celula, depois horario, depois padrao global.

- **Nivel 1, padrao global:** som de cada bip, cada bip ligado/desligado e
  minutagem do pre-final (padrao 10 minutos antes do fim)
- **Nivel 2, horario (linha da grade):** pode sobrescrever os dois bips e a
  minutagem. "Voltar ao padrao global", no cadastro, desfaz
- **Nivel 3, celula (horario x dia):** liga e desliga cada bip naquele dia

A configuracao geral avisa quantos horarios tem ajuste proprio e por isso nao
seguem o padrao.

### Celula e cadeado

- em cada celula, 3 checkboxes (todos os bips / so o final / so o pre-final), o
  cadeado e o menu de 3 pontinhos
- cadeado ABERTO: a alteracao e temporaria; quando o dia acaba, tudo volta com os
  bips marcados
- cadeado FECHADO: e a regra maxima. A celula travada nao muda por nenhum caminho,
  nem por "aplicar a todos", nem pelo dialogo com escopo em Sim. Guarda os bips,
  o inicio, o fim e os minutos que mostra (o som segue o padrao global) e impede
  remover o horario. Abrir o cadeado desfaz a alteracao na hora
- operacao em lote pula as travadas e diz quantas ficaram de fora

O cadeado e a peca mais importante do sistema para o Iago: de manha o pessoal
desativa o bip e ninguem avisa nem reclama.

### Desativar dia, manha ou tarde

- tres botoes no cabecalho de cada dia; clicar de novo reativa
- manha: comeca antes das 12:00. Tarde: das 12:00 ate antes das 18:00. Noite: das
  18:00 em diante, e nenhum dos botoes de periodo mexe nela. Conta o inicio do
  horario naquele dia
- temporario, e nao mexe em celula com cadeado fechado
- reativar nao religa bip desligado no proprio horario ou no padrao global; a
  mensagem avisa

### Dialogo do bip

- aberto pelos 3 pontinhos de qualquer celula: um toggle para o final, outro para
  o pre-final e os minutos do pre-final
- dois escopos, cada um Sim/Nao: todos os dias deste horario, e todos os dias e
  horarios. O segundo manda no primeiro
- com os dois em Nao, muda so aquela celula
- com escopo em Sim: e permanente (grava no horario), aplica so o que foi alterado
  no dialogo e nao mexe em celula travada

### Cadastro e horario por dia

- a lista de horarios e o MOLDE da semana, cadastrada na mao, um por vez.
  "Configurar para os dias da semana" leva o molde para segunda a domingo; sem
  isso o horario nao toca
- cada horario tem uma caixa de marcar, e o botao age so nos marcados: os 7 dias
  voltam ao molde, apagando o que tinham de proprio, menos os travados. Pergunta
  antes; se houver sobreposicao, recusa tudo
- cada dia pode ter inicio, fim e minutos proprios. Vale toda semana, com cadeado
  aberto ou fechado, ate "voltar ao molde"
- a sobreposicao e validada POR DIA, inclusive na passagem de um dia para o outro

### Modo Edicao

- o PC fica na copa: o app abre com a edicao DESLIGADA e nenhum clique muda nada.
  Nao persiste entre execucoes, e fechar a janela desliga
- ligado, o botao do topo fica amarelo e a janela ganha uma borda amarela
- o resultado de cada acao aparece em um aviso no canto, que some em 3 segundos

### Sons

- um som para o pre-final e outro para o final; toca o arquivo inteiro
- "Adicionar som" valida o arquivo e COPIA para /sons
- aceita WAV (PCM 8 ou 16 bits, mono ou estereo, 8 a 48 kHz) e MP3, ate 30 segundos
  (meio segundo de tolerancia no MP3) e 10 MB. WAV e o formato principal; MP3 e
  opcao secundaria e nao funciona em Windows 7 N/KN
- o app deve vir com 4 ou 5 sons prontos (bip simples, bip duplo, gongo, sino,
  buzzer) - ver secao 7

### Atraso e app fechado

- tolerancia de 60 segundos: bip que venceu com o PC suspenso ou com o app fechado
  ainda toca ate 1 minuto depois; passou disso, so entra no registro
- um bip nunca toca duas vezes, nem se o app cair e reabrir em seguida

### Janela e processo

- roda em segundo plano com icone na bandeja; clicar no icone abre a janela
- a versao aparece no menu da bandeja e no registro, a cada abertura
- iniciar com o Windows e escolha explicita (.cmd do pacote). Se o programa apontado
  nao existir mais, o app corrige o caminho ao abrir; nunca liga o que esta desligado
- fechar a janela (continua rodando) e "desligar programa" (encerra de verdade,
  com confirmacao) sao comandos distintos
- pausar pela bandeja funciona com o Modo Edicao desligado, mas pede confirmacao;
  retomar nao pede. A pausa nao sobrevive a reabrir o app
- a grade destaca o dia de hoje e o horario em andamento, e abre com ele no meio da
  tela
- mantem registro do que tocou e do que nao tocou, com o motivo. NAO registra
  alteracao de configuracao; nao ha auditoria

## 6. Decisoes tecnicas

- nome do app e da solution: PadelAlarm
- app desktop puro: o app nao acessa a internet, sem acesso remoto, sem custo
- versao pela tag do git (vX.Y.Z): o GitHub Actions testa e publica o .zip, com as
  notas do CHANGELOG.md; teste que falha nao publica. No clube, o atualizar.cmd
  troca so o programa
- arquivos na pasta do executavel; se ela nao aceitar gravacao, em
  %ProgramData%\PadelAlarm. Caminhos so em CaminhosDoApp
- config.json com versaoDoEsquema, o numero do formato, independente da versao do
  app. Uma migracao por salto, com backup antes e um config de exemplo de cada
  formato nos testes. Arquivo mais novo ou que nao converte nao e alterado, e sem
  ler o config o volume da musica nao vai a 100%
- textos visiveis em .resx (Textos no Desktop, Mensagens no Core), nao no codigo
- analisadores no build; aviso quebra o build
- codigo misto: termos de negocio em portugues (Horario, Quadra, Bip), termos
  tecnicos em ingles (Dictionary, string, service)
- injecao de dependencia com Microsoft.Extensions.DependencyInjection
- repository magro: interface no Core, implementacao JSON na Infrastructure.
  Sem banco e sem EF
- a antiga controller vira Service; GradeService e AgendadorService sao o coracao
- Flutter descartado (volume por aplicativo exigiria binding COM na mao)
- ASP.NET Core nao entra: o app e desktop puro
- NAudio.Wasapi fixado em 2.2.1: a linha 3 nao roda no .NET Framework
- MP3 decodificado pelo Media Foundation do Windows, sem dependencia extra
- .NET 7 em diante removeu Windows 7, .NET 10 exige Windows 10 1607+: por isso
  Framework 4.8

### Estrutura da solution

```
PadelAlarm.sln
├── PadelAlarm.Core            (netstandard2.0)
│   ├── Domain/                Horario, GradeSemanal, Bip, DiaDaSemana
│   └── Application/           GradeService, AgendadorService, interfaces
├── PadelAlarm.Infrastructure  (netstandard2.0)
│   ├── Atualizacao/           correcao do inicio automatico com o Windows
│   ├── Audio/                 NAudio + Core Audio por sessao, cadastro de sons
│   ├── Registro/              log dos bips e marcador da ultima verificacao
│   ├── Relogio/               hora do sistema
│   └── Storage/               JsonConfiguracaoRepository e migracoes
├── PadelAlarm.Desktop         (net48)
│   ├── Bandeja/               NotifyIcon e ciclo de vida
│   ├── Grade/                 a matriz de horarios x dias
│   ├── Telas/                 abas e dialogos
│   ├── Controles/, Desenho/   visual proprio
│   ├── Acessibilidade/        UI Automation da grade desenhada a mao
│   ├── Mensagens/             dialogos sem o som de alerta do Windows
│   └── Startup/               injecao de dependencia
└── PadelAlarm.Tests
```

Core e Infrastructure em netstandard2.0 migram de graca ao .NET 10; so o Desktop
fica preso ao Framework 4.8.

### Convencoes de codigo (obrigatorias)

- PascalCase para classes, metodos, propriedades e constantes
- _camelCase para campos privados; camelCase para locais e parametros
- interfaces com I na frente
- um arquivo por classe, nome do arquivo igual ao da classe
- var so quando o tipo e obvio na linha
- chaves sempre em linha nova, mesmo em if de uma linha
- comentario so para explicar o porque, nunca o obvio
- nada de abreviacao: configuracao, nao cfg
- nenhuma classe passa de cerca de 300 linhas; passou, divida por responsabilidade
- mudou algo de lugar, atualize o MAPA.md

## 7. Estado e proximos passos

Pronto: o que as secoes 4 e 5 descrevem, o pacote (.zip, atualizar.cmd e inicio
com o Windows) e o bloqueio de segunda copia.

Falta:

- sons de exemplo: hoje ha 2, bip simples e bip duplo
- watchdog: reabrir sozinho se alguem fechar, sem desfazer o "desligar programa"
- impedir a segunda copia tambem em outro usuario do Windows ou outra pasta, quando
  a pasta do programa aceita gravacao
- teste no PC do clube (roteiro em `docs/testes.md`)

### Como o projeto muda

1. o Iago manda um pacote de mudancas
2. o pacote e implementado e testado
3. se o Iago aceitar, o CLAUDE.md e os arquivos de docs/ sao REESCRITOS para
   descrever o app como ele ficou. Nada de "v2", "atualizacao" ou lista de
   mudancas neles: o historico fica no git

Agentes por camada, em .claude/agents: `core` vem antes, porque define as
interfaces; `audio`, `persistencia` e `agendador` podem rodar em paralelo; depois
`ui`; por fim `revisor`, `testes` e `qa-app` em paralelo. `pesquisa` a qualquer
momento. Ao fim de cada etapa, mostre uma tabela: agente | o que entregou |
arquivos | commit.

## 8. Regras para todos os agentes

- nenhum agente muda o escopo; divergencia vira pergunta para o Iago
- nenhum agente cria usuario/senha (ficou para versao posterior)
- nada de API que nao exista no .NET Framework 4.8 / Windows 7
- cada agente faz o proprio commit, mensagem comecando pelo nome do agente:
  `core: entidades e cascata dos 3 niveis`
- git e so local nesta fase; o repositorio privado no GitHub entra depois

## 9. Fora do escopo

- Gripo: nao e dele, e do clube. A grade fica 100% manual
- usuario e senha: versao posterior. Quando entrar, sem senha ficam os 3
  checkboxes do dia, a barrinha de volume e pausar/retomar; com senha ficam o
  cadastro da grade, o padrao global e o cadeado
- acesso remoto, celular, nuvem: nao precisa
