#!/bin/sh
# Compila no Linux com o Mono (pacote mono-mcs). No Windows, use compilar.bat.
# Usa as bibliotecas de referência da Microsoft: as do Mono têm métodos que não
# existem no .NET do Windows, e o programa quebraria só lá.
set -e
cd "$(dirname "$0")"
VERSAO=1.0.3
PACOTE=microsoft.netframework.referenceassemblies.net45
REF="${XDG_CACHE_HOME:-$HOME/.cache}/trainer-steel-artery/$PACOTE.$VERSAO"
if [ ! -d "$REF" ]; then
    curl -sSfL -o /tmp/$PACOTE.zip "https://api.nuget.org/v3-flatcontainer/$PACOTE/$VERSAO/$PACOTE.$VERSAO.nupkg"
    mkdir -p "$REF"
    unzip -q /tmp/$PACOTE.zip -d "$REF"
fi
mcs -nologo -nostdlib -noconfig -lib:"$REF/build/.NETFramework/v4.5" -langversion:5 -target:winexe -platform:x64 -optimize+ -out:TrainerSteelArtery.exe \
    -win32icon:app/icone.ico \
    -r:mscorlib.dll -r:System.dll -r:System.Core.dll -r:System.Drawing.dll -r:System.Windows.Forms.dll -r:Accessibility.dll \
    -resource:lua/anexar.lua,anexar.lua \
    -resource:lua/trainer_sa/init.lua,init.lua \
    -resource:lua/trainer_sa/cheats.lua,cheats.lua \
    -resource:lua/trainer_sa/bridge.lua,bridge.lua \
    -resource:nativo/ponte.dll,ponte.dll \
    app/*.cs
