# Parecer do item 12.3: atualização automática

Do `supervisor-pesquisa`, em 29/12/2026, sobre `pesquisa-atualizacao.md`. Nada foi executado, nem aqui nem em Windows 7.

## Veredito

| Parte | Veredito |
|---|---|
| **12.1** Autostart que se corrige | **APROVADO, com as condições A1 a A5** |
| **12.2** Atualização automática (download, integridade e troca do `.exe`) | **REPROVADO na v3** |
| Item 10 e `atualizar.cmd` | Mantidos. A atualização continua manual |

**Escopo liberado para o `atualizacao` (B9):** o 12.1 e o que falta do 10.1 (versão no menu da bandeja e no registro).

**Motivo da reprovação.** O 12.3 manda reprovar se o TLS no Windows 7 for problema sério, e é essa a conclusão da
pesquisa. Conferi a base dela: o Windows 7 não tem nenhuma cifra ECDHE-RSA com AES-GCM. Se algum servidor do GitHub usar
certificado RSA e só aceitar essa família, o app não conecta e não há código que resolva. Ninguém sabe se é o caso.
Além disso, o 12.2 contraria o "nada online" do `CLAUDE.md`, e só o Iago muda essa regra.

**Pode ser reaberto** quando as três condições valerem:

1. o Iago aceitar a exceção ao "nada online"
2. o teste T3 passar no PC do clube
3. o Iago escolher como proteger a troca do `.exe` contra queda de energia

---

## 12.1: condições

A regra do adendo, ao pé da letra, tem um risco que a pesquisa não apontou: "aponta para outro caminho, corrige" faz
**qualquer cópia aberta tomar o autostart para si**.

- No clube: alguém abre o programa na pasta extraída do `.zip`. O autostart passa a apontar para ela, e o passo 8 de
  `liberar-versao.md` manda apagar essa pasta. No dia seguinte nada abre, e o clube fica sem bip.
- No PC do Iago: `tools/PadelAlarm.UiTests` abre cópias do app em pasta de teste. Se o autostart estiver ligado, ele
  deixaria de apontar para `Documents\AlarmePadel`.

A `InstanciaUnica` não impede: ela é por pasta.

| | Condição |
|---|---|
| A1 | Corrigir **só se o `.exe` apontado não existir mais**. Se existir, não mexer e registrar no log. É o defeito que o 12.1 descreve ("aponta para o nada") |
| A2 | Chave inexistente: não criar. Valor que não dá para interpretar: não mexer |
| A3 | Conferir só depois de a cópia assumir a instância única. Qualquer erro no registro do Windows vai para o log e não atrasa nem impede a abertura |
| A4 | Usar o mesmo valor do `.cmd`: nome `PadelAlarm`, caminho entre aspas, `PadelAlarm.Desktop.exe` |
| A5 | Os testes usam uma chave própria, nunca a `Run` verdadeira |

O A1 deixa um caso de fora: pasta copiada para outro lugar com a antiga ainda no disco. O autostart segue abrindo a
antiga, e o `.cmd` resolve. O A1 restringe o texto do adendo, então está nas perguntas; sem resposta, vale a versão
restrita.

`HKCU` não pede administrador. A `Infrastructure` é netstandard2.0 e pode precisar de pacote para acessar o registro
[memória]; se precisar, a leitura fica no Desktop, atrás de uma interface.

---

## 12.2: por parte

| Parte | Situação |
|---|---|
| Conexão | **Bloqueada.** Cifras e certificados raiz sem confirmação |
| Endereço do `versao.json` | Resolvido: o endereço fixo de `latest` está documentado |
| Integridade | SHA-256 já é publicado pelo `release`. Pega arquivo estragado, não conta invadida |
| Troca do `.exe` | **Sem solução fechada.** Queda de energia no meio pode deixar o clube sem `.exe`; as duas saídas mudam o autostart |

Correções à pesquisa, para quando for reaberto:

- **O programa é `PadelAlarm.Desktop.exe`**, não `PadelAlarm.exe`.
- **TLS 1.2 "provavelmente sem administrador" está otimista.** A página do KB3140245 diz que, no Windows 7, é preciso
  criar o `DisabledByDefault=0` do TLS 1.2, que fica em HKLM. A página trata do WinHTTP e talvez não valha para um app
  que pede o 1.2 no código, mas nenhuma fonte garante isso. Se o T3 falhar por aí, a saída é uma mudança única, como
  administrador, no PC do clube.
- **O T3 decide, não o T2.** O Internet Explorer tem opções próprias de TLS [memória] e pode falhar por uma caixa
  desmarcada. T2 com falha não encerra o assunto.
- **Misturar versões é pouco provável:** o nome do `.zip` leva o número, então um `latest` trocado no meio tende a dar
  "não encontrado", não arquivo errado. O endereço por tag continua melhor.
- **A ordem de troca difere:** a pesquisa põe o `.exe` por último, o `atualizar.cmd` põe primeiro. Cada uma serve ao seu
  método (renomear e copiar por cima); não juntar as duas.
- **O `atualizar.cmd` não serve de motor:** ele faz perguntas e espera tecla.
- **Lançamento de teste chega ao clube:** o `release.yml` publica toda tag como a mais recente.

---

## O que não depende da conexão

