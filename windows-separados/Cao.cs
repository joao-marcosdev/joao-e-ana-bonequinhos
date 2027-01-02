using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;

namespace JoaoEAna
{
    /// <summary>O que um cachorro conta para o outro programa.</summary>
    class EstadoCao { public bool Existe, Visivel, Andando, Falando; public double X; public int Dir = 1, Latidos; }

    /// <summary>
    /// O cachorro de cada um: o Thor vem com o João e o Gucci, com a Ana. Tem vida própria: segue o dono, reage ao que
    /// ele está fazendo e cochila. Nas brincadeiras quem manda é a cena do dono, e "NaCena" fica ligado.
    /// </summary>
    class Cao : Corpo
    {
        readonly Vida dono; readonly string nome, desenho; readonly double bocaX, bocaY;
        /// <summary>O lado do dono em que ele costuma ficar: -1 esquerda, 1 direita.</summary>
        public readonly int Lado;
        public override string Nome { get { return nome; } }
        /// <summary>Opção do menu.</summary>
        public bool Ligado = true;
        public bool NaCena, ComBola;
        /// <summary>A bolinha no ar ou no chão; na boca é ComBola.</summary>
        public Particula Bola;
        Stack<IEnumerator> pilha; double antes, responde; int latidosVistos; bool conhecia;

        public Cao(Vida dono, Random sorte, string nome, int lado, double bocaX, double bocaY)
        {
            this.dono = dono; this.sorte = sorte; this.nome = nome; desenho = nome.ToLowerInvariant() + "-"; Lado = lado; this.bocaX = bocaX; this.bocaY = bocaY; Anim = "senta"; pilha = Pilha(Vida());
        }
        EstadoCao Outro { get { return dono.OutroCao; } }

        // ---------- entrar, sair e mouse ----------
        /// <summary>Entra pela beirada mais perto do dono.</summary>
        public void Chegar() { Copiar(); X = dono.X - Min < Max - dono.X ? Min - 110 * Escala : Max + 110 * Escala; Y = Vx = Vy = Degrau = 0; NaMao = false; telaAtual = null; Particulas.Clear(); Calar(); Livre(); }
        public void Mostrar(bool sim) { if (sim == Ligado) return; Ligado = sim; if (sim) Chegar(); else { NaMao = false; dono.SemCao(true); Livre(); } }
        /// <summary>Fim ou interrupção de uma brincadeira: volta a cuidar da própria vida.</summary>
        public void Livre() { if (NaCena) Calar(); NaCena = ComBola = false; Bola = null; responde = 0; pilha = Pilha(Vida()); }
        /// <summary>Clique nele: late, pula e solta corações. O dono nem para o que está fazendo, e o outro cachorro responde.</summary>
        public override void Tocar() { Coracoes(5); if (NaCena || NoAr) return; Alegrar(); dono.EuCao.Latidos++; }
        public override void Pegar() { dono.SemCao(false); Livre(); Calar(); NaMao = true; Vx = Vy = 0; }
        public override void Largar(double vx, double vy) { base.Largar(vx, vy); pilha = Pilha(Vida()); pilha.Push(Sentado(.8, 3)); }
        void Alegrar() { pilha = Pilha(Vida()); pilha.Push(Alegria()); }
        IEnumerator Alegria() { yield return Latir(1); yield return Abanar(1.6, true); }
        public void Coracoes(int n) { for (int i = 0; i < n; i++) Soltar("coracao", Sorteia(-18, 18), Sorteia(56, 72), .75); }

        // ---------- a cada quadro ----------
        void Copiar() { if (Mundo != dono.Mundo) { Mundo = dono.Mundo; telaAtual = null; } Min = dono.Min; Max = dono.Max; Escala = dono.Escala; MostrarNome = dono.MostrarNome; }
        /// <summary>Antes do dono: o tempo e o lugar já têm de estar certos quando a cena dele mandar no cachorro.</summary>
        public void Preparar(double segundos)
        {
            dt = segundos; t += dt; antes = X; Copiar(); if (NaMao) return;
            double longe = 120 * Escala; if (X < Min - longe || X > Max + longe) { X = X < Min ? Min - longe : Max + longe; telaAtual = null; }      // tiraram um monitor, ou abriu um jogo nele
        }
        public void Avancar()
        {
            if (Ligado)
            {
                if (Outro.Visivel && conhecia && Outro.Latidos != latidosVistos && Math.Abs(Outro.X - X) < 700 * Escala) responde = 1;
                if (responde > 0 && (responde -= dt) <= 0 && !NaCena && !NoAr) Alegrar();
                if (!NaCena && !NoAr) Passo(pilha);
                if (!NaMao) Cair(); TrocarDeTela(); PassarOTempo();
            }
            conhecia = Outro.Visivel; latidosVistos = Outro.Latidos;
            var eu = dono.EuCao; eu.Existe = true; eu.Visivel = Ligado; eu.X = X; eu.Dir = Dir; eu.Andando = Andando && !NoAr; eu.Falando = Balao != null;
        }

