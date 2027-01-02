using System;
using System.Collections;
using System.Linq;

namespace JoaoEAna
{
    /// <summary>As cenas com os cachorros. Cada programa cuida só do próprio cachorro; quando os dois brincam juntos, "Esperar" mantém os dois no mesmo ponto da cena.</summary>
    abstract partial class Vida
    {
        public Cao Cao { get; protected set; }
        public readonly EstadoCao EuCao = new EstadoCao { Latidos = Environment.TickCount }, OutroCao = new EstadoCao();
        /// <summary>A cena pedida é com o cachorro e ele está escondido: traz de volta.</summary>
        public Action TrazerCao;
        static readonly string[] ComCao = { "chamar", "bolinha" };
        /// <summary>Desta em diante, as cenas juntas precisam dos dois cachorros.</summary>
        public const int PrimeiraComCaes = 16;
        public double Encontro { get { return encontro; } }
        public bool Rodando { get { return Anim == "roda"; } }
        public double EscalaDosDois { get { return Outro.Vivo ? Math.Max(Escala, Outro.Escala) : Escala; } }

        protected bool Pode(string cena) { return Cao.Ligado || !ComCao.Contains(cena); }
        protected bool PodeJunto(int cena) { return cena < PrimeiraComCaes || Cao.Ligado && OutroCao.Visivel; }
        /// <summary>A cena de agora é com o cachorro, mesmo que ainda não tenha chegado a vez dele.</summary>
        bool CenaComCao { get { return Cao.NaCena || ComCao.Contains(CenaAtual) || Eu.Vez != 0 && (aceito ? CenaAtual == "juntos-bolinha" || CenaAtual == "juntos-pegapega" || CenaAtual == "juntos-fotocaes" : Eu.Cena >= PrimeiraComCaes); } }
        /// <summary>Pegaram ou esconderam o cachorro: se a cena era com ele, o dono vai fazer outra coisa.</summary>
        public void SemCao(bool escondeu) { if ((escondeu ? CenaComCao : Cao.NaCena) && !NaMao) { Calar(); CenaAtual = "pausa"; Anim = "frente"; Dir = 1; Recomecar(Depois(Pausa(.5))); } }

        /// <summary>Contente, sem dizer nada: cada vez dura uns 0,65 s.</summary>
        protected abstract IEnumerator Alegre(int vezes);
        /// <summary>O braço depois de jogar a bolinha.</summary>
        protected abstract void Jogou();
        string Dele { get { return Cao.Nome.ToLowerInvariant(); } }

        IEnumerator Chamar()                        // ele dá uma volta em torno do dono e faz festa
        {
            yield return Cao.Vez(); Dizer("vem, " + Dele + "!", 2); int l = Cao.X < X ? -1 : 1;
            yield return AoMesmoTempo(Alegre(3), Correr(() => X - l * 70 * Escala, () => X + l * 62 * Escala)); Cao.Dir = -l;
            yield return Cao.Latir(2); Cao.Coracoes(4); Dizer("bom garoto!", 2.4); Coracoes(3);
            yield return AoMesmoTempo(Cao.Abanar(3, true), Alegre(5)); yield return Cao.Abanar(1.2, false); Cao.Livre();
        }
        IEnumerator Correr(params Func<double>[] lugares) { foreach (var l in lugares) yield return Cao.Ate(l); }

        IEnumerator Bolinha()
        {
            yield return Cao.Vez(); yield return Jogar("pega, " + Dele + "!"); yield return Jogar("de novo!");
            yield return Cao.Latir(1); Dizer("bom garoto!", 2.2); Cao.Coracoes(3); yield return AoMesmoTempo(Cao.Abanar(2.4, false), Alegre(3)); Cao.Livre();
        }
        /// <summary>Joga para o lado em que ele fica; se não há espaço, para o lado que tiver mais.</summary>
        IEnumerator Jogar(string frase)
        {
            var tela = Mundo.Em(X); double k = Escala; Func<int, double> sobra = s => s > 0 ? tela.Fim - X : X - tela.Ini;
            int l = sobra(Cao.Lado) > 230 * k || sobra(Cao.Lado) >= sobra(-Cao.Lado) ? Cao.Lado : -Cao.Lado;
            yield return Cao.Ate(() => X + l * 62 * k); Cao.Dir = l; Dizer(frase, 2); yield return AoMesmoTempo(Alegre(2), Cao.Abanar(1.3, false));
            double x0 = X + l * 22 * k, x1 = Limitar(X + l * Sorteia(230, 390) * k, tela.Ini + 40 * k, tela.Fim - 40 * k); Jogou();
            yield return AoMesmoTempo(Cao.Voar(x0, x1), Cao.Buscar(x1, l)); Cao.Abocanhar(); yield return Pausa(.2);
            yield return Cao.Ate(() => X + l * 62 * k); Cao.ComBola = false; Cao.Dir = -l; Dizer("boa, " + Dele + "!", 2); Cao.Coracoes(3);
            yield return AoMesmoTempo(Cao.Abanar(1.6, true), Alegre(3));
        }

