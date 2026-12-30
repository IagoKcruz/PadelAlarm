# Como liberar uma versão

Há três rotas, e a diferença é só como o `.zip` é gerado e chega ao clube. A parte 3, no PC do clube, é igual em todas.

| Rota | Quando usar | Faça |
|---|---|---|
| **Botão no GitHub** | O normal | Logo abaixo, e a parte 3 |
| **Tag feita à mão** | Para escolher um número diferente do que o botão calcularia | Partes 1, 2A e 3 |
| **Pendrive** | Sem GitHub, ou se o PC do clube não conseguir baixar | Partes 1, 2B e 3 |

> Ainda falta ver funcionando:
>
> - o lançamento pelo GitHub, que só se confirma no primeiro
> - o `atualizar.cmd` no Windows 7

## O botão no GitHub

1. No `CHANGELOG.md`, escreva em "Ainda não lançada" o que mudou. Não ponha número nem data. Envie para a `main`.
2. Abra <https://github.com/IagoKcruz/PadelAlarm/actions/workflows/release.yml>, clique em **Run workflow**, deixe a branch
   em `main` e escolha o tipo:
   - **patch**, só conserto: `1.2.0` vira `1.2.1`
   - **minor**, novidade: `1.2.0` vira `1.3.0`
   - **major**, mudança grande: `1.2.0` vira `2.0.0`

   No primeiro lançamento o tipo não importa: ele é sempre o `3.0.0`.
3. O GitHub testa tudo, põe o número e a data no `CHANGELOG.md`, cria a tag e publica o `.zip`. Se ficar vermelho antes do
   passo "Enviar o CHANGELOG.md e a tag", nada mudou: conserte e clique de novo.
4. No seu PC, rode `git pull`: o GitHub fez um commit na `main`.

## Parte 1. Preparar, no seu PC

1. **Escolha o número**, no formato `maior.menor.correção`:
   - só conserto: `1.2.0` vira `1.2.1`
   - novidade: `1.2.0` vira `1.3.0`
   - mudança grande: `1.2.0` vira `2.0.0`
2. **Escreva no `CHANGELOG.md`** o que mudou, em português comum. O título da seção é o número, sem `v`, e a data:
   `## 1.2.0 - 15/01/2027`. Se já houver uma seção "Ainda não lançada", troque o título dela por esse. O texto vira a
   descrição da versão no GitHub, e sem a seção a versão não é publicada.
3. **Faça o commit** e confirme que ele está na `main`, sem nada pendente:

   ```powershell
   cd <pasta do repositório>
   git switch main
   git status
   ```

   O `git status` tem de dizer "nothing to commit, working tree clean".

4. **Rode os testes.** Se algum falhar, pare aqui.

   ```powershell
   dotnet test PadelAlarm.sln -c Debug
   ```

O número da tag é a versão **do app**. O `versaoDoEsquema`, dentro do `config.json`, é outro número: conta as mudanças de
formato do arquivo e só sobe quando o formato muda. Um não acompanha o outro, e não é para igualar os dois.

## Parte 2A. Gerar pelo GitHub

O repositório está no GitHub desde 30/12/2026. O primeiro lançamento por tag ainda não foi feito.

1. Envie a `main` e a tag, trocando `1.2.0` pelo seu número. O `v` na frente é obrigatório:

   ```powershell
   git push origin main
   git tag v1.2.0
   git push origin v1.2.0
   ```

2. Abra <https://github.com/IagoKcruz/PadelAlarm/actions> e espere a execução dessa tag terminar.
   - **Verde:** a versão está publicada.
   - **Vermelha:** nada foi publicado. Conserte, faça outro commit e use um número novo (`v1.2.1`). Não reaproveite a tag.
3. Abra <https://github.com/IagoKcruz/PadelAlarm/releases> e confira se a versão está lá com o `.zip` anexado.
   O arquivo se chama `PadelAlarm-1.2.0.zip`. O `versao.json` ao lado dele não precisa ser baixado: o programa não se atualiza sozinho.
4. No PC do clube, abra essa mesma página no Chrome e baixe o `.zip`. Se a página não abrir lá, baixe no seu PC e leve no
   pendrive.

Siga para a parte 3.

## Parte 2B. Gerar para o pendrive

