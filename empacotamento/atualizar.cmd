@echo off
rem Troca o programa do PC do clube por este do pacote, sem encostar na grade, nos sons e no registro.
rem So usa o que ja vem no Windows 7. So apaga o que ele mesmo criou (os .novo e a marca de troca).
rem Saida: 0 atualizou, 1 nada mudou, 2 ficou incompleto.
rem Texto sem acento: a janela preta do Windows usa outra tabela de letras.
setlocal EnableExtensions DisableDelayedExpansion
title Atualizar o PadelAlarm

set "PROGRAMA=PadelAlarm.Desktop.exe"
set "PADRAO=C:\PadelAlarm"
rem Existe so enquanto o programa esta sendo trocado: se sobrar, a pasta pode estar com metade nova e metade antiga.
set "MARCA_DA_TROCA=atualizacao-pela-metade.txt"
set "SISTEMA=%SystemRoot%\System32"
for %%I in ("%~dp0.") do set "ORIGEM=%%~fI"

echo.
echo  ATUALIZAR O PADELALARM
echo.

if not exist "%ORIGEM%\%PROGRAMA%" goto :pacote_incompleto
if not exist "%ORIGEM%\PadelAlarm.Core.dll" goto :pacote_incompleto
if not exist "%ORIGEM%\PadelAlarm.Infrastructure.dll" goto :pacote_incompleto

echo  Em que pasta esta o PadelAlarm deste computador?
echo  Se for %PADRAO%, so aperte Enter. Se nao, escreva o caminho.
echo.
set "DESTINO="
set /p "DESTINO= Pasta: "
if not defined DESTINO set "DESTINO=%PADRAO%"
set "DESTINO=%DESTINO:"=%"
if not defined DESTINO set "DESTINO=%PADRAO%"
for %%I in ("%DESTINO%\.") do set "DESTINO=%%~fI"
echo.

if /i "%ORIGEM%"=="%DESTINO%" goto :mesma_pasta
if not exist "%DESTINO%\%PROGRAMA%" goto :destino_errado

call :ler_versao "%ORIGEM%\%PROGRAMA%" NOVA
call :ler_versao "%DESTINO%\%PROGRAMA%" ANTIGA

echo  Pasta:          "%DESTINO%"
echo  Versao de hoje: %ANTIGA%
echo  Versao nova:    %NOVA%
echo.
echo  A grade, os cadeados, os sons e o registro ficam como estao.
echo.
set "RESPOSTA="
set /p "RESPOSTA= Atualizar agora? Escreva S para sim ou N para nao: "
if not defined RESPOSTA goto :cancelado
set "RESPOSTA=%RESPOSTA:"=%"
if /i "%RESPOSTA%"=="S" goto :confirmado
if /i "%RESPOSTA%"=="SIM" goto :confirmado
goto :cancelado

:confirmado
echo.

rem Pega tambem o programa aberto por outro usuario do Windows.
"%SISTEMA%\tasklist.exe" /fi "imagename eq %PROGRAMA%" /fo csv /nh 2>nul | "%SISTEMA%\find.exe" /i "%PROGRAMA%" >nul && goto :aberto

rem O teste de gravacao tambem revela a mesma pasta escrita de outro jeito (nome curto, atalho de pasta).
set "TESTE=atualizar-teste-%RANDOM%%RANDOM%.tmp"
2>nul (>"%DESTINO%\%TESTE%" echo teste) || goto :sem_permissao
set "MESMA="
if exist "%ORIGEM%\%TESTE%" set "MESMA=1"
del "%DESTINO%\%TESTE%"
if defined MESMA goto :mesma_pasta

rem Abrir para gravar, sem gravar nada, falha se o programa estiver em uso, mesmo que o tasklist nao o tenha visto.
"%SISTEMA%\attrib.exe" -r "%DESTINO%\%PROGRAMA%" >nul 2>&1
2>nul (>>"%DESTINO%\%PROGRAMA%" call ) || goto :aberto

rem Quando a pasta do programa nao aceita gravacao, a grade em uso fica no ProgramData.
set "COPIAS=0"
call :guardar_configuracao "%DESTINO%" || goto :sem_copia
if /i not "%DESTINO%"=="%ProgramData%\PadelAlarm" call :guardar_configuracao "%ProgramData%\PadelAlarm" || goto :sem_copia
if "%COPIAS%"=="0" echo  Nao ha config.json para guardar: o programa ainda nao tem grade.

