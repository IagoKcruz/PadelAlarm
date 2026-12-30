# Pendências da v3

## Volume da música a 100% quando o config.json não é lido

Anotado por `dados`. Já existia antes da v3 (`AplicativoNaBandeja.RecuperarVolumeDaMusica`
no commit `bf24f77` é igual) e não foi mudado.

- **`config.json` com defeito** (vira `.bak`) ou **ilegível** (preso por outro programa):
  o app sobe com os padrões, e o volume padrão é 100%. Na abertura ele leva o Chrome a
  100%, com o amplificador no máximo. Quando o arquivo está só preso, o volume certo
  continua gravado nele.
- **Arquivo de versão mais nova, ou que não converteu:** corrigido na v3. O app adota o
  volume em que o Chrome já está (30% se ele estiver mudo; nada, se estiver fechado), e a
  barrinha vale só até fechar.

Decisão para o Iago: usar a mesma regra nos dois primeiros casos.

## Decisões do Iago em 29/12/2026

- **D4 (repintar só a célula alterada) e D5 (não atualizar abas escondidas):** autorizadas,
  nas condições do parecer: 0 pixel de diferença, inclusive entre a repintura parcial e a
  completa. Ficam com o `tecnologias`.
- **Volume com `config.json` corrompido ou ilegível:** a abertura deixa de levar o Chrome a
  100% e passa a seguir a regra do arquivo protegido. Fica com o `mudancas`.
- **Cadeado (item 3):** célula travada não aceita nem clique direto, guarda horário e
  minutos, e impede a remoção do horário.
- **Replicação (item 2):** horário marcado reaplica o molde nos 7 dias e apaga os ajustes
  próprios, menos nas células travadas, com confirmação.

## Textos nos arquivos .resx

Anotado por `recursos`. Nada disto foi mudado, porque a regra era não mexer no texto.

- **O texto de um botão define o `Name` dele** (`Aparencia.CriarBotao`, e o título dos cartões em
  `TelaDeRegras`). Mudar esse texto em `Textos.resx` quebra os roteiros do `qa-app`.
- **`AvisoSemGravacao`, em `PastaDeDados`, continua no código**, por ordem recebida.
- **`NomesDeDias`, `TextoDaCelula`, `DescricaoDeErro`, `DescricaoDeBip` e `AvisosDaConfiguracao`
  continuam existindo** (adendo, 11.4): o texto saiu, mas elas decidem qual mensagem usar.

## Decisões do Iago em 29/12/2026, 21:14

Estão em `docs/v3/DECISOES-DO-IAGO.md`: envio ao GitHub liberado (pode
sobrescrever o README remoto, manter o e-mail já configurado), MVP fora da v3
(decisão das 21:30), e `csharp-lsp` segue sem ativação.

## Lançamento de versão (item 10)

Anotado por `release`.

### Versão no app (10.1) e início automático (12.1)

Feito pelo `atualizacao`. A versão aparece no menu da bandeja, `Abrir (versão 3.0.0)`, e no registro, `PadelAlarm 3.0.0
aberto`, a cada abertura. Sem tag nem `-Versao`, o número é `1.0.0`, o padrão do .NET.

- **Roteiros do `qa-app`:** nenhum procura o item `Abrir` da bandeja; usam "Pausar os bips" e "Desligar programa". Nada
  a mudar. Toda abertura agora grava uma linha `AVISO` no registro.
- **Para o `documentacao`:**
  - `docs/funcionamento.md`, linha 38, cita o item "Abrir": passou a ter a versão.
  - `LEIA-ME.txt`: se a pasta **mudar de lugar**, basta abrir o programa uma vez pela pasta nova. Se ela foi **copiada** e
    a antiga continua no disco, ainda é preciso rodar o `Iniciar com o Windows.cmd` da pasta nova.
  - `MAPA.md`: `PadelAlarm.Infrastructure/Atualizacao/` e `PadelAlarm.Desktop/Startup/ChaveDeInicioDoWindows.cs`.
- **Falta no PC do clube:** o teste T5 de `parecer-atualizacao.md`.

### Para o `atualizacao` (item 12)

- Endereço da última versão: `https://github.com/IagoKcruz/PadelAlarm/releases/latest/download/versao.json`. O `.zip` fica
  no mesmo endereço, com o nome do campo `arquivo`.
