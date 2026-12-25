using System;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Trainer Steel Artery")]
[assembly: AssemblyProduct("Trainer Steel Artery")]
[assembly: AssemblyVersion("2.0.0.0")]

namespace TrainerSteelArtery
{
    static class Programa
    {
        [DllImport("user32.dll")]
        static extern bool SetProcessDPIAware();

        // Segue a escala do Windows, mas encolhe se a janela não couber na tela.
        static float EscalaDaTela()
        {
            Size area = Screen.PrimaryScreen.WorkingArea.Size;
            float cabe = Math.Min(area.Width / (float)Janela.Largura, area.Height / (float)Janela.AlturaMaxima);
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) return Math.Min(g.DpiX / 96f, cabe);
        }

        [STAThread]
        static void Main()
        {
            bool primeiro;
            using (new Mutex(true, "TrainerSteelArtery", out primeiro))
            {
                if (!primeiro) return;
                SetProcessDPIAware();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Tema.Preparar(EscalaDaTela());
                Application.Run(new Janela());
            }
        }
    }
}
