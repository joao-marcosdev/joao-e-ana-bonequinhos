using System;
using System.Collections;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Linq;

namespace JoaoEAna
{
    /// <summary>O que um boneco conta para o outro.</summary>
    class Estado
    {
        public bool Vivo, Urgente, Falando, NoMenu; public double X, Escala = 1;
        public int Vez, Cena, Passo; public double Meio;      // a cena combinada: número do convite, qual cena, em que passo está e onde se encontram
        public long Janela; public int Pedido, PedidoCena;                       // a Ana pede ao João (ele é quem convida) pelo menu dela
    }

    /// <summary>
    /// Liga o Joao.exe ao Ana.exe por um pedacinho de memória que os dois programas enxergam. Nada passa pela internet.
    /// Cada um escreve só na sua metade e lê a do outro.
    /// </summary>
    class Ligacao : IDisposable
    {
        const int Metade = 64; readonly MemoryMappedFile arquivo; readonly MemoryMappedFile arquivoCaes; readonly MemoryMappedViewAccessor m, c; readonly int eu, outro;
        public Ligacao(bool joao)
        {
            eu = joao ? 0 : Metade; outro = Metade - eu;
            try { arquivo = MemoryMappedFile.CreateOrOpen("JoaoEAna-juntos", 2 * Metade); m = arquivo.CreateViewAccessor(); arquivoCaes = MemoryMappedFile.CreateOrOpen("JoaoEAna-caes", Metade); c = arquivoCaes.CreateViewAccessor(); }
            catch (IOException) { } catch (UnauthorizedAccessException) { }      // sem ligação, cada um vive sozinho
        }
        public void Trocar(Estado e, Estado o)
        {
            if (m == null) return;
            m.Write(eu + 4, e.Passo); m.Write(eu + 8, e.Cena); m.Write(eu + 12, e.PedidoCena); m.Write(eu + 16, e.Pedido); m.Write(eu + 20, e.Urgente ? 1 : 0);
            m.Write(eu + 24, e.X); m.Write(eu + 56, e.Janela); m.Write(eu + 32, e.Meio); m.Write(eu + 40, e.Escala); m.Write(eu + 52, (e.Vivo ? 1 : 0) + (e.Falando ? 2 : 0) + (e.NoMenu ? 4 : 0)); m.Write(eu, Environment.TickCount);
            m.Write(eu + 48, e.Vez);                         // por último: quando o outro vê o número novo, o resto já está lá
            o.Vez = m.ReadInt32(outro + 48); int sinais = m.ReadInt32(outro + 52); o.Falando = (sinais & 2) != 0; o.NoMenu = (sinais & 4) != 0; o.Vivo = (sinais & 1) != 0 && Math.Abs((long)unchecked(Environment.TickCount - m.ReadInt32(outro))) < 2500;
            o.Passo = m.ReadInt32(outro + 4); o.Cena = m.ReadInt32(outro + 8); o.PedidoCena = m.ReadInt32(outro + 12); o.Pedido = m.ReadInt32(outro + 16); o.Urgente = m.ReadInt32(outro + 20) == 1;
            o.X = m.ReadDouble(outro + 24); o.Janela = m.ReadInt64(outro + 56); o.Meio = m.ReadDouble(outro + 32); o.Escala = Math.Max(1, m.ReadDouble(outro + 40));
        }
        /// <summary>Os cachorros ficam em outro pedacinho: uma versão antiga do programa não o conhece, e para ela tudo continua igual.</summary>
        public void Trocar(EstadoCao e, EstadoCao o)
        {
            if (c == null) return; int meu = eu / 2, dele = outro / 2;
            c.Write(meu + 8, e.X); c.Write(meu + 16, e.Latidos); c.Write(meu + 20, e.Dir); c.Write(meu + 4, (e.Existe ? 1 : 0) + (e.Visivel ? 2 : 0) + (e.Andando ? 4 : 0) + (e.Falando ? 8 : 0)); c.Write(meu, Environment.TickCount);
            int s = Math.Abs((long)unchecked(Environment.TickCount - c.ReadInt32(dele))) < 2500 ? c.ReadInt32(dele + 4) : 0; o.Existe = (s & 1) != 0; o.Visivel = (s & 2) != 0; o.Andando = (s & 4) != 0; o.Falando = (s & 8) != 0;
            o.X = c.ReadDouble(dele + 8); o.Latidos = c.ReadInt32(dele + 16); o.Dir = c.ReadInt32(dele + 20);
        }
        public void Dispose() { if (c != null) { c.Write(eu / 2 + 4, 0); c.Dispose(); arquivoCaes.Dispose(); } if (m == null) return; m.Write(eu + 52, 0); m.Write(eu + 48, 0); m.Dispose(); arquivo.Dispose(); }
    }

