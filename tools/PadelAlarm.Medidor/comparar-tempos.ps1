# Tempo, pinturas e area da grade antes e depois, na mesma sessao. Leva cerca de 1 min 20 s, com a maquina livre.
#   comparar-tempos.ps1                      a3ffd71 (antes do trabalho de desempenho) contra esta pasta
#   comparar-tempos.ps1 -Antes <commit>      outro ponto de partida
#   comparar-tempos.ps1 -SoCompilar          deixa tudo compilado, para a medida comecar na hora
# Nenhuma janela aparece: o medidor abre o app em uma area de trabalho escondida. Compila so em Debug.
param([string]$Antes = 'a3ffd71', [switch]$SoCompilar)

$ErrorActionPreference = 'Stop'
$raiz = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$pasta = Join-Path ([IO.Path]::GetTempPath()) 'PadelAlarmMedidor'
$commit = (git -C $raiz rev-parse --short "$Antes^{commit}")
if ($LASTEXITCODE) { throw "Commit nao encontrado: $Antes" }

$copia = Join-Path $pasta $commit
if (-not (Test-Path (Join-Path $copia 'PadelAlarm.sln'))) {
    New-Item -ItemType Directory -Force $copia | Out-Null
    $pacote = Join-Path $pasta "$commit.zip"
    git -C $raiz archive --format=zip -o $pacote $commit
    if ($LASTEXITCODE) { throw 'git archive falhou' }
    Expand-Archive $pacote $copia -Force
}

function Compilar([string]$codigo, [string]$rotulo) {
    dotnet build (Join-Path $PSScriptRoot 'PadelAlarm.Medidor.csproj') -c Debug --nologo -v q -clp:NoSummary "-p:Raiz=$codigo" "-p:Rotulo=$rotulo" | Out-Host
    if ($LASTEXITCODE) { throw "Nao compilou: $codigo" }
    return Join-Path $PSScriptRoot "bin\$rotulo\PadelAlarm.Tests.exe"
}

function Medir([string]$medidor, [string]$csv) {
    & $medidor tempos $csv | Out-Null
    if ($LASTEXITCODE) { throw "A medida falhou: $medidor" }
    # So as linhas de medida; as contagens vem depois de uma linha vazia.
    $linhas = @(Get-Content $csv -Encoding UTF8)
    return $linhas[0..([Array]::IndexOf($linhas, '') - 1)] | ConvertFrom-Csv -Delimiter ';'
}

$medidorAntes = Compilar $copia "antes-$commit"
$medidorDepois = Compilar $raiz 'atual'
if ($SoCompilar) { return }

$antesMedido = Medir $medidorAntes (Join-Path $pasta 'antes.csv')
$depoisMedido = Medir $medidorDepois (Join-Path $pasta 'depois.csv')
$cultura = [Globalization.CultureInfo]::InvariantCulture
$tabela = foreach ($a in $antesMedido) {
    $d = $depoisMedido | Where-Object { $_.medida -eq $a.medida }
    # A abertura fria nao tem relativo: cada uma e um processo novo.
    $campo = if ($a.relativo) { 'relativo' } else { 'mediana_ms' }
    $mudanca = 100 * ([double]::Parse($d.$campo, $cultura) / [double]::Parse($a.$campo, $cultura) - 1)
    [pscustomobject]@{
        Medida   = $a.medida
        Relativo = "$($a.$campo) -> $($d.$campo)"
        Mudanca  = '{0:+0;-0;0}%' -f $mudanca
        Pinturas = "$($a.paint_matriz) -> $($d.paint_matriz)"
        Area     = "$($a.area_pintada_pct) -> $($d.area_pintada_pct)"
        Aviso    = $(if ($mudanca -gt 10) { 'PIOR' } else { '' })
    }
}
$tabela | Format-Table -AutoSize | Out-String -Width 200
"CSV em $pasta"
