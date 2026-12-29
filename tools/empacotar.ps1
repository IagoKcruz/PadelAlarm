# Monta ou atualiza a pasta pronta para usar. Nunca mexe em config.json nem em logs e nunca apaga som. Troca os sons de
# fabrica pelos novos, menos o que o clube substituiu por outro com o mesmo nome.
param([string]$Destino = (Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'AlarmePadel'))

$ErrorActionPreference = 'Stop'
$raiz = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$compilado = Join-Path $env:TEMP ('PadelAlarm-pacote-' + [Guid]::NewGuid().ToString('N'))
$extras = Join-Path $raiz 'empacotamento'

# "hash nome" de cada versao ja liberada de cada som de fabrica.
$deFabrica = Get-Content (Join-Path $extras 'sons\fabrica.txt') |
    Where-Object { $_ -and -not $_.StartsWith('#') } | ForEach-Object { $_ -replace '\s+', ' ' }
function Test-DeFabrica([string]$arquivo, [string]$nome) {
    $deFabrica -contains ((Get-FileHash -LiteralPath $arquivo -Algorithm SHA256).Hash + ' ' + $nome)
}

$novos = @(Get-ChildItem (Join-Path $extras 'sons') -File | Where-Object { '.wav', '.mp3' -contains $_.Extension })
$esquecidos = @($novos | Where-Object { -not (Test-DeFabrica $_.FullName $_.Name) })
if ($esquecidos) { "Falta em empacotamento\sons\fabrica.txt: $($esquecidos.Name -join ', ')"; exit 1 }

$aberto = Get-Process PadelAlarm.Desktop -ErrorAction SilentlyContinue |
    Where-Object { $_.Path -eq (Join-Path $Destino 'PadelAlarm.Desktop.exe') }
if ($aberto) { 'O PadelAlarm desta pasta esta aberto. Use "Desligar programa" e rode de novo.'; exit 1 }

# Fora de bin\Release, que tem o config.json de uso real.
dotnet build (Join-Path $raiz 'PadelAlarm.Desktop') -c Release -o $compilado --nologo -v q -clp:NoSummary
if ($LASTEXITCODE -ne 0) { exit 1 }

$sons = Join-Path $Destino 'sons'
New-Item -ItemType Directory -Force $sons | Out-Null
Get-ChildItem $compilado -File | Where-Object { '.exe', '.dll', '.config' -contains $_.Extension } |
    Copy-Item -Destination $Destino -Force
Get-ChildItem $extras -File | Copy-Item -Destination $Destino -Force
foreach ($som in $novos) {
    $atual = Join-Path $sons $som.Name
    if (-not (Test-Path -LiteralPath $atual) -or (Test-DeFabrica $atual $som.Name)) {
        Copy-Item -LiteralPath $som.FullName -Destination $atual -Force
    }
    else {
        "Mantido o som do clube: $($som.Name) foi substituido la e nao foi trocado pelo de fabrica."
    }
}
# O programa tambem usa a lista, quando os sons em uso ficam fora desta pasta.
Copy-Item (Join-Path $extras 'sons\fabrica.txt') -Destination $sons -Force
Remove-Item $compilado -Recurse -Force
"Pronto: $Destino"
