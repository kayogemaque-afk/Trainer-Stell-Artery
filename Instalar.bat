@echo off
setlocal
set "ORIGEM=%~dp0mod"
set "JOGO=%APPDATA%\Steel Artery Train City Builder"
set "BACKUP=%~dp0backup-saves"

if not exist "%ORIGEM%\trainer\init.lua" (
    echo Extraia o zip inteiro antes de rodar este arquivo.
    goto fim
)
if not exist "%JOGO%\" (
    echo Pasta do jogo nao encontrada:
    echo   %JOGO%
    echo Abra o jogo uma vez, feche e tente de novo.
    goto fim
)

if exist "%JOGO%\game_version\" if not exist "%BACKUP%\" (
    echo Copiando seus saves para "%BACKUP%"...
    xcopy "%JOGO%\game_version" "%BACKUP%\game_version\" /E /I /Q /Y >nul
    if errorlevel 1 (
        echo Nao consegui copiar os saves. Nada foi instalado.
        goto fim
    )
)

xcopy "%ORIGEM%" "%JOGO%\" /E /I /Q /Y >nul
if errorlevel 1 (
    echo Falha ao copiar o trainer. Feche o jogo e tente de novo.
    goto fim
)
echo Trainer instalado. Abra o jogo, carregue uma partida e aperte F10.

:fim
pause
