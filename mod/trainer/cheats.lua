-- Trapaças. Usa as mesmas funções que o jogo usa, para manter peso do trem,
-- estatísticas e tarefas coerentes.
local M = {}

M.log = function() end

local TICK_SECONDS = 0.25
local FAST_SPEED = 20
local RESEARCH_POINTS = 10
local REPUTATION = 100
local CITIZENS = 5

local tick_timer = 0
local last_T
local normal_speed

M.message = ''

local function in_game()
    return (GAME.room == 'Game' or GAME.room == 'Map')
        and GAME.loading_complete == true
        and S ~= nil and T ~= nil and D ~= nil
end
M.in_game = in_game

-- Marca o save, para que o jogo não conceda conquistas nele (mesma regra do
-- modo sandbox oficial).
local function mark_used()
    S.trainer_used = true
end

function M.guard_achievements()
    local achievements = require 'stats.achievements'
    local original_unlock = achievements.unlock
    achievements.unlock = function(id, opts)
        if S and S.trainer_used and not (opts and opts.ignore_sandbox) then
            return false
        end
        return original_unlock(id, opts)
    end
end

local function set_resource(b, resource, target)
    local current = b.storage[resource] or 0
    local delta = target - current
    if delta <= 0 then return 0 end
    b.storage[resource] = target
    require('train.weight').change(resource, delta, 'add', 'resources')
    S_stats.add_resource(resource, delta, 'generated')
    require('build.task_generation_dirty').touch_storage(b, 'trainer')
    return delta
end

local function each_built(fn)
    for _, b in pairs(S.buildings) do
        if b.build_state == 'builded' and b.p and b.storage and b.max_storage then
            fn(b)
        end
    end
end

local function fill_warehouses()
    local components = require 'build.building_components'
    local warehouse = require 'build.uniq.warehouse'
    local count = 0
    each_built(function(b)
        if not (components.is_warehouse(b) or components.is_starter_storage(b)) then return end
        count = count + 1
        local changed = 0
        for resource, max in pairs(b.max_storage) do
            changed = changed + set_resource(b, resource, max)
        end
        if changed > 0 then warehouse.update_storage_state(b) end
    end)
    return count
end

local function fill_fuel()
    each_built(function(b)
        if not (b.p.engine and b.p.engine.fuel) then return end
        for resource, needed in pairs(b.p.engine.fuel) do
            set_resource(b, resource, math.max(needed, b.max_storage[resource] or 0))
        end
    end)
end

-- Só até a metade: um caixa cheio impediria o prédio de receber pagamentos.
local function fill_salaries()
    each_built(function(b)
        local max = b.max_storage.coins
        if b.p.work and max then
            set_resource(b, 'coins', math.ceil(max / 2))
        end
    end)
end

local BAD_STATUSES = {'disease', 'disease_risk', 'starvation', 'dehydration'}

local function fill_needs()
    local nps = require 'agents.needs_properties_statuses'
    local state = require 'agents.state'
    for _, a in pairs(S.agents) do
        if a.activity_state ~= 'dead' and a.needs then
            for _, need in pairs(a.needs) do need.value = 100 end
            for _, status in ipairs(BAD_STATUSES) do
                if a.statuses and a.statuses[status] then nps.remove_status(a, status) end
            end
            -- O jogo não tira ninguém do estado "morrendo" sozinho.
            if a.activity_state == 'dying' then state.change(a, 'think') end
        end
    end
end

local function keep_region_resources()
    local cell = require('train.distance').get_cell_at_train_position()
    local snapshot = T.sandbox_infinite_region_resources
    if cell and (not snapshot or snapshot.cell ~= cell) then
        require('sandbox_mode').enable_infinite_region_resources()
    end
end

local function set_max_speed(speed)
    local index = #C.gamespeed
    local previous = C.gamespeed[index]
    C.gamespeed[index] = speed
    if S and S.gamespeed == previous then S.gamespeed = speed end
end

-- Liga um interruptor que o próprio jogo já tem (usado pelo sandbox oficial).
local function game_flag(label, hint, key)
    return {
        label = label,
        hint = hint,
        on = function() T[key] = true end,
        off = function()
            local saved = S.sandbox_settings
            T[key] = S.is_sandbox_mode == true and saved ~= nil and saved[key] == true
        end,
    }
end

