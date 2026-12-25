-- Liga o trainer aos eventos do LÖVE.
local M = {}

local installed = false

local function log(message)
    pcall(love.filesystem.append, 'trainer_log.txt',
        os.date('%Y-%m-%d %H:%M:%S ') .. tostring(message) .. '\n')
end

local function hook_callbacks()
    local cheats = require 'trainer.cheats'
    local ui = require 'trainer.ui'
    cheats.log = log
    cheats.guard_achievements()

    -- Um erro no trainer desliga o trainer, nunca o jogo.
    local alive = true
    local function guarded(fn, ...)
        if not alive then return false end
        local ok, result = xpcall(fn, debug.traceback, ...)
        if not ok then
            alive = false
            log(result)
            pcall(cheats.disable_all)
            return false
        end
        return result
    end

    -- before(...) devolve true quando o trainer consumiu o evento.
    local function wrap(name, before, after)
        local original = love[name]
        love[name] = function(...)
            if before and guarded(before, ...) then return end
            if original then original(...) end
            if after then guarded(after, ...) end
        end
    end

    wrap('update', nil, cheats.update)
    wrap('draw', nil, ui.draw)
    wrap('keypressed', ui.keypressed)
    wrap('mousepressed', ui.mousepressed)
    wrap('mousereleased', ui.mousereleased)
    wrap('mousemoved', ui.mousemoved)
    wrap('wheelmoved', ui.wheelmoved)
end

function M.install()
    if installed then return end
    installed = true

    -- main.lua ainda vai definir love.update, love.draw etc. O LÖVE só chama
    -- love.run depois que main.lua termina, então é ali que dá para embrulhar.
    local original_run = love.run
    love.run = function(...)
        local ok, err = xpcall(hook_callbacks, debug.traceback)
        if not ok then log(err) end
        return original_run(...)
    end
end

return M