        // ---------- com os dois programas abertos ----------
        bool SouEle { get { return Lado < 0; } }
        protected IEnumerator BolinhaJuntos()                 // primeiro o João com o Thor, depois a Ana com o Gucci
        {
            yield return Cao.Vez(); yield return Cao.Ate(Cao.Lugar); yield return Esperar(2);
            for (int vez = 0; vez < 2; vez++)
            {
                if (vez == 0 == SouEle) yield return Jogar("pega, " + Dele + "!");
                else yield return Enquanto(Esperar(3 + vez), () => Cao.Sentado(1));
                Anim = "frente"; yield return Esperar(3 + vez);
            }
            yield return Cao.Latir(1); if (SouEle) Dizer("bons garotos!", 2.2); Cao.Coracoes(3); yield return AoMesmoTempo(Cao.Abanar(2.4, false), Alegre(3)); Cao.Livre();
        }
        protected IEnumerator PegaPega()                      // um corre atrás do outro em volta do casal, e depois trocam
        {
            yield return Cao.Vez(); yield return Cao.Ate(Cao.Lugar); yield return Esperar(2); yield return Cao.Latir(1); yield return Esperar(3);
            if (!SouEle) Dizer("olha eles!", 2);
            yield return Enquanto(Perseguir(), () => Alegre(1));
            Anim = "frente"; yield return Esperar(8); if (SouEle) Dizer("que bagunça!", 2); Cao.Coracoes(3); yield return AoMesmoTempo(Cao.Abanar(2.2, true), Alegre(3)); Cao.Livre();
        }
        IEnumerator Perseguir()
        {
            for (int volta = 0; volta < 4; volta++)
            {
                int l = volta % 2 == 0 ? 1 : -1; double k = EscalaDosDois; var tela = Mundo.Em(encontro);
                double ponta = l > 0 ? Math.Min(encontro + 232 * k, tela.Fim - 30 * k) : Math.Max(encontro - 232 * k, tela.Ini + 30 * k);
                if (volta == 2 && SouEle) yield return Cao.Latir(1);                                     // agora é a vez do Thor correr atrás
                if (volta < 2 == SouEle) { if (volta == 2) yield return Pausa(.5); yield return Cao.Ate(() => ponta); }
                else
                {
                    while ((OutroCao.X - Cao.X) * l < 60 * k && Math.Abs(ponta - OutroCao.X) > 4) { Cao.Anim = "senta"; yield return null; }      // só sai quando o outro abriu distância, para não correr grudado
                    yield return Cao.Ate(() => ponta - l * 62 * k);
                }
                yield return Esperar(4 + volta);
            }
            yield return Cao.Ate(Cao.Lugar);
        }
        protected IEnumerator FotoDosCaes()                   // os cachorros no meio dos dois
        {
            yield return Cao.Vez(); if (!SouEle) Dizer("foto com eles!", 2.4);
            yield return AoMesmoTempo(Alegre(3), Cao.Ate(() => encontro + Lado * 24 * EscalaDosDois)); Cao.Dir = Lado; Anim = "frente"; yield return Esperar(2);      // o rabo fica para fora
            for (int i = 0; i < 3; i++) { Cao.Posar(i == 1 != SouEle); yield return Posar(i); yield return Esperar(3 + i); }
            if (!SouEle) Dizer("ficou linda!", 2); Cao.Coracoes(3); yield return AoMesmoTempo(Cao.Abanar(2.4, true), Alegre(3)); Cao.Livre();
        }
        /// <summary>A pose de cada uma das três fotos.</summary>
        protected abstract IEnumerator Posar(int i);
    }
}
