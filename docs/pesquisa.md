# Pesquisa - Onda 0

Data: 27/12/2026. Alvo: Windows 7 SP1 + .NET Framework 4.8. Nada aqui muda o
escopo do CLAUDE.md; o que diverge esta em "Perguntar ao Iago".

Como ler cada achado:

- **[fonte]** confirmado na pagina ou no codigo-fonte linkado
- **[resumo]** visto so no resumo da busca, a pagina nao foi aberta
- **[inferencia]** conclusao minha, precisa de teste

Nada foi executado: nenhum teste rodou em Windows 7 nem no PC do clube.

## Resumo

1. NAudio na linha **2.x**, com versao fixada. O 3.x abandonou o .NET Framework,
   e e ele que o NuGet instala se ninguem disser a versao.
2. **Nao usar `WasapiOut.Volume`**: na linha 2.x ele mexe no volume master do
   dispositivo, o que o CLAUDE.md proibe.
3. O Windows **grava o volume da sessao**. Se o app morrer no meio do ducking, o
   Chrome pode ficar mudo ate depois de reiniciar o PC.
4. Registro e pasta Startup so abrem o app no logon. Para reabrir quando alguem
   fecha, precisa do Agendador de Tarefas (ou de um segundo processo).
5. Duas coisas para olhar no PC do clube antes da Onda 2: por onde o som sai (se
   for pelo monitor, ele pode sumir com o monitor desligado) e se o relogio esta
   uma hora adiantado por causa do horario de verao extinto.

---

## Aplicavel agora

### Tema 1 - Sinal de fim de horario

#### 1.1 Aviso em duas etapas e o padrao, entre 1 e 10 minutos antes

- **O que e:**
  - clubes de tenis com refletor por ficha acendem uma luz 5 minutos antes de
    acabar; um deles avisa 10 minutos antes do desligamento geral [resumo]
  - escolas: sinal de aviso de 5 minutos e toques diferentes para inicio e fim
    [fonte]; uma escola toca um trecho de musica 1 minuto antes do sinal [resumo]
  - lojas: "fechamos em cinco minutos" e depois "fechado" [resumo]
- **Por que importa:** sustenta o desenho pre-final + final. Os 10 minutos estao
  no topo da faixa encontrada: servem como padrao, e a minutagem editavel cobre
  quem preferir 5.
- **Links:**
  - https://clubspark.lta.org.uk/ThrapstonDistrictTennisClub/Events/CourtLighting
  - https://clubspark.lta.org.uk/stocksbridgetennisclub/Booking/FLOODLIGHTS
  - https://clubspark.lta.org.uk/BledlowRidgeTennisClub/About/Floodlights (10 min)
  - https://www.singlewire.com/blog/school-bell-set-up
  - https://channelfutures.com/security/case-study-innovative-school-bell-application-adds-music-streaming-security-features
  - https://easyonhold.com/blog/automated-store-closing-announcements/

#### 1.2 Sons diferentes para cada aviso

- **O que e:** o guia de sinal escolar recomenda um toque por finalidade e
  considerar se ele precisa vencer o barulho do predio [fonte].
- **Por que importa:** os padroes de fabrica do pre-final e do final devem ser
  sons bem distintos (ex.: bip duplo e buzzer), senao o jogador nao sabe se
  faltam 10 minutos ou se acabou.
- **Link:** https://www.singlewire.com/blog/school-bell-set-up

#### 1.3 O que nao foi encontrado

Nenhuma fonte descrevendo aviso sonoro automatico em clube de padel, nem
procedimento padronizado de academia ou piscina. Em piscina, so um procedimento
citando voz, apito e gestos [resumo]:
https://directory.leicester.gov.uk/media/25604/foia-16937-attachment-1.pdf

### Tema 2 - Ducking

#### 2.1 Os fades de 400 ms e 1,2 s sao razoaveis, mas nao ha norma

- **O que e:** nenhuma fonte define um valor padrao. Os exemplos achados para
  locucao vao de 10 a 100 ms na descida e 50 a 500 ms na subida, com o conselho
  de errar para mais na subida [resumo]. Um produto de avisos em loja faz o mesmo
  ciclo: abaixa, toca, sobe [resumo].
- **Por que importa:** o CLAUDE.md ja segue a forma certa (desce rapido, sobe
  devagar). Sao mais lentos que os de locucao, o que cabe num aviso agendado,
  porque o app sabe a hora e nao reage a uma voz [inferencia]. Manter.
