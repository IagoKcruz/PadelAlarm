# Calcula o numero da proxima versao e fecha a secao "Ainda nao lancada" do CHANGELOG.md com ele. Quem chama e o release.yml.
#
#   preparar-versao.ps1 -Tipo patch    3.0.0 vira 3.0.1: so conserto
#   preparar-versao.ps1 -Tipo minor    3.0.1 vira 3.1.0: novidade
#   preparar-versao.ps1 -Tipo major    3.1.0 vira 4.0.0: mudanca grande
#
# Sem nenhuma tag ainda, a primeira versao e a 3.0.0, seja qual for o tipo. Devolve so o numero.
param([Parameter(Mandatory)][ValidateSet('patch', 'minor', 'major')][string]$Tipo)

$ErrorActionPreference = 'Stop'
$raiz = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$ultima = git -C $raiz tag --list 'v*' | Where-Object { $_ -match '^v\d+\.\d+\.\d+$' } |
    ForEach-Object { [Version]$_.Substring(1) } | Sort-Object | Select-Object -Last 1
if ($LASTEXITCODE -ne 0) { throw 'O git nao listou as versoes ja lancadas.' }

$versao = if (-not $ultima) { '3.0.0' }
elseif ($Tipo -eq 'major') { '{0}.0.0' -f ($ultima.Major + 1) }
elseif ($Tipo -eq 'minor') { '{0}.{1}.0' -f $ultima.Major, ($ultima.Minor + 1) }
else { '{0}.{1}.{2}' -f $ultima.Major, $ultima.Minor, ($ultima.Build + 1) }

# Os pontos do padrao sao as letras com acento: o PowerShell 5.1 leria errado um acento escrito aqui.
$arquivo = Join-Path $raiz 'CHANGELOG.md'
$texto = [IO.File]::ReadAllText($arquivo)
$secao = [regex]::Match($texto, '(?ms)^(## Ainda n.o lan.ada)[ \t]*(\r?\n)(.*?)(?=^## |\z)')
if (-not $secao.Success -or -not $secao.Groups[3].Value.Trim()) {
    throw 'Escreva no CHANGELOG.md, na secao "Ainda nao lancada", o que mudou nesta versao.'
}

# A data e a de Brasilia: a maquina do GitHub usa outro fuso.
$hoje = [TimeZoneInfo]::ConvertTimeBySystemTimeZoneId([DateTimeOffset]::UtcNow, 'E. South America Standard Time')
$data = $hoje.ToString('dd/MM/yyyy', [Globalization.CultureInfo]::InvariantCulture)
$linha = $secao.Groups[2].Value
$titulos = $secao.Groups[1].Value + $linha + $linha + "## $versao - $data" + $linha
$texto = $texto.Remove($secao.Index, $secao.Groups[3].Index - $secao.Index).Insert($secao.Index, $titulos)
[IO.File]::WriteAllText($arquivo, $texto, (New-Object Text.UTF8Encoding $false))
$versao
