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
        public bool Nicks = true, NaFrente = true; public double Tamanho = 1;
        static string Arquivo { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "JoaoEAna", "config.txt"); } }
        public static Config Ler()
        {
            var c = new Config();
            try
            {
                foreach (var linha in File.ReadAllLines(Arquivo))
                {
                    var p = linha.Split('='); double t;
                    if (p.Length != 2) continue;
                    if (p[0] == "nicks") c.Nicks = p[1] == "1";
                    if (p[0] == "nafrente") c.NaFrente = p[1] == "1";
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
                File.WriteAllLines(Arquivo, new[] { "nicks=" + (Nicks ? 1 : 0), "nafrente=" + (NaFrente ? 1 : 0), "tamanho=" + Tamanho.ToString(CultureInfo.InvariantCulture) });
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
        readonly Janela janelaA = new Janela("João"), janelaB = new Janela("Ana");      // A mostra ele ou o casal; B mostra ela
        readonly NotifyIcon bandeja; readonly ContextMenuStrip menu;
        readonly System.Windows.Forms.Timer relogio = new System.Windows.Forms.Timer { Interval = 31 };
        readonly Stopwatch cronometro = Stopwatch.StartNew();
        Rectangle area, monitor; double dpi = 1, proximaVerificacao; bool telaCheia, escondidos;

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
            foreach (var j in new[] { janelaA, janelaB })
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
            Medir(); AplicarCamada();
            historia.MostrarNicks = config.Nicks; historia.Comecar();
            relogio.Tick += (o, e) => Quadro(); relogio.Start();
        }

        // ---------- a cada quadro ----------
        void Quadro()
        {
            double dt = cronometro.Elapsed.TotalSeconds; cronometro.Restart();
            if ((proximaVerificacao -= dt) <= 0) { proximaVerificacao = 1; Medir(); if (mostrar.WaitOne(0)) Esconder(false); telaCheia = Win.TelaCheia(monitor); if (!menu.Visible) AplicarCamada();
#if TESTE
                Teste.Comando(historia);
#endif
            }
            if (escondidos || telaCheia) { janelaA.Sumir(); janelaB.Sumir(); return; }
            Arrastar(dt);
            historia.Avancar(dt);
            Boneco ele = historia.Ele, ela = historia.Ela;
            if (historia.Juntos) { Pintar(janelaA, historia.Par.X, historia.Par.Y, historia.Par); janelaB.Sumir(); }      // primeiro aparece, depois some: nenhum dos dois pisca
            else if (historia.Rodando) { Pintar(janelaA, (ele.X + ela.X) / 2, 0, ele.Plano < ela.Plano ? new[] { ele, ela } : new[] { ela, ele }); janelaB.Sumir(); }      // quem passa na frente é desenhado por último
            else { Pintar(janelaB, ela.X, ela.Y, ela); Pintar(janelaA, ele.X, ele.Y, ele); }
        }
        void Pintar(Janela j, double x, double y, params Boneco[] quem)
        {
            double e = historia.Escala;
            var tam = new Size((int)(Historia.LarguraBase * e), (int)(Historia.AlturaBase * e));
            int esq = area.Left + (int)Math.Round(x) - tam.Width / 2, topo = area.Bottom - (int)Math.Round(y) + (int)(Historia.Margem * e) - tam.Height;
            j.Mostrar(new Point(esq, topo), tam, g => historia.Desenhar(g, area.Left - esq, area.Bottom - topo, quem));
        }
        void Medir()                                 // o chão é a borda de cima da barra de tarefas
        {
            var t = Screen.PrimaryScreen; if (t == null) return;      // trocando de monitor: o Windows passa um instante sem nenhum
            monitor = t.Bounds; area = t.WorkingArea;
            double nova = dpi * config.Tamanho;
            if (nova != historia.Escala) Desenhos.Esquecer();
            historia.Redimensionar(area.Width, nova);
        }
        void AplicarCamada() { Win.Camada(janelaB.Handle, config.NaFrente); Win.Camada(janelaA.Handle, config.NaFrente); }

        // ---------- mouse: clicar faz carinho, arrastar leva o boneco ----------
        void Apertar(Janela j)
        {
            inicio = ultimo = Cursor.Position; double x = inicio.X - area.Left;
            candidato = historia.Juntos ? historia.Par : j == janelaB || (historia.Rodando && Math.Abs(x - historia.Ela.X) < Math.Abs(x - historia.Ele.X)) ? historia.Ela : historia.Ele; velX = velY = 0; viApertado = false; j.Capture = true;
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
                difX = arrastando.X - (inicio.X - area.Left); difY = arrastando.Y - (area.Bottom - inicio.Y);
            }
            if (dt > 0) { velX = velX * .6 + (p.X - ultimo.X) / dt * .4; velY = velY * .6 + (ultimo.Y - p.Y) / dt * .4; }
            ultimo = p;
            arrastando.X = Math.Max(0, Math.Min(historia.Largura, p.X - area.Left + difX));
            arrastando.Y = Math.Max(0, area.Bottom - p.Y + difY);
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
                for (int i = 0; i < grupo.Value.GetLength(0); i++) { string nome = grupo.Value[i, 1]; sub.DropDownItems.Add(grupo.Value[i, 0], null, (o, e) => { Esconder(false); historia.Pedir(nome); }); }
            }
            m.Items.Add(new ToolStripSeparator());
            var tamanho = new ToolStripMenuItem("Tamanho");
            foreach (var t in new Dictionary<string, double> { { "Pequeno", 1 }, { "Médio", 1.5 }, { "Grande", 2 } })
            {
                double valor = t.Value;
                tamanho.DropDownItems.Add(new ToolStripMenuItem(t.Key, null, (o, e) => { config.Tamanho = valor; config.Salvar(); Medir(); }) { Tag = valor });
            }
            m.Items.Add(tamanho);
            var nicks = new ToolStripMenuItem("Mostrar nomes", null, (o, e) => { config.Nicks = historia.MostrarNicks = !config.Nicks; config.Salvar(); });
            var frente = new ToolStripMenuItem("Ficar na frente das janelas", null, (o, e) => { config.NaFrente = !config.NaFrente; config.Salvar(); AplicarCamada(); });
            var iniciar = new ToolStripMenuItem("Abrir junto com o Windows", null, (o, e) => IniciarComWindows(!IniciaComWindows()));
            var esconder = new ToolStripMenuItem("Esconder", null, (o, e) => Esconder(!escondidos));
            m.Items.AddRange(new ToolStripItem[] { nicks, frente, iniciar, new ToolStripSeparator() });
            m.Items.Add("Abrir o nosso site", null, (o, e) => { try { Process.Start(new ProcessStartInfo(Site) { UseShellExecute = true }); } catch (System.ComponentModel.Win32Exception) { } });
            m.Items.Add(esconder);
            m.Items.Add("Sair", null, (o, e) => ExitThread());
            m.Opening += (o, e) =>
            {
                nicks.Checked = config.Nicks; frente.Checked = config.NaFrente; iniciar.Checked = IniciaComWindows(); esconder.Text = escondidos ? "Mostrar" : "Esconder";
                foreach (ToolStripMenuItem i in tamanho.DropDownItems) i.Checked = (double)i.Tag == config.Tamanho;
            };
            return m;
        }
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
            relogio.Stop(); janelaA.Sumir(); janelaB.Sumir(); bandeja.Visible = false; bandeja.Dispose(); janelaA.Close(); janelaB.Close();
            base.ExitThreadCore();
        }
    }
}
