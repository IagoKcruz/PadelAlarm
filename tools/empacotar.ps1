# Monta ou atualiza a pasta pronta para usar. Nunca mexe em config.json, logs nem nos sons que ja estao la.
param([string]$Destino = (Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'AlarmePadel'))

$ErrorActionPreference = 'Stop'
$raiz = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$compilado = Join-Path $env:TEMP ('PadelAlarm-pacote-' + [Guid]::NewGuid().ToString('N'))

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
$extras = Join-Path $raiz 'empacotamento'
Get-ChildItem $extras -File | Copy-Item -Destination $Destino -Force
Get-ChildItem (Join-Path $extras 'sons') -File |
    Where-Object { -not (Test-Path (Join-Path $sons $_.Name)) } | Copy-Item -Destination $sons
Remove-Item $compilado -Recurse -Force
"Pronto: $Destino"