echo  Trocando o programa. Nao feche esta janela.
rem Primeiro tudo e copiado ao lado, como .novo, e conferido. So depois o que esta em uso e trocado:
rem queda de energia ou disco cheio durante a copia nao deixa o clube sem programa.
set "PELA_METADE="
if exist "%DESTINO%\%MARCA_DA_TROCA%" set "PELA_METADE=1"
set "CRIOU_SONS="
if not exist "%DESTINO%\sons\" set "CRIOU_SONS=1"
if defined CRIOU_SONS mkdir "%DESTINO%\sons" || goto :sem_preparo
call :para_cada preparar || goto :sem_preparo

2>nul (>"%DESTINO%\%MARCA_DA_TROCA%" echo Rode o atualizar.cmd de novo antes de abrir o PadelAlarm.) || goto :sem_preparo
call :para_cada trocar || goto :incompleto
del "%DESTINO%\%MARCA_DA_TROCA%" >nul 2>&1

call :ler_versao "%DESTINO%\%PROGRAMA%" INSTALADA
echo.
echo  PRONTO, ATUALIZADO.
echo.
echo  Versao antiga: %ANTIGA%
echo  Versao nova:   %INSTALADA%
echo.
echo  Agora abra o PadelAlarm pela pasta de sempre:
echo  "%DESTINO%"
call :esperar
exit /b 0


:pacote_incompleto
echo  NADA FOI MUDADO. Faltam arquivos ao lado deste atualizar.cmd.
echo  Extraia o .zip inteiro para uma pasta nova e rode o atualizar.cmd de la.
call :esperar
exit /b 1

:mesma_pasta
echo  NADA FOI MUDADO. Este atualizar.cmd esta na propria pasta do PadelAlarm.
echo  Extraia o .zip da versao nova para outra pasta e rode o atualizar.cmd de la.
call :esperar
exit /b 1

:destino_errado
echo  NADA FOI MUDADO. Nao achei o %PROGRAMA% nesta pasta:
echo  "%DESTINO%"
echo.
echo  Rode de novo e escreva a pasta certa. Para descobrir qual e: botao direito no
echo  atalho do PadelAlarm, "Propriedades", e veja o campo "Destino".
echo  Se o PadelAlarm nunca esteve neste computador, nao ha o que atualizar: copie
echo  esta pasta para %PADRAO% e abra o programa de la.
call :esperar
exit /b 1

:cancelado
echo.
echo  NADA FOI MUDADO. Atualizacao cancelada.
call :esperar
exit /b 1

:aberto
echo  NADA FOI MUDADO. O PadelAlarm esta aberto.
echo  Clique com o botao direito no icone dele, perto do relogio, e escolha "Desligar
echo  programa". Fechar a janela no X nao desliga. Depois rode este arquivo de novo.
echo  Se o icone nao aparecer, ele pode estar aberto em outro usuario do Windows.
call :esperar
exit /b 1

:sem_permissao
echo  NADA FOI MUDADO. O Windows nao deixou gravar nesta pasta:
echo  "%DESTINO%"
echo  Clique com o botao direito no atualizar.cmd e escolha "Executar como administrador".
call :esperar
exit /b 1

:sem_preparo
call :para_cada descartar
if defined CRIOU_SONS rmdir "%DESTINO%\sons" >nul 2>&1
rem Uma atualizacao anterior parou no meio das trocas: dizer que nada mudou faria abrir o programa misturado.
if defined PELA_METADE goto :incompleto
if exist "%DESTINO%\%MARCA_DA_TROCA%" del "%DESTINO%\%MARCA_DA_TROCA%" >nul 2>&1
echo.
echo  NADA FOI MUDADO. Nao consegui copiar a versao nova para esta pasta.
echo  Veja se ha espaco no disco e se o pendrive continua no lugar, e rode este arquivo de novo.
call :esperar
exit /b 1

:sem_copia
if exist "%DESTINO%\%MARCA_DA_TROCA%" goto :incompleto
echo.
echo  O PROGRAMA NAO FOI MUDADO. Nao consegui guardar a copia do config.json, que e a grade.
echo  Veja se ha espaco no disco e rode este arquivo de novo.
call :esperar
exit /b 1

