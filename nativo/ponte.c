// Leva o trainer para dentro do jogo já aberto.
//
// A janela do trainer registra Gancho como gancho de mensagens da thread
// principal do jogo e manda a mensagem "TrainerSteelArtery.Conectar". O Windows
// então carrega esta DLL no jogo e chama Gancho nessa thread, a mesma que roda
// o Lua. Falta só o lua_State: ele vem na próxima chamada da love.dll a
// lua_pushnumber, que é desviada até sessao\anexar.lua rodar, e depois volta ao
// normal. Os arquivos do jogo não são tocados.

#include <windows.h>
#include <string.h>

typedef struct lua_State lua_State;
typedef void (*PushNumber)(lua_State *, double);

#define LUA_API(ret, nome, args) typedef ret (*T_##nome) args; static T_##nome nome
LUA_API(int, lua_gettop, (lua_State *));
LUA_API(void, lua_settop, (lua_State *, int));
LUA_API(int, lua_checkstack, (lua_State *, int));
LUA_API(void, lua_pushstring, (lua_State *, const char *));
LUA_API(int, lua_toboolean, (lua_State *, int));
LUA_API(int, lua_pcall, (lua_State *, int, int, int));
LUA_API(int, luaL_loadbuffer, (lua_State *, const char *, size_t, const char *));

// Devolve true quando terminou, com ou sem erro, e false para tentar de novo.
static const char CARREGADOR[] =
    "local pasta = ...\n"
    "local ok, pronto = xpcall(function()\n"
    "    return assert(loadfile(pasta .. '\\\\anexar.lua'))(pasta)\n"
    "end, debug.traceback)\n"
    "if ok then return pronto end\n"
    "local erros = io.open(pasta .. '\\\\erros.txt', 'a')\n"
    "if erros then erros:write(tostring(pronto), '\\n') erros:close() end\n"
    "local estado = io.open(pasta .. '\\\\estado.txt', 'wb')\n"
    "if estado then estado:write('falha=1\\nfim\\n') estado:close() end\n"
    "return true\n";

static const DWORD INTERVALO_MS = 250;

static HMODULE esta_dll;
static DWORD thread_do_lua;
static PushNumber push_number;
static PushNumber *desvio; // posição na tabela de importação; NULL sem desvio
static BOOL ocupado;
static DWORD ultima_tentativa;

static void trocar(PushNumber *posicao, PushNumber valor)
{
    DWORD antes;
    if (!VirtualProtect(posicao, sizeof *posicao, PAGE_READWRITE, &antes)) return;
    *posicao = valor;
    VirtualProtect(posicao, sizeof *posicao, antes, &antes);
}

static BOOL pasta_da_sessao(char *destino, int tamanho)
{
    WCHAR caminho[MAX_PATH];
    DWORD n = GetModuleFileNameW(esta_dll, caminho, MAX_PATH);
    if (n == 0 || n >= MAX_PATH) return FALSE;
    WCHAR *barra = wcsrchr(caminho, L'\\');
    if (!barra || barra - caminho + 8 >= MAX_PATH) return FALSE;
    lstrcpyW(barra, L"\\sessao");
    return WideCharToMultiByte(CP_ACP, 0, caminho, -1, destino, tamanho, NULL, NULL) > 0;
}

static BOOL rodar(lua_State *L)
{
    char pasta[MAX_PATH * 2];
    BOOL terminou = TRUE;
    if (!pasta_da_sessao(pasta, sizeof pasta) || !lua_checkstack(L, 8)) return TRUE;
    int topo = lua_gettop(L);
    if (luaL_loadbuffer(L, CARREGADOR, sizeof CARREGADOR - 1, "=trainer") == 0) {
        lua_pushstring(L, pasta);
        if (lua_pcall(L, 1, 1, 0) == 0) terminou = lua_toboolean(L, -1);
    }
    lua_settop(L, topo);
    return terminou;
}

static void push_number_desviado(lua_State *L, double n)
{
    if (!ocupado && desvio && GetCurrentThreadId() == thread_do_lua
        && GetTickCount() - ultima_tentativa >= INTERVALO_MS) {
        ocupado = TRUE;
        if (rodar(L)) {
            trocar(desvio, push_number);
            desvio = NULL;
        }
        ultima_tentativa = GetTickCount();
        ocupado = FALSE;
    }
    push_number(L, n);
}

static PushNumber *achar_importacao(HMODULE modulo, PushNumber funcao)
{
    BYTE *base = (BYTE *)modulo;
    IMAGE_NT_HEADERS *nt = (IMAGE_NT_HEADERS *)(base + ((IMAGE_DOS_HEADER *)base)->e_lfanew);
    DWORD inicio = nt->OptionalHeader.DataDirectory[IMAGE_DIRECTORY_ENTRY_IMPORT].VirtualAddress;
    if (!inicio) return NULL;
    for (IMAGE_IMPORT_DESCRIPTOR *d = (IMAGE_IMPORT_DESCRIPTOR *)(base + inicio); d->Name; d++) {
        if (lstrcmpiA((char *)(base + d->Name), "lua51.dll") != 0) continue;
        for (PushNumber *p = (PushNumber *)(base + d->FirstThunk); *p; p++)
            if (*p == funcao) return p;
    }
    return NULL;
}

static void conectar(void)
{
    if (desvio) return;
    HMODULE lua = GetModuleHandleW(L"lua51.dll");
    HMODULE love = GetModuleHandleW(L"love.dll");
    if (!lua || !love) return;

#define PEGAR(nome) if (!(nome = (T_##nome)(void *)GetProcAddress(lua, #nome))) return
    PEGAR(lua_gettop);
    PEGAR(lua_settop);
    PEGAR(lua_checkstack);
    PEGAR(lua_pushstring);
    PEGAR(lua_toboolean);
    PEGAR(lua_pcall);
    PEGAR(luaL_loadbuffer);
    push_number = (PushNumber)(void *)GetProcAddress(lua, "lua_pushnumber");
    if (!push_number) return;

    PushNumber *posicao = achar_importacao(love, push_number);
    if (!posicao) return;

    // O trainer pode fechar a qualquer momento; a DLL precisa continuar no jogo.
    HMODULE fixa;
    if (!GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_PIN | GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS,
            (LPCWSTR)(void *)conectar, &fixa)) return;

    thread_do_lua = GetCurrentThreadId();
    ultima_tentativa = GetTickCount() - INTERVALO_MS;
    desvio = posicao;
    trocar(posicao, push_number_desviado);
}

__declspec(dllexport) LRESULT CALLBACK Gancho(int codigo, WPARAM w, LPARAM l)
{
    static UINT pedido;
    if (!pedido) pedido = RegisterWindowMessageW(L"TrainerSteelArtery.Conectar");
    if (codigo == HC_ACTION && w == PM_REMOVE && ((MSG *)l)->message == pedido) conectar();
    return CallNextHookEx(NULL, codigo, w, l);
}

BOOL WINAPI DllMain(HINSTANCE instancia, DWORD motivo, LPVOID reservado)
{
    (void)reservado;
    if (motivo == DLL_PROCESS_ATTACH) {
        esta_dll = instancia;
        DisableThreadLibraryCalls(instancia);
    }
    return TRUE;
}
