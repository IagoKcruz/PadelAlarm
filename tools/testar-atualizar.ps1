# Roda o atualizar.cmd do pacote em pastas temporarias e confere que ele nunca perde nada do clube.
# Usa outro nome de programa, para nao esbarrar em um PadelAlarm aberto nesta maquina, e um ProgramData de mentira.
param([Parameter(Mandatory)][string]$Zip)

$ErrorActionPreference = 'Stop'
$programa = 'PadelAlarm.Teste.exe'
# No GitHub o TEMP vem com nome curto (RUNNER~1), mas os arquivos sao listados com o longo: o Get-Retrato cortaria errado.
$temp = (Get-Item -LiteralPath $env:TEMP).FullName
$base = Join-Path $temp ('PadelAlarm-atualizar-' + [Guid]::NewGuid().ToString('N'))
$modelo = Join-Path $base 'pacote'
$programData = $env:ProgramData
$windows = Join-Path $env:SystemRoot 'System32'
$script:falhas = 0

function Confirm-Que([bool]$certo, [string]$oque) {
    if ($certo) { "  ok      $oque" } else { "  FALHOU  $oque"; $script:falhas++ }
}

function Get-Retrato([string]$pasta) {
    $retrato = @{}
    Get-ChildItem -LiteralPath $pasta -Recurse -File -Force |
        ForEach-Object { $retrato[$_.FullName.Substring($pasta.Length + 1)] = (Get-FileHash -LiteralPath $_.FullName).Hash }
    $retrato
}

function Get-Mudancas($antes, $depois) {
    @($antes.Keys | Where-Object { $antes[$_] -ne $depois[$_] }) + @($depois.Keys | Where-Object { -not $antes.ContainsKey($_) })
}

function New-Cenario([string]$nome, [string]$pastaDoClube = 'Clube') {
    $script:raizDoCenario = Join-Path $base $nome
    $script:pacote = Join-Path $raizDoCenario 'Pacote novo (1)'
    $script:clube = Join-Path $raizDoCenario $pastaDoClube
    New-Item -ItemType Directory -Force (Join-Path $clube 'sons'), (Join-Path $clube 'logs') | Out-Null
    New-Item -ItemType Directory -Force (Join-Path $raizDoCenario 'ProgramData') | Out-Null
    Copy-Item -LiteralPath $modelo -Destination $pacote -Recurse
    $env:ProgramData = Join-Path $raizDoCenario 'ProgramData'

    # Um executavel do Windows faz o papel do programa antigo: tem versao e abre de verdade.
    Copy-Item (Join-Path $windows 'ping.exe') (Join-Path $clube $programa)
    foreach ($dll in 'PadelAlarm.Core.dll', 'PadelAlarm.Infrastructure.dll', 'NAudio.Core.dll') {
        Set-Content (Join-Path $clube $dll) 'antiga'
    }
    [IO.File]::WriteAllBytes((Join-Path $clube 'config.json'), [byte[]](0xEF, 0xBB, 0xBF, 123, 26, 10, 0, 125))
    Set-Content (Join-Path $clube 'config.v2.bak.json') 'copia antiga'
    Set-Content (Join-Path $clube 'logs\bips-2026-12-28.txt') 'registro'
    Set-Content (Join-Path $clube 'sons\bip-simples.wav') 'som do clube com nome de som de fabrica'
    Set-Content (Join-Path $clube 'sons\sirene do clube.wav') 'som do clube'
    $script:antes = Get-Retrato $clube
}