:incompleto
echo.
echo  ATENCAO: A ATUALIZACAO FICOU INCOMPLETA. NAO ABRA O PADELALARM AINDA.
echo.
echo  Uma parte do programa e nova e outra e antiga. A grade, os sons e o registro
echo  estao intactos. Para terminar:
echo    1. veja se ha espaco no disco e se o pendrive continua no lugar;
echo    2. rode este atualizar.cmd de novo, com a mesma pasta. Ele refaz tudo.
echo  Se falhar outra vez, reinicie o computador e rode antes de abrir qualquer coisa.
call :esperar
exit /b 2


rem %1 arquivo, %2 variavel que recebe a versao. O PowerShell 2 ja vem no Windows 7; se faltar, so o numero nao aparece.
:ler_versao
set "ARQUIVO_DA_VERSAO=%~1"
set "%~2=nao identificada"
for /f "delims=" %%V in ('%SISTEMA%\WindowsPowerShell\v1.0\powershell.exe -NoProfile -Command "$v = [Diagnostics.FileVersionInfo]::GetVersionInfo($env:ARQUIVO_DA_VERSAO); '{0}.{1}.{2}' -f $v.FileMajorPart, $v.FileMinorPart, $v.FileBuildPart" 2^>nul ^<nul') do set "%~2=%%V"
exit /b 0

rem Nunca escreve por cima de uma copia anterior.
:guardar_configuracao
if not exist "%~1\config.json" exit /b 0
set "NUMERO=1"
:proximo_numero
set "COPIA=config.antes-de-atualizar-%NUMERO%.json"
if exist "%~1\%COPIA%" set /a NUMERO+=1 & goto :proximo_numero
copy /b "%~1\config.json" "%~1\%COPIA%" >nul 2>&1 || exit /b 1
"%SISTEMA%\fc.exe" /b "%~1\config.json" "%~1\%COPIA%" >nul 2>&1 || exit /b 1
set "COPIAS=1"
echo  Copia da grade guardada em "%~1\%COPIA%"
exit /b 0

rem %1 o que fazer com cada arquivo do pacote: preparar, trocar ou descartar. O .exe vai primeiro: se ele
rem nao puder ser trocado, as DLLs antigas ainda estao todas la. Dos sons, so os que faltam no clube.
:para_cada
call :%1 "%ORIGEM%\%PROGRAMA%" "%DESTINO%\%PROGRAMA%" || goto :parou
for %%F in ("%ORIGEM%\*.dll" "%ORIGEM%\*.config" "%ORIGEM%\*.exe") do if /i not "%%~nxF"=="%PROGRAMA%" call :%1 "%%~fF" "%DESTINO%\%%~nxF" || goto :parou
for %%F in ("%ORIGEM%\sons\*.wav" "%ORIGEM%\sons\*.mp3") do if not exist "%DESTINO%\sons\%%~nxF" call :%1 "%%~fF" "%DESTINO%\sons\%%~nxF" || goto :parou
exit /b 0
:parou
exit /b 1

rem O "+nul" faz o copy criar um arquivo novo so com o conteudo. Sem ele iria junto a marca "veio da internet"
rem do pacote baixado, e o Windows bloquearia o programa.
:preparar
if exist "%~2.novo" "%SISTEMA%\attrib.exe" -r "%~2.novo" >nul 2>&1
copy /y /b "%~1"+nul "%~2.novo" >nul 2>&1 || goto :falhou
"%SISTEMA%\fc.exe" /b "%~1" "%~2.novo" >nul 2>&1 || goto :falhou
exit /b 0

:trocar
if exist "%~2" "%SISTEMA%\attrib.exe" -r "%~2" >nul 2>&1
move /y "%~2.novo" "%~2" >nul 2>&1 || goto :falhou
if /i "%~x2"==".wav" echo  Som novo: "%~nx2"
if /i "%~x2"==".mp3" echo  Som novo: "%~nx2"
exit /b 0

:descartar
if exist "%~2.novo" del /f /q "%~2.novo" >nul 2>&1
exit /b 0

:falhou
echo  Nao consegui gravar "%~2"
exit /b 1

:esperar
echo.
echo  Aperte qualquer tecla para fechar.
pause >nul
exit /b 0
