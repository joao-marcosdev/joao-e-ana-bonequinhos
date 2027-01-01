#if TESTE
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;

namespace JoaoEAna
{
    /// <summary>Simula horas de uso sem abrir janela e anota qualquer coisa fora do normal.</summary>
    static class Teste
    {
        static byte[] Foto(Bitmap b)
        {
            var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            var f = new byte[d.Stride * d.Height]; System.Runtime.InteropServices.Marshal.Copy(d.Scan0, f, 0, f.Length); b.UnlockBits(d); return f;
        }
        static Tela T(int x, int y, int l, int a, int barra = 40) { return new Tela { Monitor = new Rectangle(x, y, l, a), Area = new Rectangle(x, y, l, a - barra) }; }
        static Dictionary<string, Mundo> Monitores()
        {
            return new Dictionary<string, Mundo>
            {
                { "um monitor", new Mundo(new[] { T(0, 0, 1920, 1080) }) }, { "dois lado a lado", new Mundo(new[] { T(0, 0, 1920, 1080), T(1920, 0, 1920, 1080, 0) }) },
                { "segundo à esquerda e menor", new Mundo(new[] { T(0, 0, 1920, 1080), T(-1366, 200, 1366, 768) }) }, { "um em cima do outro", new Mundo(new[] { T(0, 0, 1920, 1080), T(200, -900, 1600, 900) }) },
                { "três", new Mundo(new[] { T(0, 0, 1366, 768), T(1366, -300, 1920, 1080), T(3286, 0, 1280, 1024) }) },
            };
        }
        /// <summary>Os dois juntos, com a informação chegando atrasada como acontece entre dois programas de verdade.</summary>
        static void Juntos(string nome, Mundo mundo, double comeco, List<string> saida, Action<bool, string> confere)
        {
            double fim = mundo.Telas.Last().Fim, agora = comeco; var jo = new Joao(3); var an = new Ana(4); var r = new Random(9);
            foreach (Vida v in new Vida[] { jo, an }) { v.Relogio = () => agora; v.Medir(mundo, 0, fim); v.Comecar(); v.Eu.Vivo = true; }
            var fez = new Dictionary<string, int>(); var telas = new HashSet<Tela>(); string antes = ""; int trocas = 0, sozinho = 0; Tela telaJ = null;
            Action<Estado, Estado> copia = (de, para) => { para.Vivo = de.Vivo; para.X = de.X; para.Escala = de.Escala; para.Cena = de.Cena; para.Passo = de.Passo; para.Meio = de.Meio; para.Urgente = de.Urgente; para.PedidoCena = de.PedidoCena; para.Pedido = de.Pedido; para.Vez = de.Vez; };
            for (int i = 0; i < 120000; i++)                                    // uma hora
            {
                agora += .031; copia(an.Eu, jo.Outro); jo.Avancar(.031); if (i % 2 == 0) copia(jo.Eu, an.Outro); an.Avancar(.031);
                var tj = mundo.Em(jo.X); telas.Add(tj); if (telaJ != null && tj != telaJ) trocas++; telaJ = tj;
                confere(jo.Y >= 0 && an.Y >= 0 && jo.Degrau >= 0 && jo.X > -62 && jo.X < fim + 62, nome + ": posição " + jo.X + " " + jo.Y);
                foreach (var v in new Vida[] { jo, an }) if (v.Balao != null) confere(Desenhos.TemLetras(v.Balao), "letra faltando em " + v.Balao);
                if (jo.ComOOutro && an.ComOOutro && jo.Eu.Passo >= 2 && jo.Eu.Passo < 99 && an.Eu.Passo >= 2)
                {
                    double d = an.X - jo.X; confere(jo.CenaAtual == an.CenaAtual, nome + ": cenas diferentes"); confere(mundo.Em(an.X) == mundo.Em(jo.X), nome + ": em monitores diferentes");
                    if (jo.Anim == "roda" && an.Anim == "roda") { confere(Math.Abs(jo.X + an.X - 2 * jo.Eu.Meio) < 14 && Math.Abs(d) < 62, nome + ": roda torta " + d); if (jo.Quadro >= 2 && an.Quadro >= 2 && Math.Abs(d) < 20) confere(jo.Plano == -an.Plano, "os dois na frente"); }
                    else if (!jo.CenaAtual.EndsWith("roda")) confere(d > 60 && d < 130, nome + ": distância " + d + " em " + jo.CenaAtual);
                }
                foreach (var v in new Vida[] { jo, an }) confere(v.Quadro >= 0, nome + ": quadro " + v.Quadro + " em " + v.CenaAtual);
                if (jo.CenaAtual != antes) { antes = jo.CenaAtual; if (antes.StartsWith("juntos")) { int n; fez.TryGetValue(antes, out n); fez[antes] = n + 1; } }
                sozinho = jo.ComOOutro != an.ComOOutro ? sozinho + 1 : 0; confere(sozinho < 6, nome + ": um ficou preso sozinho em " + jo.CenaAtual + " / " + an.CenaAtual);
                if (i > 50000)                                                     // bagunça: cliques, puxões, pedidos, lembretes, um fechando e abrindo
                {
                    if (i % 1733 == 0) jo.Tocar(); if (i % 2111 == 0) an.Tocar(); if (i % 2903 == 0) an.PedirJunto(r.Next(Vida.CenasJuntos.GetLength(0))); if (i % 3301 == 0) jo.PedirJunto(r.Next(Vida.CenasJuntos.GetLength(0)));
                    if (i % 4001 == 0) { Vida v = r.Next(2) == 0 ? (Vida)jo : an; v.Pegar(); v.X = r.NextDouble() * fim; v.Y = 300; v.Avancar(.031); v.Largar(r.Next(-900, 900), 200); }
                    if (i % 9001 == 0) jo.Lembrar("agua", "oi"); if (i % 15013 == 0) an.Eu.Vivo = false; if (i % 15013 == 400) an.Eu.Vivo = true;
                    if (mundo.Telas.Count > 1 && i % 20011 == 0) foreach (var v in new Vida[] { jo, an }) { mundo.Telas[0].Cheia = true; double a, b; mundo.Livre(v.X, out a, out b); v.Medir(mundo, a, b); }      // jogo em tela cheia
                    if (mundo.Telas.Count > 1 && i % 20011 == 3000) foreach (var v in new Vida[] { jo, an }) { mundo.Telas[0].Cheia = false; double a, b; mundo.Livre(v.X, out a, out b); v.Medir(mundo, a, b); }
                }
                if (mundo.Telas[0].Cheia) foreach (var v in new Vida[] { jo, an }) confere(v.NaMao || v.X >= mundo.Telas[0].Fim - 62, nome + ": entrou no monitor do jogo");
            }
            confere(telas.Count == mundo.Telas.Count, nome + ": não visitou todos os monitores"); confere(fez.Count == Vida.CenasJuntos.GetLength(0), nome + ": só fez " + string.Join(", ", fez.Keys));
            saida.Add(nome + ": " + trocas + " trocas de monitor; " + string.Join(", ", fez.Select(f => f.Key.Substring(7) + " " + f.Value)));
        }
        /// <summary>Só no teste: obedece a um arquivo, para eu poder fotografar cada cena.</summary>
        public static void Comando(Vida v, Action<bool> esconder)
        {
            var arq = Path.Combine(Path.GetDirectoryName(System.Windows.Forms.Application.ExecutablePath), "comando.txt"); string c;
            try { c = File.ReadAllText(arq).Trim(); File.Delete(arq); } catch (IOException) { return; }
            int n; if (int.TryParse(c, out n)) v.PedirJunto(n); else if (c == "esconder") esconder(true); else if (c == "agua") ((Joao)v).Lembrar("agua", Lembretes.Texto("agua", DateTime.Now, true, "churrinhos")); else v.Pedir(c);
        }
        /// <summary>Só no teste: finge que há mais de um monitor (um por linha: x,y,largura,altura,barra).</summary>
        public static IEnumerable<Tela> Telas(IEnumerable<Tela> reais)
        {
            var arq = Path.Combine(Path.GetDirectoryName(System.Windows.Forms.Application.ExecutablePath), "telas.txt"); if (!File.Exists(arq)) return reais;
            return File.ReadAllLines(arq).Select(l => l.Split(',').Select(int.Parse).ToArray()).Select(n => T(n[0], n[1], n[2], n[3], n[4])).ToList();
        }
        public static bool Rodar(string[] args)
        {
            if (args.Length < 2 || args[0] != "--teste") return false;
            var saida = new List<string>(); int erros = 0;
            Action<bool, string> confere = (ok, oque) => { if (ok) return; if (erros++ < 20) saida.Add("ERRO " + oque); };
            try
            {
                Desenhos.Carregar(); var r = new Random(5);
                foreach (double esc in new[] { 1, 1.5, 2 }) foreach (int larg in new[] { 1920, 800 })
                {
                    var v = Programa.Criar(7); v.Escala = esc; v.Medir(Mundo.Simples(larg), 0, larg); Desenhos.Esquecer(); v.Comecar(); var j = v as Joao;
                    var vistas = new HashSet<string>(); var falas = new HashSet<string>(); int sim = 0, nao = 0, pedidos = 0; if (j != null) j.Respondeu = (q, s) => { if (s) sim++; else nao++; };
                    string antes = null; byte[] fotoAntes = null; var declarou = new List<double>(); bool dizendo = false;
                    using (var b = new Bitmap((int)(340 * esc), (int)(270 * esc))) using (var g = Graphics.FromImage(b))
                        for (int i = 0; i < 40000; i++)                         // uns 20 minutos
                        {
                            v.Avancar(.031); vistas.Add(v.CenaAtual); bool diz = v.Balao != null && v.Balao.StartsWith("eu te amo\n"); if (diz && !dizendo && i <= 20000) declarou.Add(i * .031); dizendo = diz; if (v.Balao != null) { falas.Add(v.Balao.Replace('\n', ' ')); confere(Desenhos.TemLetras(v.Balao), "letra faltando em " + v.Balao); }
                            confere(v.X >= -61 * esc && v.X <= larg + 61 * esc && v.Y >= 0 && !double.IsNaN(v.X), "posição " + v.X + " " + v.Y);
                            confere(v.Particulas.Count < 60, "partículas demais: " + v.Particulas.Count);
                            if (i % 7 == 0)
                            {
                                g.Clear(Color.Transparent); v.Desenhar(g, b.Width / 2, b.Height - (int)(8 * esc)); var r1 = v.Retrato(b.Width / 2);
                                if (esc == 1 && i % 49 == 0) { var foto = Foto(b); if (r1 != null && r1 == antes) confere(foto.SequenceEqual(fotoAntes), "o desenho mudou e o retrato não: " + r1); antes = r1; fotoAntes = foto; }
                            }
                            if (i > 20000 && i % 997 == 0) { v.Pegar(); for (int k = 0; k < 20; k++) { v.X = Math.Max(0, Math.Min(larg, v.X + r.Next(-20, 20))); v.Y += 8; v.Avancar(.031); } v.Largar(r.Next(-2000, 2000), r.Next(-500, 2000)); }
                            if (i > 20000 && i % 611 == 0) v.Tocar();
                            if (i > 30000 && i % 409 == 0) v.Pedir(v.Menu[r.Next(v.Menu.GetLength(0)), 1]);
                            if (j != null && i % 6000 == 3000) { pedidos += 2; j.Lembrar("agua", Lembretes.Texto("agua", DateTime.Now, true, "churrinhos")); j.Lembrar("comer", Lembretes.Texto("comer", DateTime.Today.AddHours(8 + i / 6000 * 2), true, "minha artesã")); }
                            if (j != null && j.Lembrando && i % 1500 == 1499) j.Tocar();
                        }
                    foreach (var c in v.Cenas) confere(vistas.Contains(c), "nunca fez " + c);
                    saida.Add(string.Format("escala {0} largura {1}: {2} cenas; lembretes {3} (sim {4}, depois {5}); {6} falas", esc, larg, vistas.Count, pedidos, sim, nao, falas.Count));
                    if (j != null) { confere(sim > 0 && nao > 0, "lembretes sem resposta"); confere(falas.Any(f => f.StartsWith("eu te amo ")), "não se declarou"); confere(declarou.Count >= 2, "se declarou pouco: " + declarou.Count); for (int k = 1; k < declarou.Count; k++) confere(declarou[k] - declarou[k - 1] >= 299, "se declarou cedo demais: " + (declarou[k] - declarou[k - 1])); }
                }
                foreach (var m in Monitores()) Juntos(m.Key, m.Value, 0, saida, confere);
                confere(Programa.Criar().Relogio() >= 0, "relógio negativo"); Juntos("computador reiniciando a contagem", new Mundo(new[] { T(0, 0, 1920, 1080) }), 4294967.296 - 1800, saida, confere);
                // horários
                var h = new DateTime(2027, 1, 4, 7, 0, 0); var l = new Lembretes(h); l.Ajustar(60, Lembretes.NasRefeicoes, h); var quando = new List<string>();
                for (int s = 0; s < 24 * 3600; s++) foreach (var q in l.Verificar(h.AddSeconds(s))) quando.Add(q + " " + h.AddSeconds(s).ToString("HH:mm"));
                confere(quando.Count(q => q.StartsWith("agua")) == 23, "água: " + quando.Count(q => q.StartsWith("agua"))); confere(string.Join(",", quando.Where(q => q.StartsWith("comer"))) == "comer 08:00,comer 12:00,comer 16:00,comer 19:00", "refeições: " + string.Join(",", quando));
                l = new Lembretes(h); l.Ajustar(0, 0, h); confere(l.Verificar(h.AddDays(2)).Count == 0, "desligado avisou");
                l = new Lembretes(h); l.Ajustar(30, 180, h); confere(l.Verificar(h.AddHours(9)).Count == 2 && l.Verificar(h.AddHours(9).AddSeconds(1)).Count == 0, "depois de o computador dormir, avisa uma vez só");
                l.Adiar("agua", h.AddHours(9)); confere(l.Verificar(h.AddHours(9).AddMinutes(9)).Count == 0 && l.Verificar(h.AddHours(9).AddMinutes(10)).Count == 1, "adiar 10 minutos");
                l = new Lembretes(h); l.Ajustar(0, Lembretes.NasRefeicoes, h); confere(l.Verificar(h.Date.AddHours(14)).Count == 0, "ligou às 14h e avisou do almoço");
                l = new Lembretes(h); l.Ajustar(60, 0, h); l.Verificar(h.AddHours(-5)); confere(l.Verificar(h.AddHours(-4)).Count == 1, "relógio atrasado");
            }
            catch (Exception e) { erros++; saida.Add(e.ToString()); }
            saida.Add("erros: " + erros); File.WriteAllLines(Path.Combine(args[1], Programa.Id + ".txt"), saida);
            return true;
        }
    }
}
#endif
