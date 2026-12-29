# Pendências da v3

## Volume da música a 100% quando o config.json não é lido

Anotado por `dados`. Já existia antes da v3 (`AplicativoNaBandeja.RecuperarVolumeDaMusica`
no commit `bf24f77` é igual) e não foi mudado.

- **`config.json` com defeito** (vira `.bak`) ou **ilegível** (preso por outro programa):
  o app sobe com os padrões, e o volume padrão é 100%. Na abertura ele leva o Chrome a
  100%, com o amplificador no máximo. Quando o arquivo está só preso, o volume certo
  continua gravado nele.
- **Arquivo de versão mais nova, ou que não converteu:** corrigido na v3. O app adota o
  volume em que o Chrome já está (30% se ele estiver mudo; nada, se estiver fechado), e a
  barrinha vale só até fechar.

Decisão para o Iago: usar a mesma regra nos dois primeiros casos.
