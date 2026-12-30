# Adendo à ordem de serviço v3 — PadelAlarm

Continuação do `ORDEM-DE-SERVICO-v3.md`, com os **itens 10 a 13**. Tudo aqui
entra **na mesma v3**, na mesma branch `v3`. Não é uma versão nova.

Valem sem alteração: a **REGRA DE OURO** (não mexer no design), as
convenções do `CLAUDE.md` e os portões de qualidade descritos no documento
original.

---

## ESTADO EM QUE O TRABALHO PAROU (29/12/2026, 18:00)

Ler `docs/v3/andamento.md` antes de qualquer coisa. Resumo:

- **B1 `higiene` e B2 `dados`: prontas e commitadas na `v3`.**
- **B3 `recursos` parou pela metade.** 27 arquivos alterados na pasta,
  **sem commit**, e o projeto **não compila** nesse estado. Há uma cópia na
  branch `v3-recursos-parcial`.
- O PadelAlarm em uso, em `Documents\AlarmePadel`, não foi alterado e
  funciona normalmente.

**Primeira coisa a fazer: terminar a B3** e deixar o projeto compilando de
novo. Só depois seguir para a B4 e para os itens deste adendo.

### Regra crítica enquanto houver trabalho sem commit

Vários agentes vão rodar ao mesmo tempo com arquivos de outro agente soltos
na pasta. Por isso:

- **Nenhum agente usa `git add -A`, `git add .` ou `git commit -a`.**
- Cada agente faz `git add` **apenas dos caminhos da própria zona**, listados
  um a um.
- Commit que arrastar arquivo de outra zona é erro grave: desfazer e refazer.

---

## OS AGENTES, AS ZONAS E AS LEVAS

O paralelismo aumenta a partir daqui, porque os itens novos mexem em **zonas
de arquivo que não se cruzam**. A regra que permite rodar vários agentes ao
mesmo tempo é esta: **cada agente é dono exclusivo de uma zona e não escreve
fora dela.**

### Zonas de arquivo (donos exclusivos)

| Zona | Dono | Caminhos |
|---|---|---|
| Entrega | `release` | `.github/`, `tools/`, `empacotamento/`, `CHANGELOG.md` |
| Documentação | `documentacao` | `MAPA.md`, `docs/v3/liberar-versao.md`, `docs/v3/por-que-nao-clickonce.md` |
| Núcleo | `estrutura-core` | `PadelAlarm.Core/` |
| Interface | `estrutura-ui` | `PadelAlarm.Desktop/` |
| Atualização | `atualizacao` | `PadelAlarm.Infrastructure/Atualizacao/` (nova pasta) e os pontos de entrada |

`documentacao` **não escreve** em `docs/v3/andamento.md`, `auditoria.md`,
`pesquisa.md` nem `parecer-pesquisa.md` — esses são de outros agentes.

Precisou mexer fora da própria zona: **não mexe**. Anota em
`docs/v3/pendencias.md` e o orquestrador decide.

### Começam agora, em paralelo com a cadeia que já existe

Estes dois não tocam em nenhum `.cs` e podem ser disparados **junto com a
retomada da B3**, sem risco de conflito:

| Agente | Entrega |
|---|---|
| `release` | item 10 inteiro |
| `documentacao` | item 13.1 e os dois documentos de apoio |

O `pesquisa` ganha um encargo novo: investigar os pontos do item 12.3. Se ele
já terminou, rodar de novo só para isso, e o `supervisor-pesquisa` em
seguida.

### A cadeia de código, atualizada

```
B3 recursos (terminar)
   → B4 mudancas
      → B5 novidades
         → B6 tecnologias  ∥  B7 estrutura-core
            → B8 estrutura-ui
               → B9 atualizacao
```

- **B6 e B7 correm juntos.** `tecnologias` mexe só no Desktop e
  `estrutura-core` só no Core. Se o MVP foi reprovado e o B6 não roda, o B7
  roda sozinho.
