namespace TrainerSteelArtery
{
    // Os ids são os mesmos de lua/trainer_sa/cheats.lua.
    sealed class Funcao
    {
        public readonly string Id;
        public readonly string Nome;
        public readonly string Dica;

        public Funcao(string id, string nome, string dica)
        {
            Id = id;
            Nome = nome;
            Dica = dica;
        }
    }

    sealed class Grupo
    {
        public readonly string Titulo;
        public readonly Funcao[] Interruptores;
        public readonly Funcao[] UmaVez;

        public Grupo(string titulo, Funcao[] interruptores, Funcao[] umaVez)
        {
            Titulo = titulo;
            Interruptores = interruptores;
            UmaVez = umaVez;
        }
    }

    static class Funcoes
    {
        public static readonly Grupo[] Grupos =
        {
            new Grupo("Obras e estoque",
                new Funcao[]
                {
                    new Funcao("construcao", "Construção instantânea", "Constrói e desmonta na hora, de graça"),
                    new Funcao("producao", "Produção rápida", "As oficinas terminam quase na hora"),
                    new Funcao("armazens", "Armazéns sempre cheios", "Exceto resíduos, água suja e corpos"),
                    new Funcao("extracao", "Extração 10x", "A mochila enche dez vezes mais rápido"),
                    new Funcao("pesquisa", "Pesquisa grátis", "Desbloqueia sem gastar pontos"),
                },
                new Funcao[]
                {
                    new Funcao("encher", "Encher armazéns", "Enche uma vez, exceto resíduos, água suja e corpos"),
                    new Funcao("esvaziar", "Retirar resíduos", "Esvazia os resíduos de todos os armazéns"),
                    new Funcao("pontos", "+10 pesquisa", "Dá 10 pontos de pesquisa"),
                    new Funcao("pesquisas", "Liberar pesquisas", "Libera todas de uma vez e dá as conquistas de pesquisa"),
                }),
            new Grupo("Cidadãos",
                new Funcao[]
                {
                    new Funcao("cidadaos", "Cidadãos sempre bem", "Necessidades em 100 e doentes curados"),
                    new Funcao("servicos", "Serviços rápidos", "Refeitório, banho e cabine na hora"),
                    new Funcao("salarios", "Salários sempre pagos", "Moedas no caixa de cada trabalho"),
                    new Funcao("limpeza", "Trem sempre limpo", "Remove sujeira e corpos do chão"),
                },
                new Funcao[]
                {
                    new Funcao("chegada", "+5 cidadãos", "Chegam pelo portão do trem"),
                    new Funcao("treinar", "Treinar cidadãos", "Põe todas as habilidades no máximo, para sempre"),
                }),
            new Grupo("Viagem e Império",
                new Funcao[]
                {
                    new Funcao("combustivel", "Combustível infinito", "A locomotiva ainda precisa de equipe"),
                    new Funcao("potencia", "Potência 5x", "Anda até sem equipe e sem combustível"),
                    new Funcao("regiao", "Recursos da região infinitos", "Extraia de tudo onde o trem estiver"),
                    new Funcao("velocidade", "Tempo em 20x", "A tecla 4 passa de 10x para 20x"),
                },
                new Funcao[]
                {
                    new Funcao("destino", "Chegar ao destino", "Leva o trem direto ao destino marcado no mapa"),
                    new Funcao("missao", "Concluir missão", "Conclui a missão aceita, menos a última da campanha"),
                    new Funcao("reputacao", "+100 reputação", "Aumenta a reputação com o Império"),
                }),
        };
    }
}
