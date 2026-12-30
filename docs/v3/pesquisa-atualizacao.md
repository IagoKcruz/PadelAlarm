# Pesquisa do item 12.3: atualização automática

Feita em 29/12/2026, só com documentação pública. **Nada foi testado em Windows 7.** Marcas usadas:

- **[fonte]**: está no link citado
- **[busca]**: veio do resumo de uma busca; a página não foi aberta
- **[inferência]**: conclusão tirada das fontes
- **[memória]**: conhecimento geral, sem fonte conferida aqui

## Resposta curta

**TLS no Windows 7 é risco sério e ainda não está resolvido.** São três perguntas diferentes:

| Pergunta | Situação |
|---|---|
| A versão do TLS (1.2) | Contornável pelo código do app, provavelmente sem administrador |
| As cifras em comum com o GitHub | **Não confirmado.** Pode impedir tudo, e o app não tem como contornar |
| Os certificados raiz | **Não confirmado.** Depende de o PC do clube estar atualizado |

Recomendação ao `supervisor-pesquisa`: não aprovar o 12.2 como está. Aprovar só com a condição de o teste T2 (fim do
documento) passar no PC do clube. O 12.1 e o item 10 não dependem disto.

### O que ficou sem pesquisar

O modo automático do Claude Code bloqueou estas consultas, e elas não foram refeitas por outro caminho:

- o relatório do SSL Labs para `github.com` e `release-assets.githubusercontent.com`; o de `raw.githubusercontent.com`
  foi aceito, mas voltou sem resultado ("Resolving domain names")
- duas buscas sobre as cifras do GitHub e sobre falhas de download dele no Windows 7
- a página da Microsoft sobre o KB2677070 e um artigo sobre a marca da internet; desses dois há só o resumo da busca

`api.github.com` e `objects.githubusercontent.com` não chegaram a ser consultados. Portanto **não há aqui a lista de
cifras de nenhum servidor do GitHub**, nem a cadeia de certificados deles.

---

## 1. HTTPS em net48 no Windows 7 SP1

### 1.1 Versão do TLS