- **B8 `estrutura-ui` roda sozinho.** É o de maior risco visual e mexe no
  Desktop inteiro.
- **B9 `atualizacao` é o último.** Depende do `versao.json` e do
  `atualizar.cmd` que o `release` produz, do parecer do item 12.3, e do
  Desktop já estabilizado pelo B8.

### Por que não paralelizar mais

- `estrutura-core` disputaria o Core com B4 e B5 (regra do cadeado e
  replicação seletiva mexem no `GradeService`).
- `estrutura-ui` e `atualizacao` disputam o Desktop entre si.
- Supervisor precisa de algo pronto para supervisionar.

Fora isso, tudo que podia correr junto está correndo junto: **até quatro
agentes ao mesmo tempo** enquanto a cadeia anda.

### Portões de qualidade

Iguais aos da v3, aplicados a cada agente que escreveu código, inclusive aos
novos. `release` e `documentacao` terminam fora da cadeia: o `revisor` roda
para cada um quando chegar, sem esperar os outros.

### Commits

Prefixados pelo nome do agente: `release:`, `documentacao:`,
`estrutura-core:`, `estrutura-ui:`, `atualizacao:`.

---

# ITEM 10 — Lançamento de versão pelo GitHub
**Agente:** `release` · começa agora, em paralelo

O repositório remoto existe e o `git` já está autenticado nesta máquina:

```
git remote add origin https://github.com/IagoKcruz/PadelAlarm.git
```

O repositório é **público por enquanto**, decisão do Iago. Subir `main` e as
tags. A branch `v3` sobe quando o trabalho terminar, não antes.

Hoje não existe número de versão, nem tag, nem forma segura de atualizar o PC
do clube. Esta é a base de tudo que vem depois.

## 10.1 Número de versão

- Versão no assembly, vinda da tag do git (`v1.2.0` → `1.2.0`).
- O app mostra a versão na tela — **sem alterar o visual**, só texto onde já
  cabe (rodapé da configuração geral ou menu da bandeja).
- A versão vai para o log na abertura, junto com o registro da migração do
  config.
- Convenção de tag: `v{maior}.{menor}.{correção}`.
- **A versão do app e a `versaoDoEsquema` do `config.json` são números
  independentes.** Nunca amarrar um ao outro.

## 10.2 `atualizar.cmd` — a peça que falta hoje

O `tools/empacotar.ps1` preserva `config.json`, `/sons` e `/logs`, mas roda na
máquina do Iago e precisa do SDK do .NET. No PC do clube não há nada disso, e
o `LEIA-ME.txt` manda "copiar a pasta inteira", o que apagaria a configuração
do clube.

Criar um `atualizar.cmd` que vai **dentro do pacote** e roda no PC do clube,
sem dependência nenhuma:

1. Avisa que vai atualizar e pede confirmação.
2. Verifica se o PadelAlarm está aberto; se estiver, instrui a desligar pela
   bandeja e sai sem fazer nada.
3. Faz cópia do `config.json`.
4. Copia por cima **somente** `.exe`, `.dll` e `.config`.
5. Copia som novo apenas se ainda não existir no destino.
6. **Nunca apaga nada.**
7. Mostra a versão antiga e a nova no fim.

O `LEIA-ME.txt` é da zona do `documentacao`: o `release` anota o texto novo em
`docs/v3/pendencias.md` e o `documentacao` aplica.

## 10.3 Workflow do GitHub Actions

`.github/workflows/release.yml`:

- **Gatilho:** push de tag `v*`.
- **Runner `windows-latest`** — obrigatório, é WinForms em `net48`.
- Passos: checkout → `setup-dotnet` → build em Release → **roda os testes** →
  monta o pacote → compacta → cria o Release com o `.zip` anexado.
- **Teste que falha não publica.** Esta regra sozinha já evita mandar versão
  quebrada para o clube.
