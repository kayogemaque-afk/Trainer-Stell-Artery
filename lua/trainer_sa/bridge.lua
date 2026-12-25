-- Conversa com a janela do trainer por dois arquivos na pasta da sessão:
--   comandos.txt  a janela acrescenta linhas "número ação id"; o número só
--                 aumenta, mesmo entre uma abertura da janela e outra
--   estado.txt    o jogo reescreve com a situação atual
local M = {}

local POLL_SECONDS = 0.1
local STATE_SECONDS = 1

local folder
local poll_timer = 0
local state_timer = STATE_SECONDS
local last_command = 0
local last_state

local function path(name)
    return folder .. '/' .. name
end

function M.open(new_folder)
    folder = new_folder
    last_state = nil
end

function M.log(message)
    local file = io.open(path('erros.txt'), 'a')
    if not file then return end
    file:write(os.date('%Y-%m-%d %H:%M:%S '), tostring(message), '\n')
    file:close()
end

local function read_commands()
    local file = io.open(path('comandos.txt'), 'rb')
    if not file then return nil end
    local data = file:read('*a')
    file:close()
    return data
end

-- "fim" no final permite à janela descartar um arquivo lido pela metade.
local function write_state(data)
    local file = io.open(path('estado.txt'), 'wb')
    if not file then return end
    file:write(data, 'fim\n')
    file:close()
end

local function describe(cheats)
    local enabled = {}
    for _, item in ipairs(cheats.toggles) do
        if item.enabled then enabled[#enabled + 1] = item.id end
    end
    return table.concat({
        'pronto=' .. (cheats.in_game() and '1' or '0'),
        'comando=' .. last_command,
        'ligados=' .. table.concat(enabled, ','),
        'mensagem=' .. cheats.message,
        '',
    }, '\n')
end

function M.report_failure()
    write_state('falha=1\n')
end

function M.update(dt, cheats)
    poll_timer = poll_timer + dt
    state_timer = state_timer + dt
    if poll_timer < POLL_SECONDS then return end
    poll_timer = 0

    for number, action, id in (read_commands() or ''):gmatch('(%d+) (%a+) ([%w_]+)\n') do
        number = tonumber(number)
        if number > last_command then
            last_command = number
            cheats.execute(action, id)
        end
    end

    local state = describe(cheats)
    if state ~= last_state or state_timer >= STATE_SECONDS then
        last_state = state
        state_timer = 0
        write_state(state)
    end
end

return M
