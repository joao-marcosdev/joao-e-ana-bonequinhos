using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace JoaoEAna
{
    class Boneco
    {
        public string Nome, Anim = "parado";
        public double X, Y, Vx, Vy, Andou, T;       // Y = altura acima do chão
        public int Dir = 1, Quadro;
        public bool NaMao;                          // sendo arrastado pelo mouse
    }
    class Particula { public string Nome; public double X, Y, V, T, Fase, Zoom; }

    /// <summary>
    /// O "diretor": decide o que os dois fazem. Não sabe nada de janelas, só de posições.
    /// Cada cena é um método iterador: "yield return null" espera o próximo quadro, e
    /// "yield return OutraCena()" só continua quando a outra cena termina.
    /// </summary>
    class Historia
    {
        public readonly Boneco Ele = new Boneco { Nome = "ele" }, Ela = new Boneco { Nome = "ela", T = 1.7 }, Par = new Boneco { Nome = "par" };
        public readonly List<Particula> Particulas = new List<Particula>();
        public bool Juntos { get; private set; }    // true = os dois são desenhados como um desenho só
        public double Escala = 1; double largura = 1920;
        /// <summary>Largura da tela. Se ela diminui, quem ficaria do lado de fora vem junto.</summary>
        public double Largura
        {
            get { return largura; }
            set
            {
                bool menor = value < largura; largura = value; if (!menor || CenaAtual == "chegando") return;
                double fim = value - 60 * Escala, sobra = Math.Max(0, Math.Max(Ele.X, Ela.X) - fim);
                Ele.X = Math.Max(30 * Escala, Ele.X - sobra); Ela.X = Math.Max(30 * Escala, Ela.X - sobra); Par.X = Math.Min(Par.X, fim);
            }
        }
        public bool MostrarNicks = true;
        public string CenaAtual = "chegando";

        const int Longe = 50;                       // distância entre os dois quando estão frente a frente
        readonly Random sorte;
        readonly Stack<IEnumerator> pilha = new Stack<IEnumerator>();
        readonly Dictionary<string, Func<IEnumerator>> cenas;
        string pedido;                              // cena pedida pelo menu
        double dt, ritmo = .9, esperaCoracao;
        int rindo;

        public Historia(int? semente = null)
        {
            sorte = semente.HasValue ? new Random(semente.Value) : new Random();
            cenas = new Dictionary<string, Func<IEnumerator>>
            {
                ["abraco"] = Abraco, ["flor"] = Flor, ["palhacada"] = Palhacada, ["maos"] = Maos, ["colo"] = Colo, ["sentar"] = Sentar,
                ["corrida"] = Corrida, ["costas"] = Costas, ["beijo"] = Beijo, ["frente"] = Frente, ["passeio"] = Passeio,
            };
        }
        public IEnumerable<string> Cenas { get { return cenas.Keys; } }

        // ---------- começo, pedidos e mouse ----------
        public void Comecar()
        {
            Ele.X = -50 * Escala; Ela.X = Largura + 50 * Escala; Ele.Y = Ela.Y = 0;
            Recomecar(Roteiro(true));
        }
        void Recomecar(IEnumerator cena) { pilha.Clear(); pilha.Push(cena); rindo = 0; }

        /// <summary>O menu pede uma cena: eles param o que estão fazendo, se encontram e fazem.</summary>
        public void Pedir(string nome)
        {
            if (!cenas.ContainsKey(nome) || Ele.NaMao || Ela.NaMao || Par.NaMao) return;
            if (Juntos) Soltar();
            pedido = nome; Recomecar(Roteiro(false));
        }
        public Boneco Pegar(Boneco quem)
        {
            pilha.Clear(); rindo = 0;
            if (quem == Par && !Juntos) quem = Ele;
            if (quem != Par && Juntos) quem = Par;
            quem.NaMao = true; quem.Vx = quem.Vy = 0;
            if (quem != Par) { Outro(quem).Anim = "parado"; quem.Anim = "corre"; }
            return quem;
        }
        /// <summary>Solta com a velocidade do mouse: dá para jogar de leve.</summary>
        public void Largar(Boneco quem, double vx, double vy)
        {
            quem.NaMao = false; quem.Vx = Limitar(vx, -900, 900); quem.Vy = Limitar(vy, -900, 900);
            if (quem.Vy == 0) quem.Vy = -1;
            Recomecar(DepoisDeCair(quem));
        }
        IEnumerator DepoisDeCair(Boneco quem)
        {
            while (quem.Vy != 0) yield return null;
            quem.Anim = quem == Par ? Par.Anim : "parado";
            if (quem == Par) { Coracoes(Par.X, 6); yield return Pausa(.5); Soltar(); }
            else { Outro(quem).Dir = Outro(quem).X < quem.X ? 1 : -1; yield return Pausa(.6); }
            yield return Roteiro(false);
        }
        Boneco Outro(Boneco b) { return b == Ele ? Ela : Ele; }

        // ---------- andamento ----------
        public void Avancar(double segundos)
        {
            dt = Math.Min(.06, segundos);
            Passo();
            foreach (var b in Juntos ? new[] { Par } : new[] { Ele, Ela }) if (!b.NaMao) Cair(b);
            Ele.T += dt; Ela.T += dt; Par.T += dt;
            SoltarCoracoes();
            foreach (var p in Particulas) { p.T += dt; p.Y += p.V * dt; }
            Particulas.RemoveAll(p => p.T >= 1.8);
        }
        void Passo()
        {
            while (pilha.Count > 0)
            {
                var atual = pilha.Peek();
                if (!atual.MoveNext()) { if (pilha.Count > 0 && pilha.Peek() == atual) pilha.Pop(); continue; }
                if (atual.Current is IEnumerator dentro) { pilha.Push(dentro); continue; }
                return;
            }
        }
        void Cair(Boneco b)
        {
            if (b.Vy == 0 && b.Y <= 0) { b.Y = 0; b.Vx = 0; return; }
            b.Vy -= 1500 * Escala * dt; b.Y += b.Vy * dt; b.X += b.Vx * dt;
            b.X = Limitar(b.X, 30 * Escala, Largura - 30 * Escala);
            if (b.Y <= 0) { b.Y = 0; b.Vx = b.Vy = 0; }
        }
        static double Limitar(double v, double a, double b) { return Math.Max(a, Math.Min(b, v)); }
        double Sorteia(double a, double b) { return a + sorte.NextDouble() * (b - a); }

        // ---------- peças das cenas ----------
        IEnumerator Pausa(double s) { for (double t = 0; t < s; t += dt) yield return null; }
        IEnumerator Ir(Boneco b, double destino, bool correndo = false)
        {
            while (true)
            {
                double alvo = Limitar(destino, 30 * Escala, Largura - 30 * Escala), falta = alvo - b.X;   // se a tela mudar, o destino vem junto
                if (Math.Abs(falta) <= 1.5) break;
                double v = (b == Par ? 48 : correndo ? 165 : 50) * Escala;
                b.Dir = Math.Sign(falta); b.Anim = correndo ? "corre" : b == Par ? "maos" : "anda";
                double passo = Math.Min(v * dt, Math.Abs(falta));
                b.X += b.Dir * passo; b.Andou += passo / Escala;
                yield return null;
            }
            if (b != Par) b.Anim = "parado";
        }
        /// <summary>Duas cenas ao mesmo tempo; termina quando as duas terminam.</summary>
        IEnumerator AoMesmoTempo(params IEnumerator[] partes)
        {
            var vivas = partes.Select(p => new Stack<IEnumerator>(new[] { p })).ToList();
            while (true)
            {
                foreach (var v in vivas)
                    while (v.Count > 0)
                    {
                        var c = v.Peek();
                        if (!c.MoveNext()) { v.Pop(); continue; }
                        if (c.Current is IEnumerator d) { v.Push(d); continue; }
                        break;
                    }
                vivas.RemoveAll(v => v.Count == 0);
                if (vivas.Count == 0) yield break;
                yield return null;
            }
        }
        int Lado { get { return Ele.X <= Ela.X ? 1 : -1; } }
        void Olhar() { Ele.Dir = Lado; Ela.Dir = -Ele.Dir; }
        IEnumerator Encontrar(bool correndo, bool noMeio = false)
        {
            double d = Longe / 2.0 * Escala, m;
            if (noMeio || Math.Abs(Ele.X - Ela.X) < 260 * Escala) m = (Ele.X + Ela.X) / 2;      // já estão perto: se encontram ali mesmo
            else m = Sorteia(Math.Max(Math.Min(Ele.X, Ela.X), 90 * Escala), Math.Min(Math.Max(Ele.X, Ela.X), Largura - 90 * Escala));
            m = Limitar(m, 90 * Escala, Largura - 90 * Escala);
            int lado = Lado;
            yield return AoMesmoTempo(Ir(Ele, m - lado * d, correndo), Ir(Ela, m + lado * d, correndo));
            Olhar(); yield return Pausa(.4);
        }
        void Juntar(string anim, int dir)
        {
            Par.X = (Ele.X + Ela.X) / 2; Par.Y = 0; Par.Vx = Par.Vy = 0; Par.Dir = dir; Par.Anim = anim; Par.Quadro = 0; Juntos = true;
        }
        void Soltar()
        {
            if (!Juntos) return;
            int lado = Lado; double d = Longe / 2.0 * Escala;
            Ele.X = Par.X - lado * d; Ela.X = Par.X + lado * d; Ele.Y = Ela.Y = Par.Y; Ele.Vx = Ela.Vx = Ele.Vy = Ela.Vy = 0;
            Ele.Anim = Ela.Anim = "parado"; Juntos = false; Olhar();
        }
        IEnumerator Quadros(double freq, params double[] pares)      // quadro, segundos, quadro, segundos...
        {
            for (int i = 0; i < pares.Length; i += 2) { Par.Quadro = (int)pares[i]; ritmo = freq; yield return Pausa(pares[i + 1]); }
        }

        // ---------- cenas ----------
        IEnumerator Roteiro(bool chegando)
        {
            yield return Encontrar(chegando || pedido != null || sorte.Next(2) == 0, pedido != null);      // se você pediu, eles vão correndo
            var ordem = new List<string> { "abraco", "flor", "palhacada", "maos", "colo", "sentar", "corrida", "costas", "beijo", "frente", "passeio" };
            if (!chegando) Embaralhar(ordem);
            while (true)
            {
                if (pedido != null) { var p = pedido; pedido = null; CenaAtual = p; yield return cenas[p](); }
                foreach (var nome in ordem) { CenaAtual = nome; yield return cenas[nome](); }
                Embaralhar(ordem);
            }
        }
        void Embaralhar(List<string> l) { for (int i = l.Count - 1; i > 0; i--) { int j = sorte.Next(i + 1); var t = l[i]; l[i] = l[j]; l[j] = t; } }

        IEnumerator Abraco()
        {
            Juntar("abraca", Lado); yield return Quadros(.9, 0, .35);
            yield return Quadros(.28, 1, .5, 2, .6, 1, .5, 3, .6, 1, .5, 2, .6, 1, .5, 3, .6, 1, .4);
            yield return Quadros(.9, 0, .3); Soltar(); yield return Pausa(.4);
        }
        IEnumerator Beijo()
        {
            Juntar("beija", Lado); yield return Quadros(.9, 0, .35);
            yield return Quadros(.14, 1, .45, 2, .5, 3, .7, 2, .5, 3, .8, 2, .4, 1, .4);
            yield return Quadros(.9, 0, .3); Soltar(); yield return Pausa(.4);
        }
        IEnumerator Flor()                          // ele oferece a rosa, ela pega, cheira e ganha um beijo
        {
            Juntar("flor", Lado); yield return Quadros(.9, 0, .7, 1, .8); yield return Quadros(.6, 2, .7);
            yield return Quadros(.22, 3, .7, 4, .6, 3, .7, 4, .6, 3, .6);
            Soltar(); yield return Beijo();
        }
        IEnumerator Palhacada()                     // um faz careta, o outro ri batendo palmas; depois trocam
        {
            int lado = Lado;
            foreach (var anim in new[] { "ele-graca", "ela-graca" })
            {
                Juntar(anim, lado); yield return Quadros(.8, 0, .45);
                rindo = anim == "ele-graca" ? 1 : -1;
                for (int i = 0; i < 5; i++) yield return Quadros(.3, 1, .17, 2, .17);
                for (int i = 0; i < 5; i++) yield return Quadros(.3, 3, .21, 4, .21);
                for (int i = 0; i < 4; i++) yield return Quadros(.3, 1, .15, 2, .15);
                rindo = 0; yield return Quadros(.8, 0, .4); Soltar();
            }
            yield return Abraco();
        }
        IEnumerator Maos()                          // passeio de mãos dadas: ele na frente, puxando ela
        {
            int dir = -Lado; double m = 80 * Escala, alvo = dir < 0 ? m : Largura - m;
            Juntar("maos", dir); ritmo = .45;
            if (Math.Abs(alvo - Par.X) < Largura * .3)     // pouco espaço desse lado: trocam de posição e vão para o outro
            {
                Par.Dir = -dir; var x = Ele.X; Ele.X = Ela.X; Ela.X = x; alvo = Largura - alvo;
            }
            yield return Ir(Par, Par.X + Math.Sign(alvo - Par.X) * Math.Min(420 * Escala, Math.Abs(alvo - Par.X)));
            Soltar(); yield return Pausa(.4);
        }
        IEnumerator Frente() { Juntar("frente", Lado); ritmo = .7; yield return Pausa(5); Soltar(); yield return Pausa(.3); }
        IEnumerator Costas() { Juntar("costas", Lado); ritmo = .8; yield return Pausa(5.5); Soltar(); yield return Pausa(.3); }
        IEnumerator Sentar()
        {
            Juntar("sentados", Lado);
            for (int i = 0; i < 28; i++) yield return i % 5 == 4 ? Quadros(.75, 3, .22) : Quadros(.75, new[] { 0, 1, 0, 2 }[i % 4], .5);
            Soltar(); yield return Pausa(.3);
        }
        IEnumerator Colo()                          // ele pega ela no colo e gira
        {
            Juntar("abraca", Lado); yield return Quadros(.4, 1, .5);
            Par.Anim = "gira"; yield return Quadros(.4, 0, .7);
            const int total = 20;                   // 5 voltas: começa devagar, acelera e freia
            for (int i = 0; i < total; i++)
            {
                double meio = Math.Abs(i / (total - 1.0) - .5) * 2;
                yield return Quadros(.13, 1 + i % 4, .085 + .1 * meio * meio);
            }
            yield return Quadros(.25, 0, .4, 5, .4, 0, .4, 5, .4);
            Par.Anim = "abraca"; yield return Quadros(.3, 1, .6); Soltar(); yield return Pausa(.3);
        }
        IEnumerator Corrida()                       // ela foge correndo, ele vai atrás e abraça
        {
            double dist = Math.Min(Largura * .6, 700 * Escala);
            int lado = Ela.X > Largura / 2 ? -1 : 1;
            double alvo = Limitar(Ela.X + lado * dist, 95 * Escala, Largura - 95 * Escala);
            yield return AoMesmoTempo(Ir(Ela, alvo, true), Atras(alvo - lado * Longe * Escala));
            Olhar(); yield return Pausa(.25); yield return Abraco();
        }
        IEnumerator Atras(double alvo) { yield return Pausa(.45); yield return Ir(Ele, alvo, true); }
        IEnumerator Passeio()                       // cada um dá uma voltinha e depois se encontram
        {
            double m = (Ele.X + Ela.X) / 2, d = 260 * Escala; int lado = Lado;
            yield return AoMesmoTempo(Ir(Ele, m - lado * Sorteia(.5, 1) * d), Ir(Ela, m + lado * Sorteia(.5, 1) * d));
            yield return Pausa(1.2); yield return Encontrar(sorte.Next(2) == 0);
        }

        // ---------- corações ----------
        public void Coracoes(double x, int quantos) { for (int i = 0; i < quantos; i++) Coracao(x + Sorteia(-26, 26) * Escala, (Juntos ? Par.Y : 0) + Sorteia(108, 140) * Escala); }
        void Coracao(double x, double y)
        {
            Particulas.Add(new Particula { Nome = "coracao", X = x, Y = y, V = Sorteia(32, 58) * Escala, Fase = Sorteia(0, 6), Zoom = sorte.NextDouble() < .4 ? 1.2 : .75 });
        }
        void SoltarCoracoes()
        {
            bool perto = Juntos || (Math.Abs(Ele.X - Ela.X) < 70 * Escala && Math.Abs(Ele.Y - Ela.Y) < 60 * Escala);
            if (!Juntos) ritmo = .9;
            if (!perto || (esperaCoracao -= dt) > 0) return;
            esperaCoracao = ritmo * Sorteia(.7, 1.3);
            double x = Juntos ? Par.X : (Ele.X + Ela.X) / 2, y = Juntos ? Par.Y : Math.Max(Ele.Y, Ela.Y);
            if (rindo != 0 && sorte.NextDouble() < .6)     // "HA" em cima de quem está rindo
                Particulas.Add(new Particula { Nome = "ha", X = x + (rindo * Par.Dir * 28 + Sorteia(-9, 9)) * Escala, Y = y + 128 * Escala, V = Sorteia(30, 48) * Escala, Fase = Sorteia(0, 6), Zoom = 1 });
            else Coracao(x + Sorteia(-22, 22) * Escala, y + 124 * Escala);
        }

        // ---------- desenho ----------
        static readonly Dictionary<string, double[]> lugares = new Dictionary<string, double[]>     // onde fica cada nick: ele, ela, quanto desce
        {
            ["maos"] = new double[] { 18, -18, 0 }, ["abraca"] = new double[] { -16, 16, 0 }, ["beija"] = new double[] { -18, 18, 0 }, ["flor"] = new double[] { -25, 25, 0 },
            ["ele-graca"] = new double[] { -28, 28, 0 }, ["ela-graca"] = new double[] { -28, 28, 0 }, ["sentados"] = new double[] { -18, 20, 17 },
            ["frente"] = new double[] { -25, 24, 0 }, ["costas"] = new double[] { -25, 24, 0 }, ["gira"] = new double[] { -14, 14, 0 },
        };
        /// <summary>Desenha um boneco (ou o casal) em g. (ox, chao) = onde ficam X = 0 e o chão dentro dessa imagem.</summary>
        public void Desenhar(Graphics g, Boneco b, double ox, double chao, bool particulas)
        {
            double e = Escala, x = b.X + ox, y = chao - b.Y;
            if (b == Par)
            {
                int q = b.Anim == "maos" ? (int)(b.Andou / 6.2) : b.Anim == "frente" ? (b.T % 3 > 2.8 ? 1 : 0) : b.Anim == "costas" ? 0 : b.Quadro;
                Desenhos.Desenhar(g, b.Anim, q, x, y, b.Dir, e);
            }
            else if (b.NaMao || b.Vy != 0) Desenhos.Desenhar(g, b.Nome + "-corre", b.NaMao ? (int)(b.T / .12) : 2, x, y, b.Dir, e);
            else if (b.Anim == "parado") Desenhos.Desenhar(g, b.Nome + "-parado", b.T % 3.4 > 3.25 ? 2 : (int)(b.T / .6) % 2, x, y, b.Dir, e);
            else Desenhos.Desenhar(g, b.Nome + "-" + b.Anim, (int)(b.Andou / (b.Anim == "corre" ? 12 : 6.2)), x, y, b.Dir, e);
            if (particulas)
                foreach (var p in Particulas)
                    Desenhos.Desenhar(g, p.Nome, 0, p.X + ox + Math.Sin(p.Fase + p.T * 3) * 7 * e, chao - p.Y, 1, e * p.Zoom * Math.Min(1, .3 + p.T * 4), (1.8 - p.T) * 1.6);
            if (MostrarNicks) DesenharNicks(g, b, ox, chao);
        }
        void DesenharNicks(Graphics g, Boneco b, double ox, double chao)
        {
            const string nomeEle = "João", nomeEla = "Ana";
            double e = Escala, xEle = Ele.X, xEla = Ela.X, yEle = Ele.Y, yEla = Ela.Y;
            if (Juntos) { var l = lugares[Par.Anim]; xEle = Par.X + l[0] * Par.Dir * e; xEla = Par.X + l[1] * Par.Dir * e; yEle = yEla = Par.Y - l[2] * e; }
            double livre = (Desenhos.LarguraDoNick(nomeEle, e) + Desenhos.LarguraDoNick(nomeEla, e)) / 2.0 + 4 * e, d = xEla - xEle;
            if (Math.Abs(d) < livre && Math.Abs(yEle - yEla) < 24 * e)      // perto demais: as placas se afastam
            {
                double empurra = (livre - Math.Abs(d)) / 2; int s = d < 0 ? -1 : 1; xEle -= s * empurra; xEla += s * empurra;
            }
            if (b != Ela) Desenhos.Nick(g, nomeEle, xEle + ox, chao - yEle - 111 * e, e);
            if (b != Ele) Desenhos.Nick(g, nomeEla, xEla + ox, chao - yEla - 111 * e, e);
        }
    }
}
