#!/bin/sh
# Compila no Linux com o Mono (pacote mono-mcs). No Windows, use compilar.bat.
set -e
cd "$(dirname "$0")"
mcs -nologo -langversion:5 -target:winexe -optimize+ -out:TrainerSteelArtery.exe \
    -win32icon:app/icone.ico \
    -r:System.dll -r:System.Core.dll -r:System.Drawing.dll -r:System.Windows.Forms.dll -r:Accessibility.dll \
    -resource:lua/luasteam.lua,luasteam.lua \
    -resource:lua/trainer_sa/init.lua,init.lua \
    -resource:lua/trainer_sa/cheats.lua,cheats.lua \
    -resource:lua/trainer_sa/bridge.lua,bridge.lua \
    app/*.cs
