using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace JoaoEAna
{
    class Boneco
    {
        public string Nome, Anim = "parado", Fala;
        public double X, Y, Vx, Vy, Andou, T, FalaT;       // X = posição no corredor de monitores; Y = altura acima do chão
        public Tela Onde; public double Degrau;            // monitor em que está; quanto falta subir quando o do lado tem o chão mais alto
        public int Dir = 1, Quadro, Sabor, Plano;          // Plano: na roda, -1 = passa por trás
        public bool ComBola;                               // o Gucci com a bolinha na boca
        public bool NaMao;                                 // sendo arrastado pelo mouse
    }
    class Particula { public string Nome; public double X, Y, V, T, Fase, Zoom = 1, Dura = 1.8; public bool NaTela; public Boneco De; }      // De = quem soltou

    /// <summary>
    /// O "diretor": decide o que os dois fazem. Não sabe nada de janelas, só de posições.
    /// Cada cena é um método iterador: "yield return null" espera o próximo quadro, e
    /// "yield return OutraCena()" só continua quando a outra cena termina.
    /// As cenas ficam em Cenas.cs.
    /// </summary>
    partial class Historia
    {
        public readonly Boneco Ele = new Boneco { Nome = "ele" }, Ela = new Boneco { Nome = "ela", T = 1.7 }, Par = new Boneco { Nome = "par" };
        public readonly List<Particula> Particulas = new List<Particula>();
        public bool Juntos { get; private set; }    // true = os dois são desenhados como um desenho só
        public const int LarguraBase = 340, AlturaBase = 270, LarguraCao = 170, AlturaCao = 185, Margem = 8;      // tamanho de cada janelinha, antes da escala
        public Mundo Mundo = Mundo.Simples(1920); public double Escala = 1;
        public double Largura { get { return Mundo.Largura; } set { Mundo = Mundo.Simples(value); } }
        public bool MostrarNicks = true;
        public string CenaAtual = "chegando";

        readonly Random sorte;
        readonly Stack<IEnumerator> pilha = new Stack<IEnumerator>();
        double dt, ritmo = .9, esperaCoracao, meio;
        int rindo;

        // ---------- começo, pedidos e mouse ----------
        public void Comecar()
        {
            Ele.X = -50 * Escala; Ela.X = Largura + 50 * Escala; Ele.Y = Ela.Y = 0;
            Recomecar(Roteiro(null, true)); ComecarCao();
        }
        void Recomecar(IEnumerator cena) { pilha.Clear(); pilha.Push(cena); }
        /// <summary>A cena foi interrompida ou acabou: nada dela pode sobrar.</summary>
        void Limpar() { rindo = 0; Cao.ComBola = false; if (bola != null) Particulas.Remove(bola); if (caoNaCena) VoltarAoNormal(); foreach (var b in new[] { Ele, Ela }) { b.Anim = "parado"; b.Fala = null; b.Plano = 0; } }

        /// <summary>O menu pede uma cena: eles param o que estão fazendo, se encontram e fazem.</summary>
        public void Pedir(string nome)
        {
            if (!cenas.ContainsKey(nome) || Ele.NaMao || Ela.NaMao || Par.NaMao) return;
            if (CenasDoGucci.Contains(nome) && !ComGucci) return;
            Limpar(); Soltar(); Recomecar(Roteiro(nome, false));
        }
        /// <summary>Clicaram neles: corações e um beijo.</summary>
        public void Carinho(Boneco quem) { if (quem == Cao) { CarinhoNoCao(); return; } Festa(quem, 6); Pedir("beijo"); }
        public Boneco Pegar(Boneco quem)
        {
            if (quem == Cao)                         // só ele sai do chão: o casal continua, a não ser que a cena seja com ele
            {
                if (caoNaCena) { Limpar(); Soltar(); Recomecar(Roteiro(null, false)); }
                Cao.NaMao = true; Cao.Vx = Cao.Vy = 0; Cao.Fala = null; return Cao;
            }
            pilha.Clear(); Limpar();
            if (quem == Par && !Juntos) quem = Ele;
            if (quem != Par && Juntos) quem = Par;
            quem.NaMao = true; quem.Vx = quem.Vy = 0;
            if (quem != Par) quem.Anim = "corre";
            return quem;
        }
        /// <summary>Solta com a velocidade do mouse: dá para jogar de leve.</summary>
        public void Largar(Boneco quem, double vx, double vy)
        {
            quem.NaMao = false; quem.Vx = Limitar(vx, -900, 900); quem.Vy = Limitar(vy, -900, 900);
            if (quem.Vy == 0) quem.Vy = -1;
            if (quem == Cao) { pilhaCao.Clear(); pilhaCao.Push(VidaDoCao()); pilhaCao.Push(Sentado(.8, 3)); return; }
            Recomecar(DepoisDeCair(quem));
        }
        IEnumerator DepoisDeCair(Boneco quem)
        {
            double queda = quem.Y; while (NoAr) { queda = Math.Max(queda, quem.Y); yield return null; }
            if (quem == Par) { Festa(Par, 6); yield return Pausa(.5); Soltar(); }
            else
            {
                var o = quem == Ele ? Ela : Ele; quem.Anim = "parado"; o.Dir = o.X < quem.X ? 1 : -1; yield return Pausa(.6);
                if (queda > 90 * Escala)            // caiu de longe: o outro vai correndo ver se está tudo bem
                {
                    CenaAtual = "queda"; quem.Anim = "frente";
                    for (int i = 0; i < 4 && Math.Abs(Math.Abs(o.X - quem.X) - 84 * Escala) > 6 * Escala; i++)      // repete se a tela ou o tamanho mudar no caminho
                    {
                        int lado = o.X < quem.X ? -1 : 1; double alvo = quem.X + lado * 84 * Escala;
                        yield return Ir(o, NaTela(alvo, 30) == alvo && Mundo.Em(alvo) == Mundo.Em(quem.X) ? alvo : quem.X - lado * 84 * Escala, true);      // sem espaço na borda: para do outro lado
                    }
                    DeFrente();
                    Dizer(o, "você tá bem?", 1.8); yield return Pausa(1.8); Dizer(quem, "estou sim!", 1.6); yield return quem == Ele ? Falando(2) : Pulinhos(4);
                    Calar(); yield return Pertinho(); yield return Abraco();
                }
            }
            yield return Roteiro(null, false);
        }
        bool NoAr { get { return new[] { Ele, Ela, Par }.Any(b => b.NaMao || b.Y > 0 || b.Vy != 0); } }

        /// <summary>O tamanho mudou, ou a largura de um monitor só.</summary>
        public void Redimensionar(double largura, double escala) { MudarMundo(largura == Largura ? Mundo : Mundo.Simples(largura), escala); }

        // ---------- andamento ----------
        public void Avancar(double segundos)
        {
            dt = Math.Min(.06, segundos); semCarinho += dt;
            Passo(pilha);
            foreach (var b in Juntos ? new[] { Par } : new[] { Ele, Ela }) { if (!b.NaMao) Cair(b); TrocarDeTela(b); }
            AvancarCao();
            foreach (var b in new[] { Ele, Ela, Par }) { b.T += dt; if (b.Fala != null && (b.FalaT -= dt) <= 0) b.Fala = null; }
            SoltarCoracoes();
            foreach (var p in Particulas) { p.T += dt; p.Y += p.V * dt; }
            Particulas.RemoveAll(p => p.T >= p.Dura);
        }
        void Passo(Stack<IEnumerator> pilha)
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
            b.Vy -= 1500 * Escala * dt; b.Y += b.Vy * dt; b.X = Dentro(b.X + b.Vx * dt, b == Par ? 60 : 30);      // o casal ocupa mais espaço na borda
            if (b.Y <= 0) { b.Y = 0; b.Vx = b.Vy = 0; }
        }
        static double Limitar(double v, double a, double b) { return Math.Max(a, Math.Min(Math.Max(a, b), v)); }
        double Dentro(double x, double margem) { return Limitar(x, margem * Escala, Largura - margem * Escala); }
        double Sorteia(double a, double b) { return a + sorte.NextDouble() * (b - a); }

        // ---------- peças das cenas ----------
        IEnumerator Pausa(double s) { for (double t = 0; t < s; t += dt) yield return null; }
        IEnumerator Ir(Boneco b, double destino, bool correndo = false)
        {
            while (true)
            {
                double falta = Dentro(destino, 30) - b.X;   // se a tela mudar, o destino vem junto
                if (b != Par && Mundo.Telas.Count > 1 && Math.Abs(falta) > 900 * Escala) correndo = true;      // até o outro monitor é longe
                if (Math.Abs(falta) <= 1.5) break;
                double v = (b == Par ? 48 : correndo ? 165 : 50) * Escala;
                b.Dir = Math.Sign(falta); b.Anim = b == Par ? "maos" : correndo ? "corre" : "anda";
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
            double d = 25 * Escala, m = NaTela(noMeio || Math.Abs(Ele.X - Ela.X) < 260 * Escala ? (Ele.X + Ela.X) / 2 : Sorteia(Math.Min(Ele.X, Ela.X), Math.Max(Ele.X, Ela.X)), 90);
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
            int lado = Lado; double d = 25 * Escala; Par.X = Dentro(Par.X, 60);
            Ele.X = Par.X - lado * d; Ela.X = Par.X + lado * d; Ele.Y = Ela.Y = Par.Y; Ele.Vx = Ela.Vx = Ele.Vy = Ela.Vy = 0;
            Par.Y = Par.Vx = Par.Vy = 0;            // quem cai agora são os dois, não mais o casal
            Ele.Anim = Ela.Anim = "parado"; Juntos = false; Olhar();
        }
        /// <summary>Quadros do desenho do casal: quadro, segundos, quadro, segundos...</summary>
        IEnumerator Quadros(double freq, params double[] pares)
        {
            for (int i = 0; i < pares.Length; i += 2) { Par.Quadro = (int)pares[i]; ritmo = freq; yield return Pausa(pares[i + 1]); }
        }

        // ---------- peças das cenas em que cada um tem o seu desenho ----------
        void Dizer(Boneco b, string texto, double s) { Calar(); b.Fala = texto; b.FalaT = s; }
        void Calar() { Ele.Fala = Ela.Fala = null; }
        void DeFrente() { foreach (var b in new[] { Ele, Ela }) { b.Anim = "frente"; b.Dir = 1; } }
        IEnumerator Pertinho() { for (int i = 0; i < 4 && (Math.Abs(Math.Abs(Ele.X - Ela.X) - 50 * Escala) > 4 * Escala || Math.Abs(NaTela((Ele.X + Ela.X) / 2, 60) - (Ele.X + Ela.X) / 2) > 1); i++) yield return Encontrar(false, true); }
        /// <summary>Ele à esquerda, ela à direita, de frente para quem está vendo.</summary>
        IEnumerator Posicionar(double dist)
        {
            for (int i = 0; i < 4 && (i == 0 || Math.Abs(Ela.X - Ele.X - dist * Escala) > 4 * Escala); i++)      // repete se a tela ou o tamanho mudar no caminho
            {
                double m = NaTela((Ele.X + Ela.X) / 2, dist / 2 + 65), a = m - dist / 2 * Escala, b = m + dist / 2 * Escala;
                yield return AoMesmoTempo(Ir(Ele, a, Math.Abs(a - Ele.X) > 150 * Escala), Ir(Ela, b, Math.Abs(b - Ela.X) > 150 * Escala));
            }
            DeFrente();
        }
        static readonly string[] DeLado = { "gameboy", "dorme", "bocejo", "sono", "perdao" };      // as outras são de frente e nunca espelhadas
        IEnumerator Anima(Boneco b, string anim, params double[] pares)
        {
            b.Anim = anim; if (!DeLado.Contains(anim)) b.Dir = 1;
            for (int i = 0; i < pares.Length; i += 2) { b.Quadro = (int)pares[i]; yield return Pausa(pares[i + 1]); }
        }
        IEnumerator Vezes(int n, Boneco b, string anim, params double[] pares) { for (int i = 0; i < n; i++) yield return Anima(b, anim, pares); }
        IEnumerator Falando(int n) { return Vezes(n, Ele, "fala", 1, .18, 0, .18, 2, .16, 0, .16); }
        IEnumerator Pulinhos(int n) { return Vezes(n, Ela, "feliz", 0, .17, 1, .17); }
        IEnumerator Rindo(int n) { return Vezes(n, Ela, "ri", 0, .11, 1, .11, 2, .11, 3, .11); }
        /// <summary>Os dois ao mesmo tempo; quem acaba antes espera de frente.</summary>
        IEnumerator Cada(IEnumerator dele, IEnumerator dela) { return AoMesmoTempo(Ate(Ele, dele), Ate(Ela, dela)); }
        IEnumerator Ate(Boneco b, IEnumerator cena) { yield return cena; b.Anim = "frente"; b.Dir = 1; }

        // ---------- corações, notas e outras coisinhas que sobem ----------
        Particula SoltarUm(Boneco b, string nome, double dx, double y, double zoom = 1)
        {
            var p = new Particula { Nome = nome, X = b.X + dx * Escala, Y = b.Y + y * Escala, V = Sorteia(28, 46) * Escala, Fase = Sorteia(0, 6), Zoom = zoom, De = b }; Particulas.Add(p); return p;
        }
        void Festa(Boneco b, int n) { for (int i = 0; i < n; i++) SoltarUm(b, "coracao", Sorteia(-26, 26), Sorteia(100, 130), sorte.NextDouble() < .4 ? 1.2 : .75); }
        void Brilhar(int n) { for (int i = 0; i < n; i++) SoltarUm(Ela, "brilho", Sorteia(-38, 38), Sorteia(55, 105), Sorteia(.7, 1.2)); }
        void Raivinha() { SoltarUm(Ela, "raivinha", Sorteia(34, 46), Sorteia(76, 96)); }
        void Gota() { var p = SoltarUm(Ele, "gota", 20, 62, .7); p.V = -38 * Escala; p.Dura = 1; }
        void Coracao(double x, double y)
        {
            Particulas.Add(new Particula { Nome = "coracao", X = x, Y = y, V = Sorteia(32, 58) * Escala, Fase = Sorteia(0, 6), Zoom = sorte.NextDouble() < .4 ? 1.2 : .75 });
        }
        void SoltarCoracoes()
        {
            if (!Juntos) ritmo = .9;
            if (!Juntos && Ele.Anim != "parado" && Ele.Anim != "anda" && Ele.Anim != "corre") return;      // as outras cenas soltam os seus na hora certa
            bool perto = Juntos || (Math.Abs(Ele.X - Ela.X) < 70 * Escala && Math.Abs(Ele.Y - Ela.Y) < 60 * Escala);
            if (!perto || (esperaCoracao -= dt) > 0) return;
            esperaCoracao = ritmo * Sorteia(.7, 1.3);
            double x = Juntos ? Par.X : (Ele.X + Ela.X) / 2, y = Juntos ? Par.Y : Math.Max(Ele.Y, Ela.Y);
            if (rindo != 0 && sorte.NextDouble() < .6)     // "HA" em cima de quem está rindo
                Particulas.Add(new Particula { Nome = "ha", X = x + (rindo * Par.Dir * 28 + Sorteia(-9, 9)) * Escala, Y = y + 128 * Escala, V = Sorteia(30, 48) * Escala, Fase = Sorteia(0, 6) });
            else Coracao(x + Sorteia(-22, 22) * Escala, y + 124 * Escala);
        }

        // ---------- desenho ----------
        static readonly Dictionary<string, double[]> lugares = new Dictionary<string, double[]>     // onde fica cada nick: ele, ela, quanto desce
        {
            ["maos"] = new double[] { 18, -18, 0 }, ["abraca"] = new double[] { -16, 16, 0 }, ["beija"] = new double[] { -18, 18, 0 }, ["flor"] = new double[] { -25, 25, 0 },
            ["ele-graca"] = new double[] { -28, 28, 0 }, ["ela-graca"] = new double[] { -28, 28, 0 }, ["sentados"] = new double[] { -18, 20, 17 },
            ["frente"] = new double[] { -25, 24, 0 }, ["costas"] = new double[] { -25, 24, 0 }, ["gira"] = new double[] { -14, 14, 0 },
        };
        /// <summary>Girando de mãos dadas: um passa na frente do outro, então os dois vão na mesma janela.</summary>
        public bool Rodando { get { return !Juntos && Ele.Anim == "roda" && Ela.Anim == "roda"; } }
        /// <summary>Qual desenho, e qual quadro dele.</summary>
        public void Pose(Boneco b, out string nome, out int q)
        {
            if (b == Cao) { nome = "gucci-" + (b.NaMao || b.Y > 30 * Escala && b.Anim != "feliz" ? "corre" : b.Anim); q = nome == "gucci-corre" ? (b.NaMao ? (int)(b.T / .1) : (int)(b.Andou / 13)) : nome == "gucci-anda" ? (int)(b.Andou / 7) : b.Quadro; return; }
            if (b == Par) { nome = b.Anim; q = b.Anim == "maos" ? (int)(b.Andou / 6.2) : b.Anim == "frente" ? (b.T % 3 > 2.8 ? 1 : 0) : b.Anim == "costas" ? 0 : b.Quadro; return; }
            nome = b.Nome + "-" + b.Anim; q = b.Quadro;
            if (b.NaMao || b.Y > 30 * Escala) { nome = b.Nome + "-corre"; q = b.NaMao ? (int)(b.T / .12) : 2; }
            else if (b.Anim == "parado") q = b.T % 3.4 > 3.25 ? 2 : (int)(b.T / .6) % 2;
            else if (b.Anim == "frente") q = b.T % 3.4 > 3.25 ? 1 : 0;
            else if (b.Anim == "anda" || b.Anim == "corre") q = (int)(b.Andou / (b.Anim == "corre" ? 12 : 6.2));
        }
        /// <summary>Desenha quem está nessa janela. (ox, chao) = onde ficam X = 0 e o chão dentro dessa imagem.</summary>
        public void Desenhar(Graphics g, double ox, double chao, params Boneco[] quem)
        {
            double e = Escala; string nome; int q; double cx = quem.Average(b => b.X), cy = quem[0].Y; bool cao = quem[0] == Cao;
            if (cao) DesenharCao(g, ox, chao); else foreach (var b in quem)
            {
                Pose(b, out nome, out q); Desenhos.Desenhar(g, nome, q, b.X + ox, chao - b.Y, b.Dir, e);
                if (Desenhos.Existe(nome + "-sabor")) Desenhos.Desenhar(g, nome + "-sabor", q * Sabores + b.Sabor, b.X + ox, chao - b.Y, b.Dir, e);      // a lata de Monster do sabor sorteado
            }
            bool falando = Ele.Fala != null || Ela.Fala != null;
            if (MostrarNicks && !falando && !Rodando && !cao) foreach (var b in quem) DesenharNicks(g, b, ox, chao);      // a plaquinha não tapa a fala
            foreach (var p in Particulas)
                if (p != bola && (p.De == Cao ? cao : !cao && (Juntos || quem.Length > 1 || Dono(p) == quem[0])))
                {
                    double x = p.X + ox, y = chao - p.Y, f = p.T / p.Dura, balanco = Math.Sin(p.Fase + p.T * 3) * 7 * e;
                    double borda = Math.Min(Math.Min((cao ? LarguraCao : LarguraBase) / 2 - 12 - Math.Abs(p.X + balanco - cx) / e, (cao ? AlturaCao : AlturaBase) - Margem - 18 - (p.Y - cy) / e), (p.Y - cy) / e + Margem);      // quanto falta para a beirada da janela
                    if (p.NaTela) Desenhos.Desenhar(g, p.Nome, 0, x + 30 * e * f, y + 22 * e * f, 1, e * (.6 + 4.2 * f * f), Math.Min(1, (1 - f) * 3.5));      // o beijo que vem na direção da tela
                    else Desenhos.Desenhar(g, p.Nome, 0, x + balanco, y, 1, e * p.Zoom * Math.Min(1, .3 + p.T * 4), Math.Min(1, (p.Dura - p.T) * 1.6) * Limitar(borda / 20, 0, 1));      // perto da beirada, some aos poucos em vez de aparecer cortado
                }
            if (!Juntos || cao) foreach (var b in quem) if (b.Fala != null) { Pose(b, out nome, out q); Desenhos.Balao(g, b.Fala, b.X + ox, chao - b.Y - (Desenhos.Altura(nome) + 2) * e, e, ox + Mundo.Em(b.X).Ini, ox + Mundo.Em(b.X).Fim); }
        }
        /// <summary>Em qual das duas janelas a partícula aparece: na de quem soltou ou, se eles se afastaram, na mais perto.</summary>
        Boneco Dono(Particula p) { if (p.De == Ele || p.De == Ela) return p.De; double a = Math.Abs(p.X - Ele.X); return a > 110 * Escala && Math.Abs(p.X - Ela.X) < a ? Ela : Ele; }
        double AltoDoNick(Boneco b) { string nome; int q; Pose(b, out nome, out q); int a = Desenhos.Altura(nome); return b.Y + (a < 96 ? a + 2 : 111) * Escala; }      // deitado ou sentado, a placa desce junto
        void DesenharNicks(Graphics g, Boneco b, double ox, double chao)
        {
            const string nomeEle = "João", nomeEla = "Ana";
            double e = Escala, xEle = Ele.X, xEla = Ela.X, yEle, yEla;
            if (Juntos) { var l = lugares[Par.Anim]; xEle = Par.X + l[0] * Par.Dir * e; xEla = Par.X + l[1] * Par.Dir * e; yEle = yEla = Par.Y + (111 - l[2]) * e; }
            else { yEle = AltoDoNick(Ele); yEla = AltoDoNick(Ela); }
            double livre = (Desenhos.LarguraDoNick(nomeEle, e) + Desenhos.LarguraDoNick(nomeEla, e)) / 2.0 + 4 * e, d = xEla - xEle;
            if (Math.Abs(d) < livre && Math.Abs(yEle - yEla) < 24 * e)      // perto demais: as placas se afastam
            {
                double empurra = (livre - Math.Abs(d)) / 2; int s = d < 0 ? -1 : 1; xEle -= s * empurra; xEla += s * empurra;
            }
            if (b != Ela) Desenhos.Nick(g, nomeEle, xEle + ox, chao - yEle, e);
            if (b != Ele) Desenhos.Nick(g, nomeEla, xEla + ox, chao - yEla, e);
        }
    }
}
