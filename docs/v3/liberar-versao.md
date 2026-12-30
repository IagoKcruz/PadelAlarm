# Como liberar uma versão

Há duas rotas, e a diferença é só como o `.zip` chega ao clube. A parte 3, no PC do clube, é igual nas duas.

| Rota | Quando usar | Faça |
|---|---|---|
| **GitHub** | O normal, depois que o repositório estiver no ar | Partes 1, 2A e 3 |
| **Pendrive** | Sem GitHub, ou se o PC do clube não conseguir baixar | Partes 1, 2B e 3 |

> **CONFERIR** marca o que foi escrito pelo combinado, antes de o arquivo existir. Tire a marca depois de testar.

## Parte 1. Preparar, no seu PC

1. **Escolha o número**, no formato `maior.menor.correção`:
   - só conserto: `1.2.0` vira `1.2.1`
   - novidade: `1.2.0` vira `1.3.0`
   - mudança grande: `1.2.0` vira `2.0.0`
2. **Escreva no `CHANGELOG.md`** uma seção com esse número e o que mudou, em português comum. Esse texto vira a descrição
   da versão no GitHub. **CONFERIR** o formato do título da seção.
3. **Faça o commit** e confirme que ele está na `main`, sem nada pendente:

   ```powershell
   cd C:\Users\Iago\repos\alamrPadel
   git switch main
   git status
   ```

   O `git status` tem de dizer "nothing to commit, working tree clean".

4. **Rode os testes.** Se algum falhar, pare aqui.

   ```powershell
   dotnet test PadelAlarm.sln -c Release
   ```

O número da tag é a versão **do app**. O `versaoDoEsquema`, dentro do `config.json`, é outro número: conta as mudanças de
formato do arquivo e só sobe quando o formato muda. Um não acompanha o outro, e não é para igualar os dois.

## Parte 2A. Gerar pelo GitHub

Só funciona depois do primeiro envio do repositório ao GitHub. Em 29/12/2026 ele ainda não tinha sido feito.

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
   **CONFERIR** o nome do `.zip`. O `versao.json` ao lado dele é para o app, não para você.
4. No PC do clube, abra essa mesma página no Chrome e baixe o `.zip`. Se a página não abrir lá, baixe no seu PC e leve no
   pendrive.

Siga para a parte 3.

## Parte 2B. Gerar para o pendrive

1. Monte o pacote em uma pasta **nova**, trocando o número:

   ```powershell
   powershell -ExecutionPolicy Bypass -File tools\empacotar.ps1 -Destino C:\Pacotes\PadelAlarm-1.2.0
   ```

   **CONFERIR** se há um parâmetro para o número da versão e se o script já entrega o `.zip` pronto.

   Use sempre o `-Destino`. Sem ele, o script atualiza `Documentos\AlarmePadel`, que é o PadelAlarm em uso.
2. **Não abra o programa dentro dessa pasta.** Ele criaria um `config.json` ali, e o pacote não pode levar nenhum.
3. Se o `.zip` não saiu pronto, clique com o botão direito na pasta e escolha "Enviar para", "Pasta compactada".
4. Copie o `.zip` para o pendrive.

Siga para a parte 3.

## Parte 3. Atualizar, no PC do clube

Faça fora do horário de jogo: com o programa desligado, nenhum bip toca.

1. **Copie a pasta inteira do PadelAlarm** para outro lugar, com a data no nome. É a sua volta garantida.
2. **Extraia o `.zip`** para uma pasta nova, na área de trabalho. Não rode nada de dentro do `.zip` nem extraia por cima
   da pasta do PadelAlarm.
3. **Desligue o PadelAlarm:** botão direito no ícone perto do relógio, "Desligar programa". Fechar a janela não desliga.
4. **Dê dois cliques em `atualizar.cmd`**, na pasta que você extraiu, e confirme. Se o Windows perguntar se confia no
   arquivo, permita. **CONFERIR** como ele descobre a pasta do PadelAlarm: sozinho, perguntando ou arrastando a pasta.
5. **Leia o final:** ele mostra a versão antiga e a nova. Se disser que o programa está aberto, nada foi mudado; volte ao
   passo 3.
6. **Abra o PadelAlarm** pela pasta de sempre, e não pela que você extraiu.
7. **Confira:**
   - a grade está igual, com os cadeados no lugar
   - o número novo aparece na tela (**CONFERIR** onde)
   - em "Configuração geral", o teste de som toca
8. Apague a pasta extraída. Guarde a cópia do passo 1 até a versão nova passar alguns dias sem problema.

O `atualizar.cmd` troca só o programa: não apaga nada e não mexe na grade nem no registro. Ele também guarda uma cópia do
`config.json` antes de começar (**CONFERIR** o nome).

## Se der errado: voltar para a versão anterior

O jeito mais simples é a cópia do passo 1: desligue o programa, guarde a pasta atual com outro nome e ponha a cópia no
lugar dela, com o mesmo nome de antes. O que mudou na grade depois da atualização não volta junto.

Se você não tem essa cópia:

1. Desligue o PadelAlarm. **Não abra a versão antiga ainda.**
2. Na pasta do PadelAlarm, veja se existe `config.v2.bak.json`. O programa novo só cria essa cópia quando muda o formato
   do `config.json`.
   - **Existe e foi criado nesta atualização** (veja a data): mova o `config.json` para outra pasta e troque o nome de
     `config.v2.bak.json` para `config.json`. O número é o do formato antigo; em atualizações futuras pode ser
     `config.v3.bak.json`. Havendo mais de um, use o criado nesta atualização.
   - **Não existe, ou é de outra atualização:** o formato não mudou. Deixe o `config.json` como está.
3. Ponha de volta os arquivos do programa antigo (`.exe`, `.dll` e `.config`), tirados do pacote da versão anterior.
   **CONFERIR** se o `atualizar.cmd` do pacote antigo aceita voltar a versão; se aceitar, use ele.
4. Abra e confira a grade.

A ordem importa: a versão antiga não entende o `config.json` novo e abriria sem a grade.

Se o PadelAlarm estiver em uma pasta em que o Windows não deixa gravar, como Program Files, o `config.json` e as cópias
dele ficam em `C:\ProgramData\PadelAlarm`. Nesse caso, copie também essa pasta no passo 1 da parte 3.
