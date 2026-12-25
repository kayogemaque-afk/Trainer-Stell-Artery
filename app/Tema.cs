using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace TrainerSteelArtery
{
    // Cores, letras e o semáforo ferroviário, que é o interruptor do trainer.
    static class Tema
    {
        public static readonly Color Aco = Color.FromArgb(0x22, 0x30, 0x3C);
        public static readonly Color Chapa = Color.FromArgb(0x2C, 0x3E, 0x4C);
        public static readonly Color Realce = Color.FromArgb(0x35, 0x4A, 0x5A);
        public static readonly Color Rebite = Color.FromArgb(0x4C, 0x64, 0x76);
        public static readonly Color Latao = Color.FromArgb(0xE2, 0xAE, 0x4A);
        public static readonly Color LataoClaro = Color.FromArgb(0xF2, 0xC6, 0x6E);
        public static readonly Color Verde = Color.FromArgb(0x6F, 0xD3, 0xA8);
        public static readonly Color Ferrugem = Color.FromArgb(0xC9, 0x62, 0x46);
        public static readonly Color Vapor = Color.FromArgb(0xF0, 0xE9, 0xDA);
        public static readonly Color Fumaca = Color.FromArgb(0xAE, 0xBC, 0xC5);

        public static float Escala = 1f;

        // Bahnschrift é a letra das placas ferroviárias alemãs e vem no Windows 10 e 11.
        static readonly string Placa = Primeira("Bahnschrift", "Segoe UI");

        public static Font Titulo, Grupo, Nome, Dica, Botao;

        static string Primeira(string desejada, string reserva)
        {
            using (InstalledFontCollection fontes = new InstalledFontCollection())
                foreach (FontFamily f in fontes.Families)
                    if (f.Name == desejada) return desejada;
            return reserva;
        }

        public static void Preparar(float escala)
        {
            Escala = escala;
            Titulo = Letra(Placa, 27);
            Grupo = Letra(Placa, 18);
            Nome = Letra(Placa, 16);
            Botao = Letra(Placa, 15);
            Dica = Letra("Segoe UI", 12.5f);
        }

        static Font Letra(string familia, float pixels)
        {
            return new Font(familia, pixels * Escala, FontStyle.Regular, GraphicsUnit.Pixel);
        }

        public static int E(float valor)
        {
            return (int)Math.Round(valor * Escala);
        }

        public static void Suavizar(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        }

        public static Color Misturar(Color a, Color b, float t)
        {
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        // Braço na horizontal: parado (desligado). Braço erguido: via livre (ligado).
        // x, y é o eixo do braço; t vai de 0 a 1.
        public static void Semaforo(Graphics g, float x, float y, float tamanho, float t, Color luz, bool ativo)
        {
            float u = tamanho * Escala;
            Color fundo = Aco;
            Color poste = ativo ? Rebite : Misturar(Rebite, fundo, 0.5f);
            Color braco = Misturar(Ferrugem, Latao, t);
            Color faixa = Vapor;
            if (!ativo)
            {
                braco = Misturar(braco, fundo, 0.65f);
                faixa = Misturar(faixa, fundo, 0.7f);
                luz = Misturar(luz, fundo, 0.7f);
            }

            using (SolidBrush b = new SolidBrush(poste))
            {
                g.FillRectangle(b, x - u * 0.06f, y - u * 0.2f, u * 0.12f, u * 0.85f);
                g.FillRectangle(b, x - u * 0.2f, y + u * 0.6f, u * 0.4f, u * 0.09f);
            }

            GraphicsState antes = g.Save();
            g.TranslateTransform(x, y);
            g.RotateTransform(45f * t);
            using (SolidBrush b = new SolidBrush(braco))
                g.FillRectangle(b, -u * 1.05f, -u * 0.13f, u * 1.05f, u * 0.26f);
            using (SolidBrush b = new SolidBrush(faixa))
                g.FillRectangle(b, -u * 0.86f, -u * 0.13f, u * 0.13f, u * 0.26f);
            g.Restore(antes);

            using (SolidBrush b = new SolidBrush(fundo))
                g.FillEllipse(b, x - u * 0.25f, y - u * 0.25f, u * 0.5f, u * 0.5f);
            using (SolidBrush b = new SolidBrush(luz))
                g.FillEllipse(b, x - u * 0.17f, y - u * 0.17f, u * 0.34f, u * 0.34f);
        }
    }
}
