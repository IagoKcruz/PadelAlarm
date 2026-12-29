# Ordem de serviço v3 — PadelAlarm

Documento único de trabalho da v3. Vale junto com o `CLAUDE.md`; onde houver
conflito entre os dois, **este documento vence** e o `CLAUDE.md` deve ser
atualizado ao final.

---

## REGRA DE OURO — não mexer no design

O visual atual está aprovado pelo Iago. **Nenhum agente altera cor, fonte,
espaçamento, tamanho, posição, ícone, borda ou qualquer aspecto visual dos
controles existentes.**

- Mudança estrutural de código é permitida e desejada; mudança visual não.
- Quando uma refatoração mexer num arquivo de tela, o app tem de continuar
  desenhando **exatamente** os mesmos pixels.
- Exceções a esta regra: apenas os itens 3 e 6 abaixo, que pedem remoção de
  elementos explicitamente, e o item 2, que pede um controle novo.
- Antes e depois de qualquer refatoração em `PadelAlarm.Desktop`, o agente
  `qa-app` roda os roteiros de UI Automation e os resultados têm de bater.

---

## PASSO 0 — higiene do repositório (antes de tudo)

1. O repositório tem arquivos modificados não commitados na branch `v2`
   (vários em `PadelAlarm.Infrastructure/Audio/`). **Investigar antes de
   qualquer coisa**: rodar `git diff` e verificar se é mudança real de
   conteúdo ou só fim de linha / espaço em branco.
   - Se for só fim de linha: configurar `.gitattributes` e normalizar.
   - Se for mudança real: commitar em `v2` com mensagem descritiva.
2. Criar a branch de trabalho **`v3`** a partir de `v2`, já limpa.
3. Todo o trabalho desta ordem de serviço acontece em `v3`.
4. O repositório **não tem remote e assim fica**. Não criar repositório no
   GitHub nesta ordem de serviço — decisão adiada pelo Iago.

---

## OS AGENTES E AS TRILHAS

A execução tem **duas trilhas que correm ao mesmo tempo**. A trilha A nunca
escreve código; a trilha B é a única que escreve, e nela os agentes correm
**um de cada vez**, para não dar conflito de arquivo.

### Trilha A — leitura e pesquisa (paralela, nunca escreve em `.cs`)

Estes três agentes são disparados imediatamente e ao mesmo tempo, logo após
o passo 0:

| Agente | Papel |
|---|---|
| `auditor` | Varredura do estado atual do código contra o `CLAUDE.md`. Somente leitura. |
| `pesquisa` | Pesquisa as questões técnicas em aberto (itens 4 e 5). Somente leitura. |
| `supervisor-pesquisa` | Recebe o relatório do `pesquisa`, confere as fontes e devolve veredito. |

Saída da trilha A: três arquivos em `docs/v3/` — `auditoria.md`,
`pesquisa.md`, `parecer-pesquisa.md`. Nada de código.

### Trilha B — código (serial, um agente por vez)

Cada agente só começa quando o anterior tiver **commit feito e revisão
aprovada**. Ordem obrigatória:

```
B1 higiene  →  B2 dados  →  B3 recursos  →  B4 mudancas  →  B5 novidades  →  B6 tecnologias
```

| Agente | Papel |
|---|---|
| `higiene` | Analisadores, `.editorconfig`, `Directory.Build.props`, correção do que o build apontar. |
| `dados` | Pasta raiz flexível, versionamento e migração do `config.json`. |
| `recursos` | Extração das strings para `.resx`. |
| `mudancas` | Alterações no que já existe (itens 3 e 6). |
| `novidades` | Funcionalidades novas (item 2). |
| `tecnologias` | Aplica o que a pesquisa aprovou e o supervisor liberou (item 4). |

### Portões de qualidade (rodam entre os agentes da trilha B)

> **Alterado pelo Iago em 29/12/2026:** a revisão não roda mais a cada etapa.
> `revisor` e `code-review` rodam uma vez, no final, sobre a v3 inteira. Entre os
> agentes da trilha B basta commit feito, build sem avisos e testes verdes.

Depois de **cada** agente da trilha B, antes de liberar o próximo:

1. `revisor` — supervisiona o que foi codificado: convenções, clean code,
   aderência a esta ordem de serviço, e confirma que nada visual mudou.
