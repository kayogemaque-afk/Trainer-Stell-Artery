using System;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Trainer Steel Artery")]
[assembly: AssemblyProduct("Trainer Steel Artery")]
// Versionamento semântico. Ao mudar, atualize também CHANGELOG.md.
[assembly: AssemblyVersion("2.2.0")]
[assembly: AssemblyInformationalVersion("2.2.0")]

namespace TrainerSteelArtery
{
    static class Programa
    {
        [DllImport("user32.dll")]
        static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")]
        static extern bool AllowSetForegroundWindow(int processo);
        [DllImport("user32.dll")]
        static extern bool PostMessage(IntPtr janela, int mensagem, IntPtr w, IntPtr l);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int RegisterWindowMessage(string nome);

        public static readonly int PedidoDeMostrar = RegisterWindowMessage("TrainerSteelArtery.Mostrar");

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
                if (!primeiro)
                {
                    // Já está aberto: pede para a outra janela aparecer.
                    AllowSetForegroundWindow(-1);
                    PostMessage((IntPtr)0xFFFF, PedidoDeMostrar, IntPtr.Zero, IntPtr.Zero);
                    return;
                }
                SetProcessDPIAware();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Tema.Preparar(EscalaDaTela());
                Application.Run(new Janela());
            }
        }
    }
}
