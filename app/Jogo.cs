using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace TrainerSteelArtery
{
    sealed class Estado
    {
        public bool Pronto;
        public bool Falhou;
        public long Comando;
        public string Mensagem = "";
        public HashSet<string> Ligados = new HashSet<string>();
    }

    // Acha o jogo, conecta o trainer a ele e troca mensagens por arquivos.
    // Só escreve em %LOCALAPPDATA%\TrainerSteelArtery.
    sealed class Jogo
    {
        const string AppId = "3602030";
        const string NomePadrao = "Steel Artery Train City Builder";

        static readonly string Pasta = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TrainerSteelArtery");
        static readonly string PastaSessao = Path.Combine(Pasta, "sessao");
        static readonly string ArquivoCaminho = Path.Combine(Pasta, "jogo.txt");
        static readonly DateTime Marco = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        Process processo;
        IntPtr gancho;
        uint threadDoJogo;
        long ultimoComando;

        public string Caminho { get; private set; }

        public static string ArquivoErros
        {
            get { return Path.Combine(PastaSessao, "erros.txt"); }
        }

        public bool Aberto
        {
            get { return processo != null && !processo.HasExited; }
        }

        public IntPtr JanelaDoJogo
        {
            get
            {
                if (!Aberto) return IntPtr.Zero;
                processo.Refresh();
                return processo.MainWindowHandle;
            }
        }

        public void Localizar()
        {
            foreach (string candidato in Candidatos())
            {
                if (File.Exists(candidato))
                {
                    Caminho = candidato;
                    return;
                }
            }
        }

        public void DefinirCaminho(string caminho)
        {
            Caminho = caminho;
            Directory.CreateDirectory(Pasta);
            File.WriteAllText(ArquivoCaminho, caminho);
        }

        static IEnumerable<string> Candidatos()
        {
            if (File.Exists(ArquivoCaminho)) yield return File.ReadAllText(ArquivoCaminho).Trim();

            string steam = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
            if (string.IsNullOrEmpty(steam)) steam = @"C:\Program Files (x86)\Steam";

            List<string> bibliotecas = new List<string>();
            bibliotecas.Add(steam.Replace('/', '\\'));
            string lista = Path.Combine(bibliotecas[0], @"steamapps\libraryfolders.vdf");
            if (File.Exists(lista))
            {
                foreach (Match m in Regex.Matches(File.ReadAllText(lista), "\"path\"\\s+\"([^\"]+)\""))
                    bibliotecas.Add(m.Groups[1].Value.Replace(@"\\", @"\"));
            }
            foreach (string biblioteca in bibliotecas)
                yield return Path.Combine(biblioteca, @"steamapps\common", NomePadrao, NomePadrao + ".exe");
        }

        // Procura o jogo aberto, não importa quem o abriu.
        public bool Procurar()
        {
            string nome = Caminho == null ? NomePadrao : Path.GetFileNameWithoutExtension(Caminho);
            Process[] achados = Process.GetProcessesByName(nome);
            processo = achados.Length > 0 ? achados[0] : null;
            return processo != null;
        }

        // Pela Steam, para ela contar o tempo de jogo e sincronizar os saves.
        public void Abrir()
        {
            bool daSteam = Caminho.IndexOf(@"\steamapps\", StringComparison.OrdinalIgnoreCase) >= 0;
            ProcessStartInfo info = new ProcessStartInfo(daSteam ? "steam://rungameid/" + AppId : Caminho);
            info.UseShellExecute = true;
            if (!daSteam) info.WorkingDirectory = Path.GetDirectoryName(Caminho);
            Process.Start(info);
        }

        // Prepara os arquivos e registra o gancho descrito em nativo/ponte.c.
        public void Conectar(IntPtr janela)
        {
            Directory.CreateDirectory(Path.Combine(PastaSessao, "trainer_sa"));
            File.Delete(Path.Combine(PastaSessao, "estado.txt"));
            File.Delete(ArquivoErros);
            File.WriteAllText(Path.Combine(PastaSessao, "comandos.txt"), "");
            File.WriteAllBytes(Path.Combine(PastaSessao, "anexar.lua"), Recurso("anexar.lua"));
            foreach (string nome in new string[] { "init.lua", "cheats.lua", "bridge.lua" })
                File.WriteAllBytes(Path.Combine(PastaSessao, "trainer_sa", nome), Recurso(nome));

            IntPtr ponte = LoadLibrary(ExtrairPonte());
            if (ponte == IntPtr.Zero) throw new Win32Exception();
            uint pid;
            threadDoJogo = GetWindowThreadProcessId(janela, out pid);
            gancho = SetWindowsHookEx(GanchoDeMensagens, GetProcAddress(ponte, "Gancho"), ponte, threadDoJogo);
            if (gancho == IntPtr.Zero) throw new Win32Exception();
            Chamar();
        }

        // Repetir é seguro: a ponte ignora o pedido se já estiver trabalhando.
        public void Chamar()
        {
            PostThreadMessage(threadDoJogo, RegisterWindowMessage("TrainerSteelArtery.Conectar"), IntPtr.Zero, IntPtr.Zero);
        }

        public void SoltarGancho()
        {
            if (gancho == IntPtr.Zero) return;
            UnhookWindowsHookEx(gancho);
            gancho = IntPtr.Zero;
        }

        // O jogo mantém a DLL aberta até fechar. O nome muda com o conteúdo, para
        // uma versão nova do trainer não precisar escrever por cima dela.
        static string ExtrairPonte()
        {
            byte[] dll = Recurso("ponte.dll");
            string marca;
            using (SHA256 sha = SHA256.Create())
                marca = BitConverter.ToString(sha.ComputeHash(dll), 0, 6).Replace("-", "");
            string destino = Path.Combine(Pasta, "ponte-" + marca + ".dll");
            foreach (string antiga in Directory.GetFiles(Pasta, "ponte-*.dll"))
            {
                if (string.Equals(antiga, destino, StringComparison.OrdinalIgnoreCase)) continue;
                try { File.Delete(antiga); }
                catch (UnauthorizedAccessException) { } // ainda em uso por um jogo aberto
            }
            if (!File.Exists(destino)) File.WriteAllBytes(destino, dll);
            return destino;
        }

        static byte[] Recurso(string nome)
        {
            using (Stream origem = Assembly.GetExecutingAssembly().GetManifestResourceStream(nome))
            using (MemoryStream memoria = new MemoryStream())
            {
                origem.CopyTo(memoria);
                return memoria.ToArray();
            }
        }

        // Devolve o número da ordem, para saber quando o jogo já a cumpriu.
        public long Mandar(string acao, string id)
        {
            long agora = (long)(DateTime.UtcNow - Marco).TotalMilliseconds;
            ultimoComando = Math.Max(ultimoComando + 1, agora);
            string linha = ultimoComando + " " + acao + " " + id + "\n";
            using (FileStream f = new FileStream(Path.Combine(PastaSessao, "comandos.txt"),
                FileMode.Append, FileAccess.Write, FileShare.ReadWrite))
            {
                byte[] bytes = Encoding.ASCII.GetBytes(linha);
                f.Write(bytes, 0, bytes.Length);
            }
            return ultimoComando;
        }

        // null: ainda não há estado, ou o arquivo foi lido pela metade.
        public Estado LerEstado()
        {
            string texto;
            try
            {
                using (FileStream f = new FileStream(Path.Combine(PastaSessao, "estado.txt"),
                    FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (StreamReader leitor = new StreamReader(f, Encoding.UTF8))
                    texto = leitor.ReadToEnd();
            }
            catch (IOException)
            {
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                return null;
            }
            if (!texto.EndsWith("fim\n")) return null;

            Estado estado = new Estado();
            foreach (string linha in texto.Split('\n'))
            {
                int igual = linha.IndexOf('=');
                if (igual < 0) continue;
                string valor = linha.Substring(igual + 1);
                switch (linha.Substring(0, igual))
                {
                    case "pronto": estado.Pronto = valor == "1"; break;
                    case "falha": estado.Falhou = true; break;
                    case "comando": long.TryParse(valor, out estado.Comando); break;
                    case "mensagem": estado.Mensagem = valor; break;
                    case "ligados":
                        foreach (string id in valor.Split(',')) if (id != "") estado.Ligados.Add(id);
                        break;
                }
            }
            return estado;
        }

        // A primeira versão ficava na pasta de dados do jogo. Remove só os
        // arquivos dela, e só se forem mesmo dela.
        public static bool RemoverVersaoAntiga()
        {
            string dados = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), NomePadrao);
            string entrada = Path.Combine(dados, @"data\game_modes.lua");
            if (!File.Exists(entrada) || !File.ReadAllText(entrada).Contains("trainer.init")) return false;

            File.Delete(entrada);
            foreach (string nome in new string[] { "init.lua", "cheats.lua", "ui.lua" })
            {
                string arquivo = Path.Combine(dados, "trainer", nome);
                if (File.Exists(arquivo)) File.Delete(arquivo);
            }
            ApagarSeVazia(Path.Combine(dados, "trainer"));
            ApagarSeVazia(Path.Combine(dados, "data"));
            return true;
        }

        static void ApagarSeVazia(string pasta)
        {
            if (Directory.Exists(pasta) && Directory.GetFileSystemEntries(pasta).Length == 0)
                Directory.Delete(pasta);
        }

        const int GanchoDeMensagens = 3; // WH_GETMESSAGE

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern IntPtr LoadLibrary(string caminho);
        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
        static extern IntPtr GetProcAddress(IntPtr modulo, string nome);
        [DllImport("user32.dll", SetLastError = true)]
        static extern IntPtr SetWindowsHookEx(int tipo, IntPtr funcao, IntPtr modulo, uint thread);
        [DllImport("user32.dll")]
        static extern bool UnhookWindowsHookEx(IntPtr gancho);
        [DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(IntPtr janela, out uint processo);
        [DllImport("user32.dll")]
        static extern bool PostThreadMessage(uint thread, uint mensagem, IntPtr w, IntPtr l);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern uint RegisterWindowMessage(string nome);
    }
}
