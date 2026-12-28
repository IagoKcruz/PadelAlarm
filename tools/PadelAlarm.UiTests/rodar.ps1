# Testa o app aberto. Sem parametros, roda so as partes ligadas aos arquivos mudados desde o ultimo commit.
#   rodar.ps1                         so o que mudou
#   rodar.ps1 -Desde main             so o que mudou desde outro ponto do git
#   rodar.ps1 -Partes grade,cadastro  so estas
#   rodar.ps1 -Tudo                   todas
#   rodar.ps1 -Listar                 mostra o que rodaria, sem rodar (combina com os de cima)
#   -Bandeja                          inclui o icone; abre o app por uns 5 segundos na tela de quem usa o PC
#   -Rodada <pasta nova>              onde ficam os resultados e as imagens
param([string[]]$Partes, [string]$Desde = 'HEAD', [switch]$Tudo, [switch]$Listar, [switch]$Bandeja, [string]$Rodada)

$ErrorActionPreference = 'Stop'
$raiz = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$simultaneas = 3

# Segundos de cada parte, da mais lenta para a mais rapida: comecar pelas lentas termina antes.
$duracao = [ordered]@{
    'bip' = 119; 'sons-recusados' = 81; 'travado-grade' = 75; 'sons' = 69; 'travado-configuracao' = 63
    'dialogo-do-bip' = 60; 'persistencia' = 42; 'cadastro' = 39; 'horario-do-dia' = 35; 'grade' = 33
    'capturas' = 29; 'migracao' = 20
}
$todas = @($duracao.Keys)

# Vale a primeira linha que casar. Codigo do app que nao casar com nenhuma roda tudo.
$ligacoes = @(
    @('^(docs/|\.claude/|PadelAlarm\.Tests/|[^/]*$|.*\.(md|ps1)$)', @()),
    @('Core/Application/(HorarioDoMomento|HorarioNaData)', @('grade', 'capturas')),
    @('Core/Application/I?ConfiguracaoService|Core/Application/IConfiguracaoRepository|/Storage/', @('persistencia', 'migracao', 'cadastro', 'grade')),
    @('Core/Application/(Agend|IAgendador|BipTocado|DescricaoDeBip|IMarcador|IRegistro|IRelogio)|/Registro/|/Relogio/', @('bip', 'persistencia')),
    @('Core/Application/.*(DeSom|DeSons|NomeExistente)|/Audio/(Cadastro|Validador|Inspecao|FormatoDeWav|LeitorDeWav|Suporte|SomRecusado)', @('sons', 'sons-recusados')),
    @('/Audio/|Core/Application/(IAudioService|DispositivoDeSaida)|Core/Domain/ConfiguracaoDeAudio', @('sons', 'bip', 'travado-configuracao')),
    @('PadelAlarm\.Core/(Domain|Application)/', @('grade', 'dialogo-do-bip', 'horario-do-dia', 'cadastro', 'persistencia', 'bip')),
    @('Desktop/Grade/AvisosDaConfiguracao|Telas/PainelDeAvisos', @('cadastro', 'migracao', 'capturas')),
    @('Desktop/Grade/|Telas/TelaDeGrade', @('grade', 'travado-grade', 'capturas')),
    @('Telas/(DialogoDoBip|MontadorDeAlteracao|DescricaoDaAlteracao|EscolhaSimNao)', @('dialogo-do-bip')),
    @('Telas/DialogoDeHorario', @('horario-do-dia', 'cadastro')),
    @('Telas/DialogoBase', @('dialogo-do-bip', 'horario-do-dia', 'cadastro')),
    @('Telas/CampoDeMinutos', @('dialogo-do-bip', 'sons', 'travado-configuracao')),
    @('Telas/.*DoCadastro|Telas/TelaDeCadastro', @('cadastro', 'travado-grade')),
    @('Telas/(TelaDeConfiguracaoGlobal|GravacaoAdiada|OpcaoDeLista)', @('sons', 'travado-configuracao')),
    @('Telas/(TelaDeLog|LinhaDoLog)|Controles/ListaDeRegistros', @('bip', 'capturas')),
    @('Telas/TelaDeRegras', @('capturas')),
    @('Telas/(JanelaPrincipal|ModoEdicao|FaixaDeEdicao|TelaBase)', @('travado-grade', 'travado-configuracao', 'grade', 'cadastro', 'persistencia', 'capturas')),
    @('Desktop/(Bandeja/|Program|Startup/InstanciaUnica)', @('persistencia')),
    @('Desktop/Mensagens/', @('cadastro', 'sons-recusados', 'persistencia')),
    @('Desktop/(Controles|Desenho|Acessibilidade)/', @('capturas', 'grade', 'travado-configuracao', 'dialogo-do-bip')),
    @('UiTests/RoteiroDaGrade', @('grade')),
    @('UiTests/RoteiroDosDialogos', @('dialogo-do-bip', 'horario-do-dia')),
    @('UiTests/RoteiroDoCadastro', @('cadastro')),
    @('UiTests/RoteiroDosSons', @('sons', 'sons-recusados')),
    @('UiTests/RoteiroDaPersistencia', @('persistencia')),
    @('UiTests/RoteiroDaMigracao', @('migracao')),
    @('UiTests/RoteiroDoBip', @('bip')),
    @('UiTests/RoteiroTravado', @('travado-grade', 'travado-configuracao')),
    @('UiTests/RoteiroDeCapturas', @('capturas')),
    @('UiTests/(RoteiroDaBandeja|RoteiroDeSonda|Program)', @()),
    @('^tools/', @('grade', 'dialogo-do-bip'))
)

