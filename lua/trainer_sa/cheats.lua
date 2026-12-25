-- Trapaças. Usa as mesmas funções que o jogo usa, para manter peso do trem,
-- estatísticas e tarefas coerentes.
local M = {}

local TICK_SECONDS = 0.25
local FAST_SPEED = 20
local RESEARCH_POINTS = 10
local REPUTATION = 100
local CITIZENS = 5
local EXTRACTION_FACTOR = 10
local POWER_FACTOR = 5

-- Sujeira que a equipe de limpeza precisa ter onde despejar: um armazém cheio
-- disso trava a limpeza, os banheiros e os chuveiros.
local REFUSE = {wastes = true, dirty_water = true, bodies = true}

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
        local changed, useful = 0, false
        for resource, max in pairs(b.max_storage) do
            if not REFUSE[resource] then
                useful = true
                changed = changed + set_resource(b, resource, max)
            end
        end
        if useful then count = count + 1 end
        if changed > 0 then warehouse.update_storage_state(b) end
    end)
    return count
end

local function empty_wastes()
    local warehouse = require 'build.uniq.warehouse'
    local removed = 0
    each_built(function(b)
        if warehouse.is_warehouse(b) and (b.storage.wastes or 0) > 0 then
            removed = removed + warehouse.consume_resource_amount(b, 'wastes', b.storage.wastes)
            require('build.task_generation_dirty').touch_storage(b, 'trainer')
        end
    end)
    return removed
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

