@echo off
reg delete "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" /v PadelAlarm /f
if errorlevel 1 (echo Ele ja nao estava configurado para abrir sozinho.) else (echo Pronto: o PadelAlarm nao abre mais sozinho.)
pause
