using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace TrainerSteelArtery
{
    sealed class Estado
    {
        public bool Pronto;
        public bool Falhou;
        public int Comando;
        public string Mensagem = "";
        public HashSet<string> Ligados = new HashSet<string>();
    }

    // Acha, abre e conversa com o jogo. Só escreve em %LOCALAPPDATA%\TrainerSteelArtery.
    sealed class Jogo
    {
        const string AppId = "3602030";
        const string NomeExe = "Steel Artery Train City Builder.exe";
        const string NomeProcesso = "Steel Artery Train City Builder";

        static readonly string Pasta = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TrainerSteelArtery");
        static readonly string PastaSessao = Path.Combine(Pasta, "sessao");
        static readonly string ArquivoCaminho = Path.Combine(Pasta, "jogo.txt");

        Process processo;
        int ultimoComando;

        public string Caminho { get; private set; }
        public DateTime AbertoEm { get; private set; }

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
                yield return Path.Combine(biblioteca, @"steamapps\common", NomeProcesso, NomeExe);
        }

        public static bool AbertoPorFora()
        {
            return Process.GetProcessesByName(NomeProcesso).Length > 0;
        }

        public static bool SteamAberta()
        {
            return Process.GetProcessesByName("steam").Length > 0;
        }

        public void Abrir()
        {
            PrepararSessao();
            ultimoComando = 0;

            ProcessStartInfo info = new ProcessStartInfo(Caminho);
            info.WorkingDirectory = Path.GetDirectoryName(Caminho);
            info.UseShellExecute = false;
            // O Lua do jogo procura módulos também aqui; ";;" mantém os caminhos padrão.
            info.EnvironmentVariables["LUA_PATH"] = Path.Combine(PastaSessao, "?.lua") + ";;";
            info.EnvironmentVariables["TRAINER_SA_PASTA"] = PastaSessao;
            // A Steam define estas duas quando é ela quem abre o jogo.
            info.EnvironmentVariables["SteamAppId"] = AppId;
            info.EnvironmentVariables["SteamGameId"] = AppId;
            // Em tela cheia, o jogo continua visível atrás da janela do trainer.
            info.EnvironmentVariables["SDL_VIDEO_MINIMIZE_ON_FOCUS_LOSS"] = "0";

            processo = Process.Start(info);
            AbertoEm = DateTime.Now;
        }

        static void PrepararSessao()
        {
            LimparSessao();
            Directory.CreateDirectory(Path.Combine(PastaSessao, "trainer_sa"));
            Assembly programa = Assembly.GetExecutingAssembly();
            Extrair(programa, "luasteam.lua", "luasteam.lua");
            foreach (string nome in new string[] { "init.lua", "cheats.lua", "bridge.lua" })
                Extrair(programa, nome, Path.Combine("trainer_sa", nome));
            File.WriteAllText(Path.Combine(PastaSessao, "comandos.txt"), "");
        }

        static void Extrair(Assembly programa, string recurso, string destino)
        {
            using (Stream origem = programa.GetManifestResourceStream(recurso))
            using (FileStream saida = File.Create(Path.Combine(PastaSessao, destino)))
                origem.CopyTo(saida);
        }

        static void LimparSessao()
        {
            if (Directory.Exists(PastaSessao)) Directory.Delete(PastaSessao, true);
        }

        // Devolve o número da ordem, para saber quando o jogo já a cumpriu.
        public int Mandar(string acao, string id)
        {
            ultimoComando++;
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
                    case "comando": int.TryParse(valor, out estado.Comando); break;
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
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), NomeProcesso);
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
    }
}
