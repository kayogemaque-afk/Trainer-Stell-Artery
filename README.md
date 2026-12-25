# Trainer Steel Artery

Trainer para **Steel Artery: Train City Builder** (versão 1.0.6). É um único `.exe`, com janela própria. Não coloca nem altera nada nas pastas do jogo.

## Usar

1. Baixe [TrainerSteelArtery-2.0.1.zip](download/TrainerSteelArtery-2.0.1.zip?raw=1) e extraia o `.exe` onde quiser.
2. Deixe a Steam aberta e o jogo fechado.
3. Abra `TrainerSteelArtery.exe` e clique em **Abrir jogo**.
4. Carregue uma partida. **F10** mostra ou esconde a janela por cima do jogo.

Se o trainer não achar o jogo sozinho, ele pede para você escolher o `.exe` do jogo. Se a primeira versão do trainer ainda estiver instalada, ele a remove.

Para desinstalar, apague o `.exe` e a pasta `%LOCALAPPDATA%\TrainerSteelArtery`.

## Funções

| Liga e desliga | O que faz |
|---|---|
| Construção instantânea | Constrói e desmonta na hora, sem gastar material |
| Produção rápida | Oficinas terminam cada produto quase na hora |
| Armazéns sempre cheios | Enche o recurso escolhido em cada armazém, exceto resíduos, água suja e corpos |
| Extração 10x | A mochila de quem extrai enche dez vezes mais rápido |
| Pesquisa grátis | Pesquisas não custam pontos |
| Cidadãos sempre bem | Necessidades em 100, cura doentes e quem está morrendo |
| Serviços rápidos | Refeitório, banheiro, cabine etc. atendem na hora |
| Salários sempre pagos | Mantém moedas no caixa dos locais de trabalho |
| Trem sempre limpo | Remove sujeira e corpos do chão |
| Combustível infinito | Carvão e água da locomotiva |
| Potência 5x | Cinco vezes a potência máxima, mesmo sem equipe e sem combustível |
| Recursos da região infinitos | Todo recurso extraível disponível onde o trem estiver |
| Tempo em 20x | O botão mais rápido (tecla 4) passa de 10x para 20x |

| Botão | O que faz |
|---|---|
| Encher armazéns | Enche uma única vez |
| Retirar resíduos | Esvazia os resíduos dos armazéns |
| +10 pesquisa | Dá 10 pontos |
| Liberar pesquisas | Libera todas, junto com as conquistas de pesquisa |
| +5 cidadãos | Precisa de um portão construído |
| Treinar cidadãos | Põe as habilidades de quem já está no trem no máximo. Não dá para desfazer |
| Chegar ao destino | Leva o trem ao destino marcado no mapa |
| Concluir missão | Conclui a missão aceita, menos a última da campanha |
| +100 reputação | Reputação com o Império |

## Bom saber

- **Conquistas** continuam valendo. Só o modo sandbox do próprio jogo as desliga.
- **Tudo começa desligado** a cada partida carregada, e desliga quando o trainer fecha.
- **Armazéns cheios pesam**, e o trem fica mais lento.
- Se algo der errado, o trainer se desliga e grava o motivo em `%LOCALAPPDATA%\TrainerSteelArtery\sessao\erros.txt`.

## Como funciona

O jogo é escrito em Lua e carrega o módulo `luasteam` ao iniciar. O trainer abre o jogo com a variável `LUA_PATH` apontando para a própria pasta, então o jogo acha primeiro `lua/luasteam.lua`, que instala as funções e em seguida carrega o módulo verdadeiro. A janela e o jogo conversam por dois arquivos de texto nessa pasta.

- `app/`: a janela, em C#
- `lua/trainer_sa/cheats.lua`: as funções
- `lua/trainer_sa/bridge.lua`: a conversa com a janela

Para compilar, rode `compilar.bat` no Windows ou `compilar.sh` no Linux com Mono.
