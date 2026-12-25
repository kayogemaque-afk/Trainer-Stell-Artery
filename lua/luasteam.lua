-- Ponto de entrada do trainer.
--
-- O programa abre o jogo com LUA_PATH apontando para esta pasta. O jogo faz
-- `require 'luasteam'` logo no início, e o Lua procura arquivos .lua antes das
-- DLLs: este arquivo é carregado, liga o trainer e devolve a luasteam.dll
-- verdadeira. Nada é copiado para a pasta do jogo.

local ok, err = pcall(function()
    require('trainer_sa.init').install()
end)
if not ok then
    require('trainer_sa.bridge').log('Falha ao iniciar: ' .. tostring(err))
end

local path = assert(package.searchpath('luasteam', package.cpath))
return assert(package.loadlib(path, 'luaopen_luasteam'))('luasteam')