- Formato: `{ "versao": "3.0.0", "data": "2027-01-15", "arquivo": "PadelAlarm-3.0.0.zip", "sha256": "..." }`. O `sha256`
  é do `.zip`, em minúsculas. Pega download estragado, não um GitHub invadido: os dois arquivos vêm do mesmo lugar.
- Os arquivos ficam na raiz do `.zip`, sem pasta por cima.
- O `atualizar.cmd` pergunta a pasta e pede confirmação, então não roda escondido como está. Códigos de saída: 0
  atualizou, 1 nada mudou, 2 ficou incompleto.
- Lançamento de teste também vira "o mais recente", e o programa do clube o receberia.

### Sons: duas regras, de propósito

- `empacotar.ps1`, e o app com os dados no ProgramData, trocam o som de fábrica que o clube não mexeu (7.8).
- `atualizar.cmd` só copia som que não existe (10.2.5), mais simples e seguro no `cmd` do Windows 7. Consequência: um som
  de fábrica **melhorado com o mesmo nome não chega ao clube** por ele. Para chegar, dar nome novo ao som.
- Pelo item 10.2.4, ele também não troca `LEIA-ME.txt`, `fabrica.txt` nem os outros `.cmd` da pasta do clube.

### Para o `documentacao`

**`CHANGELOG.md`:** o título da seção tem de ser `## 3.0.0 - 15/01/2027`. Sem ela, o lançamento falha.

**`liberar-versao.md`**, respostas ao que está marcado com CONFERIR:

- nome do zip: `PadelAlarm-3.0.0.zip`
- pendrive: `powershell -ExecutionPolicy Bypass -File tools\empacotar.ps1 -Versao 3.0.0 -Lancamento C:\Pacotes` já entrega
  o `.zip` e não encosta no PadelAlarm em uso
- o `atualizar.cmd` pergunta a pasta; Enter vale `C:\PadelAlarm`
- cópia da grade: `config.antes-de-atualizar-1.json`, depois `-2`, e assim por diante, ao lado do `config.json`
- ele aceita voltar a versão: só mostra os dois números. A grade ainda precisa da troca do `config.json`

**`LEIA-ME.txt`**, texto novo:

```
Atualizar (a grade, os cadeados, os sons e o registro ficam como estao):
  1. Extraia o .zip da versao nova para uma pasta nova, nunca por cima desta.
  2. Desligue o PadelAlarm: botao direito no icone, "Desligar programa".
  3. Na pasta nova, dois cliques em "atualizar.cmd". Ele pergunta onde esta o
     PadelAlarm (Enter vale C:\PadelAlarm) e pede para confirmar com S.
  4. Leia o final. "PRONTO": abra o PadelAlarm pela pasta de sempre. "NADA FOI
     MUDADO": ele diz o motivo; resolva e rode de novo. "FICOU INCOMPLETA": nao abra
     o PadelAlarm e rode o atualizar.cmd outra vez.
  Antes de comecar ele guarda a grade em config.antes-de-atualizar-1.json (depois 2,
  3...).
```

No trecho "Levar para outro PC", acrescentar: "Para atualizar, nao copie a pasta por cima: use o atualizar.cmd."

### Só se confirma no primeiro envio ao GitHub

- Os testes de MP3 e de áudio podem precisar de peças que o Windows Server do GitHub traz desligadas. O `ci.yml` liga o
  Media Foundation e o serviço de áudio em vez de pular teste. Se algum falhar lá, nada é publicado.
- O `atualizar.cmd` foi testado no Windows 11, não no Windows 7.

## Cadeado, toast e volume

Anotado por `mudancas`. Nada disto foi mexido, por estar fora do escopo dele.

- **Conferências velhas dos roteiros do app aberto (`tools/PadelAlarm.UiTests`):**
  - `RoteiroDaGrade.cs`, linha 17: espera `AvisoDeEdicaoLigada`, da faixa amarela que saiu.
  - `RoteiroDaGrade.cs`, linha 45: lê `ResultadoDaAcao`, que agora é o toast e some em 3 segundos.
  - `RoteiroDosDialogos.cs`, por volta das linhas 79 a 115: afirma que "aplicar a todos" passa por
    cima do cadeado. Agora a célula travada fica de fora e é contada.
  - `rodar.ps1`, linha 42: cita `FaixaDeEdicao`, que não existe mais.
