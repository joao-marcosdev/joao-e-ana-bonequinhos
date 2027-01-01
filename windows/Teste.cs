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
                string parte = args.Length > 2 ? args[2] : "";       // "1", "1.5" ou "2" = só esse tamanho; "fotos" = só as imagens; nada = tudo
                foreach (double escala in new[] { 1, 1.5, 2.0 }) if (parte == "" || parte == escala.ToString(System.Globalization.CultureInfo.InvariantCulture)) foreach (int largura in new[] { 1920, 1366, 800 }) Simular(escala, largura, todas, saida, confere);
                for (int sem = 1; sem <= 6; sem++)          // desligou o monitor grande: a tela ficou menor
                {
                    var m = new Historia(sem) { Largura = 2560 }; m.Comecar(); for (int i = 0; i < 400 + sem * 300; i++) m.Avancar(.031);
                    m.Redimensionar(1100, 1); foreach (var q in m.Juntos ? new[] { m.Par } : new[] { m.Ele, m.Ela }) confere(q.X >= 0 && q.X <= 1100, "fora da tela menor: " + q.X);
                }
                if (parte == "" || parte == "fotos") Folha(todas, args[1]);
            }
            catch (Exception e) { erros++; saida.WriteLine(e.ToString()); }
            saida.WriteLine("erros: " + erros); File.WriteAllText(Path.Combine(args[1], "resultado" + (args.Length > 2 ? args[2] : "") + ".txt"), saida.ToString());
            return true;
        }
        static void Simular(double escala, int largura, List<string> todas, StringWriter saida, Action<bool, string> confere)
        {
            var h = new Historia(7) { Largura = largura, Escala = escala }; h.Comecar(); Desenhos.Esquecer();
            var vistas = new HashSet<string>(); double t = 0, declarou = -999; int vezes = 0; var sorte = new Random(3); Boneco mao = null; string antes = ""; int parado = 0; string fotoAntes = ""; bool pediu = false;
            using (var b = new Bitmap((int)(340 * escala), (int)(270 * escala), PixelFormat.Format32bppPArgb)) using (var g = Graphics.FromImage(b))
            {
                Desenhos.Nitido(g);
                for (int i = 0; i < 40000; i++)                 // uns 20 minutos
                {
                    h.Avancar(.031); t += .031; vistas.Add(h.CenaAtual); string onde = " em " + h.CenaAtual;
                    if (h.CenaAtual != antes) { antes = h.CenaAtual; if (antes == "fala") { if (!pediu) confere(t - declarou >= 300, "se declarou cedo demais: " + (t - declarou)); declarou = t; vezes++; } pediu = false; }
                    var quem = h.Juntos ? new[] { h.Par } : new[] { h.Ele, h.Ela }; string foto = "";
                    foreach (var q in quem)
                    {
                        confere(!double.IsNaN(q.X) && q.Y >= 0 && (h.CenaAtual == "chegando" || (q.X >= 0 && q.X <= largura)), "posição ruim " + q.Nome + onde);
                        string nome; int n; h.Pose(q, out nome, out n); confere(Desenhos.Existe(nome), "sem desenho " + nome + onde); confere(n >= 0, "quadro negativo" + onde);
                        if (Desenhos.Existe(nome) && !nome.EndsWith("-anda") && !nome.EndsWith("-corre") && nome != "maos") confere(n < Desenhos.Quantos(nome), "quadro " + n + " de " + nome + onde);
                        if (q.Fala != null) confere(Desenhos.TemLetras(q.Fala), "letra faltando em " + q.Fala);
                        foto += nome + n + (int)q.X + q.Fala;
                    }
                    confere(h.Ele.Fala == null || h.Ela.Fala == null, "dois balões" + onde); confere(h.Particulas.Count < 80, "partículas demais" + onde);
                    parado = foto == fotoAntes && mao == null ? parado + 1 : 0; fotoAntes = foto; confere(parado < 900, "travou" + onde);
                    if (i > 20000)                   // segunda metade: o usuário mexe bastante
                    {
                        if (mao == null && sorte.Next(300) == 0) mao = h.Pegar(h.Juntos ? h.Par : sorte.Next(2) == 0 ? h.Ele : h.Ela);
                        else if (mao != null) { mao.X = Math.Max(0, Math.Min(largura, mao.X + sorte.Next(-30, 31))); mao.Y = Math.Max(0, mao.Y + sorte.Next(-20, 31)); if (sorte.Next(20) == 0) { h.Largar(mao, sorte.Next(-2000, 2000), sorte.Next(-2000, 2000)); mao = null; } }
                        if (sorte.Next(500) == 0) { h.Pedir(todas[sorte.Next(todas.Count)]); pediu = true; }
                    }
                    if (i % 9 == 0) foreach (var c in h.Juntos ? new[] { h.Par } : new[] { h.Ele, h.Ela })
                    {
                        double cx = h.Rodando ? (h.Ele.X + h.Ela.X) / 2 : c.X; g.Clear(Color.Transparent);      // igual à janela de verdade
                        h.Desenhar(g, b.Width / 2 - cx, b.Height - 8 * escala + c.Y, h.Rodando ? new[] { h.Ele, h.Ela } : new[] { c });
                        if (escala == 1 && h.CenaAtual != "corrida" && i % 36 == 0 && mao == null && i < 20000) confere(!Encosta(b), "desenho cortado na janela de " + c.Nome + onde);
                    }
                }
            }
            foreach (var c in todas) confere(vistas.Contains(c), "nunca fez " + c);
            saida.WriteLine("escala " + escala + " largura " + largura + ": " + vistas.Count + " cenas em " + (int)(t / 60) + " min; declarações " + vezes);
        }
        static bool Encosta(Bitmap b) { for (int y = 0; y < b.Height; y++) if (b.GetPixel(0, y).A > 0 || b.GetPixel(b.Width - 1, y).A > 0) return true; for (int x = 0; x < b.Width; x++) if (b.GetPixel(x, 0).A > 0) return true; return false; }
        /// <summary>Uma imagem com três momentos de cada cena.</summary>
        static void Folha(List<string> todas, string pasta)
        {
            const int L = 340, A = 215; var h = new Historia(5) { Largura = 900, Escala = 1 }; h.Comecar(); Desenhos.Esquecer();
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
                        if (h.Juntos) h.Desenhar(g, ox, chao, h.Par); else { h.Desenhar(g, ox, chao, h.Ela); h.Desenhar(g, ox, chao, h.Ele); }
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