- O corpo do Release sai do `CHANGELOG.md`.
- Publicar junto um `versao.json` com número e data, que o item 12 consome.

`.github/workflows/ci.yml`: a cada push e pull request, build mais testes mais
analisadores, sem publicar nada.

## 10.4 Não duplicar a lógica de empacotamento

O `empacotar.ps1` tem de servir tanto à máquina do Iago quanto à Action.
Parametrizar o destino, não escrever o processo duas vezes.

## 10.5 `CHANGELOG.md`

- Uma seção por versão, em português, escrita para o Iago lembrar o que
  mudou — não para desenvolvedor.
- Criado já com o histórico anterior, reconstruído do `git log`.

---

# ITEM 11 — Quebrar as classes grandes
**Agentes:** `estrutura-core` (B7, só o `GradeService`) e `estrutura-ui`
(B8, os três do Desktop) · **item de maior risco**

## 11.1 O diagnóstico

Medição de 29/12/2026, antes da B1:

- 177 arquivos `.cs`, cerca de 14.700 linhas.
- 58 arquivos com menos de 30 linhas — um terço do projeto.
- **Quatro arquivos concentram 2.641 linhas, 18% de todo o código:**

| Arquivo | Linhas | Agente |
|---|---|---|
| `PadelAlarm.Desktop/Grade/MatrizDaGrade.cs` | 771 | `estrutura-ui` |
| `PadelAlarm.Desktop/Telas/TelaDeConfiguracaoGlobal.cs` | 698 | `estrutura-ui` |
| `PadelAlarm.Core/Application/GradeService.cs` | 600 | `estrutura-core` |
| `PadelAlarm.Desktop/Telas/JanelaPrincipal.cs` | 572 | `estrutura-ui` |

No Core: 45 arquivos para 2.790 linhas, com 21 abaixo de 30 linhas e o
`GradeService` com 600. Extremos, sem meio-termo.

**Causa:** o `CLAUDE.md` manda "um arquivo por classe", o que é correto, mas
sem um segundo critério de tamanho. Resultado: todo tipinho vira arquivo e
todo serviço vira monstro.

**Refazer a medição antes de agir** — as etapas B1 a B6 mudaram esses
números.

## 11.2 A regra nova

Acrescentar ao `CLAUDE.md`: **nenhuma classe passa de cerca de 300 linhas.**
Passou, é sinal de mais de uma responsabilidade — dividir por
responsabilidade, nunca por contagem de linhas.

## 11.3 Como dividir cada um

- **`GradeService` (600) — `estrutura-core`.** É o coração da regra de
  negócio. Separar: resolução em cascata dos três níveis, regra do cadeado,
  validação de sobreposição, operações em lote. **Esta é a divisão mais
  valiosa**, porque cada parte fica testável sozinha.
- **`MatrizDaGrade` (771) — `estrutura-ui`.** Separar o que desenha do que
  decide. Candidatos a sair: cálculo de geometria e posição (já há
  `GeometriaDaMatriz`), resolução de estado da célula, tratamento de clique
  e acerto de alvo, desenho propriamente dito.
- **`TelaDeConfiguracaoGlobal` (698) — `estrutura-ui`.** Separar por bloco:
  sons, minutagem padrão, dispositivos de áudio, volume. Cada bloco vira um
  controle próprio, montado pela tela.
- **`JanelaPrincipal` (572) — `estrutura-ui`.** Separar navegação entre abas,
  montagem do cabeçalho e coordenação das telas.

## 11.4 O que NÃO mexer

- **Arquivos pequenos de enum ficam como estão.** `TipoBip`, `DiaDaSemana`,
  `PeriodoDoDia`, `MotivoDaRecusaDeSom` — um enum por arquivo é o padrão da
  linguagem; agrupar piora.
- **As classes que só guardavam texto morrem na B3**, com o `.resx`
  (`NomesDeDias`, `TextoDaCelula`, `DescricaoDeErro`, `DescricaoDeBip`,
  `AvisosDaConfiguracao`). Se alguma sobrar, vai aqui.
