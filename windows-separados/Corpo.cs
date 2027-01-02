using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace JoaoEAna
{
    class Particula { public string Nome; public double X, Y, V, T, Fase, Zoom = 1, Dura = 1.8; public bool NaTela; }

    /// <summary>
    /// O que uma pessoa e um cachorro têm em comum: posição, queda, troca de monitor, balão, corações e desenho.
    /// Não sabe nada de janelas. Quem decide o que fazer é a Vida (o João ou a Ana) ou o Cao.
    /// </summary>
    abstract class Corpo
    {
        // posição e desenho. Y = altura acima do chão
        public double X, Y, Vx, Vy; public int Dir = 1, Quadro; public string Anim = "parado"; public bool NaMao;
        public double Escala = 1; public bool MostrarNome = true;
        public abstract string Nome { get; }
        public readonly List<Particula> Particulas = new List<Particula>();
        public string Balao; double tempoBalao;
        // por onde pode andar
        public Mundo Mundo = Mundo.Simples(1920); public double Min, Max = 1920; protected Tela telaAtual;
        /// <summary>Quanto falta subir quando o monitor ao lado tem o chão mais alto.</summary>
        public double Degrau;
        protected Random sorte; protected double dt, t, andou;

        public bool NoAr { get { return NaMao || Y > 0 || Vy != 0; } }
        /// <summary>Clique.</summary>
        public abstract void Tocar();
        public abstract void Pegar();
        /// <summary>Solta com a velocidade do mouse: dá para jogar de leve.</summary>
        public virtual void Largar(double vx, double vy) { NaMao = false; Vx = Limitar(vx, -900, 900); Vy = Limitar(vy, -900, 900); if (Vy == 0) Vy = -1; }

        // ---------- iteradores: cada cena é uma pilha deles ----------
        protected static Stack<IEnumerator> Pilha(IEnumerator cena) { var p = new Stack<IEnumerator>(); p.Push(cena); return p; }
        protected static void Passo(Stack<IEnumerator> pilha)
        {
            while (pilha.Count > 0)
            {
                var atual = pilha.Peek();
                if (!atual.MoveNext()) { if (pilha.Count > 0 && pilha.Peek() == atual) pilha.Pop(); continue; }
                var dentro = atual.Current as IEnumerator;
                if (dentro == null) return;
                pilha.Push(dentro);
            }
        }
        protected static IEnumerator AoMesmoTempo(params IEnumerator[] partes)
        {
            var pilhas = partes.Select(Pilha).ToList();
            while (true) { foreach (var p in pilhas) Passo(p); if (pilhas.All(p => p.Count == 0)) yield break; yield return null; }
        }
        /// <summary>Repete "fundo" até "principal" terminar.</summary>
        protected static IEnumerator Enquanto(IEnumerator principal, Func<IEnumerator> fundo)
        {
            var a = Pilha(principal); var b = Pilha(fundo());
            while (true) { Passo(a); if (a.Count == 0) yield break; if (b.Count == 0) b = Pilha(fundo()); Passo(b); yield return null; }
        }
        protected IEnumerator Pausa(double s) { for (double p = 0; p < s; p += dt) yield return null; }
        protected static double Limitar(double v, double a, double b) { return Math.Max(a, Math.Min(Math.Max(a, b), v)); }
        protected double Sorteia(double a, double b) { return a + sorte.NextDouble() * (b - a); }

        // ---------- movimento ----------
        protected void Cair()
        {
            if (Vy == 0 && Y <= 0) { Y = 0; Vx = 0; return; }
            Vy -= 1500 * Escala * dt; Y += Vy * dt; X = Limitar(X + Vx * dt, Min + 40 * Escala, Max - 40 * Escala);
            if (Y <= 0) Y = Vx = Vy = 0;
        }
        protected void TrocarDeTela()
        {
            var agora = Mundo.Em(X); var antes = telaAtual; telaAtual = agora;
            Degrau = Math.Max(0, Degrau - 700 * Escala * dt);
            if (antes == null || antes == agora || NaMao || !Mundo.Vizinhas(antes, agora)) return;
            double desce = agora.Area.Bottom - antes.Area.Bottom;
            if (desce > 0) { Y += desce; if (Vy == 0) Vy = -1; }              // chão mais baixo: cai
            else if (Y > 0) Y = Math.Max(.01, Y + desce);
            else Degrau = -desce;                                          // chão mais alto: sobe
        }

        // ---------- balão e corações ----------
        protected void Dizer(string texto, double s) { Balao = texto; tempoBalao = s; }
        protected void Calar() { Balao = null; }
        protected void PassarOTempo()
        {
            if (Balao != null && (tempoBalao -= dt) <= 0) Balao = null;
            foreach (var p in Particulas) { p.T += dt; p.Y += p.V * dt; }
            Particulas.RemoveAll(p => p.T > p.Dura);
        }
        protected void Soltar(string nome, double dx, double y, double zoom = 1) { Particulas.Add(new Particula { Nome = nome, X = X + dx * Escala, Y = Y + y * Escala, V = Sorteia(28, 46) * Escala, Fase = Sorteia(0, 6), Zoom = zoom }); }

        // ---------- desenho ----------
        protected abstract void Pose(out string anim, out int q);
        /// <summary>A plaquinha some quando há um balão por perto, para não tapar a fala.</summary>
        protected abstract bool ComNome { get; }
        /// <summary>O que vai por cima do boneco: a lata de Monster, a bolinha na boca.</summary>
        protected virtual void Detalhes(Graphics g, string anim, int q, double x, double y) { }
        protected virtual string RetratoDosDetalhes { get { return ""; } }
        protected abstract bool Andando { get; }
        /// <summary>Precisa do relógio rápido? Parado ou dormindo, menos quadros por segundo já bastam.</summary>
        public int Ritmo { get { return NoAr || Degrau > 0 || Andando ? 31 : Particulas.Count > 0 ? 46 : 62; } }
        /// <summary>Resumo do que está desenhado: se não mudou, não é preciso desenhar de novo. Nulo = está sempre mudando.</summary>
        public string Retrato(double meia)
        {
            if (Particulas.Count > 0) return null;
            string anim; int q; Pose(out anim, out q); var tela = Mundo.Em(X);
            return anim + q + "|" + RetratoDosDetalhes + "|" + Dir + "|" + ComNome + "|" + Balao + (Balao == null ? "" : "|" + (int)Math.Min(meia, X - tela.Ini) + "|" + (int)Math.Min(meia, tela.Fim - X));
        }
        /// <summary>Desenha tudo. x = centro do boneco e y = os pés, dentro da janelinha.</summary>
        public void Desenhar(Graphics g, double x, double y)
        {
            string anim; int q; Pose(out anim, out q);
            double alto = y - Desenhos.Altura(anim) * Escala;
            Desenhos.Desenhar(g, anim, q, x, y, Dir, Escala); Detalhes(g, anim, q, x, y);
            if (ComNome) Desenhos.Nick(g, Nome, x, alto - 2 * Escala, Escala);
            foreach (var p in Particulas)
            {
                double px = x + p.X - X, py = y + Y - p.Y, f = p.T / p.Dura;
                if (p.NaTela) Desenhos.Desenhar(g, p.Nome, 0, px + 30 * Escala * f, py + 22 * Escala * f, 1, Escala * (.6 + 4.2 * f * f), Math.Min(1, (1 - f) * 3.5));
                else Desenhos.Desenhar(g, p.Nome, 0, px + Math.Sin(p.Fase + p.T * 3) * 6 * Escala, py, 1, Escala * p.Zoom * Math.Min(1, .3 + p.T * 4), Math.Min(1, (p.Dura - p.T) * 1.6));
            }
            var tela = Mundo.Em(X);
            if (Balao != null) Desenhos.Balao(g, Balao, x, alto - 2 * Escala, Escala, x + tela.Ini - X, x + tela.Fim - X);
        }
    }
}
