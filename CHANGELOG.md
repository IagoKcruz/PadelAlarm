# O que mudou em cada versão

Escrito para o Iago. Para lançar, troque "Ainda não lançada" pelo número e pela data, assim:
`## 3.0.0 - 15/01/2027`. O texto da seção vira a descrição da versão no GitHub, e sem ela a versão não é publicada.

## Ainda não lançada

**Cadeado**

- Cadeado fechado agora é a regra máxima: nada muda a célula. Nem um clique nela, nem a virada do dia, nem os botões de
  desativar, nem "aplicar a todos", nem uma mudança no horário ou no padrão geral. Ela guarda os bips, o início, o fim e
  os minutos. Só o som continua seguindo a configuração geral. Para mudar, abra o cadeado antes.
- Horário com algum cadeado fechado não pode ser removido.
- Quando uma ação vale para várias células, o programa diz quantas ficaram de fora por estarem com o cadeado fechado.

**Grade e cadastro**

- "Configurar para os dias da semana" vale só para os horários marcados no Cadastro de horários. Nos 7 dias, eles voltam
  ao que está no cadastro, e o que cada dia tinha de próprio é apagado; o programa pergunta antes. O que não está marcado
  não muda. Se os horários se sobrepuserem em algum dia, nada é mudado.
- A faixa amarela do alto saiu. O Modo Edição continua marcado pela borda amarela e pelo botão, e o resultado de cada ação
  aparece em um aviso no canto, que some sozinho.
- A grade responde mais rápido aos cliques.
- A aba de cadastro sem nenhum horário avisa que a lista está vazia.
- Acentos que faltavam nos textos da tela.

**Avisos para a grade não se perder**

- Se o arquivo da grade (`config.json`) sumir e houver uma cópia, o programa avisa e diz onde ela está.
- Se o arquivo estiver com defeito, o programa avisa e guarda o arquivo antes de começar de novo.
- Se a grade em uso puder ser uma antiga, o programa avisa para conferir os horários.
- Grade feita em versão anterior é convertida sozinha na abertura, com cópia do arquivo de antes. Se a conversão falhar,
  ou se o arquivo for de uma versão mais nova, o programa avisa e não mexe nele.
- Quando a grade não pode ser lida, a música não vai mais a 100%: fica no volume em que está (30%, se estava muda ou quase).

**Atualizar e instalar**

- O pacote traz o `atualizar.cmd`: no PC do clube, ele troca só o programa. A grade, os cadeados, os sons e o registro
  ficam como estão. Antes, ele guarda uma cópia da grade, e só troca o programa depois de copiar e conferir os arquivos
  novos.
- O número da versão aparece no menu do ícone perto do relógio e no registro.
- Se a pasta do programa mudar de lugar, basta abrir o programa uma vez pela pasta nova para ele voltar a abrir sozinho
  com o Windows. Se a pasta antiga continuar existindo, nada muda.
- O programa funciona em qualquer pasta, não só em `C:\PadelAlarm`.
- Se o Windows não deixar gravar na pasta dele, como em Program Files, a grade, os sons e o registro vão para
  `C:\ProgramData\PadelAlarm`. O programa avisa quando encontra duas grades.
- Som de fábrica melhorado chega junto com a atualização nesse caso, menos onde o clube pôs outro com o mesmo nome.

## Segunda etapa - 28/12/2026

Sem número: foi antes de o programa ter versão. Por dentro, ela se identifica como 1.0.0.

**Grade**

- Cada dia pode ter início, fim e minutos próprios, com "Voltar ao molde" para desfazer.
- Botões para desativar só a manhã ou só a tarde, além do dia inteiro.
- Menu de 3 pontinhos em cada célula, com o diálogo do bip: final e pré-final separados, valendo só ali, no horário todo
  ou na grade toda.
- O dia de hoje e o horário em andamento aparecem destacados, e a grade abre neles.
- O cadeado fechado guarda exatamente o que a célula mostra, mesmo se o horário ou o padrão mudarem.

**Telas**

- Abas novas: cadastro de horários e regras.
- Modo Edição: o programa abre travado, e nenhum clique muda nada até ligar.
- A configuração geral diz quantos horários têm ajuste próprio e não seguem o padrão.
- Pausar os bips pela bandeja pede confirmação.

**Sons**

- Dá para adicionar som próprio, em WAV ou MP3, de até 30 segundos. O arquivo é conferido e copiado.

**Funcionamento**

- Bip que venceu com o programa fechado ou o PC suspenso ainda toca até 1 minuto depois. Passou disso, só vai para o
  registro.
- Abrir o programa duas vezes não toca o bip em dobro.
- Pasta pronta para usar, com atalhos para abrir junto com o Windows.

## Primeira etapa - 27/12/2026

- Bip de pré-final e de final de quadra, com a música do Chrome abaixando e voltando sozinha.
- Grade de horários por dia da semana, com as caixas de cada bip e o cadeado.
- Ajuste em três níveis: padrão geral, horário e célula.
- Saída de som dos bips separada da saída da música.
- Registro do que tocou, do que não tocou e por quê.
- Programa perto do relógio do Windows: fechar a janela não desliga.
- Visual próprio.
