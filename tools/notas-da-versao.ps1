# Grava em -Saida o trecho do CHANGELOG.md desta versao, que vira o texto do lancamento no GitHub.
# Falha se o trecho nao existir, para nao publicar versao sem explicacao.
param([Parameter(Mandatory)][string]$Versao, [Parameter(Mandatory)][string]$Saida)

$ErrorActionPreference = 'Stop'
$linhas = Get-Content -LiteralPath (Join-Path $PSScriptRoot '..\CHANGELOG.md') -Encoding UTF8
$titulo = '^## ' + [regex]::Escape($Versao) + '(\s|$)'
$dentro = $false
$notas = foreach ($linha in $linhas) {
    if ($linha -match '^## ') { $dentro = $linha -match $titulo }
    elseif ($dentro) { $linha }
}
$texto = ($notas -join "`n").Trim()
if (-not $texto) { "Falta no CHANGELOG.md a secao desta versao: ## $Versao - dd/mm/aaaa"; exit 1 }

$caminho = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Saida)
[IO.File]::WriteAllText($caminho, $texto + "`n", (New-Object Text.UTF8Encoding $false))
"Notas da versao $Versao gravadas."
