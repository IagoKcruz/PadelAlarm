# Compila e roda os roteiros, dois por vez, cada um em sua copia do app.
# Uso: powershell -ExecutionPolicy Bypass -File rodar-tudo.ps1 -Rodada <pasta nova> [-Bandeja]
# -Bandeja abre o app por uns 5 segundos na tela de quem esta usando o PC.
param([Parameter(Mandatory = $true)][string]$Rodada, [switch]$Bandeja)

$ErrorActionPreference = 'Stop'
$raiz = Resolve-Path (Join-Path $PSScriptRoot '..\..')
dotnet build (Join-Path $raiz 'PadelAlarm.Desktop') -c Release --nologo -v q
if ($LASTEXITCODE -ne 0) { exit 1 }
dotnet build $PSScriptRoot -c Release --nologo -v q
if ($LASTEXITCODE -ne 0) { exit 1 }

$teste = Join-Path $PSScriptRoot 'bin\Release\net48\PadelAlarm.UiTests.exe'
$app = Join-Path $raiz 'PadelAlarm.Desktop\bin\Release\net48'
New-Item -ItemType Directory -Force $Rodada | Out-Null
$pares = @(
    @('travado-grade', 'travado-configuracao'), @('grade', 'dialogos'), @('sons', 'sons-recusados'),
    @('cadastro', 'persistencia'), @('migracao', 'bip'), @(, 'capturas'))
foreach ($par in $pares) {
    $abertos = $par | ForEach-Object {
        Start-Process $teste -ArgumentList "`"$app`" `"$Rodada`" $_" -NoNewWindow -PassThru `
            -RedirectStandardOutput (Join-Path $Rodada "$_.txt")
    }
    $abertos | Wait-Process
}

if ($Bandeja) { & $teste $app $Rodada bandeja --visivel | Set-Content -Encoding UTF8 (Join-Path $Rodada 'bandeja.txt') }

foreach ($arquivo in Get-ChildItem $Rodada -Filter *.txt) {
    $linhas = Get-Content $arquivo.FullName -Encoding UTF8
    '{0,-22} {1,3} passou {2,3} falhou' -f $arquivo.BaseName, @($linhas -match '^PASSOU').Count, @($linhas -match '^FALHOU').Count
    $linhas -match '^FALHOU'
}