- **Links:**
  - https://www.pippit.ai/resource/audio-ducking
  - https://cloud.smartsound.com/audio-ducking-and-automation/
  - https://easyonhold.com/blog/automated-store-closing-announcements/

#### 2.2 ARMADILHA: o volume da sessao persiste entre reinicios

- **O que e:** volume e mudo de uma sessao de saida ficam gravados, inclusive
  depois de reiniciar o sistema, e uma nova instancia herda o valor [fonte].
- **Por que importa:** se o app for morto durante o bip, o Chrome fica em 0, e
  reiniciar o PC nao resolve. Para o `audio`:
  - o alvo do fade in e o volume da barrinha salvo no config, **nunca** o valor
    lido da sessao no inicio do ducking (pode ser um 0 que sobrou)
  - ao iniciar o app, e quando surgir uma sessao nova do Chrome, reaplicar o
    volume da barrinha
  - restaurar em `finally`, inclusive se o arquivo de som falhar
  - por a sessao do proprio app em 1.0 e sem mudo antes de cada bip: alguem pode
    ter baixado o PadelAlarm no mixer, e isso tambem persiste
- **Links:**
  - https://learn.microsoft.com/en-us/windows/win32/coreaudio/audio-sessions
  - https://learn.microsoft.com/en-us/windows/win32/api/audioclient/nn-audioclient-isimpleaudiovolume

#### 2.3 Dois bips proximos nao podem brigar pelo fade

- **O que e:** com sons longos, ou com o botao "testar", um ducking pode comecar
  durante o fade in do anterior [inferencia].
- **Por que importa:** serializar os toques e cancelar o fade em curso, partindo
  do volume atual.
- **Link:** sem fonte externa.

#### 2.4 O ducking abaixa o Chrome inteiro

- **O que e:** o Chrome toca audio por um processo de servico separado [fonte] e,
  no codigo da versao 109, abre o stream normal sem GUID de sessao [fonte].
  Logo, as abas devem cair na mesma sessao [inferencia].
- **Por que importa:** se o Gripo rodar no mesmo Chrome, os sons dele abaixam
  junto. Nao da para separar por aba.
- **Links:**
  - https://chromium.googlesource.com/chromium/src/+/main/services/audio/README.md
  - https://chromium.googlesource.com/chromium/src/+/refs/tags/109.0.5414.120/media/audio/win/audio_low_latency_output_win.cc

### Tema 3 - Core Audio no net48

#### 3.1 NAudio x CSCore

| Criterio | NAudio 2.x | CSCore 1.2.1.2 |
|---|---|---|
| Ultima versao estavel | 2.4.0 (ago/2026); 2.2.1 (set/2023) | out/2017 |
| Alvo do pacote | netstandard2.0 (`NAudio.Wasapi`) | so net35 |
| Cabe na Infrastructure netstandard2.0 | sim | nao de forma nativa |
| Volume por sessao | sim | sim, segundo o README |
| Escolher dispositivo de saida | sim, por `MMDevice` | WASAPI e outras saidas; selecao nao verificada |

- **Decisao sugerida:** NAudio 2.x, que ja e o que o CLAUDE.md preve. Em recursos
  os dois se equivalem; pesam o alvo do pacote e a manutencao.
- **Links:**
  - https://www.nuget.org/packages/NAudio.Wasapi/2.2.1
  - https://www.nuget.org/packages/NAudio/2.4.0
  - https://www.nuget.org/packages/CSCore
  - https://github.com/filoe/cscore

#### 3.2 Fixar a versao: o NAudio 3 nao serve

- **O que e:** o 3.x exige net9.0; o guia de migracao manda quem usa .NET
  Framework ficar no 2.x [fonte].
- **Por que importa:** um `dotnet add package NAudio.Wasapi` sem versao busca o
  3.x. Referencia sugerida:

```xml
<PackageReference Include="NAudio.Wasapi" Version="[2.2.1]" />
```

- Sugiro a 2.2.1 porque foi o codigo que eu li. A 2.4.0 tambem e compativel com
  net48. Nao misturar pacotes 2.x e 3.x.
- **Links:**
  - https://raw.githubusercontent.com/naudio/NAudio/main/Docs/MigratingFromNAudio2.md
  - https://www.nuget.org/packages/NAudio

#### 3.3 Usar `NAudio.Wasapi`, nao o pacote `NAudio`