function Invoke-Atualizar([string[]]$respostas, [string]$de = $pacote) {
    $entrada = Join-Path $raizDoCenario 'respostas.txt'
    $saida = Join-Path $raizDoCenario 'saida.txt'
    $chamada = Join-Path $raizDoCenario 'chamada.cmd'
    # 850 e a tabela de letras da janela preta no Windows em portugues.
    [IO.File]::WriteAllText($entrada, (($respostas -join "`r`n") + "`r`n"), [Text.Encoding]::GetEncoding(850))
    [IO.File]::WriteAllText($chamada, "@chcp 850 >nul`r`n@call ""%ATUALIZAR%"" <""%ENTRADA%"" >""%SAIDA%"" 2>&1`r`n@exit %errorlevel%`r`n")
    $env:ATUALIZAR = Join-Path $de 'atualizar.cmd'
    $env:ENTRADA = $entrada
    $env:SAIDA = $saida
    $processo = Start-Process (Join-Path $windows 'cmd.exe') "/d /s /c """"$chamada""""" -Wait -PassThru -WindowStyle Hidden
    $script:codigo = $processo.ExitCode
    $script:texto = [IO.File]::ReadAllText($saida, [Text.Encoding]::GetEncoding(850))
}

function Confirm-NadaMudou([string]$aviso) {
    Confirm-Que ($codigo -eq 1) "termina com codigo 1 (veio $codigo)"
    Confirm-Que ($texto.Contains('NADA FOI MUDADO') -and $texto.Contains($aviso)) "avisa: $aviso"
    Confirm-Que (@(Get-Mudancas $antes (Get-Retrato $clube)).Count -eq 0) 'nenhum arquivo do clube mudou'
}

function Get-Sobras {
    @(Get-ChildItem -LiteralPath $clube -Recurse -Force | Where-Object { $_.Name -like '*.novo' -or $_.Name -eq 'atualizacao-pela-metade.txt' })
}

# Falha antes das trocas: o programa e a grade continuam como estavam, so a copia do config.json pode aparecer.
function Confirm-ParouAntesDaTroca([string]$arquivo) {
    $mudancas = @(Get-Mudancas $antes (Get-Retrato $clube) | Where-Object { $_ -notlike 'config.antes-de-atualizar-*.json' })
    Confirm-Que ($codigo -eq 1) "termina com codigo 1 (veio $codigo)"
    Confirm-Que ($texto.Contains('NADA FOI MUDADO') -and $texto.Contains($arquivo)) "avisa que nada mudou e em que arquivo parou: $arquivo"
    Confirm-Que ($mudancas.Count -eq 0) "nenhum arquivo do clube mudou $mudancas"
    Confirm-Que ((Get-Sobras).Count -eq 0) 'nao deixa .novo nem marca de troca'
}

function Confirm-Atualizado {
    $depois = Get-Retrato $clube
    $novos = Get-Retrato $pacote
    Confirm-Que ($codigo -eq 0) "termina com codigo 0 (veio $codigo)"
    $doPrograma = @($novos.Keys | Where-Object { $_ -notmatch '\\' -and $_ -match '\.(exe|dll|config)$' })
    Confirm-Que (@($doPrograma | Where-Object { $novos[$_] -ne $depois[$_] }).Count -eq 0) "os $($doPrograma.Count) arquivos do programa sao os novos"
    $doClube = @($antes.Keys | Where-Object { $doPrograma -notcontains $_ })
    Confirm-Que (@($doClube | Where-Object { $antes[$_] -ne $depois[$_] }).Count -eq 0) "config, sons e registro identicos, byte a byte ($($doClube.Count) arquivos)"
    Confirm-Que ($depois['sons\bip-duplo.wav'] -eq $novos['sons\bip-duplo.wav']) 'som que faltava foi copiado'
    Confirm-Que ($depois['config.antes-de-atualizar-1.json'] -eq $antes['config.json']) 'copia do config.json guardada'
    $aMais = @($depois.Keys | Where-Object { -not $antes.ContainsKey($_) -and $doPrograma -notcontains $_ -and $_ -ne 'sons\bip-duplo.wav' -and $_ -notlike 'config.antes-de-atualizar-*.json' })
    Confirm-Que ($aMais.Count -eq 0) "nenhum arquivo estranho sobrou $aMais"
}