- O Windows 7 tem TLS 1.0 ligado; 1.1 e 1.2 aparecem como "Disabled"; 1.3 como "Not supported".
  [fonte: [Protocols in TLS/SSL](https://learn.microsoft.com/en-us/windows/win32/secauthn/protocols-in-tls-ssl--schannel-ssp-)]
- Um app para .NET 4.7 ou mais novo "uses the default security protocol configured in the OS".
  [fonte: [TLS no .NET Framework](https://learn.microsoft.com/en-us/dotnet/framework/network-programming/tls)]
- Juntando os dois: **net48 sem configuração, no Windows 7, tende a ficar no TLS 1.0.** [inferência]
- O .NET 4.8 instala no Windows 7 SP1; o 4.8.1 não aparece para ele.
  [fonte: [requisitos](https://learn.microsoft.com/en-us/dotnet/framework/get-started/system-requirements)]

### 1.2 Como ligar o TLS 1.2

| Meio | Efeito aqui | Administrador |
|---|---|---|
| `ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12` no código | Pede o 1.2 só neste app. **É o caminho indicado** | não |
| `SCHANNEL\Protocols\TLS 1.2\Client`, `DisabledByDefault=0` | Liga o 1.2 como padrão do sistema | sim (HKLM) |
| `SystemDefaultTlsVersions` | Não ajuda: já vale 1 em app 4.7+, e o padrão do Windows 7 é justamente o problema | sim (HKLM) |
| `SchUseStrongCrypto` | Já vale 1 em app 4.6+. Tira cifras fracas, não acrescenta nenhuma | sim (HKLM) |
| KB3140245 + `DefaultSecureProtocols` | Só para programas que usam WinHTTP | sim |

- A Microsoft recomenda não fixar a versão no código. O Windows 7 é a exceção que justifica fixar. Para não perder o
  TLS 1.3 no Windows 11, fixar só quando o sistema for o 7. [inferência]
- **Ponto a confirmar.** Que o pedido explícito funciona com o 1.2 apenas "desligado por padrão" é [memória]. A
  documentação diz que o registro tem precedência: "if SSL3 is disabled in the registry, it cannot be enabled using
  this member" ([SCHANNEL_CRED](https://learn.microsoft.com/en-us/windows/win32/api/schannel/ns-schannel-schannel_cred)).
  Se alguém gravou `Enabled=0` para o TLS 1.2 no PC do clube, o app não consegue ligar.

### 1.3 WinHTTP não é o caminho do .NET

`HttpWebRequest`, `WebClient` e `HttpClient` em net48 usam `SslStream` sobre o SChannel, e não o WinHTTP. O KB3140245
trata do WinHTTP: "The hotfix installer doesn't add the DefaultSecureProtocols value" e "The administrator must manually
add the entry".
[fonte: [KB3140245](https://support.microsoft.com/en-us/topic/update-to-enable-tls-1-1-and-tls-1-2-as-default-secure-protocols-in-winhttp-in-windows-c4bd73d2-31d7-761e-0178-11268bb10392)]
Ele não é necessário para o PadelAlarm. [inferência]

### 1.4 Cifras: o ponto crítico

Com TLS 1.2, o Windows 7 oferece por padrão
[fonte: [cifras do Windows 7](https://learn.microsoft.com/en-us/windows/win32/secauthn/tls-cipher-suites-in-windows-7)]:

| Família | AES-GCM | AES-CBC | Curvas |
|---|---|---|---|
| ECDHE com certificado **RSA** | **não existe** | sim | P-256, P-384 |
| ECDHE com certificado **ECDSA** | sim | sim | P-256, P-384 |
| DHE com RSA | sim | sim | não se aplica |
| RSA sem troca efêmera | sim | sim | não se aplica |

P-521 existe, mas vem desligada. X25519 e ChaCha20 não aparecem na lista.

O que isso significa para cada servidor [inferência]:

- certificado ECDSA e ECDHE-ECDSA-AES-GCM com P-256: **conecta**
- certificado RSA e só ECDHE-RSA-AES-GCM: **não conecta**, e nenhuma linha de código ou chave de registro resolve,
  porque a cifra não existe no sistema
- certificado RSA e alguma cifra CBC ainda aceita: conecta, até o servidor retirá-la

Há um caso parecido em outro projeto, com um app net48 no Windows 7: "Windows 7 Schannel has no ECDHE-RSA AES-GCM suite",
e o app não conectava a um servidor que só oferecia AES-GCM. É relato de terceiro.
[fonte: [epharm, PR 307](https://github.com/epharm-inkar/epharm/pull/307)]

O download passa por **mais de um servidor** (`github.com` e depois o de arquivos). Basta um recusar para não funcionar,
e abrir `github.com` não prova o segundo. O GitHub também pode mudar as cifras sem avisar: passar no teste hoje não
garante o ano que vem. Por isso a falha precisa ser silenciosa, como o 12.2 já pede.

### 1.5 Certificados raiz

- O Windows 7 busca a lista de raízes em `ctldl.windowsupdate.com` (`authrootstl.cab`); em condições normais, uma vez
  por semana. [busca: [KB2677070](https://support.microsoft.com/kb/2677070),
  [KB3004394](https://support.microsoft.com/en-us/kb/3004394)]
- Se esse endereço ainda atende o Windows 7 hoje, e se o PC do clube confia na cadeia do GitHub: **não confirmado**.
- Nunca desligar a validação do certificado para "fazer funcionar": o app baixaria um executável de qualquer um.

### 1.6 O YouTube abrir não prova nada

O Chrome traz a própria pilha de TLS e não depende das cifras do SChannel. [memória] O **Internet Explorer 11** usa o
SChannel, como o .NET, e por isso serve de teste simples.

---

## 2. Trocar o próprio `.exe` e as DLLs

O Windows não deixa apagar nem sobrescrever um executável em uso, mas deixa renomear.
[busca: [Go 21997](https://golang.org/issue/21997), [go-update 14](https://github.com/inconshreveable/go-update/issues/14)]
Os relatos não dizem a versão do Windows.

| Caminho | Queda de energia no meio | Veredito |
|---|---|---|
| Processo auxiliar que espera o app sair, renomeia o antigo e põe o novo | Pode parar entre dois arquivos; recuperável se houver anotação do andamento e os antigos guardados | **aplicável** |
| O app renomeia a si mesmo e reabre | Mesma janela, com DLLs já carregadas | reserva |
| `MoveFileEx` com `MOVEFILE_DELAY_UNTIL_REBOOT` | Roda no início do Windows, fora do nosso controle | **descartado** |
| `ReplaceFile` (`File.Replace`) | Guarda cópia do antigo, mas são "several steps"; a página não promete resistir a queda de energia | útil por arquivo |

Por que descartar o `MoveFileEx` no reinício
[fonte: [MoveFileExW](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-movefileexw)]:

- "can be used only if the process is in the context of a user who belongs to the administrators group or the
  LocalSystem account"
- "the return value cannot reflect success or failure in moving or deleting the file"

**Nenhum caminho troca vários arquivos de uma vez só.** O que dá resistência é a ordem [inferência]:

1. baixar e extrair para uma pasta no **mesmo disco** do app, e conferir a integridade ali
2. gravar um arquivo de andamento ("trocando 1.2.0 por 1.3.0")
3. renomear cada arquivo antigo para `.antigo`, sem apagar
4. mover os novos, com o `PadelAlarm.exe` por último
5. abrir a versão nova; só depois de ela subir bem, apagar o andamento e os `.antigo`

Se a energia cair entre 3 e 4, o `PadelAlarm.exe` pode não existir, e o autostart não abre nada: **o clube fica sem
bip**. O app não conserta isso, porque é ele que falta. Saídas:

- o autostart chamar um iniciador pequeno, que nunca é trocado e que termina ou desfaz a troca pendente; ou
- cada versão em sua pasta, com o iniciador escolhendo qual abrir. É o mais resistente, mas muda a estrutura da pasta

As duas mudam o que o 12.1 descreve: ver "Perguntar ao Iago".

---

## 3. Integridade

**SHA-256 no `versao.json` do mesmo Release**

- protege de download cortado ou corrompido e de `.zip` trocado sem trocar o `versao.json`
- **não protege** de conta do GitHub comprometida: quem troca o `.zip` troca também o hash
- a API do GitHub já devolve um campo `digest` por arquivo
  ([fonte](https://docs.github.com/en/rest/releases/assets)), com o mesmo limite de confiança
- Release imutável: "All files attached to the release [...] are protected from modification or deletion"
  ([fonte](https://docs.github.com/en/code-security/supply-chain-security/understanding-your-software-supply-chain/immutable-releases)).
  Impede alterar uma versão publicada, mas não impede publicar uma nova maliciosa [inferência]

**Assinatura própria, com a chave pública dentro do app**

- o net48 tem o necessário, sem pacote novo: `RSACng` existe desde o 4.6 e `VerifyData` confere a assinatura
  ([fonte](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.rsacng?view=netframework-4.8));
  falta testar no Windows 7
- só protege da conta comprometida se a chave privada ficar **fora do GitHub**. Como segredo da Action, quem controla o
  repositório pode usá-la [inferência]
- custo: assinar à mão, na máquina do Iago, a cada versão; o lançamento deixa de ser só criar a tag
- risco: chave perdida obriga a ir ao clube com pendrive; chave vazada anula a proteção
- a versão tem de estar dentro do que é assinado, para ninguém reapresentar uma versão antiga

Recomendação: SHA-256 é o mínimo. Atualização automática instala e executa código sem ninguém olhar, então a escolha de
ficar só no hash deve ser do Iago. Verificação em duas etapas na conta do GitHub ajuda nos dois casos.

---

## 4. Ler do GitHub sem autenticação

- O endereço fixo termina em `/releases/latest/download/nome-do-arquivo`.
  [fonte: [Linking to releases](https://docs.github.com/en/repositories/releasing-projects-on-github/linking-to-releases)]
- Há redirecionamento para o servidor de arquivos, e o `HttpWebRequest` segue sozinho. [memória] Registrar no log em
  qual servidor falhou.
- **Não usar a API:** sem autenticação são "60 requests per hour", por endereço IP.
  [fonte: [limites](https://docs.github.com/en/rest/using-the-rest-api/rate-limits-for-the-rest-api)]
- Releases: "There is no limit on the total size of a release, nor bandwidth usage"; cada arquivo abaixo de 2 GiB.
  [fonte: [About releases](https://docs.github.com/en/repositories/releasing-projects-on-github/about-releases)]
- O `versao.json` deve trazer o endereço do `.zip` **daquela tag**. Se o app usar `latest` nos dois, uma publicação no
  meio mistura um hash antigo com um `.zip` novo. [inferência]
- **Repositório privado quebra a atualização:** só "anyone with read access" vê os Releases (mesma fonte). O app
  passaria a receber erro. Não embutir token: qualquer um extrai do `.exe`. A saída seria um segundo repositório
  público, só com os Releases.

---

## 5. Marca da internet e SmartScreen

- Quem grava a marca é o programa que baixa, por vontade própria: "internet clients must explicitly mark their
  downloads". [busca: [textslashplain](https://textslashplain.com/2016/04/04/downloads-and-the-mark-of-the-web/)]
- `WebClient`, `HttpClient` e a extração por `ZipFile` não gravam a marca. [inferência; conferir no T4]
- Sem a marca, o aviso do SmartScreen ao abrir não deve aparecer, no 7 nem no 11. [inferência]
- No Windows 7, o SmartScreen é do Internet Explorer; o do sistema veio no 8. [memória]
- `.zip` baixado pelo **Chrome** recebe a marca, e a extração pelo Explorer a repassa. [memória] Na rota manual, usar
  Propriedades, Desbloquear no `.zip` antes de extrair.
- O antivírus é outra coisa: pode barrar um `.exe` sem assinatura mesmo sem a marca. Se há antivírus no PC do clube:
  não verificado.

---

## Classificação

**Aplicável agora, sem depender do teste:** SHA-256 no `versao.json`; endereço do `.zip` por tag; Desbloquear no `.zip`
nas instruções da rota manual.

**Aplicável depois, se o T2 passar:** 12.2 com TLS 1.2 pedido no código; processo auxiliar com andamento gravado e
`.antigo` guardados; falha silenciosa com o motivo no log.

**Descartado:** `MoveFileEx` no reinício (exige administrador e não informa falha); KB3140245 (é do WinHTTP); mexer em
HKLM pelo app (exige administrador e afeta o PC inteiro); API do GitHub (limite por IP); token dentro do app; desligar a
validação do certificado.

---

## Só dá para confirmar no PC do clube

| | O que fazer | Passou se | Se falhar |
|---|---|---|---|
| T1 | Tecla Windows + R, digitar `winver` | Aparece "Service Pack 1" | Sem SP1 não há .NET 4.8: nem o app roda |
| T2 | Abrir o **Internet Explorer 11** (não o Chrome) e colar o endereço de um arquivo de Release, terminado em `/releases/latest/download/versao.json` | O arquivo baixa sem erro nem aviso de certificado | 12.2 reprovado; atualização manual |
| T3 | Rodar um `.exe` de teste em net48, que pede TLS 1.2 e baixa o mesmo arquivo | Diz "baixou" e mostra o hash certo | Se o T2 passou, o problema está no código ou no registro |
| T4 | No arquivo que o T3 baixou: botão direito, Propriedades | Não aparece "Desbloquear" | Tratar a marca antes de abrir o `.exe` novo |

- O T2 exige um Release já publicado. Antes disso, serve o arquivo de Release de qualquer projeto público no GitHub.
- No T2, "página não pode ser exibida" indica TLS ou cifra; aviso de certificado indica a raiz. O site do GitHub
  aparecer feio no IE é normal e não conta.
- O T2 é um bom sinal, mas a prova é o T3, que usa o mesmo caminho do app. O `.exe` ainda não existe: é tarefa pequena
  do `atualizacao`.
- Não testar pelo PowerShell do Windows 7: a versão 2.0 roda sobre o .NET antigo e pode falhar sem motivo real.
  [memória]

## Perguntar ao Iago

1. O `CLAUDE.md` diz "app desktop puro: nada online" (seção 6). O 12.2 contraria isso; a regra muda se ele for aprovado?
2. Aceita o autostart apontar para um iniciador pequeno, em vez do `PadelAlarm.exe`? É o que protege de queda de energia
   no meio da troca, e muda o 12.1.
3. Basta o SHA-256, ou quer assinatura própria, com a etapa manual a cada versão?
4. O repositório vai continuar público? Se virar privado, a atualização automática para.