- **O que e:** o pacote guarda-chuva `NAudio` 2.2.1 tem alvos net472,
  netcoreapp3.1 e net6.0, sem netstandard2.0. `NAudio.Wasapi` tem [fonte].
- **Por que importa:** a Infrastructure e netstandard2.0. `AudioFileReader` fica
  no guarda-chuva e nao estara disponivel; usar `MediaFoundationReader`, que esta
  no `NAudio.Wasapi` [fonte], e `WaveFileReader` para WAV.
- **Links:**
  - https://raw.githubusercontent.com/naudio/NAudio/v2.2.1/NAudio/NAudio.csproj
  - https://raw.githubusercontent.com/naudio/NAudio/v2.2.1/NAudio.Wasapi/MediaFoundationReader.cs

#### 3.4 ARMADILHA: `WasapiOut.Volume` e o volume master

- **O que e:** a propriedade le e grava
  `AudioEndpointVolume.MasterVolumeLevelScalar`, o volume do dispositivo inteiro.
  Conferido na 2.2.1 e no branch 2.x [fonte].
- **Por que importa:** `Volume = 1` poria o Windows inteiro em 100%. O caminho
  certo e a sessao: `AudioSessionControl.SimpleAudioVolume.Volume` para o Chrome e
  `MMDevice.AudioSessionManager.SimpleAudioVolume` para o proprio app. O segundo
  serve porque o `WasapiOut` abre o stream com `Guid.Empty`, a sessao padrao do
  processo.
- **Para o `revisor`:** procurar `MasterVolumeLevelScalar` e `WasapiOut.Volume`.
- **Links:**
  - https://raw.githubusercontent.com/naudio/NAudio/v2.2.1/NAudio.Wasapi/WasapiOut.cs
  - https://raw.githubusercontent.com/naudio/NAudio/release/2.x/NAudio.Wasapi/WasapiOut.cs
  - https://raw.githubusercontent.com/naudio/NAudio/v2.2.1/NAudio.Wasapi/CoreAudioApi/AudioSessionManager.cs

#### 3.5 As APIs de sessao existem no Windows 7

- **O que e:** `ISimpleAudioVolume` existe desde o Vista; `IAudioSessionManager2`,
  que enumera as sessoes, desde o Windows 7 [fonte].
- **Por que importa:** o ducking por sessao e viavel no alvo.
- **Links:**
  - https://learn.microsoft.com/en-us/windows/win32/api/audioclient/nn-audioclient-isimpleaudiovolume
  - https://learn.microsoft.com/en-us/windows/win32/api/audiopolicy/nn-audiopolicy-iaudiosessionmanager2

#### 3.6 Como achar o Chrome

- **O que e:** cada sessao pertence a um unico dispositivo [fonte]. No NAudio,
  `Sessions` e uma foto: so atualiza com `RefreshSessions()` [fonte].
- **Por que importa:**
  - procurar no dispositivo escolhido para a **musica**
  - filtrar por nome de processo `chrome` a partir do `GetProcessID`; aplicar em
    todas as sessoes que baterem; zero sessoes nao e erro
  - chamar `RefreshSessions()` antes de cada ducking e nao guardar PID
  - o processo pode morrer entre enumerar e consultar: tratar a excecao
- **Links:**
  - https://learn.microsoft.com/en-us/windows/win32/coreaudio/audio-sessions
  - https://raw.githubusercontent.com/naudio/NAudio/v2.2.1/NAudio.Wasapi/CoreAudioApi/AudioSessionControl.cs

#### 3.7 COM: MTA e liberacao

- **O que e:** o aviso de sessao nova so chega se o COM estiver em MTA, fora da
  thread de UI [fonte]. O indexador de `SessionCollection` cria um
  `AudioSessionControl` novo a cada acesso [fonte].
- **Por que importa:** WinForms roda em STA. Concentrar o audio em uma thread MTA
  propria, ou usar so `RefreshSessions()` sob demanda, que e mais simples. Ler
  `Sessions[i]` uma vez, guardar em variavel e dar `Dispose`.
- **Links:**
  - https://learn.microsoft.com/en-us/windows/win32/api/audiopolicy/nf-audiopolicy-iaudiosessionmanager2-registersessionnotification
  - https://raw.githubusercontent.com/naudio/NAudio/v2.2.1/NAudio.Wasapi/CoreAudioApi/SessionCollection.cs