- Não criar camada nem abstração nova só para reduzir linha. Dividir por
  responsabilidade real ou não dividir.

## 11.5 Disciplina da refatoração

- **Uma classe por commit.** Nunca duas ao mesmo tempo.
- `qa-app` roda antes e depois de cada divisão; os roteiros têm de bater.
- Os testes existentes passam **sem serem alterados**. Teste que precisou
  mudar é sinal de que o comportamento mudou — parar e revisar.
- Nenhuma medição de desempenho do item 4 pode piorar.

---

# ITEM 12 — Atualização automática e autostart
**Pesquisa:** `pesquisa` + `supervisor-pesquisa`
**Implantação:** `atualizacao` (B9)

## 12.1 Autostart que se corrige sozinho

Hoje o `empacotamento/Iniciar com o Windows.cmd` grava o caminho do `.exe` em
`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`. Se a pasta mudar de
lugar, o autostart aponta para o nada — e o `LEIA-ME` apenas avisa para rodar
o `.cmd` de novo.

- Na abertura, o app confere se a chave do registro aponta para ele mesmo.
- Apontando para outro caminho **e** a chave existindo, corrige sozinho e
  registra no log.
- Chave inexistente: **não cria**. Ligar o autostart continua sendo escolha
  explícita, pelo `.cmd`.
- O `.cmd` continua existindo, para ligar e desligar.

## 12.2 Autoupdater

O que o Iago quer: não precisar ir ao clube a cada versão.

- Uma vez por dia, o app lê o `versao.json` publicado pela Action.
- Versão de lá maior que a dele → baixa o `.zip` em segundo plano, para uma
  pasta temporária.
- Verifica a integridade do arquivo baixado antes de qualquer coisa.
- Avisa na bandeja: atualização pronta, reinicie o programa.
- **Nunca atualiza sozinho durante o dia.** Trocar o executável enquanto o
  clube está jogando é inaceitável — o app existe para tocar bip na hora
  certa.
- Na próxima abertura: aplica a troca (mesma regra do item 10.2), roda a
  migração do config e sobe.
- Falhou em qualquer ponto (sem internet, download corrompido, arquivo em
  uso): **desiste em silêncio**, registra no log e tenta no dia seguinte. O
  app nunca deixa de tocar bip por causa de atualização.
- Botão "procurar atualização agora" na configuração geral, **sem alterar o
  visual**, usando o estilo de botão já existente.
- Opção de desligar a verificação automática.

## 12.3 O que o `pesquisa` investiga

- Trocar o próprio executável em Windows 7 com .NET Framework 4.8: como um
  processo substitui o próprio `.exe` com segurança (processo auxiliar,
  renomear em vez de apagar, `MoveFileEx` no reinício).
- **Baixar por HTTPS em `net48` no Windows 7**: versões de TLS suportadas e o
  que precisa ser habilitado explicitamente. Este é um ponto de falha
  conhecido e tem de ser confirmado antes de implementar.
- Verificação de integridade do download.
- Como ler um arquivo publicado no GitHub sem autenticação.

**Se a pesquisa apontar que TLS no Windows 7 é problema sério**, o
`supervisor-pesquisa` reprova o 12.2, mantém o 12.1 e o item 10, e registra o
motivo. A atualização continua manual, o que já é bem melhor que hoje.

## 12.4 ClickOnce — descartado, com motivo

Registrar em `docs/v3/por-que-nao-clickonce.md` (zona do `documentacao`),
para não ser rediscutido:

- Publicar exigiria Windows SDK ou Visual Studio, que não há na máquina.
- O `PadelAlarm.Desktop.csproj` é SDK-style, formato em que o
  `msbuild /t:Publish` não funciona; exigiria converter o projeto ou usar
  ferramenta de terceiro.
