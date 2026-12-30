# Distribuição: opções para levar o app ao PC do clube

Registro das opções. A v3 ficou com o caminho A, com o `atualizar.cmd` no lugar do `atualizar.bat` (passo a passo em
[liberar-versao.md](liberar-versao.md)). Os caminhos B e C não foram feitos.

## O que se sabe

- O PC do clube tem internet: roda o Gripo e o YouTube.
- É Windows 7. O app precisa do .NET Framework 4.8, que no Windows 7 exige o Service Pack 1. Se o PC do clube já tem os
  dois: não verificado.
- `config.json`, `sons` e `logs` ficam na mesma pasta do executável. Atualizar não pode encostar neles.

## O que já existe

- `tools/empacotar.ps1` compila em Release e monta ou atualiza a pasta pronta. Copia só `.exe`, `.dll`, `.config` e os
  arquivos de `empacotamento/`; não mexe em `config.json` nem em `logs`. O destino padrão é `Documentos\AlarmePadel`.
  Precisa do código e do SDK, então serve para o PC do Iago, e não para o do clube.
- `Iniciar com o Windows.cmd`, `Nao iniciar com o Windows.cmd`, `atualizar.cmd` e `LEIA-ME.txt` vão junto na pasta.
- `atualizar.cmd` roda no PC do clube: troca só o programa e guarda antes uma cópia da grade.
- O app não abre duas vezes na mesma pasta (`InstanciaUnica`).

## Caminhos

| | A: `.zip` + `atualizar.bat` | B: instalador (Inno Setup) | C: atualização automática |
|---|---|---|---|
| Como é | Baixa o `.zip` pelo navegador e roda o `.bat`, que troca só o `.exe` e as DLLs | Um arquivo único que faz o mesmo | O app lê um `versao.json` numa URL uma vez por dia, baixa em segundo plano, avisa na bandeja e troca o executável na próxima abertura |
| Quem age no clube | Alguém baixa, extrai e roda | Alguém baixa e abre | Ninguém, depois da primeira instalação |
| Depende de | Um lugar para baixar, ou pendrive | O mesmo, mais o Inno Setup na máquina de quem gera | Hospedagem fixa e código novo no app |
| Risco principal | Rodar com o app aberto ou extrair na pasta errada | Aviso do Windows para programa sem assinatura | Uma versão ruim chega sozinha ao clube |

Nos três:

- desligar o PadelAlarm antes de trocar os arquivos, porque o Windows não deixa sobrescrever um `.exe` em uso;
- nunca encostar em `config.json`, `logs` e nos sons do Iago;
- guardar o `.exe` e as DLLs anteriores, para poder voltar.

O caminho C contraria a seção 6 do `CLAUDE.md` ("app desktop puro: nada online"). Escolhê-lo exige mudar essa regra e
conferir a conexão segura (TLS 1.2) no Windows 7.

## Descartado: ClickOnce

Instala em uma pasta escondida do perfil do usuário e a recria a cada atualização. O `config.json` e os sons iriam
junto.

## O que a v3 deixa pronto

- **Item 7.1, pasta raiz flexível:** o app funciona em qualquer pasta, então o instalador escolhe onde.
- **Item 7.2, versão no `config.json`:** o app novo lê a configuração antiga e a converte, sem recadastrar a grade.

## Sons de fábrica na atualização

Nada é apagado, e há duas regras:

- o `empacotar.ps1`, e o programa quando os dados ficam no ProgramData, trocam o som de fábrica que o clube não mexeu;
- o `atualizar.cmd` só copia o som que ainda não existe. Para um som melhorado chegar ao clube, ele precisa de nome novo.
