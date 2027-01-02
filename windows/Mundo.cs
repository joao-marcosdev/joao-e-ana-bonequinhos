using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace JoaoEAna
{
    /// <summary>Um monitor. Ini e Fim são o começo e o fim dele no "corredor" por onde os bonecos andam.</summary>
    class Tela { public string Nome = ""; public Rectangle Area, Monitor; public double Ini; public bool Principal, Cheia; public double Fim { get { return Ini + Area.Width; } } }

    /// <summary>
    /// Os monitores em que eles podem ficar, um depois do outro, como se fossem um corredor só: o X do boneco é a posição nesse corredor.
    /// Com os monitores lado a lado, ele passa direto de um para o outro; com um em cima do outro, sai por um lado e entra pelo outro.
    /// </summary>
    class Mundo
    {
        public readonly List<Tela> Telas;
        public Mundo(IEnumerable<Tela> telas)
        {
            Telas = telas.OrderBy(t => t.Area.Left).ThenBy(t => t.Area.Top).ToList();
            double x = 0; foreach (var t in Telas) { t.Ini = x; x = t.Fim; }
        }
        public static Mundo Simples(double largura) { var r = new Rectangle(0, 0, (int)largura, 1000); return new Mundo(new[] { new Tela { Area = r, Monitor = r } }); }
        public double Largura { get { return Telas[Telas.Count - 1].Fim; } }
        public Tela Em(double x) { foreach (var t in Telas) if (x < t.Fim) return t; return Telas[Telas.Count - 1]; }
        /// <summary>O monitor onde está esse ponto da tela (ou o mais perto dele).</summary>
        public Tela No(Point p) { return Telas.OrderBy(t => Longe(p.X, t.Monitor.Left, t.Monitor.Right) + Longe(p.Y, t.Monitor.Top, t.Monitor.Bottom)).First(); }
        static int Longe(int v, int a, int b) { return v < a ? a - v : v >= b ? v - b + 1 : 0; }
        public bool Igual(Mundo m) { return m != null && m.Telas.Count == Telas.Count && Telas.Zip(m.Telas, (a, b) => a.Nome == b.Nome && a.Area == b.Area && a.Monitor == b.Monitor).All(i => i); }
        /// <summary>Estão encostados lado a lado?</summary>
        public static bool Vizinhas(Tela a, Tela b)
        {
            if (a.Monitor.Left > b.Monitor.Left) { var c = a; a = b; b = c; }
            return Math.Abs(a.Monitor.Right - b.Monitor.Left) < 10 && a.Monitor.Top < b.Monitor.Bottom && b.Monitor.Top < a.Monitor.Bottom;
        }
        /// <summary>A numeração do menu: 1 é o principal, e os outros vêm da esquerda para a direita.</summary>
        public static List<Tela> Numerar(IEnumerable<Tela> telas) { return telas.OrderBy(t => t.Principal ? 0 : 1).ThenBy(t => t.Monitor.Left).ThenBy(t => t.Monitor.Top).ToList(); }
        /// <summary>"à direita", "em cima"... em relação ao principal.</summary>
        public static string Lugar(Tela t, Tela principal)
        {
            if (t == principal) return "principal";
            return t.Monitor.Left >= principal.Monitor.Right - 10 ? "à direita" : t.Monitor.Right <= principal.Monitor.Left + 10 ? "à esquerda" : t.Monitor.Top < principal.Monitor.Top ? "em cima" : "embaixo";
        }
        /// <summary>O que foi escolhido no menu: 0 = todos; 1, 2... = só aquele. Se ele estiver desligado, vale o principal até voltar.</summary>
        public static List<Tela> Escolher(List<Tela> numeradas, int escolha) { return escolha == 0 ? numeradas : numeradas.Skip(escolha <= numeradas.Count ? escolha - 1 : 0).Take(1).ToList(); }
    }

    partial class Historia
    {
        /// <summary>Os monitores mudaram: cada um continua onde estava; quem estava em um que saiu vem andando da beirada.</summary>
        public void MudarMundo(Mundo novo, double escala)
        {
            if (novo.Igual(Mundo) && escala == Escala) return;
            var velho = Mundo; double z = escala / Escala, d = Math.Abs(Ele.X - Ela.X), m = (Ele.X + Ela.X) / 2; bool perto = d < 150 * Escala, naMao = Ele.NaMao || Ela.NaMao || Par.NaMao, recomeca = false;
            Func<Tela, Tela> achar = t => novo.Telas.FirstOrDefault(n => n.Nome == t.Nome);
            Func<double, double> levar = x =>
            {
                var t = velho.Em(x); var n = achar(t); if (n == null) return t.Area.Left < novo.Telas[0].Area.Left ? 0 : novo.Largura;
                return n.Ini + (x - t.Ini) * Math.Min(1, (double)n.Area.Width / t.Area.Width);
            };
            var sairam = new List<Boneco>();
            foreach (var b in Juntos ? new[] { Par } : new[] { Ele, Ela })
            {
                var t = velho.Em(b.X); var n = achar(t);
                if (n == null && !b.NaMao) sairam.Add(b); else if (n != null && n.Ini != t.Ini) recomeca = true;      // o corredor andou: os destinos da cena não valem mais
            }
            bool pelaDireita = sairam.Count > 0 && (velho.Em(sairam[0].X).Area.Left > novo.Telas[0].Area.Left) != velho.Em(sairam[0].X).Cheia;      // vem do lado do monitor que saiu, sem passar na frente do jogo
            double centro = Limitar(levar(m), (30 * escala + d * z / 2), novo.Largura - (30 * escala + d * z / 2)), larguraAntes = Largura;
            foreach (var b in new[] { Ele, Ela })
                b.X = b.X < 0 && !perto ? b.X : b.X > larguraAntes && !perto ? b.X - larguraAntes + novo.Largura      // quem ainda está chegando continua lá fora
                    : perto ? centro + (b.X - m) * z : Limitar(levar(b.X), 30 * escala, novo.Largura - 30 * escala);
            foreach (var p in Particulas) p.X = levar(p.X);
            foreach (var c in Caes) c.X = c.X < 0 ? c.X : c.X > larguraAntes ? c.X - larguraAntes + novo.Largura : Limitar(levar(c.X), 30 * escala, novo.Largura - 30 * escala);      // se o monitor dele saiu, corre até os dois
            Par.X = Limitar(levar(Par.X), 60 * escala, novo.Largura - 60 * escala); meio = perto ? centro : levar(meio);
            Mundo = novo; Escala = escala; foreach (var b in new[] { Ele, Ela, Par, Gucci, Thor }) { b.Onde = null; b.Degrau = 0; }
            if (sairam.Count == 0 && (!recomeca || naMao)) return;
            if (sairam.Contains(Par)) { Soltar(); sairam = new List<Boneco> { Ele, Ela }; }
            double fora = 50 * Escala;
            foreach (var b in sairam) { b.X = pelaDireita ? Largura + fora : -fora; b.Y = b.Vx = b.Vy = 0; fora += 50 * Escala; Particulas.RemoveAll(p => p.De == b || p.De == null); }
            if (naMao) return;                       // quando soltar, eles se encontram
            Limpar(); Soltar(); if (sairam.Count > 0) CenaAtual = "chegando"; Recomecar(Roteiro(null, sairam.Count > 0));
        }

        /// <summary>Passou de um monitor para o outro com o chão em outra altura: cai, ou sobe.</summary>
        void TrocarDeTela(Boneco b)
        {
            var agora = Mundo.Em(b.X); var antes = b.Onde; b.Onde = agora;
            b.Degrau = b.NaMao ? 0 : Math.Max(0, b.Degrau - 700 * Escala * dt);
            if (antes == null || antes == agora || b.NaMao || !Mundo.Vizinhas(antes, agora)) return;
            double desce = agora.Area.Bottom - antes.Area.Bottom;
            if (desce > 0) { b.Y += desce; if (b.Vy == 0) b.Vy = -1; }
            else if (b.Y > 0) b.Y = Math.Max(.01, b.Y + desce);
            else b.Degrau = -desce;
        }

        /// <summary>A mesma posição, mas inteira dentro de um monitor: nenhuma cena acontece na emenda entre dois.</summary>
        double NaTela(double x, double margem) { var t = Mundo.Em(x); return Limitar(x, t.Ini + margem * Escala, t.Fim - margem * Escala); }
        /// <summary>Um vai na frente para outro monitor, chama, e o outro vai atrás.</summary>
        System.Collections.IEnumerator Mudar()
        {
            CenaAtual = "mudar"; var aqui = Mundo.Em((Ele.X + Ela.X) / 2); var outras = Mundo.Telas.Where(t => t != aqui).ToList(); if (outras.Count == 0) yield break;
            var la = outras[sorte.Next(outras.Count)]; double alvo = la.Ini + Sorteia(.25, .75) * la.Area.Width; int lado = la.Ini > aqui.Ini ? 1 : -1;
            bool ele = sorte.Next(2) == 0; Boneco primeiro = ele ? Ele : Ela, segundo = ele ? Ela : Ele;
            yield return Ir(primeiro, NaTela(alvo, 90), true); primeiro.Dir = -lado; segundo.Dir = lado; yield return Pausa(.3);
            Dizer(primeiro, "vem cá!", 2); yield return Pausa(1.2);
            yield return Ir(segundo, primeiro.X - lado * 50 * Escala, true); Olhar(); Calar(); yield return Pausa(.4);
        }
    }
}
