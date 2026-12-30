# Desempenho da grade (itens D1 a D5)

Um clique na grade custa hoje de um quarto a metade do que custava, e a atualização de 30 em 30 segundos deixou de
repintar. Nenhum pixel mudou. Um tempo piorou, como o parecer previa: abrir a aba Cadastro.

"Antes" é o commit `a3ffd71`; "depois", a branch `v3-desempenho`. O MVP ficou fora da v3 (`DECISOES-DO-IAGO.md`).

## Tempos

Medidos em 30/12/2026, nesta máquina (Windows 11), em Debug e com a máquina livre. Mediana de 3 rodadas do comando
abaixo; a variação entre elas foi de até 8 pontos na coluna Mudança.

"Relativo" é o tempo dividido pelo de um desenho fixo, para tirar da conta a oscilação do processador.

| Medida | Relativo | ms | Mudança | Pinturas | Área pintada |
|---|---|---|---|---|---|
| abertura, processo novo | sem relativo | 527 -> 451 | -13% a -15% | | |
| abertura, janela inteira | 9,92 -> 7,25 | 232 -> 177 | -23% a -29% | | |
| atualizar sem mudança (30 s) | 1,52 -> 0,07 | 31 -> 1,5 | -95% a -96% | 1 -> 0 | 100% -> 0 |
| pintar a grade inteira | 1,44 -> 1,44 | 29 -> 28 | -4% a +4% | 1 -> 1 | 100% -> 100% |
| checkbox | 1,69 -> 0,96 | 34 -> 19 | -39% a -44% | 1 -> 1 | 100% -> 40% (*) |
| checkbox, gravando em disco | 2,34 -> 1,06 | 47 -> 21 | -53% a -55% | 1 -> 1 | 100% -> 1,5% |
| cadeado | 1,80 -> 0,49 | 36 -> 9,5 | -72% a -73% | 1 -> 1 | 100% -> 1,5% |
| desativar ou reativar manhã | 1,94 -> 0,82 | 38 -> 16 | -56% a -59% | 1 -> 1 | 100% -> 32% (*) |
| desativar ou reativar dia | 1,83 -> 0,96 | 37 -> 19 | -48% a -51% | 1 -> 1 | 100% -> 40% (*) |
| aplicar a todos (serviço) | 4,56 -> 1,42 | 89 -> 28 | -67% a -69% | 1 -> 1 | 100% -> 77% |
| aplicar a todos (diálogo) | 5,45 -> 1,79 | 117 -> 38 | -66% a -68% | 1 -> 1 | 100% -> 77% |
| mouse de um checkbox a outro | 1,47 -> 0,02 | 29 -> 0,3 | -99% | 1 -> 0 | 100% -> 0 |
| rolar uma linha | 1,47 -> 1,40 | 29 -> 28 | -1% a -7% | 1 -> 1 | 100% -> 100% |
| **abrir a aba Cadastro depois de "aplicar a todos"** | 12,00 -> 14,64 | 237 -> 294 | **+21% a +24%** | | |

(*) Inclui a mensagem flutuante do clique anterior, que some na mesma pintura. O Windows entrega um retângulo só, e ele
junta a célula com o canto da mensagem. Sem mensagem na tela, a área é a da seção seguinte.

**Aba Cadastro:** o custo que "aplicar a todos" pagava com ela escondida passou para a hora de abri-la. A soma das duas
ações ficou igual (16,6 -> 16,1), e quem não abre a aba não paga.

Para repetir, sem abrir janela na tela (cerca de 1 min 20 s):

```
powershell -ExecutionPolicy Bypass -File tools\PadelAlarm.Medidor\comparar-tempos.ps1
```

## Cada item

| | Resultado | Aceite |
|---|---|---|
| D1, mouse | 0 pinturas de um checkbox a outro; o realce continua igual | cumprido |
| D2, calcular uma vez | sem ganho acima do ruído, como o parecer admitia; posições iguais depois de rolar, redimensionar, trocar fonte e mudar dados | cumprido |
| D3, pincéis e canetas | sem ganho acima do ruído; objetos GDI estáveis em 200 pinturas (89 e 89) | cumprido |
| D4, repintura por região | checkbox e cadeado de 0,5% a 10%, manhã 10%, tarde e dia 13%; sem mudança, 0 pinturas | cumprido, menos em cliques seguidos com a mensagem na tela (até 49%) |
| D5, só a aba visível | "aplicar a todos" 67% mais rápido; as abas atrasadas abrem iguais às de um app recém-aberto; as caixas marcadas continuam | cumprido, com o custo da aba Cadastro acima |

- **Imagens:** 90 capturas, 0 pixel de diferença. São as 80 da B5 e 10 novas, geradas com o código de antes.
- **Repintura parcial:** 148 ações, em janela normal e estreita: nenhuma sobra e nenhuma ação com mais de 1 pintura.
- **Testes:** de 608 para 633.

## O modo repintura acusa um campo esquecido?

Tirei da comparação um campo de cada vez e rodei o modo:

- **acusou 11 de 13:** cadeado, alteração temporária, bip final, bip pré-final, minutos, horário da célula, horário da
  linha, cabeçalho, realce, dia de hoje e horário em andamento
- **não acusou 2:** "exceção tem período" e "exceção tem minutos". Nas ações do roteiro eles mudam sempre junto com
  outro campo, que já repinta a célula. Quem os protege é o teste `AreaAlteradaTests`, que muda um por vez

**Campo novo desenhado na célula tem de entrar em `Grade/AreaAlterada.cs` e no `AreaAlteradaTests`.** Senão a célula
velha fica na tela.

## Sobre o medidor

- As 4 imagens `grade-mouse-*` eram idênticas entre si: o Windows tirava o mouse da grade antes da foto, e nenhuma
  mostrava o realce. As 3 `grade-realce-*` mostram.
- O despejo de textos usado na etapa dos recursos não veio para `tools/`. Era ele que pedia a variável `EXEMPLOS`.
- Outros modos do `PadelAlarm.Tests.exe` do medidor: `capturas <pasta>`, `comparar <antes> <depois>` e
  `repintura <pasta>`. As imagens só valem nesta máquina e nesta escala.

## Não verificado

- Windows 7 e o PC do clube: conferir a grade a olho na instalação.
- Outras escalas de tela além da desta máquina.
- A repintura parcial foi conferida por simulação do que o Windows copia para a tela, e não lendo a tela.
