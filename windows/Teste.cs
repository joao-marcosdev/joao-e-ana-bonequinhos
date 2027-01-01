#if TESTE
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace JoaoEAna
{
    /// <summary>Só existe na versão de teste: roda a história sem janelas e confere as regras.</summary>
    static class Teste
    {
        public static bool Rodar(string[] args)
        {
            if (args.Length < 2 || args[0] != "--teste") return false;
            Desenhos.Carregar(); var saida = new StringWriter(); int erros = 0;
            foreach (double escala in new[] { 1, 1.5, 2.0 }) foreach (int largura in new[] { 1920, 1366, 800 })
            {
                var h = new Historia(7) { Largura = largura, Escala = escala }; h.Comecar();
                var vistas = new HashSet<string>(); double t = 0; var sorte = new Random(3); Boneco mao = null;
                using (var b = new Bitmap((int)(300 * escala), (int)(270 * escala), PixelFormat.Format32bppPArgb)) using (var g = Graphics.FromImage(b))
                {
                    Desenhos.Nitido(g);
                    for (int i = 0; i < 9000; i++)
                    {
                        h.Avancar(.031); t += .031; vistas.Add(h.CenaAtual);
                        foreach (var q in h.Juntos ? new[] { h.Par } : new[] { h.Ele, h.Ela })
                            if (double.IsNaN(q.X) || q.Y < 0 || (t > 20 && (q.X < 0 || q.X > largura))) { erros++; if (erros < 8) saida.WriteLine("posição ruim " + q.Nome + " " + q.X + " " + q.Y + " " + h.CenaAtual); }
                        if (i > 4500)                   // segunda metade: o usuário mexe bastante
                        {
                            if (mao == null && sorte.Next(150) == 0) mao = h.Pegar(h.Juntos ? h.Par : sorte.Next(2) == 0 ? h.Ele : h.Ela);
                            else if (mao != null) { mao.X = Math.Max(0, Math.Min(largura, mao.X + sorte.Next(-30, 31))); mao.Y = Math.Max(0, mao.Y + sorte.Next(-20, 31)); if (sorte.Next(20) == 0) { h.Largar(mao, sorte.Next(-2000, 2000), sorte.Next(-2000, 2000)); mao = null; } }
                            if (sorte.Next(400) == 0) h.Pedir(new List<string>(h.Cenas)[sorte.Next(11)]);
                        }
                        if (i % 40 == 0) { g.Clear(Color.Transparent); h.Desenhar(g, h.Juntos ? h.Par : h.Ela, 0, 200, true); }
                    }
                }
                saida.WriteLine("escala " + escala + " largura " + largura + ": " + vistas.Count + " cenas em " + (int)t + " s; partículas " + h.Particulas.Count);
            }
            for (int sem = 1; sem <= 6; sem++)          // desligou o monitor grande: a tela ficou menor
            {
                var m = new Historia(sem) { Largura = 2560 }; m.Comecar(); for (int i = 0; i < 400 + sem * 300; i++) m.Avancar(.031);
                var q0 = m.Juntos ? m.Par : m.Ele; double onde = q0.X; m.Largura = 1100; double fora = 0;
                for (int i = 0; i < 9000; i++) { m.Avancar(.031); foreach (var q in m.Juntos ? new[] { m.Par } : new[] { m.Ele, m.Ela }) if (q.X > 1100) { fora += .031; break; } }
                saida.WriteLine("tela 2560 -> 1100 com eles em " + (int)onde + ": " + fora.ToString("0.0") + " s fora da tela"); if (fora > .1) erros++;
            }
            // uma imagem de cada cena
            var h2 = new Historia(5) { Largura = 900, Escala = 1 }; h2.Comecar();
            using (var folha = new Bitmap(900 * 2, 250 * 6)) using (var g = Graphics.FromImage(folha))
            {
                Desenhos.Nitido(g); g.Clear(Color.FromArgb(70, 110, 150)); int n = 0;
                for (int i = 0; i < 60; i++) h2.Avancar(.031);
                foreach (var cena in new List<string>(h2.Cenas))
                {
                    h2.Pedir(cena); for (int i = 0; i < 130; i++) h2.Avancar(.031);
                    int ox = n % 2 * 900, chao = n / 2 * 250 + 245; g.SetClip(new Rectangle(ox, chao - 245, 900, 250));
                    if (h2.Juntos) h2.Desenhar(g, h2.Par, ox, chao, true); else { h2.Desenhar(g, h2.Ela, ox, chao, false); h2.Desenhar(g, h2.Ele, ox, chao, true); }
                    n++;
                }
                folha.Save(Path.Combine(args[1], "cenas.png"), ImageFormat.Png);
            }
            saida.WriteLine("erros: " + erros); File.WriteAllText(Path.Combine(args[1], "resultado.txt"), saida.ToString());
            return true;
        }
    }
}
#endif
