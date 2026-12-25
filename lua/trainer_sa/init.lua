-- Liga o trainer aos eventos do LÖVE.
local M = {}

local installed = false

local function hook_callbacks()
    local bridge = require 'trainer_sa.bridge'
    local cheats = require 'trainer_sa.cheats'
    cheats.install()

    -- Um erro no trainer desliga o trainer, nunca o jogo.
    local alive = true
    local original_update = love.update
    love.update = function(dt)
        original_update(dt)
        if not alive then return end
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

function M.install()
    if installed then return end
    installed = true

    -- main.lua ainda vai definir love.update. O LÖVE só chama love.run depois
    -- que main.lua termina, então é ali que dá para embrulhar.
    local original_run = love.run
    love.run = function(...)
        local ok, err = xpcall(hook_callbacks, debug.traceback)
        if not ok then require('trainer_sa.bridge').log(err) end
        return original_run(...)
    end
end

return M
