using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace JoaoEAna
{
    /// <summary>
    /// O Gucci, cachorro da Ana. Ele tem vida própria: segue os dois, reage ao que estão fazendo e cochila.
    /// Nas cenas dele (chamar, bolinha e foto) quem manda é a cena, e "caoNaCena" fica ligado.
    /// </summary>
    partial class Historia
    {
        public readonly Boneco Cao = new Boneco { Nome = "gucci", Anim = "senta", T = .8 };
        public bool ComGucci = true;                // opção do menu
        static readonly string[] CenasDoGucci = { "gucci", "bolinha", "fotogucci" };
        readonly Stack<IEnumerator> pilhaCao = new Stack<IEnumerator>();
        bool caoNaCena; Particula bola;             // bola: no ar ou no chão (na boca dele é ComBola)
        public Particula Bola { get { return ComGucci ? bola : null; } }
        bool CaoOcupado { get { return Cao.NaMao || Cao.Y > 0 || Cao.Vy != 0; } }

        void ComecarCao() { Cao.X = -110 * Escala; Cao.Y = Cao.Vx = Cao.Vy = 0; Cao.Anim = "senta"; VoltarAoNormal(); }
        /// <summary>Liga ou desliga pelo menu. Se estavam em uma cena com ele, passam para a próxima.</summary>
        public void MostrarGucci(bool sim)
        {
            if (sim == ComGucci) return; ComGucci = sim; Cao.NaMao = false; Particulas.RemoveAll(p => p.De == Cao);
            if (!sim && caoNaCena) { Limpar(); Soltar(); Recomecar(Roteiro(null, false)); }
            if (sim) ComecarCao();
        }
        /// <summary>Fim ou interrupção de uma cena: ele volta a cuidar da própria vida.</summary>
        void VoltarAoNormal() { caoNaCena = false; bola = null; Cao.Fala = null; pilhaCao.Clear(); pilhaCao.Push(VidaDoCao()); }

        void AvancarCao()
        {
            if (!ComGucci) return;
            if (!caoNaCena && !CaoOcupado) Passo(pilhaCao);
            if (!Cao.NaMao) Cair(Cao);
            TrocarDeTela(Cao); Cao.T += dt; if (Cao.Fala != null && (Cao.FalaT -= dt) <= 0) Cao.Fala = null;
        }
        /// <summary>Clicaram nele: late, pula e solta corações. O casal nem para o que está fazendo.</summary>
        void CarinhoNoCao()
        {
            SoltarDoCao(5); if (caoNaCena) return;
            pilhaCao.Clear(); pilhaCao.Push(VidaDoCao()); pilhaCao.Push(Alegria());
        }
        IEnumerator Alegria() { yield return Latir(1); yield return Abanar(1.6, true); }
        void SoltarDoCao(int n) { for (int i = 0; i < n; i++) SoltarUm(Cao, "coracao", Sorteia(-18, 18), Sorteia(56, 72), .75); }

        // ---------- a vida dele ----------
        /// <summary>O lugar dele: do lado de fora do casal, perto da Ana; se não couber na tela, do outro lado.</summary>
        double LugarDoCao()
        {
            double a = Juntos ? Par.X : Math.Min(Ele.X, Ela.X), b = Juntos ? Par.X : Math.Max(Ele.X, Ela.X), folga = (Juntos ? 92 : 74) * Escala; int lado = Juntos ? Lado * (Par.Anim == "maos" ? -Par.Dir * Lado : 1) : Lado;
            if (b - a > 300 * Escala) { a = b = Ela.X; }      // os dois estão longe um do outro: fica com a Ana
            double alvo = lado > 0 ? b + folga : a - folga;
            if (NaTela(alvo, 30) != alvo || Mundo.Em(alvo) != Mundo.Em((a + b) / 2)) { double outro = lado > 0 ? a - folga : b + folga; if (NaTela(outro, 30) == outro && Mundo.Em(outro) == Mundo.Em((a + b) / 2)) return outro; }
            return Dentro(alvo, 30);
        }
        bool CaoLonge(double quanto) { return Math.Abs(LugarDoCao() - Cao.X) > quanto * Escala; }
        IEnumerator VidaDoCao()
        {
            while (true)
            {
                if (CaoLonge(10)) { yield return Seguir(); yield return Sentado(.5); }
                else if (CenaAtual == "dormir" || CenaAtual == "soneca" || CenaAtual == "sentar") yield return Cochilar(6);
                else if (CenaAtual == "pizza" || CenaAtual == "hamburguer") { yield return Abanar(2.5, false); if (sorte.Next(3) == 0) yield return Latir(1); else yield return Sentado(1, 3); }      // pedindo um pedaço
                else if (CenaAtual == "musica" || CenaAtual == "roda" || CenaAtual == "colo" || CenaAtual == "monster") yield return Abanar(2, true);
                else if (CenaAtual == "raiva" || CenaAtual == "nerd") { yield return Sentado(1.4, 3); yield return Sentado(1.4); }      // não está entendendo nada
                else if (CenaAtual == "abraco" || CenaAtual == "beijo" || CenaAtual == "fala") { yield return Abanar(2, false); if (sorte.Next(2) == 0) SoltarDoCao(1); }
                else switch (sorte.Next(6))
                    {
                        case 0: yield return Abanar(2, false); break;
                        case 1: yield return Sentado(1.5, 3); break;
                        case 2: yield return Cochilar(4); break;
                        default: yield return Sentado(Sorteia(2, 4)); break;
                    }
            }
        }
        bool CaoNaFrente() { return (Juntos ? new[] { Par } : new[] { Ele, Ela }).Any(b => Math.Abs(b.X - Cao.X) < 48 * Escala); }
        IEnumerator Seguir()
        {
            bool correndo = CaoLonge(170);
            while (true)
            {
                double falta = LugarDoCao() - Cao.X; if (Math.Abs(falta) <= 2) break;
                if (Math.Abs(falta) > 170 * Escala || CaoNaFrente()) correndo = true;      // não fica andando na frente de ninguém
                AndarCao(falta, correndo); yield return null;
            }
            Cao.Anim = "senta";
        }
        void AndarCao(double falta, bool correndo)
        {
            double passo = Math.Min((correndo ? 200 : 62) * Escala * dt, Math.Abs(falta)); Cao.Dir = Math.Sign(falta); Cao.Anim = correndo ? "corre" : "anda"; Cao.X += Cao.Dir * passo; Cao.Andou += passo / Escala;
        }
        IEnumerator CaoAte(Func<double> onde, bool correndo)      // usado nas cenas: vai até um lugar, mesmo que ele mude
        {
            for (double f; Math.Abs(f = Dentro(onde(), 30) - Cao.X) > 2;) { if (!CaoOcupado) AndarCao(f, correndo); yield return null; }
            Cao.Anim = "senta"; Cao.Quadro = 0;
        }
        /// <summary>Faz uma coisa por alguns segundos, mas larga tudo se o casal saiu de perto.</summary>
        IEnumerator Sentado(double s, int quadro = 0) { Cao.Anim = "senta"; for (double t = 0; t < s && (caoNaCena || !CaoLonge(45)); t += dt) { Cao.Quadro = quadro > 0 ? quadro : Cao.T % 3.1 > 2.95 ? 1 : Cao.T % 5 < 1 && (int)(Cao.T / .16) % 2 == 1 ? 2 : 0; yield return null; } }
        IEnumerator Abanar(double s, bool pulando)
        {
            Cao.Anim = "feliz";
            for (double t = 0, p = 0; t < s && (caoNaCena || !CaoLonge(45)); t += dt, p -= dt) { Cao.Quadro = (int)(Cao.T / .13) % 2; if (pulando && p <= 0 && !CaoOcupado) { Cao.Vy = 190 * Escala; p = .5; } yield return null; }
        }
        IEnumerator Cochilar(double s)
        {
            Cao.Anim = "dorme"; Cao.Dir = Ela.X < Cao.X ? -1 : 1; double z = .6;
            for (double t = 0; t < s && !CaoLonge(45); t += dt) { Cao.Quadro = (int)(t / .9) % 2; if ((z -= dt) <= 0) { z = 1.8; SoltarUm(Cao, "z", 16, 42, .7); } yield return null; }
        }
        IEnumerator Latir(int n)
        {
            Cao.Anim = "late"; if (!caoNaCena && (Ele.Fala != null || Ela.Fala != null)) n = 1; else { Cao.Fala = "au au!"; Cao.FalaT = .5 * n + .5; }      // não fala por cima dos dois
            for (int i = 0; i < n * 2; i++) { Cao.Quadro = 1; yield return PausaCao(.14); Cao.Quadro = 0; yield return PausaCao(.12); }
        }
        IEnumerator PausaCao(double s) { for (double t = 0; t < s; t += dt) yield return null; }

        // ---------- cenas com ele ----------
        IEnumerator EsperarCao() { for (double t = 0; CaoOcupado && t < 20; t += dt) yield return null; caoNaCena = true; Cao.Fala = null; Cao.Anim = "senta"; Cao.Quadro = 0; }
        IEnumerator ChamarGucci()                   // a Ana chama e ele vem correndo para o meio dos dois
        {
            yield return EsperarCao(); Dizer(Ela, "vem, gucci!", 2); yield return AoMesmoTempo(Pulinhos(4), CaoAte(() => (Ele.X + Ela.X) / 2, true)); Calar();
            Ela.Anim = "frente"; yield return Latir(2); SoltarDoCao(4); Dizer(Ela, "que fofo!", 2.4); Festa(Ela, 3);
            yield return AoMesmoTempo(Abanar(3, true), Cada(Falando(4), Pulinhos(8))); Dizer(Ele, "bom garoto!", 2.2); SoltarDoCao(4);
            yield return AoMesmoTempo(Abanar(2.4, false), Cada(Falando(3), Rindo(5))); VoltarAoNormal();
        }
        IEnumerator Bolinha()                       // o João joga, ele busca e traz de volta
        {
            yield return EsperarCao(); var aqui = Mundo.Em(Ele.X); bool direita = aqui.Fim - Ela.X > Ele.X - aqui.Ini; int lado = direita ? 1 : -1; Func<double> perto = () => direita ? Ela.X + 62 * Escala : Ele.X - 62 * Escala;
            yield return CaoAte(perto, true); Cao.Dir = lado;
            for (int vez = 0; vez < 2; vez++)
            {
                double x0 = Ele.X - 24 * Escala, x1 = NaTela(perto() + lado * Sorteia(170, 330) * Escala, 40), tempo = .95; Dizer(Ele, vez == 0 ? "pega, gucci!" : "de novo!", 2); yield return AoMesmoTempo(Falando(2), Abanar(1.3, false));
                var b = bola = new Particula { Nome = "bola", X = x0, Y = 48 * Escala, Dura = 60, De = Cao }; Particulas.Add(b); Ele.Anim = "fala"; Ele.Quadro = 3;
                yield return AoMesmoTempo(Voar(b, x0, x1, tempo), Depois(.35, CaoAte(() => b.X - lado * 8 * Escala, true)));
                Particulas.Remove(b); bola = null; Cao.ComBola = true; yield return PausaCao(.2); yield return CaoAte(perto, true); Cao.ComBola = false; Cao.Dir = lado; if (vez == 0) Dizer(Ela, "boa, gucci!", 2); SoltarDoCao(3);
                yield return AoMesmoTempo(Abanar(1.6, true), Cada(Falando(1), Pulinhos(5)));
            }
            yield return Latir(2); Dizer(Ele, "bom garoto!", 2.2); SoltarDoCao(4); yield return AoMesmoTempo(Abanar(2.4, false), Cada(Falando(3), Pulinhos(6))); VoltarAoNormal();
        }
        IEnumerator Depois(double s, IEnumerator cena) { yield return PausaCao(s); yield return cena; }
        IEnumerator Voar(Particula b, double x0, double x1, double tempo)      // um arco e dois quiques
        {
            double ini = b.Y; for (double t = 0; t < tempo; t += dt) { double f = t / tempo; b.X = x0 + (x1 - x0) * f * .8; b.Y = ini * (1 - f) + 110 * Escala * 4 * f * (1 - f); yield return null; }
            for (double t = 0; t < .5; t += dt) { double f = t / .5; b.X = x0 + (x1 - x0) * (.8 + .2 * f); b.Y = Math.Abs(Math.Sin(f * 2 * Math.PI)) * 22 * (1 - f) * Escala; yield return null; }
            b.X = x1; b.Y = 0;
        }
        IEnumerator FotoDoGucci()                   // selfie dos três
        {
            yield return EsperarCao(); Dizer(Ela, "foto com o gucci!", 2.4); yield return AoMesmoTempo(Pulinhos(5), CaoAte(() => (Ele.X + Ela.X) / 2, true));
            string[] pose = { "fala", "nerd", "beijo" }; int[] qual = { 3, 1, 1 };
            for (int i = 0; i < 3; i++)
            {
                Ele.Anim = pose[i]; Ele.Quadro = qual[i]; Cao.Anim = i == 1 ? "senta" : "feliz"; Cao.Quadro = i == 1 ? 3 : 0; if (i == 0) Dizer(Ela, "xis!", 1.6);
                yield return Anima(Ela, "selfie", i * 2, 1.3, i * 2 + 1, .12, i * 2, .1, i * 2 + 1, .14, i * 2, .8);
            }
            Dizer(Ela, "ficou linda!", 2); Festa(Ela, 3); SoltarDoCao(3); yield return AoMesmoTempo(Abanar(2.4, true), Cada(Falando(3), Pulinhos(6))); VoltarAoNormal();
        }

        // ---------- desenho ----------
        /// <summary>Muda quando o desenho dele muda; se for igual ao de antes, a janela só anda e não gasta nada.</summary>
        public string RetratoDoCao()
        {
            if (Cao.Fala != null || Particulas.Any(p => p.De == Cao)) return null;
            string nome; int q; Pose(Cao, out nome, out q); return nome + q % Desenhos.Quantos(nome) + Cao.Dir + Cao.ComBola + MostrarNicks + Escala + (caoNaCena ? CenaAtual : "");
        }
        void DesenharCao(Graphics g, double ox, double chao)
        {
            string nome; int q; Pose(Cao, out nome, out q); double e = Escala; Desenhos.Desenhar(g, nome, q, Cao.X + ox, chao - Cao.Y, Cao.Dir, e);
            if (Cao.ComBola) Desenhos.Desenhar(g, "bola", 0, Cao.X + ox + 9 * Cao.Dir * e, chao - Cao.Y - 17 * e, 1, e);
            if (MostrarNicks && Cao.Fala == null && !(caoNaCena && CenaAtual == "fotogucci")) Desenhos.Nick(g, "Gucci", Cao.X + ox, chao - Cao.Y - (Desenhos.Altura(nome) + 2) * e, e);
        }
    }
}