try {
    Expand-Archive -LiteralPath $Zip -DestinationPath $modelo
    'Pacote'
    $itens = Get-Retrato $modelo
    Confirm-Que (@($itens.Keys | Where-Object { $_ -match '^config.*\.json|^logs' }).Count -eq 0) 'nao leva config.json nem registro'
    Confirm-Que ($itens.ContainsKey('atualizar.cmd') -and $itens.ContainsKey('PadelAlarm.Desktop.exe')) 'leva o programa e o atualizar.cmd'

    # A unica diferenca para o arquivo entregue e o nome do programa.
    $cmd = Join-Path $modelo 'atualizar.cmd'
    $conteudo = [IO.File]::ReadAllText($cmd)
    $trocado = $conteudo.Replace('set "PROGRAMA=PadelAlarm.Desktop.exe"', "set ""PROGRAMA=$programa""")
    if ($trocado -eq $conteudo) { throw 'Nao achei a linha PROGRAMA= no atualizar.cmd' }
    if ($conteudo -match '[^\r]\n') { throw 'O atualizar.cmd tem de usar fim de linha do Windows (CRLF)' }
    [IO.File]::WriteAllText($cmd, $trocado)
    Rename-Item (Join-Path $modelo 'PadelAlarm.Desktop.exe') $programa

    'Atualizacao normal'
    New-Cenario 'normal'
    Invoke-Atualizar $clube, 'S'
    Confirm-Atualizado
    $versaoNova = (Get-Item (Join-Path $pacote $programa)).VersionInfo
    $versaoAntiga = (Get-Item (Join-Path $windows 'ping.exe')).VersionInfo
    foreach ($v in $versaoNova, $versaoAntiga) {
        $numero = '{0}.{1}.{2}' -f $v.FileMajorPart, $v.FileMinorPart, $v.FileBuildPart
        Confirm-Que ($texto.Contains($numero)) "mostra a versao $numero"
    }

    'Segunda atualizacao na mesma pasta'
    Invoke-Atualizar $clube, 'sim'
    Confirm-Que ($codigo -eq 0) "termina com codigo 0 (veio $codigo)"
    Confirm-Que (Test-Path (Join-Path $clube 'config.antes-de-atualizar-2.json')) 'nova copia do config, sem apagar a primeira'

    'Caminho com espaco, acento, parenteses e &, escrito entre aspas e com barra no fim'
    New-Cenario ('dif' + [char]0xED + 'cil & cia') ('Padel & Al' + [char]0xE3 + 'rme (x86)')
    Invoke-Atualizar ('"' + $clube + '\"'), 's'
    Confirm-Atualizado

    'Arquivos so para leitura e marcados como vindos da internet'
    New-Cenario 'protegidos'
    Get-ChildItem -LiteralPath $clube, $pacote -Recurse -File | ForEach-Object {
        if ($_.FullName.StartsWith($pacote)) { Set-Content -LiteralPath $_.FullName -Stream Zone.Identifier -Value '[ZoneTransfer]', 'ZoneId=3' }
        $_.IsReadOnly = $true
    }
    Invoke-Atualizar $clube, 'S'
    Confirm-Atualizado
    $marcados = @(Get-ChildItem -LiteralPath $clube -Recurse -File | Where-Object { Get-Item -LiteralPath $_.FullName -Stream Zone.Identifier -ErrorAction SilentlyContinue })
    Confirm-Que ($marcados.Count -eq 0) 'o programa instalado nao fica bloqueado'

    'Grade no ProgramData'
    New-Cenario 'programdata'
    $dados = Join-Path $env:ProgramData 'PadelAlarm'
    New-Item -ItemType Directory $dados | Out-Null
    Set-Content (Join-Path $dados 'config.json') 'grade em uso'
    Invoke-Atualizar $clube, 'S'
    Confirm-Atualizado
    Confirm-Que ((Get-Content (Join-Path $dados 'config.json')) -eq 'grade em uso') 'a grade em uso nao mudou'
    Confirm-Que ((Get-Content (Join-Path $dados 'config.antes-de-atualizar-1.json')) -eq 'grade em uso') 'a grade em uso tambem foi copiada'

    'Pasta errada'
    New-Cenario 'errada'
    Invoke-Atualizar (Join-Path $raizDoCenario 'nao existe'), 'S'
    Confirm-NadaMudou 'Nao achei o'
    Invoke-Atualizar $env:ProgramData, 'S'
    Confirm-NadaMudou 'Nao achei o'

    'A propria pasta do programa'
    New-Cenario 'propria'
    Copy-Item (Join-Path $pacote '*') $clube -Recurse -Force
    $antes = Get-Retrato $clube
    Invoke-Atualizar $clube, 'S' -de $clube
    Confirm-NadaMudou 'esta na propria pasta'
    $atalho = Join-Path $raizDoCenario 'atalho'
    New-Item -ItemType Junction -Path $atalho -Target $clube | Out-Null
    Invoke-Atualizar $atalho, 'S' -de $clube
    Confirm-NadaMudou 'esta na propria pasta'
    [IO.Directory]::Delete($atalho)

    'Sem confirmacao'
    New-Cenario 'cancelada'
    foreach ($resposta in 'N', '', 'talvez') {
        Invoke-Atualizar $clube, $resposta
        Confirm-NadaMudou 'cancelada'
    }

    'Programa aberto'
    New-Cenario 'aberto'
    $aberto = Start-Process (Join-Path $clube $programa) '-n 120 127.0.0.1' -PassThru -WindowStyle Hidden
    try {
        Invoke-Atualizar $clube, 'S'
        Confirm-NadaMudou 'esta aberto'
    }
    finally {
        $aberto.Kill()
        $aberto.WaitForExit()
    }
    $preso = [IO.File]::Open((Join-Path $clube $programa), 'Open', 'Read', 'Read')
    try { Invoke-Atualizar $clube, 'S' } finally { $preso.Close() }
    Confirm-NadaMudou 'esta aberto'

    'Pasta sem permissao de gravar'
    New-Cenario 'sempermissao'
    $quem = [Security.Principal.WindowsIdentity]::GetCurrent().User
    $regra = New-Object Security.AccessControl.FileSystemAccessRule $quem, 'CreateFiles', 'Deny'
    $acesso = Get-Acl $clube
    $acesso.AddAccessRule($regra)
    Set-Acl $clube $acesso
    Invoke-Atualizar $clube, 'S'
    $acesso.RemoveAccessRule($regra) | Out-Null
    Set-Acl $clube $acesso
    Confirm-NadaMudou 'administrador'

    'Falha antes das trocas'
    New-Cenario 'antes'
    # Um .novo preso no meio da lista: o .exe e as primeiras DLLs ja foram copiados ao lado quando a copia falha.
    $sobra = Join-Path $clube 'NAudio.Core.dll.novo'
    Set-Content $sobra 'preso'
    $preso = [IO.File]::Open($sobra, 'Open', 'Read', 'None')
    try { Invoke-Atualizar $clube, 'S' } finally { $preso.Close() }
    Remove-Item -LiteralPath $sobra
    Confirm-ParouAntesDaTroca 'NAudio.Core.dll'

    'Falha antes das trocas, ja sem a pasta de sons'
    New-Cenario 'semsons'
    Remove-Item -LiteralPath (Join-Path $clube 'sons') -Recurse
    $antes = Get-Retrato $clube
    $sobra = Join-Path $clube 'PadelAlarm.Infrastructure.dll.novo'
    Set-Content $sobra 'preso'
    $preso = [IO.File]::Open($sobra, 'Open', 'Read', 'None')
    try { Invoke-Atualizar $clube, 'S' } finally { $preso.Close() }
    Remove-Item -LiteralPath $sobra
    Confirm-ParouAntesDaTroca 'PadelAlarm.Infrastructure.dll'
    Confirm-Que (-not (Test-Path (Join-Path $clube 'sons'))) 'desfaz a pasta de sons que criou'

    'Sobra de .novo de uma tentativa anterior'
    New-Cenario 'sobra'
    foreach ($nome in "$programa.novo", 'PadelAlarm.Core.dll.novo', 'sons\bip-duplo.wav.novo') {
        Set-Content (Join-Path $clube $nome) 'copia cortada'
    }
    (Get-Item (Join-Path $clube 'PadelAlarm.Core.dll.novo')).IsReadOnly = $true
    $antes = Get-Retrato $clube
    foreach ($nome in "$programa.novo", 'PadelAlarm.Core.dll.novo', 'sons\bip-duplo.wav.novo') { $antes.Remove($nome) }
    Invoke-Atualizar $clube, 'S'
    Confirm-Atualizado
    Confirm-Que ((Get-Sobras).Count -eq 0) 'as sobras sumiram'

    'Falha durante as trocas, e depois de novo'
    New-Cenario 'meio'
    $preso = [IO.File]::Open((Join-Path $clube 'PadelAlarm.Core.dll'), 'Open', 'Read', 'Read')
    try { Invoke-Atualizar $clube, 'S' } finally { $preso.Close() }
    Confirm-Que ($codigo -eq 2) "termina com codigo 2 (veio $codigo)"
    Confirm-Que ($texto.Contains('FICOU INCOMPLETA') -and $texto.Contains('PadelAlarm.Core.dll')) 'avisa que ficou incompleta e em que arquivo'
    Confirm-Que (-not $texto.Contains('PRONTO')) 'nao diz que deu certo'
    $depois = Get-Retrato $clube
    $novos = Get-Retrato $pacote
    Confirm-Que ($depois[$programa] -eq $novos[$programa] -and $depois['PadelAlarm.Core.dll'] -eq $antes['PadelAlarm.Core.dll']) 'parou no meio: .exe novo, DLL antiga'
    Confirm-Que ($depois['config.json'] -eq $antes['config.json'] -and $depois['logs\bips-2026-12-28.txt'] -eq $antes['logs\bips-2026-12-28.txt']) 'config e registro identicos'

    'Rodar de novo e falhar antes das trocas nao diz que nada mudou'
    $sobra = Join-Path $clube 'NAudio.Core.dll.novo'
    $preso = [IO.File]::Open($sobra, 'OpenOrCreate', 'Read', 'None')
    try { Invoke-Atualizar $clube, 'S' } finally { $preso.Close() }
    Confirm-Que ($codigo -eq 2) "termina com codigo 2 (veio $codigo)"
    Confirm-Que ($texto.Contains('FICOU INCOMPLETA') -and -not $texto.Contains('NADA FOI MUDADO')) 'continua avisando que ficou incompleta'

    'Rodar de novo resolve'
    Invoke-Atualizar $clube, 'S'
    Confirm-Atualizado
    Confirm-Que ((Get-Sobras).Count -eq 0) 'nao sobra .novo nem marca de troca'

    'Pacote extraido pela metade'
    New-Cenario 'metade'
    Remove-Item (Join-Path $pacote 'PadelAlarm.Core.dll')
    Invoke-Atualizar $clube, 'S'
    Confirm-NadaMudou 'Extraia o .zip inteiro'
}
finally {
    $env:ProgramData = $programData
    if (Test-Path -LiteralPath $base) {
        Get-ChildItem -LiteralPath $base -Recurse -File | ForEach-Object { $_.IsReadOnly = $false }
        Remove-Item -LiteralPath $base -Recurse -Force
    }
}

if ($script:falhas) { "$($script:falhas) conferencia(s) falharam."; exit 1 }
'Tudo certo com o atualizar.cmd.'
exit 0
