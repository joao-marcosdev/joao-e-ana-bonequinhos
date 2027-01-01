using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace JoaoEAna
{
    class Particula { public string Nome; public double X, Y, V, T, Fase, Zoom = 1, Dura = 1.8; public bool NaTela; }

    /// <summary>
    /// O que os dois têm em comum: andar, cair, falar, soltar corações e sortear a próxima cena. Não sabe nada de janelas nem de horas, só de posições.
    /// As cenas de cada um ficam em Joao.cs e Ana.cs. Cada cena é um método iterador: "yield return null" espera o próximo quadro, e
    /// "yield return OutraCena()" só continua quando a outra cena termina.
    /// </summary>
    abstract partial class Vida
    {
        // posição e desenho. Y = altura acima do chão
        public double X, Y, Vx, Vy; public int Dir = 1, Quadro, Sabor; public string Anim = "parado"; public bool NaMao;
        public const int Sabores = 15;
        public double Escala = 1; public bool MostrarNome = true;
        public abstract string Nome { get; }
        /// <summary>As cenas que aparecem no menu, na ordem: texto do menu e nome da cena.</summary>
        public abstract string[,] Menu { get; }
        public virtual bool TemLembretes { get { return false; } }
        public readonly List<Particula> Particulas = new List<Particula>();
        public string CenaAtual = "chegando", Balao;

        protected readonly Random sorte; readonly Stack<IEnumerator> pilha = new Stack<IEnumerator>();
        protected readonly Dictionary<string, Func<IEnumerator>> cenas = new Dictionary<string, Func<IEnumerator>>();
        protected double dt; double t, andou, tempoBalao; bool entreCenas;

        protected Vida(int? semente)
        {
            sorte = semente.HasValue ? new Random(semente.Value) : new Random();
            cenas["passeio"] = Passeio;
        }
        public IEnumerable<string> Cenas { get { return cenas.Keys; } }

        // ---------- começo, pedidos e mouse ----------
        public void Comecar() { X = Min - 50 * Escala; telaAtual = Mundo.Em(X); Recomecar(Chegada()); }
        protected void Recomecar(IEnumerator cena) { Sair(); pilha.Clear(); pilha.Push(cena); }
        /// <summary>O que faz assim que chega.</summary>
        protected abstract IEnumerator Oi();
        IEnumerator Chegada() { yield return Ir(telaAtual.Ini + Sorteia(.25, .75) * telaAtual.Area.Width, true); yield return Oi(); yield return Roteiro(null); }

        protected bool NoAr { get { return NaMao || Y > 0 || Vy != 0; } }
        public virtual void Pedir(string nome)
        {
            if (!cenas.ContainsKey(nome) || NoAr) return;
            Calar(); Recomecar(Roteiro(nome));
        }
        /// <summary>Clique nele ou nela.</summary>
        public abstract void Tocar();
        public virtual void Pegar() { Sair(); pilha.Clear(); Calar(); NaMao = true; Vx = Vy = 0; Anim = "corre"; }
        /// <summary>Solta com a velocidade do mouse: dá para jogar de leve.</summary>
        public void Largar(double vx, double vy)
        {
            NaMao = false; Vx = Limitar(vx, -900, 900); Vy = Limitar(vy, -900, 900); if (Vy == 0) Vy = -1;
            Recomecar(DepoisDeCair());
        }
        IEnumerator DepoisDeCair() { while (Vy != 0) yield return null; Anim = "frente"; yield return Pausa(.7); yield return Roteiro(null); }

        // ---------- a cada quadro ----------
        public void Avancar(double segundos)
        {
            segundos = Math.Min(.3, segundos);                       // com o relógio mais lento (parado, dormindo), divide em passos pequenos
            int n = (int)Math.Ceiling(segundos / .06); for (int i = 0; i < n; i++) UmPasso(segundos / n);
        }
        protected virtual void UmPasso(double segundos)
        {
            dt = segundos; t += dt;
            ConferirPar();
            Passo();
            if (!NaMao) Cair();
            X = Limitar(X, Min - 60 * Escala, Max + 60 * Escala);
            TrocarDeTela();
            if (Balao != null && (tempoBalao -= dt) <= 0) Balao = null;
            foreach (var p in Particulas) { p.T += dt; p.Y += p.V * dt; }
            Particulas.RemoveAll(p => p.T > p.Dura);
        }
        void Passo()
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
        void Cair()
        {
            if (Vy == 0 && Y <= 0) { Y = 0; Vx = 0; return; }
            Vy -= 1500 * Escala * dt; Y += Vy * dt; X = Limitar(X + Vx * dt, Min + 40 * Escala, Max - 40 * Escala);
            if (Y <= 0) Y = Vx = Vy = 0;
        }
        protected static double Limitar(double v, double a, double b) { return Math.Max(a, Math.Min(Math.Max(a, b), v)); }
        protected double Sorteia(double a, double b) { return a + sorte.NextDouble() * (b - a); }

        // ---------- peças das cenas ----------
        protected IEnumerator Pausa(double s) { for (double p = 0; p < s; p += dt) yield return null; }
        protected IEnumerator Ir(double destino, bool correndo)
        {
            double v = (correndo ? 165 : 50) * Escala;
            while (true)
            {
                double falta = Limitar(destino, Min + 45 * Escala, Max - 45 * Escala) - X;       // se a tela mudar de tamanho, o destino vem junto
                if (Math.Abs(falta) <= 1.5) break;
                Dir = Math.Sign(falta); Anim = correndo ? "corre" : "anda";
                double passo = Math.Min(v * dt, Math.Abs(falta)); X += Dir * passo; andou += passo / Escala; yield return null;
            }
            Anim = "frente"; Dir = 1;
        }
        static readonly string[] DeLado = { "gameboy", "dorme", "bocejo", "sono", "perdao" };
        /// <summary>Uma sequência de quadros: número do quadro e quanto tempo ele fica.</summary>
        protected IEnumerator Quadros(string anim, params double[] pares)
        {
            Anim = anim; if (!DeLado.Contains(anim)) Dir = 1;       // de frente, nunca espelhado
            for (int i = 0; i < pares.Length; i += 2) { Quadro = (int)pares[i]; yield return Pausa(pares[i + 1]); }
        }
        protected void Dizer(string texto, double s) { Balao = texto; tempoBalao = s; }
        protected void Calar() { Balao = null; }
        public void Coracoes(int n) { for (int i = 0; i < n; i++) Soltar("coracao", Sorteia(-26, 26), Sorteia(100, 130), sorte.NextDouble() < .4 ? 1.2 : .75); }
        protected void Soltar(string nome, double dx, double y, double zoom = 1) { Particulas.Add(new Particula { Nome = nome, X = X + dx * Escala, Y = Y + y * Escala, V = Sorteia(28, 46) * Escala, Fase = Sorteia(0, 6), Zoom = zoom }); }

        // ---------- cenas ----------
        protected IEnumerator Roteiro(string pedida)
        {
            if (pedida != null) { CenaAtual = pedida; yield return cenas[pedida](); }
            string anterior = pedida;
            while (true)
                foreach (var nome in cenas.Keys.OrderBy(c => sorte.Next()).ToList())
                {
                    if (nome == anterior || nome == "fala") continue;       // a declaração tem hora certa, não entra no sorteio
                    anterior = nome;
                    if (nome != "passeio" && sorte.Next(2) == 0) { CenaAtual = "passeio"; yield return Passeio(); }
                    CenaAtual = nome; yield return cenas[nome](); Anim = "frente"; Dir = 1;
                    entreCenas = true; yield return Pausa(Sorteia(1, 3)); yield return EntreCenas(); entreCenas = false;
                }
        }
        protected IEnumerator Passeio() { double x = Sorteia(Min, Max); yield return Ir(x, sorte.Next(4) == 0 || Math.Abs(x - X) > 900 * Escala); yield return Pausa(Sorteia(.8, 2)); }
        // ---------- desenho ----------
        void Pose(out string anim, out int q)
        {
            anim = Anim; q = Quadro;
            if (NaMao || Y > 30 * Escala) { anim = "corre"; q = NaMao ? (int)(t / .12) : 2; }
            else if (anim == "anda" || anim == "corre") q = (int)(andou / (anim == "corre" ? 12 : 6.2));
            else if (anim == "frente" || anim == "parado") q = t % 3.4 > 3.25 ? 1 : 0;
        }
        /// <summary>A plaquinha some quando há um balão por perto, para não tapar a fala.</summary>
        bool ComNome { get { return MostrarNome && Balao == null && Anim != "roda" && !(aceito && Outro.Falando); } }
        /// <summary>Precisa do relógio rápido? Parado ou dormindo, menos quadros por segundo já bastam.</summary>
        public int Ritmo { get { return NoAr || Degrau > 0 || Anim == "roda" || Anim == "anda" || Anim == "corre" ? 31 : Particulas.Count > 0 ? 46 : 62; } }
        /// <summary>Resumo do que está desenhado: se não mudou, não é preciso desenhar de novo. Nulo = está sempre mudando.</summary>
        public string Retrato(double meia)
        {
            if (Particulas.Count > 0) return null;
            string anim; int q; Pose(out anim, out q); var tela = Mundo.Em(X);
            return anim + q + "|" + Sabor + "|" + Dir + "|" + ComNome + "|" + Balao + (Balao == null ? "" : "|" + (int)Math.Min(meia, X - tela.Ini) + "|" + (int)Math.Min(meia, tela.Fim - X));
        }
        /// <summary>Desenha tudo. x = centro do boneco e y = os pés, dentro da janelinha.</summary>
        public void Desenhar(Graphics g, double x, double y)
        {
            string anim; int q; Pose(out anim, out q);
            double alto = y - Desenhos.Altura(anim) * Escala;
            Desenhos.Desenhar(g, anim, q, x, y, Dir, Escala);
            if (Desenhos.Existe(anim + "-sabor")) Desenhos.Desenhar(g, anim + "-sabor", q * Sabores + Sabor, x, y, Dir, Escala);      // a lata de Monster do sabor sorteado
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