2. Skill `code-review` — roda sobre o diff daquele commit.
3. Se qualquer um reprovar, o mesmo agente corrige e os dois rodam de novo.
   O próximo agente da trilha B **não começa** antes disso.

### No final

> **Alterado pelo Iago em 29/12/2026:** as etapas `testes` e `qa-app` abaixo não rodam
> agora. Ele vai acrescentar mais itens e testar tudo depois. Nenhum agente roda os
> roteiros do app aberto; ficam só o build e os testes unitários que já existem.

4. `testes` — testes unitários de tudo que mudou, incluindo os casos de borda
   descritos nos itens abaixo.
5. `qa-app` — roteiros de UI Automation no app aberto, comparando com o
   comportamento anterior.

### Como o orquestrador conduz

- Dispara `auditor`, `pesquisa` e `higiene` **na mesma leva**.
- `supervisor-pesquisa` dispara assim que `pesquisa` entregar.
- A trilha B segue a fila, com os portões entre cada etapa.
- `tecnologias` (B6) é o único da trilha B que **depende da trilha A**: só
  roda com `parecer-pesquisa.md` pronto e aprovado.
- Cada agente faz o próprio commit, prefixado pelo nome:
  `higiene:`, `dados:`, `recursos:`, `mudancas:`, `novidades:`,
  `tecnologias:`, `revisor:`, `testes:`, `qa-app:`.
- Nenhum agente da trilha B edita arquivo fora do seu escopo. Se precisar,
  anota em `docs/v3/pendencias.md` e o orquestrador redireciona.

---

# ITEM 1 — Auditoria do estado atual
**Agente:** `auditor` · **Trilha A** · somente leitura

Produzir `docs/v3/auditoria.md` respondendo:

1. O código bate com o que o `CLAUDE.md` descreve? Listar cada divergência.
2. Os 12 itens da "ordem de serviço v2" foram todos implementados? Marcar
   feito / parcial / não feito, com o arquivo e a linha de cada um.
3. **Pergunta específica a responder:** quando se cria um horário novo no
   Cadastro de horários e se clica em "Configurar para os dias da semana",
   hoje o sistema replica a grade **inteira** ou apenas o horário novo?
   Apontar o método exato que faz isso.
4. **Medição que decide o item 4.** Para cada classe de
   `PadelAlarm.Desktop/Telas/` e `PadelAlarm.Desktop/Grade/`, contar:
   - linhas de montagem visual (criar controle, posicionar, pintar);
   - linhas de decisão (`if` de regra, validação, chamada de serviço,
     cálculo, tratamento de resultado).
   Entregar uma tabela com os dois números e a proporção por arquivo.
5. **Medição de desempenho da grade** (base para o item 4.3). Instrumentar e
   registrar, em milissegundos:
   - tempo para montar a tela de grade na abertura;
   - tempo para redesenhar após marcar um checkbox;
   - tempo para redesenhar após "Desativar dia";
   - tempo para redesenhar após "aplicar a todos os dias e horários";
   - número de controles filhos vivos na tela de grade;
   - número de chamadas de `Invalidate` / repintura por cada ação acima.
   Esses números são a **linha de base**: depois do item 4, nenhum deles
   pode piorar.
6. Mapear todas as interfaces do projeto e em que camada estão declaradas.
   Suspeita já levantada: `PadelAlarm.Infrastructure/Audio/` declara cinco
   interfaces próprias (`ICoreAudio`, `ICronometro`, `ISessaoDeAudio`,
   `IReprodutorDeSom`, `IReproducaoDeSom`) — avaliar se deveriam estar no
   Core ou se são abstrações internas legítimas da infraestrutura.
7. Levantar todas as strings de texto visível ainda escritas direto no
   código, com arquivo e linha. Alimenta o item 8.
8. O `config.json` atual tem campo de versão de esquema? Existe alguma
   rotina de migração? (o commit `73112c5` menciona "migracao" — verificar o
   que de fato existe).
