#if TESTE
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

namespace JoaoEAna
{
    /// <summary>Só existe na versão de teste: roda a história sem janelas e confere as regras.</summary>
    static class Teste
    {
        /// <summary>Só no teste: obedece a um arquivo, para eu poder fotografar cada cena.</summary>
        public static void Comando(Historia h)
        {
            var arq = Path.Combine(Path.GetDirectoryName(System.Windows.Forms.Application.ExecutablePath), "comando.txt");
            try { var c = File.ReadAllText(arq).Trim(); File.Delete(arq); h.Pedir(c); } catch (IOException) { }
        }
        /// <summary>Só no teste: lê os monitores de um arquivo (x,y,largura,altura,barra), para simular o que eu não tenho.</summary>
        public static List<Tela> Telas(List<Tela> reais)
        {
            var arq = Path.Combine(Path.GetDirectoryName(System.Windows.Forms.Application.ExecutablePath), "telas.txt"); if (!File.Exists(arq)) return reais;
            return File.ReadAllLines(arq).Select(l => l.Split(',').Select(int.Parse).ToArray()).Select((n, i) => T("M" + i, n[0], n[1], n[2], n[3], n[4], i == 0)).ToList();
        }
        static Tela T(string nome, int x, int y, int l, int a, int barra = 40, bool principal = false) { return new Tela { Nome = nome, Monitor = new Rectangle(x, y, l, a), Area = new Rectangle(x, y, l, a - barra), Principal = principal }; }
        static Dictionary<string, Func<List<Tela>>> Mesas()      // cada chamada cria telas novas, como no programa
        {
            return new Dictionary<string, Func<List<Tela>>>
            {
                { "um monitor", () => new List<Tela> { T("A", 0, 0, 1920, 1080, 40, true) } },
                { "dois lado a lado", () => new List<Tela> { T("A", 0, 0, 1920, 1080, 40, true), T("B", 1920, 0, 1920, 1080, 0) } },
                { "segundo à esquerda e menor", () => new List<Tela> { T("A", 0, 0, 1920, 1080, 40, true), T("B", -1366, 200, 1366, 768) } },
                { "um em cima do outro", () => new List<Tela> { T("A", 0, 0, 1920, 1080, 40, true), T("B", 200, -900, 1600, 900) } },
                { "três", () => new List<Tela> { T("A", 1366, -300, 1920, 1080, 40, true), T("B", 0, 0, 1366, 768), T("C", 3286, 0, 1280, 1024) } },
            };
        }
        /// <summary>Vários monitores: visitam todos quando podem, ficam só no escolhido, e nenhuma cena acontece na emenda.</summary>
        static void Monitores(List<string> todas, StringWriter saida, Action<bool, string> confere)
        {
            foreach (var mesa in Mesas()) for (int escolha = 0; escolha <= mesa.Value().Count; escolha++)
            {
                var h = new Historia(11 + escolha); var numeradas = Mundo.Numerar(mesa.Value()); var podem = Mundo.Escolher(numeradas, escolha); h.MudarMundo(new Mundo(podem), 1); h.Comecar(); string onde = mesa.Key + ", escolha " + escolha;
                confere(escolha == 0 || podem.Count == 1, onde + ": escolheu errado"); var visitou = new HashSet<string>(); int naEmenda = 0, trocas = 0; Tela antes = null; double t = 0;
                for (int i = 0; i < 90000; i++)      // uns 45 minutos
                {
                    h.Avancar(.031); t += .031; var b = h.Juntos ? h.Par : h.Ele; var c = h.Juntos ? h.Par : h.Ela; var tela = h.Mundo.Em(b.X); visitou.Add(tela.Nome); if (antes != null && tela != antes) trocas++; antes = tela;
                    foreach (var q in new[] { b, c }) { confere(h.CenaAtual == "chegando" || q.X >= 0 && q.X <= h.Largura, onde + ": fora do lugar em " + h.CenaAtual); confere(q.Y >= 0 && q.Degrau >= 0, onde + ": altura errada"); }
                    bool cena = h.Juntos ? b.Anim != "maos" : !new[] { "parado", "anda", "corre" }.Any(a => h.Ele.Anim == a || h.Ela.Anim == a);
                    double beirada = Math.Min(b.X - tela.Ini, tela.Fim - b.X); naEmenda = cena && b.Y <= 0 && (beirada < 22 || h.Mundo.Em(c.X) != tela) ? naEmenda + 1 : 0; confere(naEmenda < 12, onde + ": cena na emenda em " + h.CenaAtual);
                }
                confere(visitou.Count == podem.Count, onde + ": visitou " + visitou.Count + " de " + podem.Count); saida.WriteLine(onde + ": " + visitou.Count + " monitor(es), " + trocas + " trocas");
            }
            // arrastar o João para o outro monitor e soltar: ele fica lá, e a Ana vai encontrar com ele
            {
                var h = new Historia(3); h.MudarMundo(new Mundo(Mesas()["dois lado a lado"]()), 1); h.Comecar(); h.Ele.X = 400; h.Ela.X = 500; h.Avancar(.031); var b = h.Pegar(h.Ele); b.X = 3000; b.Y = 500; h.Avancar(.031); h.Largar(b, 0, 0);
                for (int i = 0; i < 90; i++) h.Avancar(.031); confere(h.Mundo.Em(h.Ele.X).Nome == "B" && h.Ele.Y == 0, "solto no monitor 2, não ficou lá: x=" + (int)h.Ele.X);
                for (int i = 0; i < 900; i++) h.Avancar(.031); confere(h.Mundo.Em(h.Juntos ? h.Par.X : h.Ela.X).Nome == "B", "a Ana não foi até o monitor 2");
            }
            // trocar a escolha: saem do monitor 1 e chegam no 2, e o contrário
            foreach (int destino in new[] { 2, 1 })
            {
                var h = new Historia(5); h.MudarMundo(new Mundo(Mundo.Escolher(Mundo.Numerar(Mesas()["dois lado a lado"]()), 3 - destino)), 1); h.Comecar(); for (int i = 0; i < 1500; i++) h.Avancar(.031);
                h.MudarMundo(new Mundo(Mundo.Escolher(Mundo.Numerar(Mesas()["dois lado a lado"]()), destino)), 1); confere(destino == 2 ? h.Ele.X < 0 : h.Ele.X > h.Largura, "troca para " + destino + ": veio do lado errado"); for (int i = 0; i < 1000; i++) h.Avancar(.031);
                confere(h.Ele.X > 0 && h.Ela.X > 0 && h.Ele.X < h.Largura && h.Ela.X < h.Largura, "troca para " + destino + ": não chegaram");
            }
            var d = Mundo.Numerar(Mesas()["três"]()); confere(string.Join("|", d.Select(x => x.Nome + " " + Mundo.Lugar(x, d[0]))) == "A principal|B à esquerda|C à direita", "numeração errada"); confere(Mundo.Escolher(d, 9).Single().Nome == "A", "monitor desligado devia voltar para o principal");
        }
        public static bool Rodar(string[] args)
        {
            if (args.Length < 2 || args[0] != "--teste") return false;
            Desenhos.Carregar(); var saida = new StringWriter(); int erros = 0; var ja = new HashSet<string>();
            Action<bool, string> confere = (ok, oque) => { if (ok) return; erros++; if (ja.Count < 25 && ja.Add(oque)) saida.WriteLine("ERRO " + oque); };
            try
            {
                var todas = new List<string>(new Historia().Cenas); var menu = new List<string>();
                foreach (var grupo in Historia.Menu) for (int i = 0; i < grupo.Value.GetLength(0); i++) menu.Add(grupo.Value[i, 1]);
                confere(menu.Count == todas.Count && todas.All(menu.Contains) && menu.Distinct().Count() == menu.Count, "menu e cenas diferentes: " + menu.Count + " x " + todas.Count); saida.WriteLine("menu: " + menu.Count + " cenas");
                string parte = args.Length > 2 ? args[2] : "";       // "1", "1.5" ou "2" = só esse tamanho; "2x800" = só nessa largura de tela; "fotos" = só as imagens; nada = tudo
                foreach (double escala in new[] { 1, 1.5, 2.0 }) foreach (int largura in new[] { 1920, 1366, 800 }) { string tam = escala.ToString(System.Globalization.CultureInfo.InvariantCulture); if (parte == "" || parte == tam || parte == tam + "x" + largura) Simular(escala, largura, todas, saida, confere); }
                for (int sem = 1; sem <= 6; sem++)          // desligou o monitor grande: a tela ficou menor
                {
                    var m = new Historia(sem) { Largura = 2560 }; m.Comecar(); for (int i = 0; i < 400 + sem * 300; i++) m.Avancar(.031);
                    m.Redimensionar(1100, 1); foreach (var q in m.Juntos ? new[] { m.Par } : new[] { m.Ele, m.Ela }) confere(q.X >= 0 && q.X <= 1100, "fora da tela menor: " + q.X);
                }
                if (parte == "" || parte == "casos") Casos(todas, saida, confere);
                if (parte == "" || parte == "monitores") Monitores(todas, saida, confere);
                if (parte.StartsWith("bagunca")) Bagunca(int.Parse(parte.Substring(7)), todas, saida, confere);
                if (parte == "" || parte == "fotos") Folha(todas, args[1]);
            }
            catch (Exception e) { erros++; saida.WriteLine(e.ToString()); }
            saida.WriteLine("erros: " + erros); File.WriteAllText(Path.Combine(args[1], "resultado" + (args.Length > 2 ? args[2] : "") + ".txt"), saida.ToString());
            return true;
        }
        static void Simular(double escala, int largura, List<string> todas, StringWriter saida, Action<bool, string> confere)
        {
            var h = new Historia(7) { Largura = largura, Escala = escala }; h.Comecar(); Desenhos.Esquecer();
            var vistas = new HashSet<string>(); double t = 0, declarou = -999; int vezes = 0; var sorte = new Random(3); Boneco mao = null; string antes = ""; int parado = 0; string fotoAntes = ""; bool pediu = false; var caoFez = new HashSet<string>(); int bolaPresa = 0; var caoMal = new int[7];
            using (var b = new Bitmap((int)(340 * escala), (int)(270 * escala), PixelFormat.Format32bppPArgb)) using (var g = Graphics.FromImage(b))
            {
                Desenhos.Nitido(g);
                for (int i = 0; i < 40000; i++)                 // uns 20 minutos
                {
                    h.Avancar(.031); t += .031; vistas.Add(h.CenaAtual); string onde = " em " + h.CenaAtual;
                    bool diz = h.Ele.Fala != null && h.Ele.Fala.StartsWith("eu te amo");      // vale a fala, não o começo da cena: ele pode ser agarrado antes de falar
                    if (diz && antes != "diz") { if (!pediu) confere(t - declarou >= 299.9, "se declarou cedo demais: " + (t - declarou)); declarou = t; vezes++; pediu = false; }
                    antes = diz ? "diz" : "";
                    var quem = h.Juntos ? new[] { h.Par } : new[] { h.Ele, h.Ela }; string foto = "";
                    foreach (var q in quem)
                    {
                        confere(!double.IsNaN(q.X) && q.Y >= 0 && (h.CenaAtual == "chegando" || (q.X >= 0 && q.X <= largura)), "posição ruim " + q.Nome + onde);
                        string nome; int n; h.Pose(q, out nome, out n); confere(Desenhos.Existe(nome), "sem desenho " + nome + onde); confere(n >= 0, "quadro negativo" + onde);
                        if (Desenhos.Existe(nome) && !nome.EndsWith("-anda") && !nome.EndsWith("-corre") && nome != "maos") confere(n < Desenhos.Quantos(nome), "quadro " + n + " de " + nome + onde);
                        if (q.Fala != null) confere(Desenhos.TemLetras(q.Fala), "letra faltando em " + q.Fala);
                        foto += nome + n + (int)q.X + q.Fala;
                    }
                    Caes(h, largura, onde, caoFez, caoMal, confere); bolaPresa = h.Bola != null ? bolaPresa + 1 : 0; confere(bolaPresa < 400, "bolinha esquecida" + onde);
                    confere(h.Ele.Fala == null || h.Ela.Fala == null, "dois balões" + onde); confere(h.Particulas.Count < 80, "partículas demais" + onde);
                    parado = foto == fotoAntes && mao == null ? parado + 1 : 0; fotoAntes = foto; confere(parado < 900, "travou" + onde);
                    if (i > 20000)                   // segunda metade: o usuário mexe bastante
                    {
                        if (mao == null && sorte.Next(300) == 0) mao = h.Pegar(sorte.Next(3) == 0 ? h.Caes[sorte.Next(2)] : h.Juntos ? h.Par : sorte.Next(2) == 0 ? h.Ele : h.Ela);
                        else if (mao != null) { mao.X = Math.Max(0, Math.Min(largura, mao.X + sorte.Next(-30, 31))); mao.Y = Math.Max(0, mao.Y + sorte.Next(-20, 31)); if (sorte.Next(20) == 0) { h.Largar(mao, sorte.Next(-2000, 2000), sorte.Next(-2000, 2000)); mao = null; } }
                        if (sorte.Next(500) == 0) { var c = todas[sorte.Next(todas.Count)]; h.Pedir(c); pediu = c == "fala" && mao == null; }
                    }
                    if (i % 9 == 0) foreach (var d in h.Caes) using (var bc = new Bitmap((int)(Historia.LarguraCao * escala), (int)(Historia.AlturaCao * escala), PixelFormat.Format32bppPArgb)) using (var gc = Graphics.FromImage(bc)) { Desenhos.Nitido(gc); h.Desenhar(gc, bc.Width / 2 - d.X, bc.Height - 8 * escala + d.Y, d); if (escala == 1 && i % 36 == 0) confere(!Encosta(bc), d.Placa + " cortado na janela" + onde); }
                    if (i % 9 == 0) foreach (var c in h.Juntos ? new[] { h.Par } : new[] { h.Ele, h.Ela })
                    {
                        double cx = h.Rodando ? (h.Ele.X + h.Ela.X) / 2 : c.X; g.Clear(Color.Transparent);      // igual à janela de verdade
                        h.Desenhar(g, b.Width / 2 - cx, b.Height - 8 * escala + c.Y, h.Rodando ? new[] { h.Ele, h.Ela } : new[] { c });
                        if (escala == 1 && i % 36 == 0 && mao == null && i < 20000) confere(!Encosta(b), "desenho cortado na janela de " + c.Nome + onde);
                    }
                }
            }
            confere(caoFez.Count >= 12, "os cachorros só fizeram " + string.Join(", ", caoFez)); foreach (var c in todas) confere(vistas.Contains(c), "nunca fez " + c);
            saida.WriteLine("escala " + escala + " largura " + largura + ": " + vistas.Count + " cenas em " + (int)(t / 60) + " min; declarações " + vezes);
        }
        /// <summary>Os cachorros: sempre com desenho, na tela, e sem ficar parados em cima do casal ou um do outro.</summary>
        static readonly double[] ultimoX = new double[2];
        static void Caes(Historia h, double largura, string onde, HashSet<string> fez, int[] mal, Action<bool, string> confere)
        {
            bool cena = new[] { "gucci", "thor", "bolinha", "pegapega", "fotocaes" }.Contains(h.CenaAtual);
            for (int k = 0; k < 2; k++)
            {
                var c = h.Caes[k]; if (!c.Ligado) { confere(!c.NaCena, c.Placa + " escondido em cena" + onde); mal[k] = 0; continue; }
                string nome; int q; h.Pose(c, out nome, out q); fez.Add(nome); confere(Desenhos.Existe(nome) && q >= 0, c.Placa + " sem desenho " + nome); if (!nome.EndsWith("anda") && !nome.EndsWith("corre")) confere(q < Desenhos.Quantos(nome), c.Placa + ": quadro " + q + " de " + nome);
                confere(!double.IsNaN(c.X) && c.Y >= 0 && c.X <= largura + 230 && c.X > -230, c.Placa + " fora da tela" + onde + " x=" + (int)c.X);
                double d = h.Juntos ? Math.Abs(h.Par.X - c.X) : Math.Min(Math.Abs(h.Ele.X - c.X), Math.Abs(h.Ela.X - c.X));
                mal[k] = !cena && !c.Ocupado && d < 40 * h.Escala ? mal[k] + 1 : 0; confere(mal[k] < 130, c.Placa + " parado em cima dos dois" + onde + " cão " + (int)c.X + " outro " + (int)h.Caes[1 - k].X + " ele " + (int)h.Ele.X + " ela " + (int)h.Ela.X + " escala " + h.Escala + " monitor " + (int)h.Mundo.Em(c.X).Ini + " a " + (int)h.Mundo.Em(c.X).Fim);
                confere(Desenhos.TemLetras(c.Placa + c.Fala), "letra faltando em " + c.Placa + " " + c.Fala);
            }
            Cachorro a = h.Gucci, b = h.Thor;
            mal[2] = a.Ligado && b.Ligado && !a.Ocupado && !b.Ocupado && !cena && Math.Abs(a.X - b.X) < 40 * h.Escala ? mal[2] + 1 : 0; confere(mal[2] < 130, "um cachorro em cima do outro" + onde + " gucci " + (int)a.X + " thor " + (int)b.X + " ele " + (int)h.Ele.X + " ela " + (int)h.Ela.X + (h.Juntos ? " par " + (int)h.Par.X : "") + " escala " + h.Escala + " monitor " + (int)h.Mundo.Em(a.X).Ini + " a " + (int)h.Mundo.Em(a.X).Fim);
            mal[3] = h.CenaAtual == "pegapega" && a.Anim == "corre" && b.Anim == "corre" && a.Dir == b.Dir && Math.Abs(a.X - b.X) < 28 * h.Escala ? mal[3] + 1 : 0;      // o normal é 60; dobrar o tamanho no meio da corrida deixa uns 30
            confere(mal[3] < 25, "pega-pega grudado" + onde);
            mal[4] = a.Ligado && b.Ligado && !cena && a.Anim == "corre" && b.Anim == "corre" && a.Dir == b.Dir && !a.Ocupado && !b.Ocupado && Math.Abs(a.X - b.X) < 30 * h.Escala ? mal[4] + 1 : 0; confere(mal[4] < 45, "correndo um em cima do outro" + onde);
            foreach (var c in h.Caes) { int k = c == a ? 5 : 6; mal[k] = c.Ligado && !c.Ocupado && !c.NaCena && (c.Anim == "corre" || c.Anim == "anda") && c.X == ultimoX[k - 5] ? mal[k] + 1 : 0; ultimoX[k - 5] = c.X; confere(mal[k] < 12, c.Placa + " congelado no meio do passo" + onde); }
            confere(a.Fala == null || b.Fala == null, "dois latidos ao mesmo tempo" + onde);
        }
        static int Pintados(Historia h, Boneco b)      // pontos pintados na janela dele ou dela, com escala 1
        {
            using (var im = new Bitmap(340, 270, PixelFormat.Format32bppPArgb)) using (var g = Graphics.FromImage(im))
            {
                Desenhos.Nitido(g); h.MostrarNicks = false; h.Desenhar(g, 170 - b.X, 262 + b.Y, b); int n = 0;
                for (int y = 0; y < 270; y += 2) for (int x = 0; x < 340; x += 2) if (im.GetPixel(x, y).A > 0) n++; return n;
            }
        }
        /// <summary>Situações difíceis, uma a uma.</summary>
        static void Casos(List<string> todas, StringWriter saida, Action<bool, string> confere)
        {
            // trocar o tamanho, ou a tela encolher, enquanto andam até o lugar da cena: não podem ficar um em cima do outro
            foreach (var cena in new[] { "pizza", "selfie", "oferta", "raiva", "soneca" }) foreach (bool tela in new[] { false, true }) for (int espera = 5; espera < 90; espera += 12)
            {
                var h = new Historia(espera) { Largura = 2400 }; h.Comecar(); for (int i = 0; i < 700; i++) h.Avancar(.031);
                h.Pedir("passeio"); for (int i = 0; i < 260; i++) h.Avancar(.031);
                h.Pedir(cena); for (int i = 0; i < espera; i++) h.Avancar(.031);
                if (tela) h.Redimensionar(1100, 1); else h.Redimensionar(2400, 2);
                for (int i = 0; i < 2000 && (h.Juntos || h.Ele.Fala == null && h.Ela.Fala == null); i++) h.Avancar(.031);
                double d = Math.Abs(h.Ele.X - h.Ela.X) / h.Escala; confere(d > 60, (tela ? "tela menor" : "tamanho trocado") + " no meio da caminhada: um em cima do outro em " + cena + ", distância " + (int)d);
            }
            // clicar na Ana longe do João: os corações têm de aparecer em cima dela
            {
                var h = new Historia(3) { Largura = 1900 }; h.Comecar(); h.Ele.X = 200; h.Ela.X = 1500; h.Avancar(.031); h.Particulas.Clear(); h.Carinho(h.Ela); for (int i = 0; i < 8; i++) h.Avancar(.031);
                int depois = Pintados(h, h.Ela); h.Particulas.Clear(); int antes = Pintados(h, h.Ela); confere(depois > antes + 60, "clique na Ana longe do João: corações não aparecem (" + antes + " e " + depois + " pontos)");
            }
            // cair perto da borda: o outro vem ajudar sem parar em cima
            foreach (var caso in new[] { new[] { 70, 34 }, new[] { 50, 31 }, new[] { 1330, 1365 }, new[] { 40, 900 }, new[] { 1340, 300 } })
            {
                var h = new Historia(4) { Largura = 1400 }; h.Comecar(); var b = h.Pegar(h.Ele); b.X = caso[0]; b.Y = 400; h.Ela.X = caso[1]; h.Largar(b, 0, 0);
                for (int i = 0; i < 1500 && h.Ela.Fala == null; i++) h.Avancar(.031); double d = Math.Abs(h.Ele.X - h.Ela.X); confere(d > 60, "queda na borda " + caso[0] + "/" + caso[1] + ": um em cima do outro, distância " + (int)d);
            }
            // casal solto na borda: ninguém pode sair da tela
            foreach (int x in new[] { 0, 1400 })
            {
                var h = new Historia(4) { Largura = 1400 }; h.Comecar(); for (int i = 0; i < 3000 && !h.Juntos; i++) h.Avancar(.031);
                var b = h.Pegar(h.Par); b.X = x; b.Y = 200; h.Largar(b, 0, 0); for (int i = 0; i < 200 && h.Juntos; i++) h.Avancar(.031);
                confere(h.Ele.X >= 20 && h.Ela.X >= 20 && h.Ele.X <= 1380 && h.Ela.X <= 1380, "casal solto na borda " + x + ": " + (int)h.Ele.X + " e " + (int)h.Ela.X);
            }
            // tempo para desenhar um quadro, em cada tamanho
            foreach (double e in new[] { 1.0, 2, 4 })
            {
                var h = new Historia(2) { Largura = 1900, Escala = e }; h.Comecar(); var r = new System.Diagnostics.Stopwatch(); int n = 1500;
                using (var im = new Bitmap((int)(340 * e), (int)(270 * e), PixelFormat.Format32bppPArgb)) using (var g = Graphics.FromImage(im))
                    for (int i = 0; i < n; i++) { Desenhos.Nitido(g); h.Avancar(.031); r.Start(); g.Clear(Color.Transparent); h.Desenhar(g, 170 * e - h.Ele.X, 262 * e, h.Juntos ? h.Par : h.Ele); r.Stop(); }
                saida.WriteLine("desenhar um quadro na escala " + e + ": " + (r.Elapsed.TotalMilliseconds / n).ToString("0.00") + " ms");
            }
        }
        /// <summary>Uso caótico: arrasta, joga, clica, pede cenas, troca tamanho e tela, sem parar.</summary>
        static void Bagunca(int semente, List<string> todas, StringWriter saida, Action<bool, string> confere)
        {
            var passo = System.Diagnostics.Stopwatch.StartNew(); int rodadas = 0, quadros = 0;
            for (int sem = semente * 1000; passo.Elapsed.TotalSeconds < 40; sem++, rodadas++)
            {
                var s = new Random(sem); int larg = 1920; double esc = 1; var h = new Historia(sem) { Largura = larg, Escala = esc }; h.Comecar(); Boneco mao = null; int juntosAMais = 0, foraDemais = 0, bolaPresa = 0; var caoMal = new int[7]; var caoFez = new HashSet<string>(); bool eleEntrou = false, elaEntrou = false;
                using (var im = new Bitmap(340 * 4, 270 * 4, PixelFormat.Format32bppPArgb)) using (var g = Graphics.FromImage(im))
                for (int i = 0; i < 12000; i++, quadros++)
                {
                    var mundoAntes = h.Mundo; h.Avancar(s.Next(60) == 0 ? .5 : s.Next(10, 60) / 1000.0); string onde = " em " + h.CenaAtual + " (semente " + sem + ", quadro " + i + ")";
                    if (mao == null && s.Next(260) == 0) mao = h.Pegar(new[] { h.Ele, h.Ela, h.Par, h.Gucci, h.Thor }[s.Next(5)]);
                    else if (mao != null) { mao.X = Math.Max(0, Math.Min(h.Largura, mao.X + s.Next(-60, 61))); mao.Y = Math.Max(0, mao.Y + s.Next(-60, 71)); if (s.Next(25) == 0) { h.Largar(mao, s.Next(-3000, 3000), s.Next(-3000, 3000)); mao = null; } }
                    if (s.Next(400) == 0) h.Pedir(todas[s.Next(todas.Count)]);
                    if (s.Next(300) == 0) h.Carinho(new[] { h.Ele, h.Ela, h.Par, h.Gucci, h.Thor }[s.Next(5)]); if (s.Next(900) == 0) { var d = h.Caes[s.Next(2)]; if (mao == d) mao = null; h.Mostrar(d, !d.Ligado); }
                    if (s.Next(350) == 0) { larg = new[] { 1920, 1366, 2560, 1280 }[s.Next(4)]; h.Redimensionar(larg, esc); }
                    if (s.Next(350) == 0) { var mesas = Mesas(); var lista = Mundo.Numerar(mesas.ElementAt(s.Next(mesas.Count)).Value()); var podem = Mundo.Escolher(lista, s.Next(lista.Count + 1)); foreach (var v in h.Mundo.Telas) v.Cheia = s.Next(3) == 0; h.MudarMundo(new Mundo(podem), esc); larg = (int)h.Largura; }
                    if (s.Next(350) == 0) { esc = new[] { 1, 1.5, 2 }[s.Next(3)]; if (s.Next(2) == 0) h.Redimensionar(larg, esc); else h.MudarMundo(h.Mundo, esc); }
                    if (h.Mundo != mundoAntes) eleEntrou = elaEntrou = false;      // podem estar vindo andando do monitor que saiu
                    foraDemais = mao == null && !h.Juntos && (!eleEntrou || !elaEntrou) ? foraDemais + 1 : 0; confere(foraDemais < 1500, "ficou do lado de fora" + onde);
                    Caes(h, h.Largura, onde, caoFez, caoMal, confere); bolaPresa = h.Bola != null ? bolaPresa + 1 : 0; confere(bolaPresa < 600, "bolinha esquecida" + onde);
                    bool chao = mao == null && h.Ele.Y <= 0 && h.Ela.Y <= 0 && !h.Juntos && !h.Rodando;
                    bool parados = !new[] { "parado", "anda", "corre", "roda" }.Any(a => h.Ele.Anim == a || h.Ela.Anim == a);
                    juntosAMais = chao && parados && Math.Abs(h.Ele.X - h.Ela.X) < 40 * esc ? juntosAMais + 1 : 0; confere(juntosAMais < 10, "um em cima do outro em " + h.CenaAtual);
                    if (juntosAMais == 10) saida.WriteLine("   " + onde);
                    foreach (var q in h.Juntos ? new[] { h.Par } : new[] { h.Ele, h.Ela })
                    {
                        bool dentro = q.X >= 0 && q.X <= larg, entrou = q == h.Ele ? eleEntrou : q == h.Ela ? elaEntrou : true;      // só não vale enquanto ainda estão chegando
                        if (dentro && q != h.Ela) eleEntrou = true; if (dentro && q != h.Ele) elaEntrou = true;
                        confere(!double.IsNaN(q.X) && q.Y >= 0 && (dentro || !entrou), "fora da tela" + onde + " x=" + (int)q.X);
                        string nome; int n; h.Pose(q, out nome, out n); confere(Desenhos.Existe(nome) && n >= 0, "desenho " + nome + onde);
                    }
                    confere(h.Ele.Fala == null || h.Ela.Fala == null, "dois balões" + onde); confere(h.Particulas.Count < 120, "partículas demais" + onde);
                    if (i % 15 == 0) { Desenhos.Nitido(g); foreach (var d in h.Caes) h.Desenhar(g, 170 * esc - d.X, 262 * esc, d); foreach (var q in h.Juntos ? new[] { h.Par } : new[] { h.Ele, h.Ela }) h.Desenhar(g, 170 * esc - q.X, 262 * esc + q.Y, h.Rodando ? new[] { h.Ele, h.Ela } : new[] { q }); }
                }
            }
            saida.WriteLine("bagunça " + semente + ": " + rodadas + " usos, " + quadros + " quadros");
        }
        static bool Encosta(Bitmap b) { for (int y = 0; y < b.Height; y++) if (b.GetPixel(0, y).A > 0 || b.GetPixel(b.Width - 1, y).A > 0) return true; for (int x = 0; x < b.Width; x++) if (b.GetPixel(x, 0).A > 0) return true; return false; }
        /// <summary>Uma imagem com três momentos de cada cena.</summary>
        static void Folha(List<string> todas, string pasta)
        {
            const int L = 340, A = 215; var h = new Historia(5) { Largura = 1920, Escala = 1 }; h.Comecar(); Desenhos.Esquecer();
            using (var folha = new Bitmap(L * 6, A * ((todas.Count + 1) / 2))) using (var g = Graphics.FromImage(folha)) using (var fonte = new Font("Arial", 9))
            {
                Desenhos.Nitido(g); g.Clear(Color.FromArgb(70, 110, 150)); int n = 0;
                foreach (var cena in todas)
                {
                    for (int k = 0; k < 60; k++) h.Avancar(.031);
                    h.Pedir(cena); while (h.CenaAtual != cena) h.Avancar(.031);
                    for (int f = 0; f < 3; f++)
                    {
                        for (int i = 0; i < (f == 0 ? 75 : 105); i++) h.Avancar(.031);
                        int x = (n % 2 * 3 + f) * L, chao = n / 2 * A + A - 4; g.SetClip(new Rectangle(x, chao - A + 4, L, A)); double ox = x + L / 2 - (h.Juntos ? h.Par.X : (h.Ele.X + h.Ela.X) / 2);
                        if (h.Juntos) h.Desenhar(g, ox, chao, h.Par); else { h.Desenhar(g, ox, chao, h.Ela); h.Desenhar(g, ox, chao, h.Ele); } h.Desenhar(g, ox, chao, h.Thor); h.Desenhar(g, ox, chao, h.Gucci); if (h.Bola != null) Desenhos.Desenhar(g, "bola", 0, h.Bola.X + ox, chao - h.Bola.Y, 1, 1);
                        if (f == 0) g.DrawString(cena, fonte, Brushes.White, x + 4, chao - A + 6);
                    }
                    n++;
                }
                folha.Save(Path.Combine(pasta, "cenas.png"), ImageFormat.Png);
            }
        }
    }
}
#endif
