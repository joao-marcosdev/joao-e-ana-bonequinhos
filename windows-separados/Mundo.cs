using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace JoaoEAna
{
    /// <summary>Um monitor. Ini e Fim são o começo e o fim dele no "corredor" por onde os bonecos andam.</summary>
    class Tela { public Rectangle Area, Monitor; public double Ini; public bool Cheia; public double Fim { get { return Ini + Area.Width; } } }

    /// <summary>
    /// Todos os monitores, um depois do outro, como se fossem um corredor só: o X do boneco é a posição nesse corredor.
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
        public static Mundo Simples(int largura) { var r = new Rectangle(0, 0, largura, 1000); return new Mundo(new[] { new Tela { Area = r, Monitor = r } }); }
        public Tela Em(double x) { foreach (var t in Telas) if (x < t.Fim) return t; return Telas[Telas.Count - 1]; }
        /// <summary>O monitor onde está esse ponto da tela (ou o mais perto dele).</summary>
        public Tela No(Point p) { return Telas.OrderBy(t => Longe(p.X, t.Monitor.Left, t.Monitor.Right) + Longe(p.Y, t.Monitor.Top, t.Monitor.Bottom)).First(); }
        static int Longe(int v, int a, int b) { return v < a ? a - v : v >= b ? v - b + 1 : 0; }
        public bool Igual(Mundo m) { return m != null && m.Telas.Count == Telas.Count && Telas.Zip(m.Telas, (a, b) => a.Area == b.Area && a.Monitor == b.Monitor).All(i => i); }
        /// <summary>Estão encostados lado a lado?</summary>
        public static bool Vizinhas(Tela a, Tela b)
        {
            if (a.Monitor.Left > b.Monitor.Left) { var c = a; a = b; b = c; }
            return Math.Abs(a.Monitor.Right - b.Monitor.Left) < 10 && a.Monitor.Top < b.Monitor.Bottom && b.Monitor.Top < a.Monitor.Bottom;
        }
        /// <summary>O pedaço do corredor onde dá para andar: monitor com jogo ou vídeo em tela cheia fica de fora. Devolve falso se não sobrou nenhum.</summary>
        public bool Livre(double x, out double min, out double max)
        {
            min = max = 0; var livres = Telas.Where(t => !t.Cheia).ToList(); if (livres.Count == 0) return false;
            int i = Telas.IndexOf(livres.OrderBy(t => x < t.Ini ? t.Ini - x : x > t.Fim ? x - t.Fim : 0).First()), a = i, b = i;
            while (a > 0 && !Telas[a - 1].Cheia) a--;
            while (b < Telas.Count - 1 && !Telas[b + 1].Cheia) b++;
            min = Telas[a].Ini; max = Telas[b].Fim; return true;
        }
    }

    abstract partial class Vida
    {
        public Mundo Mundo = Mundo.Simples(1920); public double Min, Max = 1920; Tela telaAtual;
        /// <summary>Quanto falta subir quando o monitor ao lado tem o chão mais alto.</summary>
        public double Degrau;

        /// <summary>Os monitores mudaram, ou abriu/fechou algo em tela cheia.</summary>
        public void Medir(Mundo m, double min, double max)
        {
            if (m != Mundo) { Mundo = m; telaAtual = null; }
            Min = min; Max = max;
            if (X >= min - 60 * Escala && X <= max + 60 * Escala) return;
            X = X < min ? min : max; telaAtual = null;
            if (!NaMao && CenaAtual != "chegando") Recomecar(Roteiro(null));
        }
        void TrocarDeTela()
        {
            var agora = Mundo.Em(X); var antes = telaAtual; telaAtual = agora;
            Degrau = Math.Max(0, Degrau - 700 * Escala * dt);
            if (antes == null || antes == agora || NaMao || !Mundo.Vizinhas(antes, agora)) return;
            double desce = agora.Area.Bottom - antes.Area.Bottom;
            if (desce > 0) { Y += desce; if (Vy == 0) Vy = -1; }              // chão mais baixo: cai
            else if (Y > 0) Y = Math.Max(.01, Y + desce);
            else Degrau = -desce;                                          // chão mais alto: sobe
        }
    }
}