### Tema 4 - Autostart e watchdog

#### 4.1 Comparacao

| Mecanismo | Abre no logon | Reabre se fecharem |
|---|---|---|
| Registro (`Run`) | sim, sem garantia de rapidez | nao |
| Pasta Startup | sim, idem | nao, e e facil de apagar |
| Agendador de Tarefas | sim | sim, com repeticao; minimo de 1 minuto |

- **O que e:** `Run` executa quando o usuario entra, e o Windows pode atrasar
  tanto ele quanto a pasta Startup [fonte]. No Agendador, a repeticao minima e 1
  minuto e, sem duracao definida, repete para sempre [fonte].
- **Por que importa:** so o Agendador cobre "se reabre sozinho" sem um segundo
  processo. O CLAUDE.md preve registro para o autostart e nao diz como fazer o
  watchdog: ver pergunta 3.
- **Links:**
  - https://learn.microsoft.com/en-us/windows/win32/setupapi/run-and-runonce-registry-keys
  - https://learn.microsoft.com/en-us/windows/win32/taskschd/repetitionpattern-interval
  - https://learn.microsoft.com/en-us/windows/win32/taskschd/repetitionpattern-duration

#### 4.2 Configuracao da tarefa, se for aprovada

| Item | Valor | Motivo |
|---|---|---|
| `ExecutionTimeLimit` | `PT0S` | o padrao **encerra o programa apos 72 horas** |
| `Priority` | 5 | o padrao 7 roda abaixo do normal; arriscado para audio |
| `MultipleInstancesPolicy` | `IgnoreNew` | nao abre outra copia se ja esta rodando |
| Logon | token interativo do usuario | conta System nao mostra bandeja |
| Repeticao | `PT1M`, sem duracao | reabre em ate cerca de 1 minuto |

- Os padroes e valores sao [fonte]; as escolhas sao recomendacao minha.
- Conferir tambem as opcoes de bateria e ociosidade no XML (nao verificadas).
- A documentacao diverge sobre exigir administrador para criar a tarefa: a pagina
  do `schtasks` diz que so administradores agendam; a de contextos de seguranca
  descreve usuario comum registrando tarefa propria. Instalar como administrador
  evita a duvida.
- **Links:**
  - https://learn.microsoft.com/en-us/windows/win32/taskschd/tasksettings-executiontimelimit
  - https://learn.microsoft.com/en-us/windows/win32/taskschd/tasksettings-priority
  - https://learn.microsoft.com/en-us/windows/win32/taskschd/tasksettings-multipleinstances
  - https://learn.microsoft.com/en-us/windows/win32/taskschd/security-contexts-for-running-tasks
  - https://learn.microsoft.com/en-us/windows-server/administration/windows-commands/schtasks-create

#### 4.3 O watchdog exige duas pecas no app

- **O que e** [inferencia]:
  - instancia unica por `Mutex`: se o app foi aberto pelo registro ou por clique,
    o Agendador nao sabe e abre outra copia a cada minuto; ela tem que sair calada
  - marca de "desligado de proposito": sem isso o watchdog desfaz o "desligar
    programa" em ate 1 minuto
- **Por que importa:** sem o mutex, bip em dobro; sem a marca, o comando de
  desligar nao funciona.
- **Link:** sem fonte externa.

### Tema 5 - Saida especifica

#### 5.1 `WasapiOut` com o `MMDevice` escolhido

- **O que e:** o construtor completo recebe o dispositivo, e no modo
  compartilhado o Windows converte a taxa de amostragem [fonte].
- **Por que importa:** cobre os bips em um adaptador USB sem mexer no padrao do
  Windows. Usar modo **compartilhado**: o controle por sessao nao funciona em modo
  exclusivo [fonte].
- **Ponto a testar:** a conversao depende da flag `AUTOCONVERTPCM`. A tabela da
  Microsoft indica Vista como minimo; em um forum consta "Windows 7 ou mais novo"
  [resumo]. Se falhar no PC do clube, o plano B e o 5.2.
- **Links:**
  - https://raw.githubusercontent.com/naudio/NAudio/v2.2.1/NAudio.Wasapi/WasapiOut.cs
  - https://learn.microsoft.com/en-us/windows/win32/coreaudio/audclnt-streamflags-xxx-constants
  - https://handmade.network/forums/t/8622/p/29145

#### 5.2 Plano B: `WaveOutEvent`