- O ClickOnce instala em pasta escondida e de nome variável dentro do
  AppData, e recria essa pasta a cada atualização — levaria junto o
  `config.json` e os sons.
- Não há configuração de autostart, e não há forma confiável de localizar o
  atalho `.appref-ms` criado pelo instalador — quebraria o autostart, o
  watchdog e o controle de instância única.
- Evitar o aviso de "editor desconhecido" exigiria certificado pago (a partir
  de cerca de US$ 219 ao ano), que desde 2023 obriga token físico ou HSM e
  desde fevereiro de 2026 vale no máximo cerca de 459 dias.
- Conclusão: o ClickOnce resolve distribuição para muitos usuários. Aqui é um
  PC. O custo não se paga.

## 12.5 As duas rotas de entrega

A diferença entre pendrive e GitHub é **só como o `.zip` chega ao clube**. O
passo que importa (desligar, rodar o `atualizar.cmd`, abrir) é idêntico.
Documentar as duas em `docs/v3/liberar-versao.md`, passo a passo, escrito
para o Iago seguir sem pensar.

---

# ITEM 13 — Achar as coisas no código
**Agentes:** `documentacao` (agora) e `estrutura-core` / `estrutura-ui`
(depois)

Queixa do Iago: é difícil achar onde uma coisa acontece quando vai mexer.

## 13.1 `MAPA.md` na raiz

Uma página ligando assunto a lugar no código. Não é documentação de API — é
índice para quem vai mexer. Linhas do tipo:

```
Regra do cadeado          → GradeService, método ResolverCelula
Cálculo do horário do bip → AgendadorService
Onde o config é gravado   → JsonConfiguracaoRepository
Desenho da grade          → MatrizDaGrade
Volume do Chrome          → ControleDaMusica
Migração do config        → (classe criada na B2)
```

- Primeira versão escrita pelo `documentacao`, a partir do `auditoria.md`.
- Atualizado pelo `estrutura-core` e pelo `estrutura-ui` depois de quebrarem
  as classes.
- Entra no `CLAUDE.md` como obrigação: mudou de lugar, atualiza o `MAPA.md`.

## 13.2 `csharp-lsp`

O Iago deixou esse plugin de fora. É o que dá "ir para a definição" e "achar
todos os usos" — resolve o problema de achar sem refatorar nada, e torna a
refatoração do item 11 bem mais segura.

**Pendente do Iago:** ativar o plugin antes do B7 começar.

---

# FECHAMENTO ATUALIZADO DA v3

Substitui o fechamento do documento original. Depois de todos os itens, do
`testes` e do `qa-app`:

1. Atualizar o `CLAUDE.md` com tudo que mudou: regra do cadeado invertida,
   pasta raiz flexível, esquema versionado do config, strings em `.resx`,
   limite de tamanho de classe (11.2), obrigação de manter o `MAPA.md`
   (13.1), versionamento por tag e processo de liberação (item 10),
   autostart autocorretivo (12.1).
2. Atualizar os agentes em `.claude/agents` que tenham ficado desatualizados.
3. Atualizar o `LEIA-ME.txt` do pacote com o `atualizar.cmd`.
4. Escrever `docs/v3/resumo.md`: o que mudou, o que ficou pendente, o que foi
   reprovado e por quê.
5. Escrever `docs/v3/desempenho.md` com as medições antes e depois.
6. Fazer uma liberação de teste de ponta a ponta: criar a tag, deixar a Action
   rodar, baixar o `.zip` do Release e rodar o `atualizar.cmd` numa **cópia**
   da pasta — sem tocar na instalação real em `Documents\AlarmePadel`.
7. Subir a branch `v3`. **Não** fazer merge em `main` sem o Iago mandar.
8. Apagar a branch `v3-recursos-parcial` depois que a B3 estiver commitada.

## Decisões pendentes do Iago

- Ativar o plugin `csharp-lsp` (13.2).
- Aprovar ou não a refatoração MVP, depois de ler o parecer (item 4 do
  documento original).
