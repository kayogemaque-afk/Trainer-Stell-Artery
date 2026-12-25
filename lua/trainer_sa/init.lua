-- Liga o trainer ao jogo que já está rodando.
local M = {}

local bridge = require 'trainer_sa.bridge'
local cheats = require 'trainer_sa.cheats'

local installed = false
local alive = false

local function hook_update()
    local original_update = love.update
    love.update = function(dt)
        original_update(dt)
        if not alive then return end
        -- Um erro no trainer desliga o trainer, nunca o jogo.
        local ok, err = xpcall(function()
            cheats.update(dt)
            bridge.update(dt, cheats)
        end, debug.traceback)
        if not ok then
            alive = false
            bridge.log(err)
            pcall(cheats.disable_all)
            pcall(bridge.report_failure)
        end
    end
end

-- Chamado cada vez que a janela do trainer se conecta, mesmo que seja ao mesmo
-- jogo aberto de antes.
function M.attach(folder)
    bridge.open(folder)
    if not installed then
        cheats.install()
        hook_update()
        installed = true
    end
    alive = true
end

return M
