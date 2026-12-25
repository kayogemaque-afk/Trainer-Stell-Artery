-- Painel do trainer, desenhado por cima do jogo.
local M = {}

local cheats = require 'trainer.cheats'

local TOGGLE_KEY = 'f10'
local WIDTH, HEADER, ROW, GAP, PAD = 400, 40, 28, 14, 14
local FONT_PATH = 'resources/fonts/notosans-regular.ttf'

local open = false
local px, py = 40, 120
local drag_dx, drag_dy
local pressed_inside = false
local fonts = {}

local function scale()
    local _, h = love.graphics.getDimensions()
    return math.max(0.75, h / 1080)
end

local function get_font(size)
    if not fonts[size] then
        local ok, font = pcall(love.graphics.newFont, FONT_PATH, size)
        if not ok then font = love.graphics.newFont(size) end
        font:setFilter('linear', 'linear')
        fonts[size] = font
    end
    return fonts[size]
end

-- Linhas do painel em coordenadas próprias (antes da escala).
local function layout()
    local rows = {}
    local y = HEADER + 8
    for _, item in ipairs(cheats.toggles) do
        rows[#rows + 1] = {kind = 'toggle', item = item, y = y}
        y = y + ROW
    end
    y = y + GAP
    for _, item in ipairs(cheats.actions) do
        rows[#rows + 1] = {kind = 'action', item = item, y = y}
        y = y + ROW
    end
    return rows, y + GAP + 62
end

local function to_panel(x, y)
    local s = scale()
    return (x - px) / s, (y - py) / s
end

local function is_inside(x, y)
    local lx, ly = to_panel(x, y)
    local _, height = layout()
    return lx >= 0 and lx <= WIDTH and ly >= 0 and ly <= height
end

local function row_at(x, y)
    local lx, ly = to_panel(x, y)
    if lx < 0 or lx > WIDTH then return nil end
    for _, row in ipairs((layout())) do
        if ly >= row.y and ly < row.y + ROW then return row end
    end
end

local function keep_on_screen()
    local w, h = love.graphics.getDimensions()
    local s = scale()
    local _, height = layout()
    px = math.max(0, math.min(px, w - WIDTH * s))
    py = math.max(0, math.min(py, h - height * s))
end

function M.keypressed(key, _, isrepeat)
    if key ~= TOGGLE_KEY then return false end
    if not isrepeat then
        open = not open
        drag_dx, drag_dy = nil, nil
        pressed_inside = false
    end
    return true
end

function M.mousepressed(x, y, button)
    if not open or not is_inside(x, y) then return false end
    pressed_inside = true
    if button == 1 then
        local _, ly = to_panel(x, y)
        local row = row_at(x, y)
        if ly <= HEADER then
            drag_dx, drag_dy = x - px, y - py
        elseif row and row.kind == 'toggle' then
            cheats.toggle(row.item)
        elseif row then
            cheats.run(row.item)
        end
    end
    return true
end

function M.mousereleased()
    if not pressed_inside then return false end
    pressed_inside = false
    drag_dx, drag_dy = nil, nil
    return true
end

function M.mousemoved(x, y)
    if not drag_dx then return false end
    px, py = x - drag_dx, y - drag_dy
    return true
end

function M.wheelmoved()
    return open and is_inside(love.mouse.getPosition())
end

function M.draw()
    if not open then return end
    keep_on_screen()

    local g = love.graphics
    local rows, height = layout()
    local hovered = row_at(love.mouse.getPosition())
    local active = cheats.in_game()
    local s = scale()
    -- A fonte é criada no tamanho final, para o texto não ficar borrado.
    local function text(str, size, x, y, limit)
        g.setFont(get_font(math.floor(size * s + 0.5)))
        g.printf(str, math.floor(px + x * s), math.floor(py + y * s), math.floor(limit * s), 'left')
    end
    local function rect(mode, x, y, w, h)
        g.rectangle(mode, px + x * s, py + y * s, w * s, h * s)
    end

    g.push('all')
    g.reset()

    g.setColor(0.03, 0.03, 0.035, 0.94)
    rect('fill', 0, 0, WIDTH, height)
    g.setColor(0.25, 0.12, 0.03)
    rect('fill', 0, 0, WIDTH, HEADER)
    g.setColor(1, 0.75, 0.4)
    text('Trainer Steel Artery', 17, PAD, 8, 260)
    g.setColor(0.8, 0.7, 0.6)
    text('F10 fecha', 13, WIDTH - 80, 11, 80)

    for _, row in ipairs(rows) do
        if hovered and hovered.item == row.item then
            g.setColor(1, 1, 1, 0.08)
            rect('fill', 0, row.y, WIDTH, ROW)
        end
        local on = row.item.enabled
        if row.kind == 'toggle' then
            g.setColor(on and 0.2 or 0.35, on and 0.75 or 0.35, on and 0.25 or 0.35)
            rect(on and 'fill' or 'line', PAD, row.y + 7, 14, 14)
        else
            g.setColor(1, 0.6, 0.2)
            text('>', 15, PAD + 2, row.y + 3, 20)
        end
        local shade = active and 0.9 or 0.3
        g.setColor(shade, shade, shade)
        text(row.item.label, 15, PAD + 26, row.y + 3, WIDTH - PAD * 2 - 26)
    end

    local footer = cheats.message
    if not active then
        footer = 'Carregue ou comece uma partida para usar.'
    elseif hovered and hovered.item.hint then
        footer = hovered.item.hint
    elseif footer == '' then
        footer = 'Usar o trainer desativa as conquistas deste save.'
    end
    g.setColor(0.75, 0.75, 0.6)
    text(footer, 13, PAD, height - 54, WIDTH - PAD * 2)

    g.pop()

    -- O jogo desenha o próprio cursor; sem isto ele ficaria atrás do painel.
    require('render.mouse_cursor').draw()
end

return M
