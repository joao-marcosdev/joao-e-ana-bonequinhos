using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace JoaoEAna
{
    /// <summary>O mesmo código gera dois programas: Joao.exe e Ana.exe (veja "Quem" no Bonequinho.csproj).</summary>
    static class Programa
    {
#if ANA
        public const string Id = "Ana"; public static Vida Criar(int? semente = null) { return new Ana(semente); }
#else
        public const string Id = "Joao"; public static Vida Criar(int? semente = null) { return new Joao(semente); }
#endif
        [STAThread]
        static void Main(string[] args)
        {
            bool primeiro;
            using (new Mutex(true, Id + "-boneco", out primeiro))      // não deixa abrir dois ao mesmo tempo
            using (var mostrar = new EventWaitHandle(false, EventResetMode.AutoReset, Id + "-mostrar"))
            {
#if TESTE
                if (Teste.Rodar(args)) return;
#endif
                if (!primeiro) { mostrar.Set(); return; }                // já está aberto: só pede para o boneco aparecer
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Desenhos.Carregar();
                Application.Run(new Palco(mostrar));
            }
        }
    }

    /// <summary>As escolhas do menu, guardadas em %AppData%\JoaoBonequinho (ou AnaBonequinho)\config.txt.</summary>
    class Config
    {
        public bool Nicks = true, NaFrente = true, Cao = true; public double Tamanho = 1; public int Agua = 60, Comer = Lembretes.NasRefeicoes;
        static string Arquivo { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Programa.Id + "Bonequinho", "config.txt"); } }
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
                    if (p[0] == "cachorro") c.Cao = p[1] == "1";
                    if (p[0] == "agua" && int.TryParse(p[1], out n) && n >= 0 && n <= 1440) c.Agua = n;
                    if (p[0] == "comer" && int.TryParse(p[1], out n) && n >= -1 && n <= 1440) c.Comer = n;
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
                File.WriteAllLines(Arquivo, new[] { "nicks=" + (Nicks ? 1 : 0), "nafrente=" + (NaFrente ? 1 : 0), "cachorro=" + (Cao ? 1 : 0), "agua=" + Agua, "comer=" + Comer, "tamanho=" + Tamanho.ToString(CultureInfo.InvariantCulture) });
            }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    /// <summary>Alguém na tela, com a própria janelinha e o próprio mouse: a pessoa ou o cachorro dela.</summary>
    class Figura
    {
        public readonly Corpo Corpo; public readonly Janela Janela; public readonly Size Base;
        public bool Apertado, Arrastando, ViApertado; public Point Inicio, Ultimo; public double VelX, VelY, DifX, DifY;
        public Figura(Corpo corpo, int largura, int altura) { Corpo = corpo; Janela = new Janela(corpo.Nome); Base = new Size(largura, altura); }
    }

    /// <summary>Junta tudo: o relógio, as janelas, o mouse, o menu, os lembretes e o ícone perto do relógio do Windows.</summary>
    class Palco : ApplicationContext
    {
        const string ChaveInicio = @"Software\Microsoft\Windows\CurrentVersion\Run", NomeInicio = Programa.Id + "Bonequinho", Site = "https://joao-marcosdev.github.io/presenteanonovo/";
        const int Margem = 8;             // abaixo dos pés, antes da escala

        readonly Vida vida = Programa.Criar();
        readonly Config config = Config.Ler();
        readonly Figura dono, cao; readonly Figura[] figuras; readonly Janela janela, janelaBola = new Janela("Bolinha");
        readonly Lembretes lembretes = new Lembretes(DateTime.Now);
        readonly NotifyIcon bandeja; readonly ContextMenuStrip menu;
        readonly System.Windows.Forms.Timer relogio = new System.Windows.Forms.Timer { Interval = 31 };
        readonly Stopwatch cronometro = Stopwatch.StartNew();
        Mundo mundo; double dpi = 1, proximaVerificacao; bool semLugar, escondido, atras, naFrente;
        readonly Ligacao ligacao = new Ligacao(Programa.Id == "Joao"); readonly Dictionary<Rectangle, IntPtr> cheias = new Dictionary<Rectangle, IntPtr>();

        bool saindo;

        readonly EventWaitHandle mostrar;
        public Palco(EventWaitHandle pedidoDeMostrar)
        {
            mostrar = pedidoDeMostrar;
            dono = new Figura(vida, 340, 270); cao = new Figura(vida.Cao, 170, 185); figuras = new[] { dono, cao }; janela = dono.Janela;
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) dpi = Math.Max(1, Math.Round(g.DpiX / 96));
            menu = MontarMenu();
            using (var s = Desenhos.Recurso("icone.ico")) bandeja = new NotifyIcon { Icon = new Icon(s, SystemInformation.SmallIconSize), Text = vida.Nome, ContextMenuStrip = menu, Visible = true };
            bandeja.DoubleClick += (o, e) => Esconder(!escondido);
            foreach (var cada in figuras)
            {
                var f = cada;
                f.Janela.MouseDown += (o, e) => { if (e.Button == MouseButtons.Left) Apertar(f); };
                f.Janela.MouseUp += (o, e) =>
                {
                    if (e.Button == MouseButtons.Left) SoltarMouse(f);
                    if (e.Button == MouseButtons.Right) { Win.SetForegroundWindow(f.Janela.Handle); menu.Show(Cursor.Position); }
                };
                f.Janela.MouseCaptureChanged += (o, e) => { if (f.Arrastando && Control.MouseButtons == MouseButtons.None) SoltarMouse(f); };
                f.Janela.FormClosed += (o, e) => ExitThread();           // Alt+F4 ou Gerenciador de Tarefas: encerra de verdade
                f.Janela.Show();
            }
            janelaBola.Show();
            Medir(); AplicarCamada();
            var joao = vida as Joao;
            if (joao != null)
            {
                lembretes.Ajustar(config.Agua, config.Comer, DateTime.Now);
                joao.Respondeu = (tipo, sim) => { if (sim) lembretes.Feito(tipo, DateTime.Now); else lembretes.Adiar(tipo, DateTime.Now); };
            }
            vida.MostrarNome = config.Nicks; vida.Cao.Ligado = config.Cao; vida.TrazerCao = () => MostrarCao(true); vida.Comecar();
            relogio.Tick += (o, e) => Quadro(); relogio.Start();
        }

        // ---------- a cada quadro ----------
        void Quadro()
        {
            double dt = cronometro.Elapsed.TotalSeconds; cronometro.Restart();
            if ((proximaVerificacao -= dt) <= 0)
            {
                proximaVerificacao = 1; Medir();
                if (mostrar.WaitOne(0)) Esconder(false);
                if (!menu.Visible && !vida.ComOOutro && !(vida.Outro.Vivo && vida.Outro.NoMenu)) AplicarCamada();      // não cobre o menu do outro
                if (!semLugar && vida.TemLembretes) foreach (var tipo in lembretes.Verificar(DateTime.Now)) Lembrar(tipo);      // em jogo ou vídeo, espera acabar
#if TESTE
                Teste.Comando(vida, Esconder);
#endif
            }
            vida.Eu.Janela = janela.Handle.ToInt64(); vida.Eu.NoMenu = menu.Visible; vida.Eu.Vivo = !escondido && !semLugar; ligacao.Trocar(vida.Eu, vida.Outro); vida.EuCao.Visivel = vida.Cao.Ligado && vida.Eu.Vivo; ligacao.Trocar(vida.EuCao, vida.OutroCao);
            if (!vida.Eu.Vivo) { foreach (var f in figuras) f.Janela.Sumir(); janelaBola.Sumir(); Ritmo(500); return; }
            foreach (var f in figuras) Arrastar(f, dt);
            vida.Avancar(dt);
            if (vida.Cao.Bola != null) PintarBola(vida.Cao.Bola); else janelaBola.Apagar();      // antes do cachorro, para não aparecer no chão e na boca
            Pintar(dono); if (vida.Cao.Ligado) Pintar(cao); else cao.Janela.Sumir();
            if (vida.Plano < 0 && !atras && vida.Outro.Janela != 0) Win.FicarAtras(janela.Handle, new IntPtr(vida.Outro.Janela));
            if (vida.Plano > 0 && !naFrente && config.NaFrente && !menu.Visible && !vida.Outro.NoMenu) AplicarCamada();       // quem passa pela frente sobe
            atras = vida.Plano < 0; naFrente = vida.Plano > 0;
            Ritmo(figuras.Any(f => f.Apertado || f.Arrastando) || vida.Cao.Bola != null ? 31 : vida.Cao.Ligado ? Math.Min(vida.Ritmo, vida.Cao.Ritmo) : vida.Ritmo);
        }
        void Pintar(Figura f)
        {
            var c = f.Corpo; double k = c.Escala; var tela = mundo.Em(c.X);
            var tam = new Size((int)(f.Base.Width * k), (int)(f.Base.Height * k)); int pes = tam.Height - (int)(Margem * k);
            int esq = tela.Area.Left + (int)Math.Round(c.X - tela.Ini) - tam.Width / 2, topo = tela.Area.Bottom - (int)Math.Round(c.Y - c.Degrau) - pes;
            f.Janela.Mostrar(new Point(esq, topo), tam, c.Retrato(tam.Width / 2), g => c.Desenhar(g, tam.Width / 2, pes));
        }
        void PintarBola(Particula b)                 // ela voa longe do cachorro, por isso tem a própria janelinha
        {
            double k = vida.Escala; var tela = mundo.Em(b.X); int lado = (int)Math.Ceiling(11 * k);
            janelaBola.Mostrar(new Point(tela.Area.Left + (int)Math.Round(b.X - tela.Ini) - lado / 2, tela.Area.Bottom - (int)Math.Round(b.Y) - lado), new Size(lado, lado), "bola", g => Desenhos.Desenhar(g, "bola", 0, lado / 2, lado, 1, k));
        }
        void Ritmo(int ms) { if (relogio.Interval != ms) relogio.Interval = ms; }
        void Lembrar(string tipo)
        {
            var texto = Lembretes.Texto(tipo, DateTime.Now, config.Comer == Lembretes.NasRefeicoes, Joao.Apelidos[DateTime.Now.Second % Joao.Apelidos.Length]);
            if (escondido) bandeja.ShowBalloonTip(8000, vida.Nome, texto.Replace("\nclica em mim", "").Replace('\n', ' '), ToolTipIcon.None);      // escondido: avisa pelo Windows
            else ((Joao)vida).Lembrar(tipo, texto);
        }
        void Medir()                                 // olha os monitores: o chão de cada um é a borda de cima da barra de tarefas
        {
            var telas = Screen.AllScreens.Select(s => new Tela { Area = s.WorkingArea, Monitor = s.Bounds });
#if TESTE
            telas = Teste.Telas(telas);
#endif
            var novo = new Mundo(telas); if (novo.Telas.Count == 0) { semLugar = true; return; }      // trocando de monitor: o Windows passa um instante sem nenhum
            if (!novo.Igual(mundo)) mundo = novo;
            var ativa = Win.JanelaAtiva();
            foreach (var t in mundo.Telas)           // lembra do jogo em tela cheia mesmo se ela clicar no outro monitor
            {
                IntPtr h; if (Win.TelaCheia(ativa, t.Monitor)) cheias[t.Monitor] = ativa;
                t.Cheia = cheias.TryGetValue(t.Monitor, out h) && Win.TelaCheia(h, t.Monitor); if (!t.Cheia) cheias.Remove(t.Monitor);
            }
            double nova = dpi * config.Tamanho, min, max;
            if (nova != vida.Escala) { Desenhos.Esquecer(); vida.Escala = nova; }
            semLugar = !mundo.Livre(vida.X, out min, out max);
            if (!semLugar) vida.Medir(mundo, min, max);
            var joao = vida as Joao; if (joao != null) joao.Foco = mundo.No(Cursor.Position);
        }
        void AplicarCamada() { foreach (var j in config.NaFrente ? new[] { dono.Janela, cao.Janela, janelaBola } : new[] { janelaBola, cao.Janela, dono.Janela }) Win.Camada(j.Handle, config.NaFrente); }      // o cachorro fica na frente do dono

        // ---------- mouse: clicar faz carinho, arrastar leva o boneco ----------
        void Apertar(Figura f) { f.Apertado = true; f.ViApertado = false; f.Inicio = f.Ultimo = Cursor.Position; f.VelX = f.VelY = 0; f.Janela.Capture = true; }
        void Arrastar(Figura f, double dt)
        {
            if (!f.Apertado && !f.Arrastando) return;
            if (Win.MouseApertado()) f.ViApertado = true; else if (f.ViApertado) { SoltarMouse(f); return; }      // soltou com a tela bloqueada, por exemplo: o aviso não chega
            var p = Cursor.Position; var c = f.Corpo;
            if (!f.Arrastando)
            {
                if (Math.Abs(p.X - f.Inicio.X) + Math.Abs(p.Y - f.Inicio.Y) < 6) return;
                f.Arrastando = true; f.Apertado = false; c.Pegar();
                var de = mundo.Em(c.X); f.DifX = c.X - de.Ini + de.Area.Left - f.Inicio.X; f.DifY = c.Y - (de.Area.Bottom - f.Inicio.Y);
            }
            if (dt > 0) { f.VelX = f.VelX * .6 + (p.X - f.Ultimo.X) / dt * .4; f.VelY = f.VelY * .6 + (f.Ultimo.Y - p.Y) / dt * .4; }
            f.Ultimo = p;
            var tela = mundo.No(p);                  // dá para levar de um monitor para o outro
            c.X = tela.Ini + Math.Max(0, Math.Min(tela.Area.Width - 1, p.X + f.DifX - tela.Area.Left));
            c.Y = Math.Max(0, tela.Area.Bottom - p.Y + f.DifY);
        }
        void SoltarMouse(Figura f)
        {
            if (f.Arrastando) { f.Arrastando = false; f.Corpo.Largar(f.VelX, f.VelY); }
            else if (f.Apertado) f.Corpo.Tocar();
            f.Apertado = false;
        }

        // ---------- menu ----------
        ContextMenuStrip MontarMenu()
        {
            var m = new ContextMenuStrip();
            for (int i = 0; i < vida.Menu.GetLength(0); i++) { string nome = vida.Menu[i, 1]; m.Items.Add(vida.Menu[i, 0], null, (o, e) => { Esconder(false); vida.Pedir(nome); }); }
            var juntos = new ToolStripMenuItem();
            for (int i = 0; i < Vida.CenasJuntos.GetLength(0); i++) { int cena = i; juntos.DropDownItems.Add(Vida.CenasJuntos[i, 0], null, (o, e) => { Esconder(false); vida.PedirJunto(cena); }); }
            m.Items.Add(juntos);
            if (vida.TemLembretes) m.Items.Add(new ToolStripSeparator());
            var agua = Opcoes("Lembrete de beber água", new Dictionary<string, int> { { "A cada 30 minutos", 30 }, { "A cada 1 hora", 60 }, { "A cada 2 horas", 120 }, { "Desligado", 0 } }, v => config.Agua = v);
            var comer = Opcoes("Lembrete de comer", new Dictionary<string, int> { { "Às 8h, 12h, 16h e 19h", Lembretes.NasRefeicoes }, { "A cada 3 horas", 180 }, { "A cada 4 horas", 240 }, { "Desligado", 0 } }, v => config.Comer = v);
            if (vida.TemLembretes) { m.Items.Add(agua); m.Items.Add(comer); }
            m.Items.Add(new ToolStripSeparator());
            var tamanho = new ToolStripMenuItem("Tamanho");
            foreach (var t in new Dictionary<string, double> { { "Pequeno", 1 }, { "Médio", 1.5 }, { "Grande", 2 } })
            {
                double valor = t.Value;
                tamanho.DropDownItems.Add(new ToolStripMenuItem(t.Key, null, (o, e) => { config.Tamanho = valor; config.Salvar(); Medir(); }) { Tag = valor });
            }
            m.Items.Add(tamanho);
            var nicks = new ToolStripMenuItem("Mostrar nome", null, (o, e) => { config.Nicks = vida.MostrarNome = !config.Nicks; config.Salvar(); });
            var cachorro = new ToolStripMenuItem("Mostrar o " + vida.Cao.Nome, null, (o, e) => MostrarCao(!config.Cao));
            var frente = new ToolStripMenuItem("Ficar na frente das janelas", null, (o, e) => { config.NaFrente = !config.NaFrente; config.Salvar(); AplicarCamada(); });
            var iniciar = new ToolStripMenuItem("Abrir junto com o Windows", null, (o, e) => IniciarComWindows(!IniciaComWindows()));
            var esconder = new ToolStripMenuItem("Esconder", null, (o, e) => Esconder(!escondido));
            m.Items.AddRange(new ToolStripItem[] { nicks, cachorro, frente, iniciar, new ToolStripSeparator() });
            m.Items.Add("Abrir o nosso site", null, (o, e) => { try { Process.Start(new ProcessStartInfo(Site) { UseShellExecute = true }); } catch (System.ComponentModel.Win32Exception) { } });
            m.Items.Add(esconder);
            m.Items.Add("Sair", null, (o, e) => ExitThread());
            m.Opening += (o, e) =>
            {
                string par = Programa.Id == "Joao" ? "a Ana" : "o João"; juntos.Enabled = vida.Outro.Vivo;
                juntos.Text = vida.Outro.Vivo ? "Junto com " + par : "Junto com " + par + " (abra o outro programa)";
                for (int i = Vida.PrimeiraComCaes; i < juntos.DropDownItems.Count; i++) juntos.DropDownItems[i].Enabled = vida.OutroCao.Existe;      // o outro programa é de antes dos cachorros
                nicks.Checked = config.Nicks; cachorro.Checked = config.Cao; frente.Checked = config.NaFrente; iniciar.Checked = IniciaComWindows(); esconder.Text = escondido ? "Mostrar" : "Esconder";
                foreach (ToolStripMenuItem i in agua.DropDownItems) i.Checked = (int)i.Tag == config.Agua;
                foreach (ToolStripMenuItem i in comer.DropDownItems) i.Checked = (int)i.Tag == config.Comer;
                foreach (ToolStripMenuItem i in tamanho.DropDownItems) i.Checked = (double)i.Tag == config.Tamanho;
            };
            return m;
        }
        ToolStripMenuItem Opcoes(string titulo, Dictionary<string, int> itens, Action<int> escolher)
        {
            var m = new ToolStripMenuItem(titulo);
            foreach (var i in itens) { int valor = i.Value; m.DropDownItems.Add(new ToolStripMenuItem(i.Key, null, (o, e) => { escolher(valor); config.Salvar(); lembretes.Ajustar(config.Agua, config.Comer, DateTime.Now); }) { Tag = valor }); }
            return m;
        }
        void MostrarCao(bool sim) { config.Cao = sim; config.Salvar(); cao.Apertado = cao.Arrastando = false; vida.Cao.Mostrar(sim); }
        void Esconder(bool sim) { escondido = sim; Ritmo(31); }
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
            relogio.Stop(); foreach (var f in figuras) f.Janela.Sumir(); janelaBola.Sumir(); bandeja.Visible = false; bandeja.Dispose(); foreach (var f in figuras) f.Janela.Close(); janelaBola.Close(); ligacao.Dispose();
            base.ExitThreadCore();
        }
    }
}
