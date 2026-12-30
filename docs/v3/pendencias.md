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

- **Textos sem acento que podem aparecer na tela ou no registro:** em `Mensagens.resx`,
  `PeriodoNaoDesativavel`, `MinutosForaDoLimite`, `HoraInvalidaNoArquivo`,
  `DataInvalidaNoArquivo`, `VersaoAusenteNoArquivo` e `ConteudoSobrandoNoArquivo`. Além deles,
  `DescricaoDeHorario` escreve o dia pelo nome do enum ("terca", "sabado"). Decisão para o Iago.
- **O texto de um botão define o `Name` dele** (`Aparencia.CriarBotao`, e o título dos cartões em
  `TelaDeRegras`). Mudar esse texto em `Textos.resx` quebra os roteiros do `qa-app`.
- **`AvisoSemGravacao`, em `PastaDeDados`, continua no código**, por ordem recebida.
- **`NomesDeDias`, `TextoDaCelula`, `DescricaoDeErro`, `DescricaoDeBip` e `AvisosDaConfiguracao`
  continuam existindo** (adendo, 11.4): o texto saiu, mas elas decidem qual mensagem usar.

## Decisões do Iago em 29/12/2026, 21:14

Estão em `docs/v3/DECISOES-DO-IAGO.md`: envio ao GitHub liberado (pode
sobrescrever o README remoto, manter o e-mail já configurado), MVP aprovado
com as restrições do item 4.4, e `csharp-lsp` segue sem ativação.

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