    /// <summary>
    /// A parte comum das cenas dos dois. O João convida, a Ana aceita, os dois vão para o lugar combinado e cada um faz a sua parte.
    /// Esperar(n) segura um até o outro chegar no mesmo passo. Se um deles sai (clique, arrastar, fechar), o outro volta à vida normal.
    /// </summary>
    abstract partial class Vida
    {
        public static readonly string[,] CenasJuntos = { { "Ouvir música", "musica" }, { "João entregar chocolate", "chocolate" }, { "João entregar coca", "coca" }, { "Rodar de mãos dadas", "roda" }, { "Dormir sentados", "dormir" }, { "Comer pizza", "pizza" }, { "Comer hambúrguer", "hamburguer" }, { "Ana com raiva, João pede perdão", "raiva" },
            { "Se declarar", "declaracao" }, { "João nerd, Ana rindo", "nerd" }, { "Beijo na tela e ciúme", "ciume" }, { "Torcer no Game Boy", "gameboy" }, { "Foto do João dormindo", "soneca" }, { "Elogiar a maquiagem", "maquiagem" }, { "Tirar selfies", "selfie" }, { "Ana oferecer Monster", "monster" },
            { "Jogar bolinha para os cachorros", "bolinha" }, { "Pega-pega dos cachorros", "pegapega" }, { "Foto com os cachorros", "fotocaes" } };
        protected const int Declaracao = 8;
        const double Raio = 23;
        static readonly double[] Distancia = { 84, 92, 92, Raio * 2, 66, 84, 84, 90, 84, 88, 88, 92, 124, 88, 92, 92, 100, 84, 160 };
        const int Fim = 99;
        public readonly Estado Eu = new Estado { Pedido = Environment.TickCount }, Outro = new Estado();
        public bool ComOOutro { get { return aceito; } }
        bool aceito; double encontro;
        /// <summary>Quando os dois se cruzam rodando: -1 = este está atrás do outro.</summary>
        public int Plano;
        /// <summary>Relógio comum aos dois programas, em segundos.</summary>
        public Func<double> Relogio = () => unchecked((uint)Environment.TickCount) / 1000.0;      // sem o uint, fica negativo depois de 24 dias ligado
        protected abstract int Lado { get; }                       // ele fica à esquerda (-1), ela à direita (1)
        protected abstract IEnumerator Parte(string cena);
        protected virtual IEnumerator EntreCenas() { return Pausa(0); }
        public abstract void PedirJunto(int cena);
        protected bool Disponivel { get { return entreCenas || CenaAtual == "passeio"; } }

        void Sair() { if (Cao.NaCena) Cao.Livre(); Eu.Vez = Eu.Passo = 0; aceito = entreCenas = false; Plano = 0; }
        void ConferirPar()
        {
            Eu.X = X; Eu.Escala = Escala; Eu.Falando = Balao != null;
            if (aceito && (!Outro.Vivo || Outro.Vez != Eu.Vez)) { Calar(); Recomecar(Voltar()); }
        }
        IEnumerator Voltar() { CenaAtual = "pausa"; Anim = "frente"; Dir = 1; yield return Pausa(1); yield return Roteiro(null); }
        protected IEnumerator Depois(IEnumerator cena) { yield return cena; yield return Roteiro(null); }
        protected IEnumerator Junto(int cena, double meio)
        {
            aceito = true; encontro = meio; Calar(); CenaAtual = "juntos-" + CenasJuntos[cena, 1];
            double destino = meio + Lado * Distancia[cena] / 2 * Math.Max(Escala, Outro.Escala);
            yield return Ir(destino, Math.Abs(destino - X) > 150 * Escala);
            yield return Esperar(1); yield return Parte(CenasJuntos[cena, 1]); yield return Esperar(Fim);
            Eu.Vez = Eu.Passo = 0; aceito = false; CenaAtual = "pausa"; Anim = "frente"; Dir = 1; if (Cao.NaCena) Cao.Livre();
        }
        protected IEnumerator Esperar(int passo)
        {
            Eu.Passo = passo;
            for (double s = 0; Outro.Passo < passo; s += dt) { if (s > 90) { Recomecar(Voltar()); yield break; } yield return null; }
        }
        /// <summary>Os dois giram em volta do ponto de encontro, sempre em lados opostos. O relógio comum mantém a roda certinha.</summary>
        protected IEnumerator Roda(int voltas)
        {
            const double volta = 1.5; double k = Math.Max(Escala, Outro.Escala);
            Anim = "roda"; Quadro = 0; Dir = -Lado; double ja = Math.Floor((Relogio() + .5) / volta) + 1;
            if (Lado < 0) { Eu.PedidoCena = (int)ja; while (Relogio() / volta < ja) yield return null; }      // o João marca a volta em que começam, com folga para a Ana ficar sabendo
            else for (double s = 0; ; s += dt)
                {
                    double agora = Relogio() / volta; int marcada = Outro.PedidoCena; if (marcada > agora - 2 && marcada <= agora) { ja = marcada; break; }
                    if (s > 3) { ja = Math.Floor(agora); break; }                          // não soube: começa assim mesmo
                    yield return null;
                }
            for (int feitas = -1; ;)
            {
                double r = Relogio() / volta, a = (r - Math.Floor(r)) * 2 * Math.PI, c = Lado * Math.Cos(a), s = Lado * Math.Sin(a);
                if ((int)(Math.Floor(r) - ja) != feitas) { feitas = (int)(Math.Floor(r) - ja); if (feitas < 0 || feitas >= voltas) break; Coracoes(1); }
                X = encontro + c * Raio * k;
                if (Math.Abs(c) > .6) { Quadro = (int)(r * 8) % 2; Dir = c < 0 ? 1 : -1; Plano = 0; }
                else { Quadro = s < 0 ? 2 : 3; Dir = 1; Plano = s < 0 ? -1 : 1; }           // de frente lá atrás, de costas aqui na frente
                yield return null;
            }
            if (Lado < 0) Eu.PedidoCena = 0;
            Plano = 0; X = encontro + Lado * Raio * k; Anim = "frente"; Dir = 1;
        }
        protected IEnumerator Repetir(int vezes, string anim, params double[] pares) { for (int i = 0; i < vezes; i++) yield return Quadros(anim, pares); }
    }
}