9. Onde está escrito o caminho `C:\PadelAlarm\`? Listar todas as ocorrências.
   Alimenta o item 7.1.

---

# ITEM 2 — Replicação seletiva no Cadastro de horários
**Agente:** `novidades` (B5) · depende da resposta 3 do item 1

**Problema:** hoje "Configurar para os dias da semana" é tudo ou nada. Com a
regra da v2 (horário pode ser alterado por dia), replicar tudo sobrescreve os
ajustes já feitos em dias específicos.

**O que fazer:**

- Checkbox ao lado de **cada linha** da lista de horários, na aba Cadastro de
  horários, marcando quais horários serão replicados para a semana.
- O botão "Configurar para os dias da semana" passa a agir **somente** sobre
  os horários marcados.
- Horário não marcado fica intacto: nem o horário, nem os bips, nem o estado
  das células daquele horário são tocados.
- Estado inicial dos checkboxes: **todos desmarcados**, exceto horários que
  ainda nunca foram replicados (os que hoje mostram "Ainda não toca"), que
  vêm marcados — é o caso mais comum.
- Com nenhum marcado, o botão fica desabilitado.
- O botão mostra a contagem: "Configurar para os dias da semana (3)".
- Confirmação antes de aplicar, dizendo quantos horários e quantos dias serão
  afetados, e quantas células travadas serão **puladas** (ver item 3).
- Depois de replicar, o aviso amarelo do topo e a linha vermelha "Ainda não
  toca" daquele horário somem sozinhos. **Validar que isso de fato acontece.**

**Testes:** replicar 1 de 14 horários não altera os outros 13; replicar com
zero marcados não faz nada; horário com alteração própria num dia não é
sobrescrito se não estiver marcado.

---

# ITEM 3 — Cadeado passa a ser a regra máxima
**Agente:** `mudancas` (B4) · **inverte uma regra existente**

**Regra antiga, a REMOVER do código, do `CLAUDE.md` e de toda a
documentação:** *"aplicar em todos ignora o cadeado — aplica mesmo nas
células bloqueadas"*.

**Regra nova:** célula com cadeado fechado **nunca** é alterada por nada.
Cadeado é a autoridade máxima do sistema.

Passa a respeitar o cadeado:

- "Aplicar a todos os dias deste horário"
- "Aplicar a todos os dias e horários"
- "Desativar dia", "Desativar manhã" e "Desativar tarde" no cabeçalho
- A replicação do item 2
- O reset automático da meia-noite (já respeitava — confirmar)
- Qualquer operação em lote futura

Única forma de alterar uma célula travada: abrir o cadeado antes, na mão.

**Textos a corrigir:**

- O aviso do diálogo do bip hoje diz "inclusive nas células com cadeado
  fechado". Passa a dizer que as travadas ficam de fora, **com a contagem**:
  por exemplo "3 células travadas não serão alteradas".
- Quando a operação não afetar nada porque tudo estava travado, avisar.
- Revisar a aba Regras, que descreve o comportamento antigo.

**Testes:** cada uma das operações da lista acima, com uma célula travada no
caminho, deixa aquela célula idêntica; a contagem mostrada bate com o número
real de células puladas.

---

# ITEM 4 — Camada de apresentação: MVP Passive View e desempenho da grade
**Pesquisa:** `pesquisa` + `supervisor-pesquisa` (trilha A)
**Implantação:** `tecnologias` (B6), **somente se aprovado**

**Contexto:** a estrutura atual (Core `netstandard2.0` / Infrastructure /
Desktop `net48`, DI com `Microsoft.Extensions.DependencyInjection` montada no
`Program.cs`) está correta e **não deve ser mexida**. A dúvida é só sobre a
camada de apresentação.

Dois objetivos, que caminham juntos: **testabilidade** (4.1 e 4.2) e
**desempenho da grade** (4.3). A grade tem ordem de 14 horários × 7 dias × 3
caixas, perto de 300 elementos — é a tela mais pesada do app e a que mais
sofre numa máquina Windows 7 modesta.

## 4.1 O que o `pesquisa` investiga

- Padrão Model-View-Presenter na variante **Passive View** para WinForms: a
  tela implementa uma interface de view, o presenter concentra a lógica e a
  tela não decide nada.
- Comparar com a variante Supervising Presenter e justificar a escolha.
- Como resolver telas pela DI (fábrica de telas) em vez de `new Tela()`.
- Como tratar `MessageBox` e exceções dentro do padrão — o projeto já tem
  `IMensageiro` e `ISeletorDeArquivo`, o que indica caminho já aberto.
- Desempenho de WinForms desenhado à mão com muitos elementos: double
  buffering, `SuspendLayout`/`ResumeLayout`, `BeginUpdate`/`EndUpdate`,
  repintura por região em vez da tela inteira, desenho próprio num único
  controle em vez de centenas de controles filhos, e o custo de handles do
  Windows (limite por processo) quando há muitos controles.
- Custo real de aplicar tudo isso num projeto WinForms escrito 100% em
  código, sem designer.

## 4.2 Critério de decisão

Fica com o `supervisor-pesquisa`, usando as medições 4 e 5 do item 1:

- Muita lógica dentro das telas → **aprova** a refatoração, incremental, uma
  tela por vez, começando pela `TelaDeGrade`.
- Pouca lógica → **reprova**, registra o porquê em `parecer-pesquisa.md` e o
  agente `tecnologias` não roda.

Em qualquer dos dois casos, o orquestrador **avisa o Iago do veredito antes
de o `tecnologias` começar**, e segue sem esperar resposta, salvo se o
parecer apontar risco ao visual.

## 4.3 Desempenho — o que tem de melhorar

Independentemente do veredito sobre MVP, estes pontos entram, desde que
nenhum altere um pixel:

- **Montar a grade uma vez só.** Alterar uma célula não pode recriar a
  matriz inteira; só a célula afetada é atualizada e repintada.
- **Repintura por região.** Usar `Invalidate(retangulo)` da célula ou da
  linha, nunca `Invalidate()` da tela toda, exceto quando a grade inteira
  realmente mudou.
- **Operação em lote é uma repintura só.** "Aplicar a todos os dias e
  horários", "Desativar dia" e a replicação do item 2 calculam tudo em
  memória e repintam uma vez no fim, não uma vez por célula.
- **Double buffering ligado** nos controles que desenham a matriz, para
  acabar com tremulação.
- **Reaproveitar pincéis, canetas e fontes.** Nada de criar objeto de
  desenho dentro do `OnPaint`; manter campos estáticos ou de instância e
  liberar no `Dispose`.
- **Desenhar só o que está visível.** Com rolagem, pular as linhas fora da
  área visível.
- **Nada de busca linear dentro do desenho.** Índice por (horário, dia) num
  dicionário, resolvido antes de pintar.
- **Nenhum acesso a disco durante o desenho.** Leitura e gravação do
  `config.json` ficam fora do caminho de repintura; a gravação continua
  adiada, como já faz o `GravacaoAdiada`.

## 4.4 Restrições inegociáveis

- **Zero mudança visual.** O `qa-app` roda antes e depois de cada tela e os
  roteiros têm de dar idêntico.
- Uma tela por commit.
- O ganho de testabilidade tem de aparecer em teste: cada presenter novo vem
  com teste unitário que antes só era possível via UI Automation.
- O ganho de desempenho tem de aparecer em número: refazer as medições da
  resposta 5 do item 1 e registrar antes/depois em `docs/v3/desempenho.md`.
  **Nenhuma medição pode piorar.**

---

# ITEM 5 — Varredura de clean code
**Agente:** `higiene` (B1) · primeiro da trilha B

Analisadores no build, que é o que pega problema de forma determinística:

- `Microsoft.CodeAnalysis.NetAnalyzers`
- `Roslynator.Analyzers`
- `SonarAnalyzer.CSharp`
- `.editorconfig` na raiz travando as convenções já definidas no `CLAUDE.md`:
  PascalCase para classes, métodos, propriedades e constantes; `_camelCase`
  para campo privado; `camelCase` para local e parâmetro; `I` na frente de
  interface; chave sempre em linha nova; `var` só com tipo óbvio na linha;
  sem abreviação.
- `Directory.Build.props` na raiz aplicando tudo nos quatro projetos.
- Começar com os avisos **não** quebrando o build; corrigir; só então avaliar
  `TreatWarningsAsErrors`.

Depois de configurado, corrigir o que aparecer, em commits separados por tipo
de problema. Nada de correção automática em massa sem revisão.

Fica para o `revisor` e para a skill `code-review`, que analisador não pega:

- Nome que não diz o que a coisa faz.
- Classe com mais de uma responsabilidade.
- Interface declarada na camada errada (ver resposta 6 do item 1).
- Método longo demais para ser lido de uma vez.
- Duplicação de regra entre Core e Desktop.

---

# ITEM 6 — Modo Edição sem a faixa amarela
**Agente:** `mudancas` (B4)

- Remover a barra amarela "MODO EDIÇÃO LIGADO" do topo da tela de grade. O
  botão amarelo do cabeçalho ("Desligar Modo Edição") já comunica o estado.
- **Consequência a resolver:** essa faixa também servia de retorno de ação
  ("Bips gravados. Onde: no horário 09:45-11:00, de segunda a domingo…").
  Esse aviso passa a ser um **toast** no canto inferior direito, que some
  sozinho em 3 segundos, sem bloquear a tela.
- O toast segue o visual já existente do app — sem inventar estilo novo.
- O texto do toast já nasce com a regra nova do item 3 (nada de "inclusive
  nas células com cadeado fechado").
- O toast não pode disparar repintura da grade inteira (ver item 4.3).

---

# ITEM 7 — Pasta flexível, versionamento e migração do config.json
**Agente:** `dados` (B2)

**Problema:** ao instalar uma versão nova, o `config.json` antigo não pode
ser perdido nem ficar incompatível. A grade, os cadeados e os sons precisam
sobreviver.

## 7.1 Pasta raiz flexível — substitui a regra do caminho fixo

**Regra antiga, a REMOVER:** *"arquivos em pasta fixa `C:\PadelAlarm\`"*.

**Regra nova:** a raiz do app é **a pasta onde o `.exe` está**
(`AppDomain.CurrentDomain.BaseDirectory`). `config.json`, `/sons` e `/logs`
ficam ao lado do executável, onde quer que ele esteja.

- Funciona em `C:\PadelAlarm\`, em outro disco, no pendrive, e numa cópia de
  teste no PC de desenvolvimento, sem mudar uma linha.
- Na abertura, o app testa se consegue escrever na própria pasta. Se não
  conseguir (caso de `C:\Program Files\`), cai para
  `%ProgramData%\PadelAlarm\` e registra no log onde foi parar.
- Centralizar isso em `CaminhosDoApp.cs`, que já existe no Core. Nenhum
  outro arquivo pode ter caminho escrito à mão (ver resposta 9 do item 1).
- `C:\PadelAlarm\` continua sendo a pasta **recomendada** de instalação no
  PC do clube — vira convenção, não regra de código.

## 7.2 Esquema versionado

- Campo `versaoDoEsquema` no `config.json` — número do **formato do arquivo**,
  não da versão do app. Começa em 1.
- Constante no código com a versão de esquema que aquele app entende.

## 7.3 Migrações encadeadas

- Interface `IMigracao` com `De`, `Para` e `Aplicar(documento)`.
- Uma classe por salto: `Migracao1Para2`, `Migracao2Para3`, e assim por
  diante. Nunca uma migração "de qualquer versão direto para a atual".
- Um executor roda em cadeia: config na v1 com app na v4 aplica 1→2, 2→3,
  3→4 em sequência. Isso é necessário porque não se controla quando o PC do
  clube é atualizado.

Exemplo do que uma migração é, no caso de renomear um campo:

```csharp
public class Migracao1Para2 : IMigracao
{
    public int De => 1;
    public int Para => 2;

