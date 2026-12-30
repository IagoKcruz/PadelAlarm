# O que mudou em cada versão

Escrito para o Iago. Para lançar, troque "Ainda não lançada" pelo número e pela data, assim:
`## 3.0.0 - 15/01/2027`. O texto da seção vira a descrição da versão no GitHub, e sem ela a versão não é publicada.

## Ainda não lançada

É a v3, em andamento.

**Atualizar sem perder nada**

- O pacote agora traz o `atualizar.cmd`: no PC do clube, ele troca só o programa. A grade, os cadeados, os sons e o
  registro ficam como estão, e ele guarda uma cópia da grade antes de começar.
- O programa passa a ter número de versão.
- A grade feita em uma versão antiga é convertida sozinha na abertura, com cópia do arquivo anterior. Se a conversão
  falhar, ou se o arquivo for de uma versão mais nova, o programa avisa e não mexe nele.

**Onde ficam os arquivos**

- O programa funciona em qualquer pasta, não só em `C:\PadelAlarm`.
- Se o Windows não deixar gravar na pasta dele, como em Program Files, a grade, os sons e o registro vão para
  `C:\ProgramData\PadelAlarm`. O programa avisa quando encontra duas grades ou quando a grade sumiu.
- Som de fábrica melhorado chega junto com a atualização nesse caso, menos onde o clube pôs outro com o mesmo nome.

**Volume**

- Quando a grade não pode ser lida por ser de outra versão, a música fica no volume em que está, em vez de ir a 100%.

**Por dentro**

- Horas e textos não dependem mais da região configurada no Windows.
- Todos os textos da tela ficam em um lugar só, e o código passa por conferência automática a cada mudança.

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
