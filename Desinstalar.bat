@echo off
setlocal
set "JOGO=%APPDATA%\Steel Artery Train City Builder"

del /Q "%JOGO%\data\game_modes.lua" 2>nul
del /Q "%JOGO%\trainer\init.lua" "%JOGO%\trainer\cheats.lua" "%JOGO%\trainer\ui.lua" 2>nul
del /Q "%JOGO%\trainer_log.txt" 2>nul
rem Sem /S: so remove as pastas se estiverem vazias.
rmdir "%JOGO%\trainer" 2>nul
rmdir "%JOGO%\data" 2>nul

if exist "%JOGO%\data\game_modes.lua" (
    echo Nao consegui remover. Feche o jogo e tente de novo.
) else (
    echo Trainer removido. Seus saves continuam no lugar.
)
pause