local function clean_floor()
    local dirt = require 'grid.dirt'
    local dirty, corpses = {}, {}
    for _, cell in pairs(S.grid) do
        if cell and cell.dirt then dirty[#dirty + 1] = cell.dirt end
        if cell and cell.corpse then corpses[#corpses + 1] = cell.corpse end
    end
    for _, item in ipairs(dirty) do dirt.remove_dirt(item.tile_x, item.tile_y) end
    for _, item in ipairs(corpses) do dirt.remove_corpse(item.tile_x, item.tile_y) end
end

-- "race" é o valor natural do cidadão; o jogo soma a ele o efeito dos status.
local function train_citizens()
    local nps = require 'agents.needs_properties_statuses'
    local count = 0
    for _, a in pairs(S.agents) do
        if a.activity_state ~= 'dead' and a.properties and a.p and a.p.properties then
            for id, property in pairs(a.properties) do
                property.why.race = a.p.properties[id].max
            end
            nps.recalculate(a)
            count = count + 1
        end
    end
    return count
end

local function arrive_at_destination()
    local destination = S.map_train.destination
    if not destination then return 'Marque um destino no mapa primeiro' end
    if T.changing_region then return 'Espere a troca de região terminar' end
    for _, a in pairs(S.agents) do
        if a.activity_state == 'out' then return 'Espere quem está extraindo voltar ao trem' end
    end
    S.map_train.segment_id = destination.segment_id
    S.map_train.t = destination.t
    S.map_train.direction = destination.direction or S.map_train.direction
    local distance = require 'train.distance'
    distance.on_destination_reached()
    distance.sync_region_from_map()
    return 'O trem chegou ao destino'
end

-- A última missão fica de fora: concluí-la encerra a campanha.
local function complete_quest()
    local politics = require 'politics'
    local final
    for id, quest in pairs(S.quests) do
        if quest.state == 'active' then
            if quest.completion_screen then
                final = true
            else
                local condition = quest.win_cond
                quest.win_cond = nil -- sem isto o jogo cobraria os recursos pedidos
                politics.complete(id)
                quest.win_cond = condition
                return 'Missão concluída'
            end
        end
    end
    if final then return 'Esta é a missão final. Conclua pelo jogo' end
    return 'Nenhuma missão aceita no momento'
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
local function game_flag(id, key)
    return {
        id = id,
        on = function() T[key] = true end,
        off = function()
            local saved = S.sandbox_settings
            T[key] = S.is_sandbox_mode == true and saved ~= nil and saved[key] == true
        end,
    }
end

local toggle_enabled

-- Troca duas contas do jogo por versões que o interruptor aumenta.
function M.install()
    local extraction = require 'agents.extraction_calc'
    local get_agent_rate = extraction.get_agent_rate
    extraction.get_agent_rate = function(a, resource)
        local rate = get_agent_rate(a, resource)
        return toggle_enabled('extracao') and rate * EXTRACTION_FACTOR or rate
    end

    local moving = require 'train.moving'
    local get_power = moving.get_power
    moving.get_power = function()
        local current, max = get_power()
        if toggle_enabled('potencia') then
            return max * POWER_FACTOR, max * POWER_FACTOR
        end
        return current, max
    end
end

-- Os ids são os mesmos usados pela janela (app/Funcoes.cs).
M.toggles = {
    game_flag('construcao', 'instant_building'),
    game_flag('producao', 'fast_production'),
    game_flag('servicos', 'fast_services'),
    game_flag('pesquisa', 'free_research'),
    {id = 'armazens', tick = fill_warehouses},
    {id = 'combustivel', tick = fill_fuel},
    {id = 'salarios', tick = fill_salaries},
    {id = 'cidadaos', tick = fill_needs},
    {id = 'limpeza', tick = clean_floor},
    {id = 'extracao'},
    {id = 'potencia'},
    {
        id = 'regiao',
        tick = keep_region_resources,
        off = function() require('sandbox_mode').disable_infinite_region_resources() end,
    },
    {
        id = 'velocidade',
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
        id = 'encher',
        run = function()
            local count = fill_warehouses()
            return count == 1 and '1 armazém cheio' or count .. ' armazéns cheios'
        end,
    },
    {
        id = 'esvaziar',
        run = function()
            local removed = empty_wastes()
            if removed == 0 then return 'Nenhum resíduo nos armazéns' end
            return removed .. ' de resíduos retirados'
        end,
    },
    {
        id = 'pontos',
        run = function()
            S.research_points = (S.research_points or 0) + RESEARCH_POINTS
            require('UI.in_game.left_bot.panel_modes').refresh_research_counter()
            return 'Pontos de pesquisa: ' .. S.research_points
        end,
    },
    {
        id = 'reputacao',
        run = function()
            S.reputation.imperor = (S.reputation.imperor or 0) + REPUTATION
            require('UI.in_game.panel_politics').reset_state()
            return 'Reputação com o Império: ' .. S.reputation.imperor
        end,
    },
    {
        id = 'chegada',
        run = function()
            require('build.runtime_lists').ensure_synced()
            for _, gate in ipairs(T.gate_buildings or {}) do
                if gate.build_state == 'builded' and not gate.freezed then
                    local tile = require('grid.path').find_closest_walkable(gate)
                    if tile then
                        for _ = 1, CITIZENS do
                            AGENTS.create(AGENTS.get_prototype(), tile[1], tile[2])
                        end
                        return CITIZENS .. ' cidadãos chegaram'
                    end
                end
            end
            return 'Construa um portão antes de chamar cidadãos'
        end,
    },
    {
        id = 'treinar',
        run = function() return train_citizens() .. ' cidadãos com habilidades no máximo' end,
    },
    {
        id = 'pesquisas',
        run = function()
            local count = require('build.uniq.research').unlock_all_available()
            if count == 0 then return 'Todas as pesquisas já estavam liberadas' end
            return count .. ' pesquisas liberadas'
        end,
    },
    {id = 'destino', run = arrive_at_destination},
    {id = 'missao', run = complete_quest},
}

local function find(list, id)
    for _, item in ipairs(list) do
        if item.id == id then return item end
    end
end

toggle_enabled = function(id)
    return find(M.toggles, id).enabled == true
end

local function set_enabled(item, enabled)
    if (item.enabled == true) == enabled then return end
    item.enabled = enabled
    M.message = ''
    if enabled then
        if item.on then item.on() end
        if item.tick then item.tick() end
    elseif item.off then
        item.off()
    end
end

-- Ordens vindas da janela: "ligar id", "desligar id", "usar id", "desligar tudo".
function M.execute(action, id)
    if not in_game() then return end
    if action == 'desligar' and id == 'tudo' then
        M.disable_all()
        return
    end
    if action == 'usar' then
        local item = find(M.actions, id)
        if item then
            M.message = item.run()
        end
        return
    end
    local item = find(M.toggles, id)
    if item then set_enabled(item, action == 'ligar') end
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
    -- alterar um save sem querer.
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

    if not in_game() then return end
    S.trainer_used = nil -- marca da primeira versão, que bloqueava conquistas
    if GAME.paused then return end
    for _, item in ipairs(M.toggles) do
        if item.enabled and item.tick then item.tick() end
    end
end

return M