- **O que e:** o autor do NAudio o recomenda como escolha geral, por ser a API
  com maior suporte. Seleciona por numero (`DeviceNumber`, -1 = padrao) [fonte].
- **Por que importa:** mais tolerante a formato, mas o numero nao e o id do
  Core Audio, entao exigiria casar os dois.
- **Link:** https://raw.githubusercontent.com/naudio/NAudio/v2.2.1/Docs/OutputDeviceTypes.md

#### 5.3 O id do dispositivo pode mudar

- **O que e:** o id sobrevive a reinicio e a tirar e por o USB, mas muda se o
  driver for atualizado ou reinstalado. O id estavel so existe no Windows 11 24H2
  [fonte].
- **Por que importa:** gravar **id e nome** no config. Ordem de busca: id, depois
  nome, depois dispositivo padrao com registro no log. O nome nao e unico se houver
  dois adaptadores iguais.
- **Link:** https://learn.microsoft.com/en-us/windows/win32/coreaudio/endpoint-id-strings

### Ambiente do PC do clube

#### 6.1 Relogio uma hora adiantado (horario de verao extinto)

- **O que e:** a atualizacao KB4507704 ensinou ao Windows que o Brasil nao tem
  mais horario de verao. Vale para o Windows 7 com SP1. A regra anterior comecava
  no primeiro domingo de novembro [fonte].
- **Por que importa:** sem ela, e com ajuste automatico ligado, o PC pode estar
  uma hora adiantado agora, em dezembro, e todos os bips tocariam na hora errada
  [inferencia].
- **Acao:** comparar o relogio com o celular. Se estiver errado, instalar a KB ou
  desmarcar o ajuste automatico de horario de verao.
- **Link:** https://support.microsoft.com/en-us/help/4507704

#### 6.2 Se o som sai pelo monitor, ele pode sumir com o monitor desligado

- **O que e:** com audio por HDMI ou DisplayPort, a saida some quando o monitor e
  desligado. A Microsoft diz que e o comportamento esperado; o artigo trata de
  Windows 8 e 10 [fonte], e no 7 deve ser parecido [inferencia].
- **Por que importa:** o P2 fica "atras do monitor Bematech". Se o conector for do
  proprio monitor, desligar a tela pode calar musica **e** bip. Ver pergunta 1.
- **Link:** https://learn.microsoft.com/en-us/troubleshoot/windows-client/shell-experience/errors-play-audio-displayport-hdmi-monitor

#### 6.3 Instalar o .NET 4.8 por pendrive

- **O que e:** o 4.8 e suportado no Windows 7 **SP1**. O instalador offline exige
  antes o certificado "Microsoft Root Certificate Authority 2011" [fonte].
- **Por que importa:** o pendrive precisa levar o instalador offline e o
  certificado. Conferir o SP1 antes de tudo.
- **Links:**
  - https://learn.microsoft.com/en-us/previous-versions/dotnet/framework/install/on-windows-7
  - https://support.microsoft.com/en-us/help/4503548

#### 6.4 Chrome parado na versao 109

- **O que e:** o 109 e o ultimo Chrome para Windows 7 [resumo]. Nao achei anuncio
  oficial de bloqueio do YouTube a essa versao.
- **Por que importa:** se o YouTube parar no 109, o clube pode trocar de navegador
  e o ducking deixaria de achar a sessao. Manter o nome do processo em **um lugar
  so** no codigo. Ver pergunta 5.
- **Links:**
  - https://support.google.com/chrome/a/answer/7100626?hl=en
  - https://www.ghacks.net/2023/01/18/here-is-what-happens-when-you-try-to-install-and-run-unsupported-browsers-on-windows-7/

### Persistencia

#### 7.1 Gravacao atomica com `File.Replace`

- **O que e:** existe no .NET Framework 4.8 e no netstandard2.0. Lanca
  `FileNotFoundException` se o destino nao existir e falha entre volumes
  diferentes [fonte].
- **Por que importa:** temporario na mesma pasta; na primeira gravacao usar
  `File.Move`. Nao usar `config.json.bak` como backup do `Replace`: esse nome ja e
  do arquivo corrompido e um apagaria o outro.
- **Link:** https://learn.microsoft.com/en-us/dotnet/api/system.io.file.replace?view=netframework-4.8.1

#### 7.2 `System.Text.Json` funciona, com varias DLLs

