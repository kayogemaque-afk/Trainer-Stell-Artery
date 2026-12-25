-- Ponto de entrada do trainer.
--
-- O jogo faz `require 'data.game_modes'`, que normalmente cai em
-- data/game_modes/init.lua. O LÖVE procura "?.lua" antes de "?/init.lua" e a
-- pasta de saves antes do pacote do jogo, então este arquivo é carregado
-- primeiro, liga o trainer e devolve o módulo original. Nenhum arquivo do jogo
-- é substituído.

local ok, err = pcall(function()
    require('trainer.init').install()
end)
if not ok then
    pcall(love.filesystem.append, 'trainer_log.txt', 'Falha ao iniciar: ' .. tostring(err) .. '\n')
end

return require('data.game_modes.init')
