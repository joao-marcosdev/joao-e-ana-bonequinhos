using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace JoaoEAna
{
    /// <summary>
    /// O que os dois têm em comum: andar e sortear a próxima cena. Não sabe nada de janelas nem de horas, só de posições (veja Corpo.cs).
    /// As cenas de cada um ficam em Joao.cs e Ana.cs. Cada cena é um método iterador: "yield return null" espera o próximo quadro, e
    /// "yield return OutraCena()" só continua quando a outra cena termina.
    /// </summary>
    abstract partial class Vida : Corpo
    {
        public int Sabor; public const int Sabores = 15;
        /// <summary>As cenas que aparecem no menu, na ordem: texto do menu e nome da cena.</summary>
        public abstract string[,] Menu { get; }
        public virtual bool TemLembretes { get { return false; } }
        public string CenaAtual = "chegando";

        readonly Stack<IEnumerator> pilha = new Stack<IEnumerator>();
        protected readonly Dictionary<string, Func<IEnumerator>> cenas = new Dictionary<string, Func<IEnumerator>>();
        bool entreCenas;

        protected Vida(int? semente)
        {
            sorte = semente.HasValue ? new Random(semente.Value) : new Random();
            cenas["passeio"] = Passeio; cenas["chamar"] = Chamar; cenas["bolinha"] = Bolinha; TrazerCao = () => Cao.Mostrar(true);
        }
        public IEnumerable<string> Cenas { get { return cenas.Keys; } }

        // ---------- começo, pedidos e mouse ----------
        public void Comecar() { X = Min - 50 * Escala; telaAtual = Mundo.Em(X); Recomecar(Chegada()); Cao.Chegar(); }
        protected void Recomecar(IEnumerator cena) { Sair(); pilha.Clear(); pilha.Push(cena); }
        /// <summary>O que faz assim que chega.</summary>
        protected abstract IEnumerator Oi();
        IEnumerator Chegada() { yield return Ir(telaAtual.Ini + Sorteia(.25, .75) * telaAtual.Area.Width, true); yield return Oi(); yield return Roteiro(null); }

        public virtual void Pedir(string nome)
        {
            if (!cenas.ContainsKey(nome) || NoAr) return;
            if (!Pode(nome)) TrazerCao();
            Calar(); Recomecar(Roteiro(nome));
        }
        public override void Pegar() { Sair(); pilha.Clear(); Calar(); CenaAtual = "pausa"; NaMao = true; Vx = Vy = 0; Anim = "corre"; }
        public override void Largar(double vx, double vy) { base.Largar(vx, vy); Recomecar(DepoisDeCair()); }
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
            ConferirPar(); Cao.Preparar(dt);
            Passo(pilha);
            if (!NaMao) Cair();
            X = Limitar(X, Min - 60 * Escala, Max + 60 * Escala);
            TrocarDeTela(); PassarOTempo(); Cao.Avancar();
        }

        // ---------- peças das cenas ----------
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
        public void Coracoes(int n) { for (int i = 0; i < n; i++) Soltar("coracao", Sorteia(-26, 26), Sorteia(100, 130), sorte.NextDouble() < .4 ? 1.2 : .75); }

        // ---------- cenas ----------
        protected IEnumerator Roteiro(string pedida)
        {
            if (pedida != null) { CenaAtual = pedida; yield return cenas[pedida](); }
            string anterior = pedida;
            while (true)
                foreach (var nome in cenas.Keys.OrderBy(c => sorte.Next()).ToList())
                {
                    if (nome == anterior || nome == "fala" || !Pode(nome)) continue;       // a declaração tem hora certa, não entra no sorteio
                    anterior = nome;
                    if (nome != "passeio" && sorte.Next(2) == 0) { CenaAtual = "passeio"; yield return Passeio(); if (!Pode(nome)) continue; }      // esconderam o cachorro durante o passeio
                    CenaAtual = nome; yield return cenas[nome](); Anim = "frente"; Dir = 1;
                    entreCenas = true; yield return Pausa(Sorteia(1, 3)); yield return EntreCenas(); entreCenas = false;
                }
        }
        protected IEnumerator Passeio() { double x = Sorteia(Min, Max); yield return Ir(x, sorte.Next(4) == 0 || Math.Abs(x - X) > 900 * Escala); yield return Pausa(Sorteia(.8, 2)); }
        // ---------- desenho ----------
        protected override void Pose(out string anim, out int q)
        {
            anim = Anim; q = Quadro;
            if (NaMao || Y > 30 * Escala) { anim = "corre"; q = NaMao ? (int)(t / .12) : 2; }
            else if (anim == "anda" || anim == "corre") q = (int)(andou / (anim == "corre" ? 12 : 6.2));
            else if (anim == "frente" || anim == "parado") q = t % 3.4 > 3.25 ? 1 : 0;
        }
        protected override bool ComNome { get { return MostrarNome && Balao == null && Anim != "roda" && !(aceito && Outro.Falando); } }
        protected override bool Andando { get { return Anim == "roda" || Anim == "anda" || Anim == "corre"; } }
        protected override string RetratoDosDetalhes { get { return Sabor.ToString(); } }
        protected override void Detalhes(Graphics g, string anim, int q, double x, double y)
        {
            if (Desenhos.Existe(anim + "-sabor")) Desenhos.Desenhar(g, anim + "-sabor", q * Sabores + Sabor, x, y, Dir, Escala);      // a lata de Monster do sabor sorteado
        }
    }
}