    public void Aplicar(JObject documento)
    {
        documento["campoToqueTempo"] = documento["campoToque"];
        documento.Remove("campoToque");
    }
}
```

## 7.4 Sequência de arranque do app

Nesta ordem, **antes** de montar os serviços e antes de o agendador começar a
contar:

1. Resolve a pasta raiz (7.1).
2. Abre o `config.json` e lê o `versaoDoEsquema`.
3. Igual à do app → segue normal.
4. Menor → faz backup, roda as migrações em cadeia, grava, segue.
   Silencioso: o usuário não percebe nada.
5. Maior (alguém voltou para uma versão antiga) → **não mexe no arquivo**,
   abre avisando que o config é de uma versão mais nova. Migração só anda
   para frente.
6. Arquivo inexistente → cria do zero com os padrões.
7. Migração que estourar → **não sobrescreve nada**, mantém o original
   intacto e avisa. Melhor subir sem config do que apagar a grade do clube.

Toda migração executada entra no log, com data e o salto feito.

## 7.5 Tolerância

- Campo novo que o arquivo antigo não tem → entra com o valor padrão, sem
  precisar de migração.
- Campo que sumiu do código mas ainda está no arquivo → ignorado em silêncio.
- Só precisa de classe de migração quando o dado tem de ser **transformado**:
  renomeado, convertido, dividido ou recalculado.

## 7.6 Backup

- Antes de migrar, copiar para `config.v{N}.bak.json` na mesma pasta.
- Manter os três backups mais recentes; apagar os mais antigos.

## 7.7 Teste de regressão

- Guardar no repositório um `config.json` de exemplo de **cada versão já
  liberada**, em `PadelAlarm.Tests/configs/`.
- Teste automático que carrega cada um deles e confere que a grade, os
  cadeados, os bips e os sons chegam corretos na versão atual.
- Esse teste é o que trava a regressão: mudar o formato sem escrever a
  migração quebra o build.

## 7.8 Regra dos sons na atualização

Decisão do Iago: pasta `/sons` única, sem separar fábrica de próprios.

- A atualização **sobrescreve** os sons de fábrica — versão nova pode trazer
  som melhor com o mesmo nome.
- A atualização **nunca apaga** nenhum arquivo que já esteja na pasta.
- Som que o clube adicionou nunca é tocado.
- Se um som estiver selecionado na configuração, continua selecionado depois
  da atualização, mesmo que o arquivo tenha sido substituído.

---

# ITEM 8 — Strings para resources
**Agente:** `recursos` (B3) · usa o levantamento da resposta 7 do item 1

Todo texto visível ao usuário sai do código e vai para `.resx`.

- `Textos.resx` em `PadelAlarm.Desktop` → rótulos, botões, títulos de tela,
  mensagens de diálogo, textos de menu e de bandeja.
- `Mensagens.resx` em `PadelAlarm.Core` → textos de regra de negócio:
  descrição do bip, motivo de recusa de som, conflito de horário, descrição
  de alteração.
- Boa parte do trabalho é **mover** o que já está centralizado em
  `NomesDeDias.cs`, `TextoDaCelula.cs`, `DescricaoDeErro.cs`,
  `DescricaoDeBip.cs` e `AvisosDaConfiguracao.cs` — não é caçar string solta
  do zero.
- Sem Visual Studio na máquina, o `.resx` gera a classe tipada pelo próprio
  build em projeto SDK-style:
  `<EmbeddedResource Update="Textos.resx"><Generator>MSBuild:Compile</Generator></EmbeddedResource>`.
  O acesso continua sendo `Textos.BotaoSalvar`, com IntelliSense.
- Nome das chaves em português, seguindo a convenção do projeto.
- Mensagem com parâmetro usa marcador posicional (`{0}`), nunca concatenação.
- **Desempenho:** não ler recurso dentro de `OnPaint` nem dentro de laço de
  desenho. Resolver o texto uma vez e guardar em campo.
- Ao final, nenhuma string literal visível ao usuário pode sobrar em `.cs`.
  O `revisor` confere isso explicitamente.

---

# ITEM 9 — Distribuição (NÃO implementar nesta v3)
**Agente:** `auditor`, só documentação

O Iago vai decidir depois como mandar o app para o PC do clube. **Nenhum
agente implementa nada disso agora.** O que a v3 faz é deixar o terreno
pronto, o que já acontece com os itens 7.1 e 7.2.

Registrar em `docs/v3/distribuicao.md`, para a decisão futura:

- O PC do clube tem internet (roda o Gripo e o YouTube).
- Caminho A: `.zip` publicado, baixado pelo navegador, com um `atualizar.bat`
  que troca só o `.exe` e as DLLs e não encosta em `config.json`, `/sons` e
  `/logs`.
- Caminho B: instalador único (Inno Setup) fazendo o mesmo.
- Caminho C: atualização automática dentro do app — lê um `versao.json` numa
  URL uma vez por dia, baixa em segundo plano, avisa na bandeja e troca o
  executável na próxima abertura. Depende de ter onde hospedar.
- ClickOnce está **descartado**: instala em pasta escondida do perfil do
  usuário e recria essa pasta a cada atualização, o que levaria junto o
  `config.json` e os sons.

---

# FECHAMENTO

Depois de todos os itens, do `testes` e do `qa-app`:

1. Atualizar o `CLAUDE.md` com tudo que mudou — em especial a inversão da
   regra do cadeado (item 3), a pasta raiz flexível (item 7.1), o esquema
   versionado do config (item 7.2) e o padrão de strings em `.resx` (item 8).
2. Atualizar os agentes em `.claude/agents` que tenham ficado desatualizados.
3. Escrever `docs/v3/resumo.md`: o que mudou, o que ficou pendente, o que foi
   reprovado e por quê.
4. Escrever `docs/v3/desempenho.md` com as medições antes e depois.
5. Deixar a branch `v3` pronta para o Iago conferir. **Não** fazer merge em
   `main` nem em `v2` sem ele mandar.
