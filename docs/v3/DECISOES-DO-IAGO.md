# Decisões do Iago — 29/12/2026

Respostas aos pontos listados em "Esperando o Iago" no
`docs/v3/andamento.md`. Transmitidas por ele pelo celular.

## 1. Enviar para o GitHub — liberado (21:14)

- **Pode sobrescrever o commit do README** que existe no repositório remoto
  `https://github.com/IagoKcruz/PadelAlarm.git`. O Iago autorizou
  explicitamente. Não precisa juntar as histórias.
- **Usar o e-mail que já está configurado no git local.** Ele está ciente de
  que o repositório é público e de que o e-mail fica visível, e optou por
  manter. Não trocar para o e-mail anônimo do GitHub.
- O repositório é público por enquanto, decisão anterior dele.
- A branch `v3` sobe quando o trabalho terminar, não antes. Continua valendo:
  **nada de merge em `main` ou `v2`** sem ele mandar.

## 2. MVP (item 4 da ordem de serviço original) — FORA DA v3 (21:30)

**Esta decisão substitui a aprovação dada às 21:14.** O Iago aprovou o MVP
e, quinze minutos depois, voltou atrás: **o MVP sai da v3 e fica para uma
versão posterior.**

Motivo: é a parte mais cara da v3 e ele quer encurtar o tempo de execução.

- O agente `tecnologias` (B6) **não faz refatoração MVP**.
- A B6 fica **somente com o desempenho da grade** (itens D1 a D5 do parecer,
  com D4 e D5 já autorizados em `pendencias.md`).
- Não começar, não deixar pela metade, não criar presenter nenhum. Se algo
  de MVP já tiver sido feito depois das 21:14, desfazer.
- O material de pesquisa sobre MVP fica guardado para a versão seguinte.

## 3. `csharp-lsp` — continua sem ativação (21:14)

Ele não ativou o plugin. Seguir sem ele, como o próprio `andamento.md` já
previa. Não é bloqueio para a B7.

## 4. Para depois da v3 — anotado, não executar agora (21:30)

Combinados que o Iago quer tratar no dia seguinte, **sem efeito sobre a v3
em andamento**:

- Rever a forma de trabalho para gastar menos tempo relendo contexto a cada
  etapa.
- Separar as próximas versões em duas trilhas: uma de **funcionalidades
  novas do sistema** e outra de **trabalho técnico**.
- A refatoração MVP entra nessa trilha técnica.