1. Gere o `.zip`, trocando o número. Aqui ele vai sem o `v`:

   ```powershell
   powershell -ExecutionPolicy Bypass -File tools\empacotar.ps1 -Versao 1.2.0 -Lancamento C:\Pacotes
   ```

   No fim aparece `Pronto: C:\Pacotes\PadelAlarm-1.2.0.zip`. Se disser "Ja existe", esse número já foi gerado: apague o
   `.zip` antigo, se ele ainda não foi para o clube, ou use um número novo.

   Não esqueça o `-Lancamento`. Sem ele, o script atualiza `Documentos\AlarmePadel`, que é o PadelAlarm em uso.
2. Copie só o `.zip` para o pendrive. O `versao.json` que sai junto não precisa ir.

Siga para a parte 3.

## Parte 3. Atualizar, no PC do clube

Faça fora do horário de jogo: com o programa desligado, nenhum bip toca.

1. **Copie a pasta inteira do PadelAlarm** para outro lugar, com a data no nome. É a sua volta garantida.
2. **Extraia o `.zip`** para uma pasta nova, na área de trabalho. Não rode nada de dentro do `.zip` nem extraia por cima
   da pasta do PadelAlarm.
3. **Desligue o PadelAlarm:** botão direito no ícone perto do relógio, "Desligar programa". Fechar a janela não desliga.
4. **Dê dois cliques em `atualizar.cmd`**, na pasta que você extraiu. Se o Windows perguntar se confia no arquivo,
   permita.
   - Ele pergunta em que pasta está o PadelAlarm. Se for `C:\PadelAlarm`, só aperte Enter; se não, escreva o caminho.
   - Ele mostra a versão de hoje e a nova. Escreva `S` e aperte Enter.
   - Primeiro ele copia os arquivos novos ao lado dos antigos, terminados em `.novo`, e confere. Só depois troca.
5. **Leia o final:**
   - **"PRONTO, ATUALIZADO":** deu certo. Confira ali o número da versão nova.
   - **"NADA FOI MUDADO"** ou **"O PROGRAMA NAO FOI MUDADO":** ele diz o motivo. Resolva e rode de novo.
   - **"FICOU INCOMPLETA":** não abra o PadelAlarm. Rode o `atualizar.cmd` outra vez, com a mesma pasta.
6. **Abra o PadelAlarm** pela pasta de sempre, e não pela que você extraiu.
7. **Confira:**
   - a grade está igual, com os cadeados no lugar
   - o número da versão é o novo: botão direito no ícone perto do relógio, "Abrir (versão 1.2.0)". Ele também fica na
     aba "Registro de bips", na linha "PadelAlarm 1.2.0 aberto"
   - em "Configuração geral", o teste de som toca
8. Apague a pasta extraída. Guarde a cópia do passo 1 até a versão nova passar alguns dias sem problema.

O `atualizar.cmd` troca só o programa: não mexe na grade, no registro nem nos sons que já estão lá, e só acrescenta som
que falta. Por isso, um som de fábrica melhorado precisa de nome novo para chegar ao clube.

Antes de começar, ele guarda a grade ao lado do `config.json`, em `config.antes-de-atualizar-1.json`. Na vez seguinte é
`-2`, depois `-3`, sem escrever por cima das anteriores.

## Se der errado: voltar para a versão anterior

O jeito mais simples é a cópia do passo 1: desligue o programa, guarde a pasta atual com outro nome e ponha a cópia no
lugar dela, com o mesmo nome de antes. O que mudou na grade depois da atualização não volta junto.

Se você não tem essa cópia:

1. Desligue o PadelAlarm. **Não abra a versão antiga ainda.**
2. Na pasta do PadelAlarm, mova o `config.json` para outro lugar.
3. Ponha a grade de antes no lugar dele. Use o `config.antes-de-atualizar-` de **maior número**, que é o da última
   atualização, e troque o nome para `config.json`.
   - Se não houver nenhum, use o `config.v2.bak.json`, do mesmo jeito. É a cópia que o programa faz quando o formato do
     arquivo muda; o número é o do formato antigo, e no futuro pode ser `config.v3.bak.json`.
4. Extraia o `.zip` da versão anterior para uma pasta nova e rode o `atualizar.cmd` dela, como na parte 3. Ele aceita
   voltar: a "versão nova" que ele mostra será a mais antiga. As versões de antes do `atualizar.cmd` não têm esse
   `.zip`: para elas, só serve a cópia da pasta inteira.
5. Abra e confira a grade.

A ordem importa: a versão antiga pode não entender o `config.json` novo e abrir sem a grade.

Se o PadelAlarm estiver em uma pasta em que o Windows não deixa gravar, como Program Files, o `config.json` e as cópias
dele ficam em `C:\ProgramData\PadelAlarm`. Nesse caso, copie também essa pasta no passo 1 da parte 3.