        // ---------- a vida dele ----------
        bool DonoPerto { get { return dono.Outro.Vivo && Math.Abs(dono.Outro.X - dono.X) < 230 * dono.EscalaDosDois; } }
        /// <summary>O lugar dele: ao lado do dono, do lado de fora se o outro dono está por perto. Se não couber na tela, vai para o outro lado.</summary>
        public double Lugar()
        {
            bool perto = DonoPerto; double k = dono.EscalaDosDois, centro = dono.Rodando ? dono.Encontro : dono.X, folga = Folga() * (perto ? k : Escala);
            int l = perto && !dono.ComOOutro ? (dono.X < dono.Outro.X ? -1 : 1) : Lado;
            double alvo = centro + l * folga; if (Cabe(alvo)) return alvo;
            double doOutro = perto ? (dono.Rodando ? centro : dono.Outro.X) - l * (82 + (Outro.Visivel ? 62 : 0)) * k : centro - l * folga;      // depois do outro dono e do outro cachorro
            return Cabe(doOutro) ? doOutro : Dentro(alvo);
        }
        double Folga() { return dono.Rodando ? 84 : dono.Anim == "dorme" ? 104 : Lado > 0 ? 74 : 82; }
        bool Cabe(double x) { var tela = Mundo.Em(Limitar(dono.X, Min, Max)); return x >= tela.Ini + 30 * Escala && x <= tela.Fim - 30 * Escala; }
        double Dentro(double x) { return Limitar(x, Min + 30 * Escala, Max - 30 * Escala); }
        bool Longe(double quanto) { return Math.Abs(Lugar() - X) > quanto * Escala; }
        bool NaFrente { get { return Math.Abs(dono.X - X) < 48 * Escala || dono.Outro.Vivo && Math.Abs(dono.Outro.X - X) < 48 * Escala; } }
        bool Encostados { get { return Outro.Visivel && Math.Abs(Outro.X - X) < 52 * Escala; } }
        /// <summary>Está na hora de ir para o lugar dele: ficou para trás, ou está na frente de alguém.</summary>
        bool Atrapalha { get { return Longe(45) || Longe(10) && (NaFrente || Encostados); } }
        IEnumerator Vida()
        {
            while (true)
            {
                string cena = dono.CenaAtual.Replace("juntos-", "");
                if (Longe(10)) { yield return Seguir(); yield return Sentado(.5); continue; }
                switch (cena)
                {
                    case "dormir": case "soneca": yield return Cochilar(6); break;
                    case "pizza": case "hamburguer": case "comer": case "chocolate":                              // pedindo um pedaço
                        yield return Abanar(2.5, false); if (sorte.Next(3) == 0) yield return Latir(1); else yield return Sentado(Sorteia(1, 2), 3); break;
                    case "musica": case "roda": case "monster": yield return Abanar(2, true); break;
                    case "raiva": case "nerd": yield return Sentado(1.4, 3); yield return Sentado(1.4); break;      // não está entendendo nada
                    case "declaracao": case "fala": case "feliz": case "beijo": case "obrigado": yield return Abanar(2, false); if (sorte.Next(2) == 0) Coracoes(1); break;
                    default:
                        switch (sorte.Next(6))
                        {
                            case 0: yield return Abanar(2, false); break;
                            case 1: yield return Sentado(1.5, 3); break;
                            case 2: yield return Cochilar(4); break;
                            default: yield return Sentado(Sorteia(2, 4)); break;
                        }
                        break;
                }
            }
        }
        IEnumerator Seguir()
        {
            bool correndo = Longe(170);
            while (true)
            {
                double falta = Lugar() - X; if (Math.Abs(falta) <= 2) break;
                if (Math.Abs(falta) > 170 * Escala || NaFrente || Encostados) correndo = true;      // não fica andando na frente de ninguém
                Andar(falta, correndo); yield return null;
            }
            Anim = "senta";
        }
        void Andar(double falta, bool correndo)
        {
            Dir = Math.Sign(falta); double frente = (Outro.X - antes) * Dir;
            bool atras = !NaCena && Outro.Visivel && Outro.Andando && Outro.Dir == Dir && frente < 52 * Escala && frente > 14 * Lado * Escala;      // os dois indo juntos: quem está atrás segura o passo (lado a lado, é o Thor)
            double passo = Math.Min((correndo ? 200 : 62) * (atras ? .55 : 1) * Escala * dt, Math.Abs(falta)); Anim = correndo ? "corre" : "anda"; X += Dir * passo; andou += passo / Escala;
        }