- **`CLAUDE.md`, `docs/funcionamento.md`, `docs/testes.md` e `.claude/agents`** ainda precisam ser
  conferidos no fechamento: a regra antiga do cadeado (só "aplicar a todos" passa por cima) e a faixa amarela.
- **Voltar para uma versão anterior do app:** ela não conhece `guardadoPeloCadeado`, e trata como
  defeituoso o `config.json` sem `volumeMusica`, que só existe depois de um arquivo com defeito e
  antes de alguém mexer na barrinha.
- **Medidor de capturas:** `DrawToBitmap` pinta os controles na ordem inversa, e o toast não sai na
  foto da janela sem ser pintado à parte.

## Replicação seletiva (item 2)

Anotado por `novidades`. Nada disto foi mexido, por estar fora do escopo dele.

- **Roteiros do app aberto (`tools/PadelAlarm.UiTests`):**
  - `RoteiroDoCadastro.cs`, linha 40: depois de `ConfigurarParaOsDiasDaSemana` agora vem uma pergunta; falta clicar em
    "Configurar".
  - `RoteiroTravado.cs`, linha 19: o botão `ConfigurarParaOsDiasDaSemana` fica desabilitado sem nenhum horário marcado.
- **`MAPA.md`:** a regra do "Configurar para os dias da semana" agora está em `Core/Application/ReplicacaoDoMolde.cs` →
  `Aplicar`.
- **`docs/funcionamento.md`** ainda diz que o botão "não mexe no que já existe", e o `CLAUDE.md` não fala da caixa de
  marcar.

## Tamanho do AgendadorService

Tem 405 linhas, acima do limite de cerca de 300 (11.2). Ficou fora da B7, que o adendo limita ao `GradeService`.

## Achados da revisão final, parte 1, que ficam para depois

- **Arquivo preso na abertura** (já existia na v2): se um antivírus segurar o `config.json` por mais de 0,4 s na partida, o
  app abre vazio, com aviso, até ser reaberto; com o Modo Edição ligado, a primeira mudança põe o arquivo bom em `.bak`.
  Correção: insistir por alguns segundos e não gravar até conseguir ler. `JsonConfiguracaoRepository.cs`, `ArquivoAtomico.cs`
- **Duas cópias tocando em dobro** (já existia na v2): dois usuários do Windows ao mesmo tempo, ou a cópia de segurança da
  pasta aberta junto com a principal. A trava do PC inteiro só vale para dados no ProgramData. O Iago deixou para a
  próxima versão (29/12/2026)
- **Aviso permanente** quando há um `config.json` diferente no ProgramData: não dá para dispensar. `PastaDeDados.cs`
- **Palavras fixas** do registro ("TOCOU", "NAO TOCOU", "FALHA", "AVISO") em `RegistroDeBipsEmArquivo.cs`; `LinhaDoLog.cs` lê
- **Tamanho:** `ControleDaMusica` tem 393 linhas
- **`release.yml`** recompila em vez de publicar o pacote testado (mesmo commit); actions fixadas por tag, não por hash

## Teste do aviso que falhou uma vez

`ToastTests.ApareceNoCantoSemFocoNemRepintarAGradeInteira` falhou uma vez na B6 (a grade mudou de 599 para 585 pixels de
altura no meio do teste) e passou em mais de 50 repetições depois. Causa desconhecida. Se voltar, investigar a barra de
rolagem ou a fonte mudando durante o teste.

## Mensagem ao abrir o cadeado

Abrir o cadeado de uma célula que não tinha alteração diz "voltou à configuração do horário", mesmo sem nada ter mudado. O
texto próprio para esse caso (`CadeadoAbertoSemMudanca`) existe, mas nunca aparece, porque toda célula travada guarda os bips
(`RegraDoCadeado.CompletarTravadas`). Achado no MVP da Grade; mudar altera um texto na tela.

## Achados da revisão final, parte 2, que ficam para depois

- **Dois avisos para o mesmo problema:** com os dados no ProgramData, se o `config.json` sumir e houver cópia, aparecem
  `PastaSemGrade` e `GradeSumidaComCopia` juntos. Deixar só o segundo
- **O aviso de grade possivelmente antiga dura uma abertura** (`PastaComGradeAntiga`); depois fica só no registro. O certo é
  mantê-lo até alguém mudar a grade
- **Tamanho:** `JanelaPrincipal` tem 356 linhas; `TelaDeCadastro`, 310; `TelaDeConfiguracaoGlobal`, 305
