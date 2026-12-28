@echo off
reg add "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" /v PadelAlarm /t REG_SZ /d "\"%~dp0PadelAlarm.Desktop.exe\"" /f
if errorlevel 1 (echo NAO deu certo.) else (echo Pronto: o PadelAlarm abre sozinho quando este usuario entrar no Windows.)
pause
