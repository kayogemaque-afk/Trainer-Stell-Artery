@echo off
rem Compila o trainer com o compilador que ja vem no Windows 10 e 11.
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /out:TrainerSteelArtery.exe ^
 /win32icon:app\icone.ico /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:Accessibility.dll ^
 /resource:lua\anexar.lua,anexar.lua /resource:lua\trainer_sa\init.lua,init.lua ^
 /resource:lua\trainer_sa\cheats.lua,cheats.lua /resource:lua\trainer_sa\bridge.lua,bridge.lua /resource:nativo\ponte.dll,ponte.dll app\*.cs
if errorlevel 1 pause
