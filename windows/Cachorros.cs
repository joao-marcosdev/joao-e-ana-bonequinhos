using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace JoaoEAna
{
    class Cachorro : Boneco
    {
        public string Placa; public bool DaAna;            // o nome na plaquinha; de quem ele é (e do lado de quem fica)
        public bool Ligado = true;                         // opção do menu
        public bool NaCena;                                // quem manda nele agora é a cena
        public bool ComBola; public double BocaX, BocaY;   // com a bolinha, e onde fica a boca quando ele corre
        public double Antes, Responde;                     // onde estava no começo do quadro; quanto falta para responder ao latido do outro
        public readonly Stack<IEnumerator> Pilha = new Stack<IEnumerator>();
        public bool Ocupado { get { return NaMao || Y > 0 || Vy != 0; } }
    }

    /// <summary>
    /// Os cachorros: o Gucci, da Ana, e o Thor, do João. Cada um tem vida própria: segue os dois, reage ao que estão
    /// fazendo e cochila. Nas cenas com eles quem manda é a cena, e "NaCena" fica ligado.
    /// </summary>
    partial class Historia
    {
        public readonly Cachorro Gucci = new Cachorro { Nome = "gucci", Placa = "Gucci", DaAna = true, Anim = "senta", T = .8, BocaX = 9, BocaY = 17 };
        public readonly Cachorro Thor = new Cachorro { Nome = "thor", Placa = "Thor", Anim = "senta", T = 2.1, BocaX = 12, BocaY = 22 };
        public Cachorro[] Caes { get { return new[] { Gucci, Thor }; } }
        Cachorro Outro(Cachorro c) { return c == Gucci ? Thor : Gucci; }
        List<Cachorro> Ligados { get { return Caes.Where(c => c.Ligado).ToList(); } }
        int ladoDaAna = 1;
        Particula bola;                             // no ar ou no chão (na boca é ComBola)
        public Particula Bola { get { return bola; } }

        // ---------- de quais cachorros cada cena precisa ----------
        static readonly string[] CenasComCaes = { "gucci", "thor", "bolinha", "pegapega", "fotocaes" };
        bool Pode(string cena) { return cena == "gucci" ? Gucci.Ligado : cena == "thor" ? Thor.Ligado : cena == "pegapega" ? Gucci.Ligado && Thor.Ligado : !CenasComCaes.Contains(cena) || Gucci.Ligado || Thor.Ligado; }
        /// <summary>Quem precisa aparecer para a cena pedida no menu poder acontecer.</summary>
        public IEnumerable<Cachorro> Faltam(string cena) { return Pode(cena) ? Enumerable.Empty<Cachorro>() : Caes.Where(c => !c.Ligado && (cena == c.Nome || cena != Outro(c).Nome)); }

        void ComecarCaes() { foreach (var c in Caes) Chegar(c); }
        void Chegar(Cachorro c) { c.X = c.DaAna ? Largura + 110 * Escala : -110 * Escala; c.Y = c.Vx = c.Vy = 0; c.Anim = "senta"; VoltarAoNormal(c); }      // cada um vem do lado do dono
        /// <summary>Liga ou desliga pelo menu. Se estavam em uma cena com cachorro, passam para a próxima.</summary>
        public void Mostrar(Cachorro c, bool sim)
        {
            if (sim == c.Ligado) return; c.Ligado = sim; c.NaMao = false; Particulas.RemoveAll(p => p.De == c && p != bola);
            if (!sim && !NoAr && CenasComCaes.Contains(CenaAtual)) { Limpar(); Soltar(); Recomecar(Roteiro(null, false)); }
            if (sim) Chegar(c);
        }
        /// <summary>Fim ou interrupção de uma cena: ele volta a cuidar da própria vida.</summary>
        void VoltarAoNormal(Cachorro c) { c.NaCena = c.ComBola = false; c.Fala = null; c.Responde = 0; c.Pilha.Clear(); c.Pilha.Push(Vida(c)); }
        void LimparCaes() { if (bola != null) Particulas.Remove(bola); bola = null; foreach (var c in Caes) if (c.NaCena) VoltarAoNormal(c); }

        void AvancarCaes()
        {
            foreach (var c in Caes) c.Antes = c.X;      // os dois decidem com as mesmas posições, senão ambos acham que estão atrás
            foreach (var c in Ligados)
            {
                if (c.Responde > 0 && (c.Responde -= dt) <= 0 && !c.NaCena && !c.Ocupado) Alegrar(c);
                if (!c.NaCena && !c.Ocupado) Passo(c.Pilha);
                if (!c.NaMao) Cair(c);
                TrocarDeTela(c); c.T += dt; if (c.Fala != null && (c.FalaT -= dt) <= 0) c.Fala = null;
            }
        }
        /// <summary>Clicaram nele: late, pula e solta corações, e o outro responde. O casal nem para o que está fazendo.</summary>
        void CarinhoNoCao(Cachorro c)
        {
            Coracoes(c, 5); if (c.NaCena) return; Alegrar(c); Outro(c).Responde = 1.3;
        }
        void Alegrar(Cachorro c) { c.Pilha.Clear(); c.Pilha.Push(Vida(c)); c.Pilha.Push(Alegria(c)); }
        IEnumerator Alegria(Cachorro c) { yield return Latir(c, 1); yield return Abanar(c, 1.6, true); }
        void Coracoes(Cachorro c, int n) { for (int i = 0; i < n; i++) SoltarUm(c, "coracao", Sorteia(-18, 18), Sorteia(56, 72), .75); }
        void Pegaram(Cachorro c)
        {
            if (c.NaCena) { Limpar(); Soltar(); Recomecar(Roteiro(null, false)); }      // a cena era com ele: o casal faz outra coisa
            c.NaMao = true; c.Vx = c.Vy = 0; c.Fala = null;
        }
        void Largaram(Cachorro c) { c.Pilha.Clear(); c.Pilha.Push(Vida(c)); c.Pilha.Push(Sentado(c, .8, 3)); }

        // ---------- a vida deles ----------
        /// <summary>O lugar de cada um: do lado de fora do casal, perto do dono. Se não couber na tela, vai para o outro lado, atrás do outro cachorro.</summary>
        double Lugar(Cachorro c)
        {
            double a = Juntos ? Par.X : Math.Min(Ele.X, Ela.X), b = Juntos ? Par.X : Math.Max(Ele.X, Ela.X), folga = Folga(c);
            if (Rodando) a = b = (a + b) / 2; else ladoDaAna = Juntos && Par.Anim == "maos" ? -Par.Dir : Lado;      // rodando eles trocam de lado o tempo todo: os cachorros só olham
            int lado = ladoDaAna;
            if (!c.DaAna) lado = -lado;
            if (b - a > 300 * Escala) a = b = c.DaAna ? Ela.X : Ele.X;      // os dois estão longe um do outro: fica com o dono
            double alvo = lado > 0 ? b + folga : a - folga; if (Cabe(alvo, (a + b) / 2)) return alvo;
            if (Outro(c).Ligado) folga = Folga(Outro(c)) + 62 * Escala;
            double outro = lado > 0 ? a - folga : b + folga; if (Cabe(outro, (a + b) / 2)) return outro;
            return b - a < 150 * Escala ? Dentro(alvo, 30) : (a + b) / 2 + (b - a < 210 * Escala ? 0 : c.DaAna == ladoDaAna > 0 ? 31 : -31) * Escala;      // tela estreita e os dois afastados: fica entre eles
        }
        double Folga(Cachorro c) { return (Juntos ? 92 : Rodando ? 84 : c.DaAna ? 74 : CenaAtual == "soneca" ? 108 : 82) * Escala; }      // na soneca o João deita para o lado do Thor
        bool Cabe(double x, double perto) { return NaTela(x, 30) == x && Mundo.Em(x) == Mundo.Em(perto); }
        bool Longe(Cachorro c, double quanto) { return Math.Abs(Lugar(c) - c.X) > quanto * Escala; }
        IEnumerator Vida(Cachorro c)
        {
            while (true)
            {
                if (Longe(c, 10)) { yield return Seguir(c); yield return Sentado(c, .5); }
                else if (CenaAtual == "dormir" || CenaAtual == "soneca" || CenaAtual == "sentar") yield return Cochilar(c, 6);
                else if (CenaAtual == "pizza" || CenaAtual == "hamburguer") { yield return Abanar(c, 2.5, false); if (sorte.Next(3) == 0) yield return Latir(c, 1); else yield return Sentado(c, 1, 3); }      // pedindo um pedaço
                else if (CenaAtual == "musica" || CenaAtual == "roda" || CenaAtual == "colo" || CenaAtual == "monster") yield return Abanar(c, 2, true);
                else if (CenaAtual == "raiva" || CenaAtual == "nerd") { yield return Sentado(c, 1.4, 3); yield return Sentado(c, 1.4); }      // não está entendendo nada
                else if (CenaAtual == "abraco" || CenaAtual == "beijo" || CenaAtual == "fala") { yield return Abanar(c, 2, false); if (sorte.Next(2) == 0) Coracoes(c, 1); }
                else switch (sorte.Next(6))
                    {
                        case 0: yield return Abanar(c, 2, false); break;
                        case 1: yield return Sentado(c, 1.5, 3); break;
                        case 2: yield return Cochilar(c, 4); break;
                        default: yield return Sentado(c, Sorteia(2, 4)); break;
                    }
            }
        }
        bool NaFrente(Cachorro c) { return (Juntos ? new[] { Par } : new[] { Ele, Ela }).Any(b => Math.Abs(b.X - c.X) < 48 * Escala); }
        bool Encostados { get { return Gucci.Ligado && Thor.Ligado && Math.Abs(Gucci.X - Thor.X) < 52 * Escala; } }
        /// <summary>Está na hora de ir para o lugar dele: ficou para trás, ou está na frente de alguém.</summary>
        bool Atrapalha(Cachorro c) { return Longe(c, 45) || Longe(c, 10) && (NaFrente(c) || Encostados); }
        IEnumerator Seguir(Cachorro c)
        {
            bool correndo = Longe(c, 170);
            while (true)
            {
                double falta = Lugar(c) - c.X; if (Math.Abs(falta) <= 2) break;
                if (Math.Abs(falta) > 170 * Escala || NaFrente(c) || Encostados) correndo = true;      // não fica andando na frente de ninguém
                Andar(c, falta, correndo); yield return null;
            }
            c.Anim = "senta";
        }
        void Andar(Cachorro c, double falta, bool correndo)
        {
            c.Dir = Math.Sign(falta); var o = Outro(c); double frente = (o.Antes - c.Antes) * c.Dir;
            bool atras = !c.NaCena && o.Ligado && !o.Ocupado && o.Dir == c.Dir && (o.Anim == "corre" || o.Anim == "anda") && frente < 52 * Escala && frente > (c.DaAna ? 14 : -14) * Escala;      // os dois indo juntos: quem está atrás segura o passo (lado a lado, é o Thor)
            double passo = Math.Min((correndo ? 200 : 62) * (atras ? .55 : 1) * Escala * dt, Math.Abs(falta)); c.Anim = correndo ? "corre" : "anda"; c.X += c.Dir * passo; c.Andou += passo / Escala;
        }
        IEnumerator CaoAte(Cachorro c, Func<double> onde)      // usado nas cenas: corre até um lugar, mesmo que ele mude
        {
            for (double f; Math.Abs(f = Dentro(onde(), 30) - c.X) > 2;) { if (!c.Ocupado) Andar(c, f, true); yield return null; }
            c.Anim = "senta"; c.Quadro = 0;
        }
        /// <summary>Faz uma coisa por alguns segundos, mas larga tudo se o casal saiu de perto.</summary>
        IEnumerator Sentado(Cachorro c, double s, int quadro = 0) { c.Anim = "senta"; for (double t = 0; t < s && (c.NaCena || !Atrapalha(c)); t += dt) { c.Quadro = quadro > 0 ? quadro : c.T % 3.1 > 2.95 ? 1 : c.T % 5 < 1 && (int)(c.T / .16) % 2 == 1 ? 2 : 0; yield return null; } }
        IEnumerator Abanar(Cachorro c, double s, bool pulando)
        {
            c.Anim = "feliz";
            for (double t = 0, p = 0; t < s && (c.NaCena || !Atrapalha(c)); t += dt, p -= dt) { c.Quadro = (int)(c.T / .13) % 2; if (pulando && p <= 0 && !c.Ocupado) { c.Vy = 190 * Escala; p = .5; } yield return null; }
        }
        IEnumerator Cochilar(Cachorro c, double s)
        {
            c.Anim = "dorme"; c.Dir = (c.DaAna ? Ela : Ele).X < c.X ? -1 : 1; double z = .6;
            for (double t = 0; t < s && !Atrapalha(c); t += dt) { c.Quadro = (int)(t / .9) % 2; if ((z -= dt) <= 0) { z = 1.8; SoltarUm(c, "z", 16, 42, .7); } yield return null; }
        }
        IEnumerator Latir(Cachorro c, int n)
        {
            c.Anim = "late"; if (!c.NaCena && (Ele.Fala != null || Ela.Fala != null || Outro(c).Fala != null)) n = 1; else { Outro(c).Fala = null; c.Fala = "au au!"; c.FalaT = .5 * n + .5; }      // não fala por cima de ninguém
            for (int i = 0; i < n * 2; i++) { c.Quadro = 1; yield return Pausa(.14); c.Quadro = 0; yield return Pausa(.12); }
        }

        // ---------- cenas com eles ----------
        IEnumerator Vez(Cachorro c) { for (double t = 0; c.Ocupado && t < 20; t += dt) yield return null; c.NaCena = true; c.Fala = null; c.Anim = "senta"; c.Quadro = 0; }
        IEnumerator Depois(double s, IEnumerator cena) { yield return Pausa(s); yield return cena; }
        IEnumerator Todos(List<Cachorro> caes, Func<Cachorro, IEnumerator> cena) { return AoMesmoTempo(caes.Select(cena).ToArray()); }

        IEnumerator Chamar(Cachorro c)              // o dono chama e ele vem correndo para o meio dos dois
        {
            var dono = c.DaAna ? Ela : Ele; yield return Vez(c); Dizer(dono, "vem, " + c.Nome + "!", 2);
            yield return AoMesmoTempo(c.DaAna ? Pulinhos(4) : Falando(2), CaoAte(c, () => (Ele.X + Ela.X) / 2)); Calar(); DeFrente();
            yield return Latir(c, 2); Coracoes(c, 4); Dizer(Ela, "que fofo!", 2.4); Festa(dono, 3);
            yield return AoMesmoTempo(Abanar(c, 3, true), Cada(Falando(4), Pulinhos(8))); Dizer(Ele, "bom garoto!", 2.2); Coracoes(c, 4);
            yield return AoMesmoTempo(Abanar(c, 2.4, false), Cada(Falando(3), Rindo(5))); VoltarAoNormal(c);
        }
        IEnumerator Bolinha()                       // o João joga duas vezes; com os dois cachorros, uma para cada um
        {
            var caes = Ligados; if (caes.Count == 0) yield break; if (caes.Count == 2 && sorte.Next(2) == 0) caes.Reverse();
            yield return Todos(caes, Vez); var aqui = Mundo.Em(Ele.X); Func<double> ini = () => Math.Min(Ele.X, Ela.X), fim = () => Math.Max(Ele.X, Ela.X); bool direita = aqui.Fim - fim() > ini() - aqui.Ini; int lado = direita ? 1 : -1;
            Func<int, double> posto = k =>          // quem joga espera do lado com mais espaço; o outro, do outro lado do casal (ou atrás, se não couber)
            {
                double a = direita ? fim() : ini(), b = direita ? ini() : fim(); if (k == 0) return a + lado * 62 * Escala;
                double x = b - lado * 72 * Escala; return Cabe(x, a) ? x : a + lado * 126 * Escala;
            };
            yield return Todos(caes, c => CaoAte(c, () => posto(caes.IndexOf(c)))); foreach (var c in caes) c.Dir = lado;
            for (int vez = 0; vez < 2; vez++)
            {
                var c = caes[vez % caes.Count]; int meu = vez % caes.Count; var outros = caes.Where(o => o != c).ToList();
                double x0 = Ele.X - 24 * Escala, x1 = NaTela(posto(0) + lado * Sorteia(170, 330) * Escala, 40); Dizer(Ele, vez == 0 || caes.Count == 2 ? "pega, " + c.Nome + "!" : "de novo!", 2); yield return AoMesmoTempo(Falando(2), Todos(caes, o => Abanar(o, 1.3, false)));
                var b = bola = new Particula { Nome = "bola", X = x0, Y = 48 * Escala, Dura = 60, De = c }; Particulas.Add(b); Ele.Anim = "fala"; Ele.Quadro = 3;
                yield return AoMesmoTempo(Voar(b, x0, x1, .95), Depois(.35, CaoAte(c, () => b.X - lado * 8 * Escala)), Todos(outros, o => Sentado(o, 1.4)));
                Particulas.Remove(b); bola = null; c.ComBola = true; yield return Pausa(.2); yield return CaoAte(c, () => posto(meu)); c.ComBola = false; c.Dir = lado; Dizer(Ela, "boa, " + c.Nome + "!", 2); Coracoes(c, 3);
                yield return AoMesmoTempo(Abanar(c, 1.6, true), Todos(outros, o => Abanar(o, 1.6, false)), Cada(Falando(1), Pulinhos(5)));
            }
            foreach (var c in caes) yield return Latir(c, 1);
            Dizer(Ele, caes.Count == 2 ? "bons garotos!" : "bom garoto!", 2.2); foreach (var c in caes) Coracoes(c, 3);
            yield return AoMesmoTempo(Todos(caes, c => Abanar(c, 2.4, false)), Cada(Falando(3), Pulinhos(6))); foreach (var c in caes) VoltarAoNormal(c);
        }
        IEnumerator Voar(Particula b, double x0, double x1, double tempo)      // um arco e dois quiques
        {
            double ini = b.Y; for (double t = 0; t < tempo; t += dt) { double f = t / tempo; b.X = x0 + (x1 - x0) * f * .8; b.Y = ini * (1 - f) + 110 * Escala * 4 * f * (1 - f); yield return null; }
            for (double t = 0; t < .5; t += dt) { double f = t / .5; b.X = x0 + (x1 - x0) * (.8 + .2 * f); b.Y = Math.Abs(Math.Sin(f * 2 * Math.PI)) * 22 * (1 - f) * Escala; yield return null; }
            b.X = x1; b.Y = 0;
        }
        IEnumerator PegaPega()                      // um corre atrás do outro em volta do casal, e depois trocam
        {
            var caes = Ligados; if (caes.Count < 2) yield break; if (sorte.Next(2) == 0) caes.Reverse();
            yield return Todos(caes, Vez); yield return Todos(caes, c => CaoAte(c, () => Lugar(c))); foreach (var c in caes) yield return Latir(c, 1);
            Dizer(Ela, "olha eles!", 2); Ele.Anim = Ela.Anim = "frente";
            int lado = caes[0].X < (Ele.X + Ela.X) / 2 ? 1 : -1;      // quem foge começa indo para o lado mais longe
            var casal = Cada(Falando(9), Rindo(14));
            yield return AoMesmoTempo(casal, Perseguir(caes, lado));
            Dizer(Ele, "que bagunça!", 2); foreach (var c in caes) Coracoes(c, 3);
            yield return AoMesmoTempo(Todos(caes, c => Abanar(c, 2.2, true)), Cada(Falando(3), Pulinhos(6))); foreach (var c in caes) VoltarAoNormal(c);
        }
        IEnumerator Perseguir(List<Cachorro> caes, int lado)
        {
            for (int volta = 0; volta < 4; volta++, lado = -lado)
            {
                if (volta == 2) { caes = new List<Cachorro> { caes[1], caes[0] }; foreach (var c in caes) c.Dir = -c.Dir; yield return Latir(caes[1], 1); }      // agora é a vez do outro correr atrás
                int l = lado; Func<double> ponta = () => l > 0 ? NaTela(Ela.X + 190 * Escala, 30) : NaTela(Ele.X - 190 * Escala, 30);
                yield return AoMesmoTempo(CaoAte(caes[0], ponta), Atras(caes[1], caes[0], l, ponta));
            }
            yield return Todos(caes, c => CaoAte(c, () => Lugar(c)));
        }
        IEnumerator Atras(Cachorro c, Cachorro dele, int lado, Func<double> ponta)      // só sai quando o outro abriu distância, para não correr grudado
        {
            while ((dele.X - c.X) * lado < 60 * Escala && Math.Abs(ponta() - dele.X) > 3) yield return null;
            yield return CaoAte(c, () => ponta() - lado * 62 * Escala);
        }
        IEnumerator FotoDosCaes()                   // selfie com quem estiver na tela
        {
            var caes = Ligados; if (caes.Count == 0) yield break; yield return Todos(caes, Vez); Dizer(Ela, caes.Count == 2 ? "foto com eles!" : "foto com o " + caes[0].Nome + "!", 2.4);
            yield return AoMesmoTempo(Pulinhos(5), Todos(caes, c => CaoAte(c, () => (Ele.X + Ela.X) / 2 + (caes.Count == 1 ? 0 : c.DaAna ? 24 : -24) * Escala))); foreach (var c in caes) c.Dir = c.DaAna ? 1 : -1;      // o rabo fica para fora
            string[] pose = { "fala", "nerd", "beijo" }; int[] qual = { 3, 1, 1 };
            for (int i = 0; i < 3; i++)
            {
                Ele.Anim = pose[i]; Ele.Quadro = qual[i]; foreach (var c in caes) { bool serio = caes.Count == 2 ? (i == 1) == c.DaAna : i == 1; c.Anim = serio ? "senta" : "feliz"; c.Quadro = serio ? 3 : 0; }
                if (i == 0) Dizer(Ela, "xis!", 1.6);
                yield return Anima(Ela, "selfie", i * 2, 1.3, i * 2 + 1, .12, i * 2, .1, i * 2 + 1, .14, i * 2, .8);
            }
            Dizer(Ela, "ficou linda!", 2); Festa(Ela, 3); foreach (var c in caes) Coracoes(c, 3); yield return AoMesmoTempo(Todos(caes, c => Abanar(c, 2.4, true)), Cada(Falando(3), Pulinhos(6))); foreach (var c in caes) VoltarAoNormal(c);
        }

        // ---------- desenho ----------
        void PoseDoCao(Cachorro c, out string nome, out int q)
        {
            string anim = c.NaMao || c.Y > 30 * Escala && c.Anim != "feliz" ? "corre" : c.Anim; nome = c.Nome + "-" + anim;
            q = anim == "corre" ? (c.NaMao ? (int)(c.T / .1) : (int)(c.Andou / 13)) : anim == "anda" ? (int)(c.Andou / 7) : c.Quadro;
        }
        bool SemPlaca(Cachorro c) { return !MostrarNicks || c.Fala != null || c.NaCena && (CenaAtual == "fotocaes" || CenaAtual == "pegapega"); }      // não tapa o celular nem uma plaquinha a outra
        /// <summary>Muda quando o desenho dele muda; se for igual ao de antes, a janela só anda e não gasta nada.</summary>
        public string Retrato(Cachorro c)
        {
            if (c.Fala != null || Particulas.Any(p => p.De == c && p != bola)) return null;
            string nome; int q; Pose(c, out nome, out q); return nome + q % Desenhos.Quantos(nome) + "|" + c.Dir + c.ComBola + SemPlaca(c) + Escala;
        }
        void DesenharCao(Graphics g, Cachorro c, double ox, double chao)
        {
            string nome; int q; Pose(c, out nome, out q); double e = Escala; Desenhos.Desenhar(g, nome, q, c.X + ox, chao - c.Y, c.Dir, e);
            if (c.ComBola) Desenhos.Desenhar(g, "bola", 0, c.X + ox + c.BocaX * c.Dir * e, chao - c.Y - c.BocaY * e, 1, e);
            if (!SemPlaca(c)) Desenhos.Nick(g, c.Placa, c.X + ox, chao - c.Y - (Desenhos.Altura(nome) + 2) * e, e);
        }
    }
}
