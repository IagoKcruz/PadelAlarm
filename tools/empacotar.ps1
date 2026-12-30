# Monta ou atualiza a pasta pronta para usar. Nunca mexe em config.json nem em logs e nunca apaga som. Troca os sons de
# fabrica pelos novos, menos o que o clube substituiu por outro com o mesmo nome.
#
#   empacotar.ps1                                     atualiza Documentos\AlarmePadel, que e o PadelAlarm em uso
#   empacotar.ps1 -Destino <pasta>                    monta ou atualiza outra pasta
#   empacotar.ps1 -Versao 3.0.0 -Lancamento <pasta>   gera la o .zip do clube e o versao.json, sem tocar em mais nada
#
# Sem -Versao, vale a ultima tag vX.Y.Z do git.
param([string]$Destino, [string]$Versao, [string]$Lancamento)

$ErrorActionPreference = 'Stop'
if ($Destino -and $Lancamento) { 'Use -Destino ou -Lancamento, nao os dois.'; exit 1 }
if ($Lancamento -and -not $Versao) { 'Para lancar, diga a versao: -Versao 3.0.0'; exit 1 }
if ($Versao -and $Versao -notmatch '^\d+\.\d+\.\d+$') { "Versao invalida: $Versao. O formato e 3.0.0, sem o v."; exit 1 }

$raiz = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$compilado = Join-Path $env:TEMP ('PadelAlarm-pacote-' + [Guid]::NewGuid().ToString('N'))
$extras = Join-Path $raiz 'empacotamento'

if ($Lancamento) {
    # O zip sai sempre de uma pasta recem-criada: assim nunca leva config.json nem registro de alguem.
    $Destino = Join-Path $env:TEMP ('PadelAlarm-zip-' + [Guid]::NewGuid().ToString('N'))
    $Lancamento = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Lancamento)
    $zip = Join-Path $Lancamento "PadelAlarm-$Versao.zip"
    if (Test-Path -LiteralPath $zip) { "Ja existe: $zip"; exit 1 }
}
elseif (-not $Destino) {
    $Destino = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'AlarmePadel'
}

if (-not $Versao) {
    # Sem tag o git reclama, e o reclamo nao pode parar o script.
    $ErrorActionPreference = 'Continue'
    $tag = git -C $raiz describe --tags --abbrev=0 --match 'v[0-9]*' 2>$null
    $ErrorActionPreference = 'Stop'
    if ($tag -match '^v(\d+\.\d+\.\d+)$') { $Versao = $Matches[1] }
}
$propriedades = @()
if ($Versao) { $propriedades += "-p:Version=$Versao" }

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
dotnet build (Join-Path $raiz 'PadelAlarm.Desktop') -c Release -o $compilado --nologo -v q -clp:NoSummary @propriedades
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

if (-not $Lancamento) {
    if (-not $Versao) { $Versao = '1.0.0, a padrao do .NET, porque nao ha tag' }
    "Pronto: $Destino (versao $Versao)"
    exit 0
}

New-Item -ItemType Directory -Force $Lancamento | Out-Null
Compress-Archive -Path (Join-Path $Destino '*') -DestinationPath $zip
Remove-Item $Destino -Recurse -Force

# Diz ao programa se ha versao nova e se o zip chegou inteiro. Sem BOM, que atrapalharia a leitura.
# A data e a de Brasilia: a maquina do GitHub usa outro fuso.
$hoje = [TimeZoneInfo]::ConvertTimeBySystemTimeZoneId([DateTimeOffset]::UtcNow, 'E. South America Standard Time')
$json = [ordered]@{
    versao  = $Versao
    data    = $hoje.ToString('yyyy-MM-dd')
    arquivo = Split-Path $zip -Leaf
    sha256  = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
} | ConvertTo-Json
[IO.File]::WriteAllText((Join-Path $Lancamento 'versao.json'), $json, (New-Object Text.UTF8Encoding $false))
"Pronto: $zip"
