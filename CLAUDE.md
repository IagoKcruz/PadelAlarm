# PadelAlarm

App desktop Windows que toca um bip avisando o fim do horario das quadras de
padel de um clube, abaixando a musica automaticamente. Escopo fechado. Este
arquivo e a fonte da verdade: nao mude nada daqui sem o Iago aprovar.

## 1. Problema

Hoje nao existe aviso nenhum. O horario acaba e quem esta esperando do lado de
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
- instalacao por pendrive, arquivos em C:\PadelAlarm\ (exe, config.json, /sons,
  /logs tudo junto)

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

## 5. Regras de negocio

Dois bips por horario, e esses sao os nomes a usar no codigo e na tela:
**pre-final de quadra** (antecipado) e **final de quadra**.

### Nivel 1 - padrao global

- som do bip pre-final e som do bip final
- bip pre-final ligado/desligado, bip final ligado/desligado
- minutagem do pre-final, padrao 10 minutos antes do fim

### Nivel 2 - horario (linha da grade)

- cada horario pode sobrescrever o padrao global
- acesso por menu de 3 pontinhos no horario, abrindo as configuracoes daquele
  horario (tempo do bip pre-final) com a opcao "aplicar em todos: sim/nao"
- vale tanto para desligar o bip pre-final quanto para mudar a minutagem
- "aplicar em todos" IGNORA o cadeado: aplica mesmo nas celulas bloqueadas

### Nivel 3 - celula (horario x dia da semana)

- a tela tem lista de horarios e calendario de segunda a domingo; da para
  configurar pelos dois
- em cada cruzamento, 3 checkboxes: desmarcar todos os bips / desmarcar so o
  final / desmarcar so o pre-final
- ao lado, um icone de cadeado
- SEM cadeado: alteracao temporaria, quando o dia acaba tudo retoma do zero com
  todos os bips marcados
- COM cadeado fechado: nao volta sozinho, so quando ele clicar no cadeado de novo
- da para desativar um dia inteiro clicando na coluna do dia (ex.: segunda,
  terca e quarta de um campeonato)

O cadeado e a peca mais importante do sistema para o Iago: de manha o pessoal
desativa o bip e ninguem avisa nem reclama.

### Cadastro da grade

- grade base cadastrada na mao, um horario por vez (ex.: 06:00-07:15,
  07:15-08:30), uma vez so
- depois um botao "configurar para os dias da semana" replica a grade para
  segunda a domingo