function Get-PartesDoArquivo([string]$arquivo) {
    foreach ($ligacao in $ligacoes) {
        if ($arquivo -match $ligacao[0]) { return $ligacao[1] }
    }
    return $todas
}

if ($Tudo) {
    $escolhidas = $todas
}
elseif ($Partes) {
    # Chamado com -File, "a,b" chega como um texto so.
    $pedidas = @($Partes | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    $erradas = @($pedidas | Where-Object { $todas -notcontains $_ })
    if ($erradas) { "Parte desconhecida: $($erradas -join ', '). Existem: $($todas -join ', ')"; exit 2 }
    $escolhidas = @($todas | Where-Object { $pedidas -contains $_ })
}
else {
    $mudados = @(git -C $raiz -c core.safecrlf=false diff --name-only $Desde)
    if ($LASTEXITCODE -ne 0) { exit 2 }
    $mudados += @(git -C $raiz ls-files --others --exclude-standard)
    $ligadas = @()
    foreach ($arquivo in $mudados) {
        $doArquivo = @(Get-PartesDoArquivo $arquivo)
        if ($doArquivo) { "{0}  ->  {1}" -f $arquivo, ($doArquivo -join ', ') }
        $ligadas += $doArquivo
        if ($arquivo -match 'Desktop/Bandeja/' -and -not $Bandeja) { '  o icone so e testado com -Bandeja' }
    }
    $escolhidas = @($todas | Where-Object { $ligadas -contains $_ })
}

if (-not $escolhidas -and -not $Bandeja) { 'Nada mudou que precise do teste no app aberto.'; exit 0 }
"Partes: $($escolhidas -join ', ')"
if ($Listar) { exit 0 }

if (-not $Rodada) { $Rodada = Join-Path $env:TEMP ('PadelAlarm-qa\' + (Get-Date -Format 'yyyy-MM-dd-HHmmss')) }

# Debug de proposito: PadelAlarm.Desktop\bin\Release tem o config.json de uso real.
foreach ($projeto in (Join-Path $raiz 'PadelAlarm.Desktop'), $PSScriptRoot) {
    dotnet build $projeto -c Debug --nologo -v q -clp:NoSummary
    if ($LASTEXITCODE -ne 0) { exit 1 }
}

$teste = Join-Path $PSScriptRoot 'bin\Debug\net48\PadelAlarm.UiTests.exe'
$app = Join-Path $raiz 'PadelAlarm.Desktop\bin\Debug\net48'
New-Item -ItemType Directory -Force $Rodada | Out-Null
$abertos = @()
foreach ($parte in $escolhidas) {
    while (@($abertos | Where-Object { -not $_.HasExited }).Count -ge $simultaneas) { Start-Sleep -Milliseconds 300 }
    $abertos += Start-Process $teste -ArgumentList "`"$app`" `"$Rodada`" $parte" -NoNewWindow -PassThru `
        -RedirectStandardOutput (Join-Path $Rodada "$parte.txt")
}
$abertos | Where-Object { -not $_.HasExited } | Wait-Process

if ($Bandeja) { & $teste $app $Rodada bandeja --visivel | Set-Content -Encoding UTF8 (Join-Path $Rodada 'bandeja.txt') }

$falhas = 0
foreach ($arquivo in Get-ChildItem $Rodada -Filter *.txt) {
    $linhas = Get-Content $arquivo.FullName -Encoding UTF8
    $passou = @($linhas -match '^PASSOU').Count
    $falhou = @($linhas -match '^FALHOU')
    # Uma parte que morreu sem escrever nada tambem e falha.
    if ($falhou -or $passou -eq 0) { $falhas++ }
    '{0,-22} {1,3} passou {2,3} falhou' -f $arquivo.BaseName, $passou, $falhou.Count
    $falhou
}
"Resultados e imagens: $Rodada"
exit [int]($falhas -gt 0)