| Trabalho | Fazer agora? |
|---|---|
| 12.1, com A1 a A5 | **Sim** |
| Versão no menu da bandeja e no registro (10.1) | **Sim.** Só texto; conferir os roteiros que procuram "Abrir" |
| `.exe` de teste do T3, separado e fora do pacote do clube | Só depois da resposta 1 do Iago |
| Comparar versões, conferir SHA-256, trocar arquivos com andamento gravado | Dá para construir e testar sem rede, mas **não agora**: ficaria código parado no app, e a troca depende da resposta 3 |

Na v3 não entram o botão "procurar atualização agora", a opção de desligar nem código de rede.

**Se a conexão nunca funcionar:** nada se perde. O `.zip` chega pelo Chrome, se ele abrir a página no clube, ou por
pendrive, e o `atualizar.cmd` faz a troca. As duas rotas estão em `liberar-versao.md`. O preço é ir ao clube a cada
versão.

---

## Testes no PC do clube

| | Teste | Vale para |
|---|---|---|
| T1 | `winver` mostra "Service Pack 1" | Tudo: sem SP1 não há .NET 4.8 |
| T5 | Mudar a pasta de lugar, abrir o app, reiniciar o Windows: ele abre sozinho | Aceite do 12.1 |
| T6 | Rodar o `atualizar.cmd` sobre uma **cópia** da pasta. Só foi testado no Windows 11 | Rota manual |
| T2 | Internet Explorer 11 baixa um arquivo de Release | Indício para o 12.2 |
| T3 | `.exe` net48 de teste baixa o mesmo arquivo e mostra o hash certo | **Decide a conexão do 12.2** |
| T4 | O arquivo do T3 não mostra "Desbloquear" em Propriedades | 12.2 |

T1, T5 e T6 não travam a construção do 12.1; são para antes de confiar nele no clube.

---

## Conferência das fontes

| Afirmação | Resultado |
|---|---|
| Windows 7: TLS 1.0 ligado, 1.1 e 1.2 "Disabled", 1.3 não existe | **Fonte**, confere |
| Windows 7 sem ECDHE-RSA com AES-GCM; ECDHE-ECDSA e DHE-RSA têm GCM | **Fonte**, confere na lista da Microsoft |
| App 4.7+ usa o padrão do sistema; a Microsoft pede para não fixar a versão | **Fonte**, confere |
| O registro do Windows vence o pedido do app | **Fonte**, confere. A página lista suporte só a partir do Windows 8.1 |
| KB3140245 trata do WinHTTP e exige SP1 | **Fonte**, confere, com a ressalva acima |
| `MoveFileEx` no reinício exige administrador e não informa falha | **Fonte**, confere. Descarte correto |
| Endereço de `latest`; 60 consultas por hora por IP na API; leitura exige acesso ao repositório; campo `digest` | **Fonte**, confere |
| Release imutável protege os arquivos publicados | **Fonte**, confere no conteúdo; não localizei a frase exata citada |
| `RSACng` existe no net48 e tem `VerifyData` | **Fonte**, confere. Windows 7 não testado |
| Caso do epharm | **Fonte**, confere, mas é relato de terceiro |
| net48 sem configuração fica no TLS 1.0 | **Inferência**, coerente com as fontes |
| Ordem da troca e risco de ficar sem `.exe` | **Inferência**, coerente |
| Pedir TLS 1.2 no código basta | **Memória**. Não confirmado |
| Chrome não depende das cifras do Windows; redirecionamento automático; SmartScreen no Windows 7 | **Memória**. Não conferido |
| Renomear `.exe` em uso; atualização das raízes; quem grava a marca da internet | **Só resumo de busca**. Não conferido |

### Peso das consultas negadas

Não foram refeitas nem contornadas. O Iago decide sobre elas.

| Lacuna | Peso |
|---|---|
| SSL Labs dos dois servidores e as duas buscas sobre o GitHub no Windows 7 | **Alto.** É a pergunta que decide o 12.2. Mesmo com elas o T3 continuaria necessário, porque o resultado depende daquele PC |
| KB2677070 (certificados raiz) | **Médio.** O T3 responde na prática |
| Artigo sobre a marca da internet | **Baixo.** O T4 responde |

Nenhuma pesa no 12.1. Liberar as consultas poderia mostrar cedo que o 12.2 é inviável, mas não bastaria para aprová-lo.

## Risco ao visual

Nenhum no 12.1. A versão no menu da bandeja muda só o texto de um item que já existe, como o 10.1 pede. O botão do 12.2
não entra.

---

## Perguntas para o Iago

1. **O app pode acessar a internet só para se atualizar?** Hoje o `CLAUDE.md` diz "nada online". Se não, o 12.2 morre
   aqui e o T3 nem precisa ser feito.
2. **O autostart pode se corrigir só quando o programa apontado não existir mais?** Recomendo que sim; do jeito que está
   no adendo, uma cópia aberta por engano toma o lugar da certa.

Só se a resposta 1 for sim:

3. Aceita o autostart abrir um iniciador pequeno, que nunca é trocado, para resistir a queda de energia?
4. Basta o SHA-256, ou quer assinatura própria, com um passo manual a cada versão?
5. O repositório continua público? Se virar privado, a atualização automática para.
6. Quer liberar as consultas negadas, ou ir direto ao teste no PC do clube?