- **O que e:** a 11.0.1 tem alvos net462 e netstandard2.0 e, no .NET Framework,
  traz 8 dependencias diretas [fonte].
- **Por que importa:** funciona no net48, mas todas as DLLs e o
  `PadelAlarm.exe.config` (binding redirects) precisam ir no pendrive
  [inferencia]. `Newtonsoft.Json` seria a alternativa com menos arquivos; nao
  verifiquei a pagina do pacote.
- **Link:** https://www.nuget.org/packages/System.Text.Json

---

## Aplicavel depois

- **Ducking pelo amplificador:** com a segunda saida, o bip pode entrar pelo MIC
  do Hayonik. Nao pesquisei se o MS-4000 abaixa a musica sozinho; conferir no
  manual antes de comprar qualquer adaptador.
- **NAudio 3 na migracao para .NET 10:** la o `WasapiPlayer.Volume` passa a ser o
  volume da sessao, e nao o do dispositivo, entao o codigo de audio precisara de
  revisao. https://raw.githubusercontent.com/naudio/NAudio/main/Docs/MigratingFromNAudio2.md
- **Aviso visual:** os clubes de tenis usam luz em vez de som. Fora do escopo.

## Descartado, e por que

- **NAudio 3.x:** nao suporta .NET Framework.
- **CSCore:** ultima versao de 2017 e pacote so para net35.
- **Ducking automatico do Windows:** existe no 7, mas foi feito para chamadas,
  reduz 80% por padrao e depende de opcao do usuario no Painel de Controle. Nao da
  controle de fade.
  https://learn.microsoft.com/en-us/windows/win32/coreaudio/stream-attenuation
- **Modo exclusivo do WASAPI:** o controle por sessao nao funciona nele.
- **`RestartOnFailure` como watchdog:** reinicia quando a tarefa **falha**; fechar
  o programa normalmente nao deve contar como falha [inferencia].
  https://learn.microsoft.com/en-us/windows/win32/taskschd/taskschedulerschema-restartonfailure-settingstype-element
- **Servico do Windows ou tarefa como System:** sem acesso a area de trabalho, nao
  ha icone na bandeja.
- **Pasta Startup:** mesmo efeito do registro, mais facil de apagar sem querer.

---

## Perguntar ao Iago

1. **Por onde o som sai?** O P2 esta ligado no proprio monitor (que recebe imagem
   por HDMI ou DisplayPort) ou no gabinete? Se for no monitor: alguem desliga a
   tela durante o dia, e a musica para quando isso acontece?
2. **O relogio do PC do clube esta certo agora**, comparado com o celular? E o
   Windows 7 tem Service Pack 1?
3. **Pode usar o Agendador de Tarefas?** O CLAUDE.md preve registro para iniciar
   com o Windows, mas o registro nao reabre o app se alguem fechar. Sugestao:
   manter o registro e somar uma tarefa que confere a cada minuto. O app voltaria
   em ate cerca de 1 minuto.
4. **"Desligar programa" vale ate quando?** Sugestao: ate o proximo logon do
   Windows ou ate alguem abrir o app na mao. O risco do contrario e o app ficar
   desligado por dias sem ninguem notar.
5. **O navegador pode mudar?** Se o YouTube parar no Chrome antigo, quer que o app
   aceite outro navegador? Hoje o escopo diz so Chrome.
6. **O seletor de saida da musica nao move a musica.** O app nao troca a saida do
   Chrome; o seletor so indica onde procurar a sessao dele. O Chrome segue o
   dispositivo padrao do Windows. Tudo bem a tela explicar isso?
7. **O Gripo roda no mesmo Chrome e tem algum som importante?** Ele abaixa junto
   com a musica durante o bip.
8. **O PC suspende sozinho?** Dormindo, nao toca bip. Pode desligar a suspensao
   automatica na instalacao?

## Conferir no PC do clube

- [ ] Windows 7 com SP1; 32 ou 64 bits
- [ ] relogio certo e KB4507704 instalada
- [ ] onde o P2 esta ligado; desligar o monitor e ver se a musica para
- [ ] versao do Chrome e se o YouTube toca
- [ ] quantas entradas do Chrome aparecem no mixer do Windows, com o Gripo aberto
- [ ] suspensao automatica e desligamento de USB por economia de energia
- [ ] a conta do Windows e administradora
- [ ] ao plugar um adaptador USB, se o Windows troca o dispositivo padrao sozinho
      (a musica iria junto)