        // ---------- o que ele sabe fazer (as brincadeiras também usam) ----------
        /// <summary>Espera ele estar no chão e passa a obedecer à cena.</summary>
        public IEnumerator Vez() { for (double s = 0; NoAr && s < 20; s += dt) yield return null; NaCena = true; Calar(); Anim = "senta"; Quadro = 0; }
        /// <summary>Corre até um lugar, mesmo que ele mude.</summary>
        public IEnumerator Ate(Func<double> onde)
        {
            for (double f; Math.Abs(f = Dentro(onde()) - X) > 2;) { if (!NoAr) Andar(f, true); yield return null; }
            Anim = "senta"; Quadro = 0;
        }
        /// <summary>Faz uma coisa por alguns segundos, mas larga tudo se o dono saiu de perto.</summary>
        public IEnumerator Sentado(double s, int quadro = 0) { Anim = "senta"; for (double p = 0; p < s && (NaCena || !Atrapalha); p += dt) { Quadro = quadro > 0 ? quadro : t % 3.1 > 2.95 ? 1 : t % 5 < 1 && (int)(t / .16) % 2 == 1 ? 2 : 0; yield return null; } }
        public IEnumerator Abanar(double s, bool pulando)
        {
            Anim = "feliz";
            for (double p = 0, pulo = 0; p < s && (NaCena || !Atrapalha); p += dt, pulo -= dt) { Quadro = (int)(t / .13) % 2; if (pulando && pulo <= 0 && !NoAr) { Vy = 190 * Escala; pulo = .5; } yield return null; }
        }
        IEnumerator Cochilar(double s)
        {
            Anim = "dorme"; Dir = dono.X < X ? -1 : 1; double z = .6;
            for (double p = 0; p < s && !Atrapalha; p += dt) { Quadro = (int)(p / .9) % 2; if ((z -= dt) <= 0) { z = 1.8; Soltar("z", 16, 42, .7); } yield return null; }
        }
        public IEnumerator Latir(int n)
        {
            Anim = "late"; if (!NaCena && (dono.Balao != null || DonoPerto && dono.Outro.Falando || Outro.Visivel && Outro.Falando)) n = 1; else Dizer("au au!", .5 * n + .5);      // não fala por cima de ninguém
            for (int i = 0; i < n * 2; i++) { Quadro = 1; yield return Pausa(.14); Quadro = 0; yield return Pausa(.12); }
        }
        /// <summary>A bolinha voa: um arco e dois quiques.</summary>
        public IEnumerator Voar(double x0, double x1)
        {
            var b = Bola = new Particula { Nome = "bola", X = x0, Y = 48 * Escala }; double alto = b.Y;
            for (double s = 0; s < .95; s += dt) { double f = s / .95; b.X = x0 + (x1 - x0) * f * .8; b.Y = alto * (1 - f) + 110 * Escala * 4 * f * (1 - f); yield return null; }
            for (double s = 0; s < .5; s += dt) { double f = s / .5; b.X = x0 + (x1 - x0) * (.8 + .2 * f); b.Y = Math.Abs(Math.Sin(f * 2 * Math.PI)) * 22 * (1 - f) * Escala; yield return null; }
            b.X = x1; b.Y = 0;
        }
        /// <summary>Espera um pouquinho, para a bolinha sair na frente, e corre atrás dela.</summary>
        public IEnumerator Buscar(double x1, int l) { yield return Pausa(.35); yield return Ate(() => (Bola == null ? x1 : Bola.X) - l * 8 * Escala); }
        public void Abocanhar() { Bola = null; ComBola = true; }
        public void Posar(bool serio) { Anim = serio ? "senta" : "feliz"; Quadro = serio ? 3 : 0; }

        // ---------- desenho ----------
        protected override void Pose(out string anim, out int q)
        {
            string a = NaMao || Y > 30 * Escala && Anim != "feliz" ? "corre" : Anim; anim = desenho + a;
            q = (a == "corre" ? (NaMao ? (int)(t / .1) : (int)(andou / 13)) : a == "anda" ? (int)(andou / 7) : Quadro) % Desenhos.Quantos(anim);
        }
        protected override bool Andando { get { return Anim == "corre" || Anim == "anda"; } }
        protected override bool ComNome { get { return MostrarNome && Balao == null && !(NaCena && (dono.CenaAtual == "juntos-fotocaes" || dono.CenaAtual == "juntos-pegapega")); } }      // não tapa o celular nem uma plaquinha a outra
        protected override string RetratoDosDetalhes { get { return ComBola ? "bola" : ""; } }
        protected override void Detalhes(Graphics g, string anim, int q, double x, double y) { if (ComBola) Desenhos.Desenhar(g, "bola", 0, x + bocaX * Dir * Escala, y - bocaY * Escala, 1, Escala); }
    }
}