- a lista de horarios e o MOLDE da grade da semana. Cada dia pode ter o horario
  alterado individualmente (regra nova em 27/12/2026, substitui a antiga "por
  dia nunca muda horario")
- a validacao de sobreposicao vale POR DIA: um horario alterado num dia nao pode
  ficar em cima de outro horario do mesmo dia

### Sons

- seletor de som para o pre-final e outro para o final, para testar sem depender
  de desenvolvimento
- os sons sao arquivos que ele coloca; toca o arquivo inteiro, sem configuracao
  de duracao nem de repeticoes
- o app vem com 4 ou 5 sons prontos (bip simples, bip duplo, gongo, sino,
  buzzer); o seletor lista o que encontrar em /sons

### Janela e processo

- roda em segundo plano com icone na bandeja; clicando no icone abre a tela de
  configuracoes
- dois comandos distintos: fechar a janela (continua rodando) e "desligar
  programa" (encerra de verdade)
- inicia junto com o Windows e se reabre sozinho se alguem fechar
- mantem log do que tocou e quando, para ele conferir quando chegar
- o log NAO registra alteracoes de configuracao; nao ha auditoria

## 6. Decisoes tecnicas

- nome do app e da solution: PadelAlarm
- app desktop puro: nada online, sem publicacao, sem acesso remoto, sem custo
- codigo misto: termos de negocio em portugues (Horario, Quadra, Bip), termos
  tecnicos em ingles (Dictionary, string, service)
- injecao de dependencia com Microsoft.Extensions.DependencyInjection
- repository magro: interface no Core, implementacao JSON na Infrastructure.
  Sem banco e sem EF
- a antiga controller vira Service; GradeService e AgendadorService sao o coracao
- Flutter descartado (volume por aplicativo exigiria binding COM na mao)
- ASP.NET Core nao entra: o app e desktop puro
- .NET 7 em diante removeu Windows 7, .NET 10 exige Windows 10 1607+: por isso
  Framework 4.8

### Estrutura da solution

```
PadelAlarm.sln
├── PadelAlarm.Core            (netstandard2.0)
│   ├── Domain/                Horario, GradeSemanal, Bip, DiaDaSemana
│   └── Application/           GradeService, AgendadorService, interfaces
├── PadelAlarm.Infrastructure  (netstandard2.0)
│   ├── Audio/                 NAudio + Core Audio por sessao
│   ├── Storage/               JsonConfiguracaoRepository
│   └── Startup/               registro do Windows (autostart)
├── PadelAlarm.Desktop         (net48)
│   └── WinForms + NotifyIcon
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

## 7. Plano em ondas

As ondas existem por causa de dependencia real entre as partes. Nao antecipe uma
onda cujas interfaces ainda nao existem.

- **Onda 0 (paralela do inicio ao fim):** agente `pesquisa`
- **Onda 1 (sozinha):** agente `core` - solution, projetos, DI, dominio, regras,
  interfaces, testes
- **Onda 2 (3 em paralelo):** agentes `audio`, `persistencia`, `agendador`
- **Onda 3:** agente `ui`
- **Onda 4 (2 em paralelo):** agentes `revisor`, `testes`
- **Empacotamento:** build Release, pasta C:\PadelAlarm\ com sons de exemplo,
  autostart via registro do Windows, watchdog, teste no PC do clube

Ao fim de cada onda, mostre uma tabela: agente | o que entregou | arquivos |
commit.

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
- (saiu do "fora de escopo" em 27/12/2026: horario diferente em um dia
  especifico agora E suportado, ver secao 5 e secao 10)
- acesso remoto, celular, nuvem: nao precisa

## 10. Mudancas v2 (27/12/2026)

Pedidas pelo Iago depois de rodar a primeira versao. Onde houver conflito com
qualquer secao acima, esta secao vence. O detalhamento esta em
`docs/mudancas-v2.md`.

### Estrutura de telas

1. A lista de horarios (coluna "Horario" com as faixas e o texto "pre-final 10
   min antes") SAI da tela de grade e vira uma aba propria de cadastro de
   horarios, nas abas de cima
2. Os botoes "Adicionar horario" e "Configurar para os dias da semana" saem da
   tela principal e ficam so nessa aba de cadastro
3. A barra de rodape da grade (legenda do cadeado e o aviso de que fechar a
   janela nao desliga o app) sai. Esse conteudo vira uma aba de regras
4. Nova aba de regras, explicando cadeado aberto x fechado, o que e temporario e
   o que persiste, e o comportamento da bandeja

### Grade

5. Cada celula (o bloco com os 3 checkboxes e o cadeado) ganha o icone de 3
   pontinhos na vertical, para alterar aquele horario naquele dia
6. No cabecalho de cada dia, alem de "Desativar dia", dois botoes novos:
   desativar manha e desativar tarde
7. Botao "Modo Edicao" ligando e desligando a edicao da tela inteira. Desligado
   (padrao), a tela so mostra: nenhum checkbox, cadeado, 3 pontinhos ou botao de
   desativar responde a clique. E a protecao contra clique sem querer

### Audio

8. O Iago precisa poder colocar o proprio arquivo de som pela tela, nao so
   escolher entre os que ja estao em /sons. Com criterio de aceite validando o
   arquivo antes de aceitar

### Dialogo do bip

10. O dialogo do bip passa a existir em todas as celulas, com dois toggles
    (habilitar bip final de quadra e habilitar bip pre-final de quadra) e dois
    escopos separados, cada um Sim/Nao: aplicar a todos os dias deste horario, e
    aplicar a todos os dias e horarios. Detalhe no item 9 do docs/mudancas-v2.md

### Regra de negocio alterada

9. Horario por dia: ver a secao 5, "Cadastro da grade". A lista e so o molde;
   cada dia pode ter horario proprio, e a sobreposicao passa a ser validada
   dentro de cada dia
