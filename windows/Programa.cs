using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace JoaoEAna
{
    static class Programa
    {
        [STAThread]
        static void Main(string[] args)
        {
            try { Abrir(args); } catch (UnauthorizedAccessException) { }      // já está aberto como administrador: esta cópia não pode falar com ele
        }
        static void Abrir(string[] args)
        {
            bool primeiro;
            using (new Mutex(true, "JoaoEAna-bonecos", out primeiro))      // não deixa abrir dois ao mesmo tempo
            using (var mostrar = new EventWaitHandle(false, EventResetMode.AutoReset, "JoaoEAna-mostrar"))
            {
#if TESTE
                if (Teste.Rodar(args)) return;
#endif
                if (!primeiro) { mostrar.Set(); return; }                // já está aberto: só pede para os bonecos aparecerem
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Desenhos.Carregar();
                Application.Run(new Palco(mostrar));
            }
        }
    }

    /// <summary>As escolhas do menu, guardadas em %AppData%\JoaoEAna\config.txt.</summary>
    class Config
    {
        public bool Nicks = true, NaFrente = true, Gucci = true, Thor = true; public double Tamanho = 1; public int Monitor;      // Monitor: 0 = todos; 1 = o principal; 2, 3... = os outros
        static string Arquivo { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "JoaoEAna", "config.txt"); } }
        public static Config Ler()
        {
            var c = new Config();
            try
            {
                foreach (var linha in File.ReadAllLines(Arquivo))
                {
                    var p = linha.Split('='); double t; int n;
                    if (p.Length != 2) continue;
                    if (p[0] == "nicks") c.Nicks = p[1] == "1";
                    if (p[0] == "nafrente") c.NaFrente = p[1] == "1";
                    if (p[0] == "gucci") c.Gucci = p[1] == "1";
                    if (p[0] == "thor") c.Thor = p[1] == "1";
                    if (p[0] == "monitor" && int.TryParse(p[1], out n) && n >= 0 && n <= 16) c.Monitor = n;
                    if (p[0] == "tamanho" && double.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out t) && t >= 1 && t <= 3) c.Tamanho = t;
                }
            }
            catch (IOException) { } catch (UnauthorizedAccessException) { }     // primeira vez, ou sem permissão: usa o padrão
            return c;
        }
        public void Salvar()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Arquivo));
                File.WriteAllLines(Arquivo, new[] { "nicks=" + (Nicks ? 1 : 0), "nafrente=" + (NaFrente ? 1 : 0), "monitor=" + Monitor, "gucci=" + (Gucci ? 1 : 0), "thor=" + (Thor ? 1 : 0), "tamanho=" + Tamanho.ToString(CultureInfo.InvariantCulture) });
            }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    /// <summary>Junta tudo: o relógio, as duas janelas, o mouse, o menu e o ícone perto do relógio do Windows.</summary>
    class Palco : ApplicationContext
    {
        const string ChaveInicio = @"Software\Microsoft\Windows\CurrentVersion\Run", NomeInicio = "JoaoEAna", Site = "https://joao-marcosdev.github.io/presenteanonovo/";

        readonly Historia historia = new Historia();
        readonly Config config = Config.Ler();
        readonly Janela janelaA = new Janela("João"), janelaB = new Janela("Ana"), janelaGucci = new Janela("Gucci"), janelaThor = new Janela("Thor"), janelaBola = new Janela("Bolinha");      // A mostra ele ou o casal; B mostra ela
        Janela[] Janelas { get { return new[] { janelaB, janelaA, janelaThor, janelaGucci, janelaBola }; } }      // de trás para a frente
        Cachorro CaoDa(Janela j) { return j == janelaGucci ? historia.Gucci : j == janelaThor ? historia.Thor : null; }
        readonly NotifyIcon bandeja; readonly ContextMenuStrip menu;
        readonly System.Windows.Forms.Timer relogio = new System.Windows.Forms.Timer { Interval = 31 };
        readonly Stopwatch cronometro = Stopwatch.StartNew();
        readonly Dictionary<string, IntPtr> cheias = new Dictionary<string, IntPtr>(); List<Tela> telas = new List<Tela>(); double dpi = 1, proximaVerificacao; bool telaCheia, escondidos;

        // arrastar com o mouse
        Boneco candidato, arrastando; Point inicio, ultimo; double velX, velY, difX, difY; bool viApertado, saindo;

        readonly EventWaitHandle mostrar;
        public Palco(EventWaitHandle pedidoDeMostrar)
        {
            mostrar = pedidoDeMostrar;
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) dpi = Math.Max(1, Math.Round(g.DpiX / 96));
            menu = MontarMenu();
            using (var s = Desenhos.Recurso("icone.ico")) bandeja = new NotifyIcon { Icon = new Icon(s, SystemInformation.SmallIconSize), Text = "João e Ana", ContextMenuStrip = menu, Visible = true };
            bandeja.DoubleClick += (o, e) => Esconder(!escondidos);
            foreach (var j in new[] { janelaA, janelaB, janelaThor, janelaGucci })
            {
                var janela = j;
                j.MouseDown += (o, e) => { if (e.Button == MouseButtons.Left) Apertar(janela); };
                j.MouseUp += (o, e) =>
                {
                    if (e.Button == MouseButtons.Left) SoltarMouse();
                    if (e.Button == MouseButtons.Right) { Win.SetForegroundWindow(janela.Handle); menu.Show(Cursor.Position); }
                };
                j.MouseCaptureChanged += (o, e) => { if (arrastando != null && Control.MouseButtons == MouseButtons.None) SoltarMouse(); };
                j.FormClosed += (o, e) => ExitThread();                  // Alt+F4 ou Gerenciador de Tarefas: encerra de verdade
                j.Show();
            }
            janelaBola.Show(); Medir(); AplicarCamada();
            historia.MostrarNicks = config.Nicks; historia.Gucci.Ligado = config.Gucci; historia.Thor.Ligado = config.Thor; historia.Comecar();
            relogio.Tick += (o, e) => Quadro(); relogio.Start();
        }

        // ---------- a cada quadro ----------
        void Quadro()
        {
            double dt = cronometro.Elapsed.TotalSeconds; cronometro.Restart();
            if ((proximaVerificacao -= dt) <= 0) { proximaVerificacao = 1; Medir(); if (mostrar.WaitOne(0)) Esconder(false); if (!menu.Visible) AplicarCamada();
#if TESTE
                Teste.Comando(historia);
#endif
            }
            if (escondidos || telaCheia) { foreach (var j in Janelas) j.Sumir(); return; }
            Arrastar(dt);
            historia.Avancar(dt);
            Boneco ele = historia.Ele, ela = historia.Ela;
            if (historia.Juntos) { Pintar(janelaA, historia.Par.X, historia.Par.Y, historia.Par); janelaB.Sumir(); }      // primeiro aparece, depois some: nenhum dos dois pisca
            else if (historia.Rodando) { Pintar(janelaA, (ele.X + ela.X) / 2, 0, ele.Plano < ela.Plano ? new[] { ele, ela } : new[] { ela, ele }); janelaB.Sumir(); }      // quem passa na frente é desenhado por último
            else { Pintar(janelaB, ela.X, ela.Y, ela); Pintar(janelaA, ele.X, ele.Y, ele); }
            foreach (var j in new[] { janelaThor, janelaGucci }) { var c = CaoDa(j); if (c.Ligado) Pintar(j, c.X, c.Y, c); else j.Sumir(); }
            var bola = historia.Bola; if (bola != null) PintarBola(bola.X, bola.Y); else janelaBola.Sumir();
        }
        void Pintar(Janela j, double x, double y, params Boneco[] quem)
        {
            double e = historia.Escala;
            var cachorro = quem[0] as Cachorro; bool cao = cachorro != null; var tam = new Size((int)((cao ? Historia.LarguraCao : Historia.LarguraBase) * e), (int)((cao ? Historia.AlturaCao : Historia.AlturaBase) * e));      // os cachorros precisam de menos espaço
            var tela = historia.Mundo.Em(x); double inicio = tela.Area.Left - tela.Ini, sobe = quem.Length > 1 ? 0 : quem[0].Degrau;      // inicio = onde o corredor começaria na tela
            int esq = (int)Math.Round(x + inicio) - tam.Width / 2, chao = tela.Area.Bottom + (int)Math.Round(sobe), topo = chao - (int)Math.Round(y) + (int)(Historia.Margem * e) - tam.Height;
            j.Mostrar(new Point(esq, topo), tam, g => historia.Desenhar(g, inicio - esq, chao - topo, quem), cao ? historia.Retrato(cachorro) : null);
        }
        void PintarBola(double x, double y)          // ela voa longe do cachorro, por isso tem a própria janelinha
        {
            double e = historia.Escala; var tela = historia.Mundo.Em(x); int lado = (int)(12 * e);
            janelaBola.Mostrar(new Point(tela.Area.Left + (int)Math.Round(x - tela.Ini) - lado / 2, tela.Area.Bottom - (int)Math.Round(y) - lado), new Size(lado, lado), g => Desenhos.Desenhar(g, "bola", 0, lado / 2.0, lado, 1, e), "bola" + e);
        }
        void Medir()                                 // olha os monitores: o chão de cada um é a borda de cima da barra de tarefas
        {
            var lista = new List<Tela>(); foreach (var s in Screen.AllScreens) lista.Add(new Tela { Nome = s.DeviceName, Area = s.WorkingArea, Monitor = s.Bounds, Principal = s.Primary });
#if TESTE
            lista = Teste.Telas(lista);
#endif
            if (lista.Count == 0) return;            // trocando de monitor: o Windows passa um instante sem nenhum
            telas = Mundo.Numerar(lista); var ativa = Win.JanelaAtiva(); var podem = new List<Tela>();
            foreach (var t in telas)                 // lembra do jogo em tela cheia mesmo se você clicar no outro monitor
            {
                IntPtr h; if (Win.TelaCheia(ativa, t.Monitor)) cheias[t.Nome] = ativa;
                t.Cheia = cheias.TryGetValue(t.Nome, out h) && Win.TelaCheia(h, t.Monitor); if (!t.Cheia) cheias.Remove(t.Nome);
            }
            foreach (var t in Mundo.Escolher(telas, config.Monitor)) if (!t.Cheia) podem.Add(t);
            foreach (var t in historia.Mundo.Telas) t.Cheia = telas.Exists(n => n.Nome == t.Nome && n.Cheia);
            double nova = dpi * config.Tamanho; if (nova != historia.Escala) Desenhos.Esquecer();
            telaCheia = podem.Count == 0;            // jogo ou vídeo em todos os monitores deles: somem até acabar
            historia.MudarMundo(telaCheia ? historia.Mundo : new Mundo(podem), nova);
        }
        void AplicarCamada() { foreach (var j in Janelas) Win.Camada(j.Handle, config.NaFrente); }

        // ---------- mouse: clicar faz carinho, arrastar leva o boneco ----------
        void Apertar(Janela j)
        {
            inicio = ultimo = Cursor.Position; var aqui = historia.Mundo.No(inicio); double x = inicio.X - aqui.Area.Left + aqui.Ini;
            candidato = CaoDa(j) != null ? CaoDa(j) : historia.Juntos ? historia.Par : j == janelaB || (historia.Rodando && Math.Abs(x - historia.Ela.X) < Math.Abs(x - historia.Ele.X)) ? historia.Ela : historia.Ele; velX = velY = 0; viApertado = false; j.Capture = true;
        }
        void Arrastar(double dt)
        {
            if (candidato == null && arrastando == null) return;
            if (Win.MouseApertado()) viApertado = true; else if (viApertado) { SoltarMouse(); return; }      // soltou com a tela bloqueada, por exemplo: o aviso não chega
            var p = Cursor.Position;
            if (arrastando == null)
            {
                if (Math.Abs(p.X - inicio.X) + Math.Abs(p.Y - inicio.Y) < 6) return;
                arrastando = historia.Pegar(candidato); candidato = null;
                var de = historia.Mundo.Em(arrastando.X); difX = arrastando.X - de.Ini + de.Area.Left - inicio.X; difY = arrastando.Y - (de.Area.Bottom - inicio.Y);
            }
            if (dt > 0) { velX = velX * .6 + (p.X - ultimo.X) / dt * .4; velY = velY * .6 + (ultimo.Y - p.Y) / dt * .4; }
            ultimo = p;
            var tela = historia.Mundo.No(p);         // dá para levar de um monitor para o outro
            arrastando.X = tela.Ini + Math.Max(0, Math.Min(tela.Area.Width - 1, p.X + difX - tela.Area.Left));
            arrastando.Y = Math.Max(0, tela.Area.Bottom - p.Y + difY);
        }
        void SoltarMouse()
        {
            if (arrastando != null) { var b = arrastando; arrastando = null; historia.Largar(b, velX, velY); }
            else if (candidato != null) historia.Carinho(candidato);
            candidato = null;
        }

        // ---------- menu ----------
        ContextMenuStrip MontarMenu()
        {
            var m = new ContextMenuStrip();
            foreach (var grupo in Historia.Menu)
            {
                var sub = new ToolStripMenuItem(grupo.Key); m.Items.Add(sub);
                for (int i = 0; i < grupo.Value.GetLength(0); i++) { string nome = grupo.Value[i, 1]; sub.DropDownItems.Add(grupo.Value[i, 0], null, (o, e) => { Esconder(false); foreach (var c in new List<Cachorro>(historia.Faltam(nome))) Mostrar(c, true); historia.Pedir(nome); }); }
            }
            m.Items.Add(new ToolStripSeparator());
            var tamanho = new ToolStripMenuItem("Tamanho");
            foreach (var t in new Dictionary<string, double> { { "Pequeno", 1 }, { "Médio", 1.5 }, { "Grande", 2 } })
            {
                double valor = t.Value;
                tamanho.DropDownItems.Add(new ToolStripMenuItem(t.Key, null, (o, e) => { config.Tamanho = valor; config.Salvar(); Medir(); }) { Tag = valor });
            }
            m.Items.Add(tamanho);
            var monitores = new ToolStripMenuItem("Monitor"); m.Items.Add(monitores);
            var nicks = new ToolStripMenuItem("Mostrar nomes", null, (o, e) => { config.Nicks = historia.MostrarNicks = !config.Nicks; config.Salvar(); });
            var gucci = new ToolStripMenuItem("Mostrar o Gucci", null, (o, e) => Mostrar(historia.Gucci, !config.Gucci));
            var thor = new ToolStripMenuItem("Mostrar o Thor", null, (o, e) => Mostrar(historia.Thor, !config.Thor));
            var frente = new ToolStripMenuItem("Ficar na frente das janelas", null, (o, e) => { config.NaFrente = !config.NaFrente; config.Salvar(); AplicarCamada(); });
            var iniciar = new ToolStripMenuItem("Abrir junto com o Windows", null, (o, e) => IniciarComWindows(!IniciaComWindows()));
            var esconder = new ToolStripMenuItem("Esconder", null, (o, e) => Esconder(!escondidos));
            m.Items.AddRange(new ToolStripItem[] { nicks, gucci, thor, frente, iniciar, new ToolStripSeparator() });
            m.Items.Add("Abrir o nosso site", null, (o, e) => { try { Process.Start(new ProcessStartInfo(Site) { UseShellExecute = true }); } catch (System.ComponentModel.Win32Exception) { } });
            m.Items.Add(esconder);
            m.Items.Add("Sair", null, (o, e) => ExitThread());
            m.Opening += (o, e) =>
            {
                MontarMonitores(monitores);
                nicks.Checked = config.Nicks; gucci.Checked = config.Gucci; thor.Checked = config.Thor; frente.Checked = config.NaFrente; iniciar.Checked = IniciaComWindows(); esconder.Text = escondidos ? "Mostrar" : "Esconder";
                foreach (ToolStripMenuItem i in tamanho.DropDownItems) i.Checked = (double)i.Tag == config.Tamanho;
            };
            return m;
        }
        /// <summary>A lista é refeita toda vez que o menu abre, porque os monitores podem ser ligados e desligados.</summary>
        void MontarMonitores(ToolStripMenuItem menu)
        {
            Medir(); menu.DropDownItems.Clear(); menu.Enabled = telas.Count > 1; menu.Text = telas.Count > 1 ? "Monitor" : "Monitor (só um ligado)";
            for (int i = 0; i <= telas.Count && telas.Count > 1; i++)
            {
                int escolha = (i + 1) % (telas.Count + 1);      // primeiro cada um, por último todos
                string texto = escolha > 0 ? "Monitor " + escolha + " (" + Mundo.Lugar(telas[escolha - 1], telas[0]) + ")" : telas.Count == 2 ? "Entre os dois monitores" : "Entre todos os monitores";
                if (escolha == 0) menu.DropDownItems.Add(new ToolStripSeparator());
                menu.DropDownItems.Add(new ToolStripMenuItem(texto, null, (o, e) => { config.Monitor = escolha; config.Salvar(); Medir(); }) { Checked = config.Monitor == escolha || (escolha == 1 && config.Monitor > telas.Count) });
            }
        }
        void Mostrar(Cachorro c, bool sim) { if (c == historia.Gucci) config.Gucci = sim; else config.Thor = sim; config.Salvar(); historia.Mostrar(c, sim); }
        void Esconder(bool sim) { escondidos = sim; }
        static bool IniciaComWindows()
        {
            try { using (var k = Registry.CurrentUser.OpenSubKey(ChaveInicio)) return k != null && string.Equals(k.GetValue(NomeInicio) as string, Caminho, StringComparison.OrdinalIgnoreCase); }      // se a pasta mudou de lugar, não conta
            catch (UnauthorizedAccessException) { } catch (System.Security.SecurityException) { } catch (IOException) { }
            return false;
        }
        static string Caminho { get { return "\"" + Application.ExecutablePath + "\""; } }
        static void IniciarComWindows(bool sim)
        {
            try { using (var k = Registry.CurrentUser.CreateSubKey(ChaveInicio)) if (sim) k.SetValue(NomeInicio, Caminho); else k.DeleteValue(NomeInicio, false); }
            catch (UnauthorizedAccessException) { } catch (System.Security.SecurityException) { } catch (IOException) { }      // computador com regras da empresa: fica desmarcado
        }
        protected override void ExitThreadCore()
        {
            if (saindo) return; saindo = true;
            relogio.Stop(); foreach (var j in Janelas) j.Sumir(); bandeja.Visible = false; bandeja.Dispose(); foreach (var j in Janelas) j.Close();
            base.ExitThreadCore();
        }
    }
}
