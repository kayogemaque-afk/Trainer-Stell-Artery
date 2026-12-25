-- Primeiro arquivo que roda dentro do jogo, chamado por nativo/ponte.c.
-- Devolve false enquanto o jogo ainda estiver carregando.
local pasta = ...

if not (rawget(_G, 'GAME') and love.update) then return false end

if not package.loaded['trainer_sa.init'] then
    package.path = pasta .. '\\?.lua;' .. package.path
end
require('trainer_sa.init').attach(pasta)
return true