M.toggles = {
    game_flag('Construção instantânea e grátis', 'Constrói e desmonta na hora, sem gastar material.', 'instant_building'),
    game_flag('Produção rápida', 'Oficinas terminam cada produto quase na hora.', 'fast_production'),
    game_flag('Serviços rápidos', 'Refeitório, banheiro, cabine etc. atendem na hora.', 'fast_services'),
    game_flag('Pesquisa grátis', 'Pesquisas não custam pontos.', 'free_research'),
    {
        label = 'Armazéns sempre cheios',
        hint = 'Também deixa o trem mais pesado. Defina antes o recurso de cada armazém.',
        tick = fill_warehouses,
    },
    {
        label = 'Combustível infinito',
        hint = 'Carvão e água da locomotiva. Ela ainda precisa de trabalhadores.',
        tick = fill_fuel,
    },
    {
        label = 'Salários sempre pagos',
        hint = 'Mantém moedas no caixa de cada local de trabalho.',
        tick = fill_salaries,
    },
    {
        label = 'Cidadãos sempre bem',
        hint = 'Todas as necessidades em 100. Cura doentes e quem está morrendo.',
        tick = fill_needs,
    },
    {
        label = 'Recursos da região infinitos',
        hint = 'Todo recurso extraível fica disponível onde o trem estiver.',
        tick = keep_region_resources,
        off = function() require('sandbox_mode').disable_infinite_region_resources() end,
    },
    {
        label = 'Velocidade máxima 20x',
        hint = 'O botão de velocidade mais rápido (tecla 4) passa de 10x para 20x.',
        on = function()
            normal_speed = C.gamespeed[#C.gamespeed]
            set_max_speed(FAST_SPEED)
        end,
        off = function()
            if normal_speed then set_max_speed(normal_speed) end
            normal_speed = nil
        end,
    },
}

M.actions = {
    {
        label = 'Encher armazéns agora',
        run = function()
            return string.format('%d armazém(ns) cheio(s).', fill_warehouses())
        end,
    },
    {
        label = string.format('+%d pontos de pesquisa', RESEARCH_POINTS),
        run = function()
            S.research_points = (S.research_points or 0) + RESEARCH_POINTS
            require('UI.in_game.left_bot.panel_modes').refresh_research_counter()
            return 'Pontos de pesquisa: ' .. S.research_points
        end,
    },
    {
        label = string.format('+%d reputação com o Império', REPUTATION),
        run = function()
            S.reputation.imperor = (S.reputation.imperor or 0) + REPUTATION
            require('UI.in_game.panel_politics').reset_state()
            return 'Reputação: ' .. S.reputation.imperor
        end,
    },
    {
        label = string.format('+%d cidadãos no portão', CITIZENS),
        run = function()
            require('build.runtime_lists').ensure_synced()
            for _, gate in ipairs(T.gate_buildings or {}) do
                if gate.build_state == 'builded' and not gate.freezed then
                    local tile = require('grid.path').find_closest_walkable(gate)
                    if tile then
                        for _ = 1, CITIZENS do
                            AGENTS.create(AGENTS.get_prototype(), tile[1], tile[2])
                        end
                        return CITIZENS .. ' cidadãos chegaram.'
                    end
                end
            end
            return 'Construa um portão primeiro.'
        end,
    },
}

function M.toggle(item)
    if not in_game() then return end
    if item.enabled then
        item.enabled = false
        if item.off then item.off() end
        M.message = 'Desligado: ' .. item.label
    else
        mark_used()
        item.enabled = true
        if item.on then item.on() end
        if item.tick then item.tick() end
        M.message = 'Ligado: ' .. item.label
    end
end

function M.run(item)
    if not in_game() then return end
    mark_used()
    M.message = item.run()
end

function M.disable_all()
    for _, item in ipairs(M.toggles) do
        if item.enabled then
            item.enabled = false
            if item.off then pcall(item.off) end
        end
    end
end

function M.update(dt)
    -- O jogo recria T a cada partida carregada: tudo começa desligado, para não
    -- alterar (nem marcar) um save sem querer.
    if T ~= last_T then
        last_T = T
        M.message = ''
        for _, item in ipairs(M.toggles) do item.enabled = false end
        if normal_speed then
            C.gamespeed[#C.gamespeed] = normal_speed
            normal_speed = nil
        end
    end

    tick_timer = tick_timer + dt
    if tick_timer < TICK_SECONDS then return end
    tick_timer = 0

    if not in_game() or GAME.paused then return end
    for _, item in ipairs(M.toggles) do
        if item.enabled and item.tick then item.tick() end
    end
end

return M
