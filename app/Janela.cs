using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TrainerSteelArtery
{
    sealed class Janela : Form
    {
        public const int Largura = 1064, AlturaMaxima = 640;
        const int Topo = 104, Rodape = 46, Margem = 24;
        const int AlturaLinha = 56, AlturaTitulo = 36;
        const string AvisoConquistas = "As conquistas continuam valendo com o trainer ligado.";

        readonly Jogo jogo = new Jogo();
        readonly Timer relogio = new Timer();
        readonly ToolTip dicas = new ToolTip();
        readonly List<Interruptor> interruptores = new List<Interruptor>();
        readonly List<Botao> acoes = new List<Botao>();
        readonly List<KeyValuePair<string, Point>> titulos = new List<KeyValuePair<string, Point>>();
        readonly Dictionary<string, int> pendentes = new Dictionary<string, int>();
        readonly Botao abrir = new Botao("Abrir jogo");

        Situacao situacao = Situacao.Fechado;
        string mensagem = AvisoConquistas;
        bool respondeu;
        bool sessaoAtiva;

        enum Situacao { Fechado, Esperando, Pronto }

        public Janela()
        {
            Text = "Trainer Steel Artery";
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Tema.Aco;
            DoubleBuffered = true;
            AutoScaleMode = AutoScaleMode.None;

            Montar();

            relogio.Interval = 150;
            relogio.Tick += delegate { Atualizar(); };
            relogio.Start();
        }

        void Montar()
        {
            const int vao = 10, alturaBotao = 36;
            int coluna = (Largura - Margem * (Funcoes.Grupos.Length + 1)) / Funcoes.Grupos.Length;
            int meia = (coluna - vao) / 2;
            int fim = 0;

            for (int n = 0; n < Funcoes.Grupos.Length; n++)
            {
                Grupo grupo = Funcoes.Grupos[n];
                int x = Margem + n * (coluna + Margem);
                int y = Topo + 14;
                titulos.Add(new KeyValuePair<string, Point>(grupo.Titulo, new Point(x, y)));
                y += AlturaTitulo;
                foreach (Funcao f in grupo.Interruptores)
                {
                    Interruptor i = new Interruptor(f);
                    i.Click += delegate { Alternar(i); };
                    Colocar(i, x, y, coluna, AlturaLinha);
                    interruptores.Add(i);
                    y += AlturaLinha;
                }
                y += 14;
                for (int i = 0; i < grupo.UmaVez.Length; i++)
                {
                    Funcao f = grupo.UmaVez[i];
                    Botao b = new Botao(f.Nome);
                    Colocar(b, x + (i % 2) * (meia + vao), y + (i / 2) * (alturaBotao + vao), meia, alturaBotao);
                    dicas.SetToolTip(b, f.Dica);
                    b.AccessibleDescription = f.Dica;
                    b.Click += delegate { Mandar("usar", f.Id); };
                    acoes.Add(b);
                }
                fim = Math.Max(fim, y + (grupo.UmaVez.Length + 1) / 2 * (alturaBotao + vao));
            }

            ClientSize = new Size(Tema.E(Largura), Tema.E(fim + 10 + Rodape));

            abrir.Principal = true;
            abrir.BackColor = Tema.Chapa;
            abrir.Click += delegate { AbrirJogo(); };
            Colocar(abrir, Largura - Margem - 150, 46, 150, 40);

            BotaoJanela fechar = new BotaoJanela(true);
            fechar.Click += delegate { Close(); };
            Colocar(fechar, Largura - 42, 0, 42, 32);
            BotaoJanela minimizar = new BotaoJanela(false);
            minimizar.Click += delegate { WindowState = FormWindowState.Minimized; };
            Colocar(minimizar, Largura - 84, 0, 42, 32);

            abrir.TabIndex = 0;
            Permitir(false);
        }

        void Colocar(Control c, int x, int y, int largura, int altura)
        {
            c.SetBounds(Tema.E(x), Tema.E(y), Tema.E(largura), Tema.E(altura));
            c.TabIndex = Controls.Count + 1;
            Controls.Add(c);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            try
            {
                if (Jogo.RemoverVersaoAntiga()) Avisar("Versão antiga do trainer removida da pasta do jogo.");
            }
            catch (Exception erro)
            {
                Avisar("Feche o jogo para eu remover a versão antiga. " + erro.Message);
            }
            jogo.Localizar();
            if (jogo.Caminho == null) Avisar("Não achei o jogo. Clique em Localizar jogo e escolha o .exe dele.");
            AtualizarBotaoAbrir();
        }

        void AtualizarBotaoAbrir()
        {
            abrir.Text = situacao != Situacao.Fechado ? "Jogo aberto"
                : jogo.Caminho == null ? "Localizar jogo" : "Abrir jogo";
            abrir.Enabled = situacao == Situacao.Fechado;
        }

        void AbrirJogo()
        {
            if (jogo.Caminho == null)
            {
                using (OpenFileDialog escolha = new OpenFileDialog())
                {
                    escolha.Title = "Escolha o Steel Artery Train City Builder.exe";
                    escolha.Filter = "Steel Artery|Steel Artery*.exe";
                    if (escolha.ShowDialog(this) != DialogResult.OK) return;
                    jogo.DefinirCaminho(escolha.FileName);
                }
                Avisar("Jogo encontrado. Clique em Abrir jogo.");
                AtualizarBotaoAbrir();
                return;
            }
            if (Jogo.AbertoPorFora())
            {
                Avisar("O jogo já está aberto. Salve, feche e abra por aqui.");
                return;
            }
            try
            {
                // A versão antiga e esta não podem rodar juntas.
                Jogo.RemoverVersaoAntiga();
                jogo.Abrir();
            }
            catch (Exception erro)
            {
                Avisar("Não consegui abrir o jogo. " + erro.Message);
                return;
            }
            sessaoAtiva = true;
            respondeu = false;
            pendentes.Clear();
            if (!RegisterHotKey(Handle, 1, SemRepetir, (uint)Keys.F10))
                Avisar("Outro programa usa a tecla F10. Troque de janela com Alt+Tab.");
            else if (Jogo.SteamAberta()) Avisar("Abrindo o jogo.");
            else Avisar("Abrindo sem a Steam: conquistas e nuvem ficam desligadas.");
            Mudar(Situacao.Esperando);
        }

        void Mudar(Situacao nova)
        {
            if (situacao == nova) return;
            situacao = nova;
            Permitir(nova == Situacao.Pronto);
            AtualizarBotaoAbrir();
            Invalidate();
        }

        void Permitir(bool sim)
        {
            foreach (Interruptor i in interruptores)
            {
                i.Enabled = sim;
                if (!sim) i.Ligado = false;
            }
            foreach (Botao b in acoes) b.Enabled = sim;
        }

        void Avisar(string texto)
        {
            if (mensagem == texto) return;
            mensagem = texto;
            Invalidate(new Rectangle(0, ClientSize.Height - Tema.E(Rodape), ClientSize.Width, Tema.E(Rodape)));
        }

        void Alternar(Interruptor i)
        {
            bool ligar = !i.Ligado;
            if (!Mandar(ligar ? "ligar" : "desligar", i.Funcao.Id)) return;
            i.Ligado = ligar;
            Avisar(i.Funcao.Nome + (ligar ? ": ligado" : ": desligado"));
        }

        bool Mandar(string acao, string id)
        {
            try
            {
                pendentes[id] = jogo.Mandar(acao, id);
                return true;
            }
            catch (IOException erro)
            {
                Avisar("A ordem não chegou ao jogo. " + erro.Message);
                return false;
            }
        }

        void Atualizar()
        {
            if (!sessaoAtiva) return;

            if (!jogo.Aberto)
            {
                sessaoAtiva = false;
                UnregisterHotKey(Handle, 1);
                TopMost = false;
                Mudar(Situacao.Fechado);
                Avisar(respondeu ? "Jogo fechado."
                    : "O jogo fechou antes de carregar. Abra a Steam e tente de novo.");
                return;
            }

            Estado estado = jogo.LerEstado();
            if (estado == null)
            {
                if (!respondeu && (DateTime.Now - jogo.AbertoEm).TotalSeconds > 60)
                    Avisar("O jogo abriu, mas o trainer não carregou. Feche o jogo e tente de novo.");
                return;
            }
            if (estado.Falhou)
            {
                respondeu = true;
                Mudar(Situacao.Esperando);
                Avisar("O trainer parou por um erro. Detalhes em " + Jogo.ArquivoErros);
                return;
            }
            if (!respondeu)
            {
                respondeu = true;
                Avisar(AvisoConquistas);
            }

            Mudar(estado.Pronto ? Situacao.Pronto : Situacao.Esperando);
            if (!estado.Pronto) return;

            foreach (Interruptor i in interruptores)
            {
                int numero;
                if (pendentes.TryGetValue(i.Funcao.Id, out numero) && numero > estado.Comando) continue;
                i.Ligado = estado.Ligados.Contains(i.Funcao.Id);
            }
            foreach (Grupo grupo in Funcoes.Grupos)
            {
                foreach (Funcao f in grupo.UmaVez)
                {
                    int numero;
                    if (!pendentes.TryGetValue(f.Id, out numero) || numero > estado.Comando) continue;
                    pendentes.Remove(f.Id);
                    if (estado.Mensagem != "") Avisar(estado.Mensagem);
                }
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (jogo.Aberto) Mandar("desligar", "tudo");
            base.OnFormClosing(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Tema.Suavizar(g);
            const TextFormatFlags linha = TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;

            using (SolidBrush b = new SolidBrush(Tema.Chapa))
            {
                g.FillRectangle(b, 0, 0, ClientSize.Width, Tema.E(Topo));
                g.FillRectangle(b, 0, ClientSize.Height - Tema.E(Rodape), ClientSize.Width, Tema.E(Rodape));
            }

            string texto;
            Color luz;
            float braco;
            switch (situacao)
            {
                case Situacao.Pronto: texto = "Partida carregada. Funções liberadas."; luz = Tema.Verde; braco = 1f; break;
                case Situacao.Esperando: texto = "Jogo aberto. Carregue ou comece uma partida."; luz = Tema.Latao; braco = 0.5f; break;
                default: texto = "Abra o jogo por aqui para usar o trainer."; luz = Tema.Ferrugem; braco = 0f; break;
            }
            Tema.Semaforo(g, Tema.E(82), Tema.E(48), 52, braco, luz, true);
            int x = Tema.E(118);
            int largura = Tema.E(Largura - Margem - 150 - 20) - x;
            TextRenderer.DrawText(g, "Trainer Steel Artery", Tema.Titulo, new Rectangle(x, Tema.E(24), largura, Tema.E(36)), Tema.Vapor, linha);
            TextRenderer.DrawText(g, texto, Tema.Nome, new Rectangle(x, Tema.E(60), largura, Tema.E(24)), Tema.Fumaca, linha);

            foreach (KeyValuePair<string, Point> t in titulos)
                TextRenderer.DrawText(g, t.Key, Tema.Grupo, new Point(Tema.E(t.Value.X + 10), Tema.E(t.Value.Y + 6)), Tema.Latao, linha);

            int y = ClientSize.Height - Tema.E(Rodape);
            const TextFormatFlags meio = linha | TextFormatFlags.VerticalCenter;
            int lado = Tema.E(250);
            TextRenderer.DrawText(g, mensagem, Tema.Dica,
                new Rectangle(Tema.E(Margem + 10), y, ClientSize.Width - lado - Tema.E(Margem * 2 + 10), Tema.E(Rodape)), Tema.Vapor, meio);
            TextRenderer.DrawText(g, "F10 mostra ou esconde esta janela", Tema.Dica,
                new Rectangle(ClientSize.Width - lado - Tema.E(Margem), y, lado, Tema.E(Rodape)), Tema.Fumaca, meio | TextFormatFlags.Right);
        }

        const int TeclaDeAtalho = 0x0312, TesteDeArea = 0x0084, AreaDeTitulo = 2;
        const uint SemRepetir = 0x4000;

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == TeclaDeAtalho)
            {
                MostrarOuEsconder();
                return;
            }
            base.WndProc(ref m);
            // Arrastar pelo topo, já que a janela não tem barra de título.
            if (m.Msg == TesteDeArea && (int)m.Result == 1)
            {
                Point p = PointToClient(Cursor.Position);
                if (p.Y < Tema.E(Topo)) m.Result = (IntPtr)AreaDeTitulo;
            }
        }

        void MostrarOuEsconder()
        {
            if (WindowState != FormWindowState.Minimized && GetForegroundWindow() == Handle)
            {
                TopMost = false;
                WindowState = FormWindowState.Minimized;
                IntPtr janela = jogo.JanelaDoJogo;
                if (janela != IntPtr.Zero) SetForegroundWindow(janela);
            }
            else
            {
                WindowState = FormWindowState.Normal;
                TopMost = true;
                Activate();
            }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams p = base.CreateParams;
                p.ClassStyle |= 0x20000; // sombra
                p.Style |= 0x20000;      // minimizar pela barra de tarefas
                return p;
            }
        }

        [DllImport("user32.dll")]
        static extern bool RegisterHotKey(IntPtr janela, int id, uint modificadores, uint tecla);
        [DllImport("user32.dll")]
        static extern bool UnregisterHotKey(IntPtr janela, int id);
        [DllImport("user32.dll")]
        static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")]
        static extern bool SetForegroundWindow(IntPtr janela);
    }
}
