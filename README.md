# Trainer Steel Artery

Trainer para **Steel Artery: Train City Builder** (versão 1.0.6). Abre um painel dentro do jogo com a tecla **F10**.

Não altera o `.exe` nem substitui arquivos do jogo: só adiciona arquivos à pasta de dados dele, em `%APPDATA%\Steel Artery Train City Builder`.

## Instalar

1. Abra o jogo pelo menos uma vez e feche.
2. Rode `Instalar.bat`. Na primeira vez ele copia seus saves para `backup-saves`.
3. Abra o jogo, carregue uma partida e aperte **F10**.

Para remover, feche o jogo e rode `Desinstalar.bat`.

## Funções

| Liga e desliga | O que faz |
|---|---|
| Construção instantânea e grátis | Constrói e desmonta na hora, sem gastar material |
| Produção rápida | Oficinas terminam cada produto quase na hora |
| Serviços rápidos | Refeitório, banheiro, cabine etc. atendem na hora |
| Pesquisa grátis | Pesquisas não custam pontos |
| Armazéns sempre cheios | Enche o recurso escolhido em cada armazém e o estoque inicial |
| Combustível infinito | Carvão e água da locomotiva |
| Salários sempre pagos | Mantém moedas no caixa dos locais de trabalho |
| Cidadãos sempre bem | Necessidades em 100, cura doentes e quem está morrendo |
| Recursos da região infinitos | Todo recurso extraível disponível onde o trem estiver |
| Velocidade máxima 20x | O botão mais rápido (tecla 4) passa de 10x para 20x |

| Botão | O que faz |
|---|---|
| Encher armazéns agora | Enche uma única vez |
| +10 pontos de pesquisa | |
| +100 reputação com o Império | |
| +5 cidadãos no portão | Precisa de um portão construído |

## Bom saber

- **Conquistas:** usar qualquer função marca o save, e ele deixa de liberar conquistas enquanto o trainer estiver instalado. É a mesma regra do modo sandbox do jogo. Outros saves não são afetados.
- **Tudo começa desligado** a cada partida carregada.
- **Armazéns cheios pesam**, e o trem fica mais lento.
- **A locomotiva ainda precisa de trabalhadores**, mesmo com combustível infinito.
- Se algo der errado no trainer, ele se desliga e grava o motivo em `trainer_log.txt`, na pasta de dados do jogo.

## Código

- `mod/data/game_modes.lua`: ponto de entrada, carregado pelo jogo ao iniciar
- `mod/trainer/init.lua`: liga o trainer aos eventos do jogo
- `mod/trainer/cheats.lua`: as funções
- `mod/trainer/ui.lua`: o painel
