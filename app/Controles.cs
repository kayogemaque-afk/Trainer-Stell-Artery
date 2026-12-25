using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TrainerSteelArtery
{
    // Base dos controles desenhados à mão: mouse, teclado e foco.
    abstract class Peca : Control
    {
        protected bool Sobre;
        protected bool Apertado;

        protected Peca()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Tema.Aco;
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        protected override void OnMouseEnter(EventArgs e) { Sobre = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { Sobre = false; Apertado = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { Apertado = e.Button == MouseButtons.Left; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { Apertado = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnTextChanged(EventArgs e) { AccessibleName = Text; Invalidate(); base.OnTextChanged(e); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                OnClick(EventArgs.Empty);
            }
            base.OnKeyDown(e);
        }

        protected override bool IsInputKey(Keys tecla)
        {
            return tecla == Keys.Enter || base.IsInputKey(tecla);
        }

        protected void Foco(Graphics g)
        {
            if (!Focused || !ShowFocusCues) return;
            using (Pen p = new Pen(Tema.Vapor, Tema.E(2)))
                g.DrawRectangle(p, Tema.E(1), Tema.E(1), Width - Tema.E(2) - 1, Height - Tema.E(2) - 1);
        }
    }

    sealed class Interruptor : Peca
    {
        const float DuracaoMs = 170f;

        public readonly Funcao Funcao;
        readonly Timer animacao = new Timer();
        DateTime ultimoQuadro;
        float posicao;
        bool ligado;

        public Interruptor(Funcao funcao)
        {
            Funcao = funcao;
            Text = funcao.Nome;
            AccessibleRole = AccessibleRole.CheckButton;
            AccessibleDescription = funcao.Dica;
            animacao.Interval = 15;
            animacao.Tick += delegate { Animar(); };
        }

        public bool Ligado
        {
            get { return ligado; }
            set
            {
                if (ligado == value) return;
                ligado = value;
                if (SystemInformation.UIEffectsEnabled && Visible)
                {
                    ultimoQuadro = DateTime.Now;
                    animacao.Start();
                }
                else posicao = ligado ? 1f : 0f;
                Invalidate();
            }
        }

        void Animar()
        {
            DateTime agora = DateTime.Now;
            float passo = (float)(agora - ultimoQuadro).TotalMilliseconds / DuracaoMs;
            ultimoQuadro = agora;
            posicao = ligado ? Math.Min(1f, posicao + passo) : Math.Max(0f, posicao - passo);
            if (posicao == (ligado ? 1f : 0f)) animacao.Stop();
            Invalidate();
        }

        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new Acessivel(this);
        }

        sealed class Acessivel : ControlAccessibleObject
        {
            readonly Interruptor dono;
            public Acessivel(Interruptor dono) : base(dono) { this.dono = dono; }
            public override AccessibleStates State
            {
                get { return base.State | (dono.ligado ? AccessibleStates.Checked : AccessibleStates.None); }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Tema.Suavizar(g);
            g.Clear(Enabled && Sobre ? Tema.Chapa : Tema.Aco);

            Color nome = Enabled ? (ligado ? Tema.LataoClaro : Tema.Vapor) : Tema.Misturar(Tema.Fumaca, Tema.Aco, 0.25f);
            Color dica = Enabled ? Tema.Fumaca : Tema.Misturar(Tema.Fumaca, Tema.Aco, 0.45f);
            int x = Tema.E(10);
            int largura = Width - Tema.E(76);
            const TextFormatFlags linha = TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;
            TextRenderer.DrawText(g, Text, Tema.Nome, new Rectangle(x, Tema.E(8), largura, Tema.E(22)), nome, linha);
            TextRenderer.DrawText(g, Funcao.Dica, Tema.Dica, new Rectangle(x, Tema.E(29), largura, Tema.E(20)), dica, linha);

            Color luz = ligado ? Tema.Verde : Tema.Misturar(Tema.Ferrugem, Tema.Aco, 0.35f);
            float t = posicao * posicao * (3f - 2f * posicao);
            Tema.Semaforo(g, Width - Tema.E(22), Tema.E(25), 30, t, luz, Enabled);

            using (Pen p = new Pen(Tema.Chapa))
                g.DrawLine(p, 0, Height - 1, Width, Height - 1);
            Foco(g);
        }
    }

    sealed class Botao : Peca
    {
        public bool Principal;

        public Botao(string texto)
        {
            Text = texto;
            AccessibleRole = AccessibleRole.PushButton;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Tema.Suavizar(g);
            Color fundo, letra;
            if (!Enabled)
            {
                fundo = Tema.Misturar(Tema.Chapa, Tema.Aco, 0.4f);
                letra = Tema.Misturar(Tema.Fumaca, Tema.Aco, 0.35f);
            }
            else if (Principal)
            {
                fundo = Sobre && !Apertado ? Tema.LataoClaro : Tema.Latao;
                letra = Tema.Aco;
            }
            else
            {
                fundo = Apertado ? Tema.Aco : Sobre ? Tema.Rebite : Tema.Realce;
                letra = Tema.Vapor;
            }

            g.Clear(Parent.BackColor);
            using (GraphicsPath forma = Chapa(new RectangleF(0, 0, Width - 1, Height - 1), Tema.E(6)))
            using (SolidBrush b = new SolidBrush(fundo))
                g.FillPath(b, forma);
            TextRenderer.DrawText(g, Text, Tema.Botao, ClientRectangle, letra,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            Foco(g);
        }

        // Chapa de metal com os cantos cortados, como as placas do trem.
        static GraphicsPath Chapa(RectangleF r, float corte)
        {
            GraphicsPath p = new GraphicsPath();
            p.AddPolygon(new PointF[]
            {
                new PointF(r.Left + corte, r.Top), new PointF(r.Right - corte, r.Top),
                new PointF(r.Right, r.Top + corte), new PointF(r.Right, r.Bottom - corte),
                new PointF(r.Right - corte, r.Bottom), new PointF(r.Left + corte, r.Bottom),
                new PointF(r.Left, r.Bottom - corte), new PointF(r.Left, r.Top + corte),
            });
            return p;
        }
    }

    // Minimizar e fechar.
    sealed class BotaoJanela : Peca
    {
        readonly bool fechar;

        public BotaoJanela(bool fechar)
        {
            this.fechar = fechar;
            Text = fechar ? "Fechar" : "Minimizar";
            AccessibleRole = AccessibleRole.PushButton;
            SetStyle(ControlStyles.Selectable, false); // o teclado já tem Alt+F4
            BackColor = Tema.Chapa;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Sobre ? (fechar ? Tema.Ferrugem : Tema.Rebite) : Tema.Chapa);
            Tema.Suavizar(g);
            float cx = Width / 2f, cy = Height / 2f, r = Tema.E(5);
            using (Pen p = new Pen(Sobre ? Tema.Vapor : Tema.Fumaca, 1.5f * Tema.Escala))
            {
                if (fechar)
                {
                    g.DrawLine(p, cx - r, cy - r, cx + r, cy + r);
                    g.DrawLine(p, cx - r, cy + r, cx + r, cy - r);
                }
                else g.DrawLine(p, cx - r, cy, cx + r, cy);
            }
            Foco(g);
        }
    }
}
