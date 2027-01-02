using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace JoaoEAna
{
    /// <summary>As cenas do João e os lembretes de água e comida.</summary>
    class Joao : Vida
    {
        public static readonly string[] Apelidos = { "princesa", "neném", "meu amor", "churrinhos", "minha artesã" };
        const double CadaCarinho = 300;                       // de quantos em quantos segundos ele se declara sozinho
        public override string Nome { get { return "João"; } }
        public override bool TemLembretes { get { return true; } }
        public override string[,] Menu { get { return new[,] { { "Dizer \"eu te amo\"", "fala" }, { "Fazer o nerd", "nerd" }, { "Mandar beijo", "beijo" }, { "Ouvir música", "musica" }, { "Jogar Game Boy", "gameboy" }, { "Tomar um Monster", "monster" }, { "Deitar e dormir", "dormir" }, { "Chamar o Thor", "chamar" }, { "Jogar a bolinha", "bolinha" }, { "Passear", "passeio" } }; } }

        /// <summary>Avisa se ela confirmou o lembrete (true) ou se é para lembrar de novo mais tarde (false).</summary>
        public Action<string, bool> Respondeu = (tipo, sim) => { };
        readonly Queue<KeyValuePair<string, string>> fila = new Queue<KeyValuePair<string, string>>();     // lembretes esperando a vez: tipo e texto
        string lembrete, apelido; double proximaFrase = CadaCarinho;
        /// <summary>A declaração, com um apelido diferente do da última vez. Recomeça a contagem.</summary>
        string Carinho() { proximaFrase = CadaCarinho; var outros = Apelidos.Where(a => a != apelido).ToArray(); apelido = outros[sorte.Next(outros.Length)]; return "eu te amo\n" + apelido + " \u2665"; }
        bool Dormindo { get { return Anim == "dorme" || Anim == "bocejo"; } }
        public bool Lembrando { get { return lembrete != null; } }

        public Joao(int? semente = null) : base(semente)
        {
            cenas["musica"] = Musica; cenas["beijo"] = Beijo; cenas["gameboy"] = GameBoy; cenas["dormir"] = Dormir; cenas["nerd"] = Nerd; cenas["fala"] = Fala; cenas["monster"] = Monster;
            Cao = new Cao(this, sorte, "Thor", -1, 12, 22);
        }
        protected override IEnumerator Oi() { return Fala(); }
        public override void Pedir(string nome)
        {
            if (!cenas.ContainsKey(nome) || NoAr) return;
            if (lembrete != null) Encerrar(false);
            base.Pedir(nome);
        }
        public override void Pegar() { if (lembrete != null) Encerrar(false); base.Pegar(); }
        /// <summary>Clique nele: confirma o lembrete, acorda ou ganha um beijo.</summary>
        public override void Tocar()
        {
            if (NoAr) return;
            if (lembrete != null) { Encerrar(true); Recomecar(Obrigado()); return; }
            Coracoes(6); Pedir("beijo");
        }
        public void Lembrar(string tipo, string texto) { if (lembrete != tipo && fila.All(f => f.Key != tipo)) fila.Enqueue(new KeyValuePair<string, string>(tipo, texto)); }
        void Encerrar(bool sim) { var tipo = lembrete; lembrete = null; Calar(); Respondeu(tipo, sim); }


        protected override void UmPasso(double segundos)
        {
            if (Outro.Vivo && conhecia && Outro.Pedido != pedidoVisto) PedirJunto(Outro.PedidoCena);
            conhecia = Outro.Vivo; pedidoVisto = Outro.Pedido;
            if (Outro.Vivo) proximoEncontro -= segundos; else proximoEncontro = 12;
            if (fila.Count > 0 && lembrete == null && !ComOOutro && !NoAr && CenaAtual != "chegando") { var f = fila.Dequeue(); lembrete = f.Key; Calar(); Recomecar(Lembrete(f.Key, f.Value)); }
            base.UmPasso(segundos);
            proximaFrase -= segundos;                            // com a Ana por perto ele se declara para ela (EntreCenas); sozinho, fala o que estiver fazendo
            if (proximaFrase <= (Outro.Vivo ? -90 : 0) && Balao == null && !Dormindo && !ComOOutro && lembrete == null && !NaMao && CenaAtual != "chegando") Dizer(Carinho(), 4.5);
        }

        // ---------- os dois juntos ----------
        /// <summary>O monitor onde está o mouse: é lá que ele dá os lembretes.</summary>
        public Tela Foco;
        bool conhecia; int pedidoVisto, vez = Environment.TickCount & 0xffffff; double proximoEncontro = 12; readonly Queue<int> proximas = new Queue<int>();
        protected override int Lado { get { return -1; } }
        /// <summary>Convida a Ana e espera ela aceitar. Ele vai até o monitor onde ela está.</summary>
        IEnumerator Convidar(int cena, bool urgente)
        {
            var dela = Mundo.Em(Outro.X); double k = Math.Max(Escala, Outro.Escala), folga = Math.Min((cena == 16 || cena == 17 ? 300 : 165) * k, dela.Area.Width / 2.0), meio = Mundo.Em(X) == dela ? (X + Outro.X) / 2 : Outro.X;
            meio = Limitar(meio, dela.Ini + folga, dela.Fim - folga); proximoEncontro = Sorteia(35, 70);
            if (dela.Ini < Min || dela.Fim > Max) yield break;
            Eu.Passo = 0; Eu.Cena = cena; Eu.Meio = meio; Eu.Urgente = urgente; Eu.Vez = ++vez; Anim = "frente"; Dir = 1;
            for (double s = 0; s < 12 && Outro.Vivo; s += dt) { if (Outro.Vez == Eu.Vez) { yield return Junto(cena, meio); yield break; } yield return null; }
            Eu.Vez = 0; proximoEncontro = 8;                        // ela estava ocupada: tenta daqui a pouco
        }
        protected override IEnumerator EntreCenas()
        {
            if (!Outro.Vivo) yield break;
            if (proximaFrase <= 0) { yield return Convidar(Declaracao, false); yield break; }
            if (proximoEncontro > 0) yield break;
            int cena; do { if (proximas.Count == 0) foreach (int c in Enumerable.Range(0, CenasJuntos.GetLength(0)).Where(c => c != Declaracao).OrderBy(c => sorte.Next())) proximas.Enqueue(c);
            cena = proximas.Dequeue(); } while (!PodeJunto(cena));
            yield return Convidar(cena, false); if (proximoEncontro == 8) proximas.Enqueue(cena);
        }
        public override void PedirJunto(int cena)
        {
            if (!Outro.Vivo || NoAr || CenaAtual == "chegando") return;
            if (lembrete != null) Encerrar(false);
            if (cena >= PrimeiraComCaes && !Cao.Ligado) TrazerCao();
            Calar(); CenaAtual = "pausa"; Recomecar(Depois(Convidar(cena, true)));
        }
        protected override IEnumerator Parte(string cena)
        {
            switch (cena)
            {
                case "bolinha": yield return BolinhaJuntos(); break;
                case "pegapega": yield return PegaPega(); break;
                case "fotocaes": yield return FotoDosCaes(); break;
                case "musica":
                    Dizer("bora dançar?", 2); yield return Repetir(3, "fala", 1, .18, 0, .18, 2, .16, 0, .16); yield return Esperar(2);
                    yield return Musica(); Coracoes(4); break;
                case "chocolate":
                case "coca":
                    string da = cena == "coca" ? "dacoca" : "dachoco";
                    Dizer("pra você!", 2.6); yield return Repetir(4, da, 0, .35, 1, .35); yield return Esperar(2);      // ela pega
                    yield return Quadros("fala", 0, .4); yield return Esperar(3);
                    yield return Gesto(); yield return Quadros("frente", 0, .1); yield return Esperar(4); Coracoes(3); yield return Quadros("fala", 0, 1); break;
                case "roda":
                    Dizer("segura minha mão!", 2); yield return Repetir(3, "fala", 1, .18, 0, .18, 2, .16, 0, .16); yield return Esperar(2);
                    yield return Roda(8); yield return Repetir(3, "fala", 1, .2, 0, .2); break;
                case "dormir":
                    Dir = -1; Dizer("que soninho...", 2); yield return Quadros("bocejo", 0, 1.4, 1, .8); yield return Esperar(2);
                    for (int i = 0; i < 12; i++) { Soltar("z", -12, 84, i % 2 == 0 ? .8 : 1.1); yield return Quadros("sono", 0, 1.1, 1, 1.1); }
                    yield return Quadros("bocejo", 1, .6, 0, 1); break;
                case "pizza":
                case "hamburguer":
                    string come = cena == "pizza" ? "pizza" : "comer";
                    Dizer(cena == "pizza" ? "bora comer\numa pizza?" : "bora comer um\nhambúrguer?", 2.4); yield return Repetir(3, "fala", 1, .18, 0, .18, 2, .16, 0, .2); yield return Esperar(2);
                    for (int i = 0; i < 6; i++) yield return Quadros(come, 0, .7, 1, .45, 2, .22, 3, .22, 2, .22, 3, .22, 2, .22, 3, .22);
                    yield return Esperar(3); Dizer("bom demais!", 2); yield return Repetir(3, "fala", 1, .2, 0, .2, 2, .15, 0, .15); break;
                case "raiva":
                    yield return Quadros("susto", 1, .1); yield return Esperar(2);                                       // ela: hunf!
                    Dizer("o que eu fiz?", 2); yield return Quadros("susto", 0, 2.2, 1, .1); yield return Esperar(3); yield return Esperar(4);      // ela: você sabe!
                    Dir = 1; Dizer("me perdoa!", 3); for (int i = 0; i < 4; i++) { Gota(); yield return Quadros("perdao", 0, .4, 1, .4); }
                    yield return Esperar(5); yield return Esperar(6);                                                 // ela: não!
                    Dizer("por favorzinho!", 3); for (int i = 0; i < 3; i++) { Gota(); yield return Quadros("perdao", 2, .7, 0, .3, 1, .3); }
                    yield return Esperar(7); yield return Esperar(8);                                                 // ela ri
                    yield return Gesto(); yield return Beijo(); break;
                case "declaracao": yield return Fala(); yield return Esperar(2); yield return Gesto(); break;
                case "nerd":
                    yield return Nerd(); yield return Esperar(2); yield return Repetir(5, "nerd", 1, .2, 2, .18, 0, .16, 2, .18); break;
                case "ciume":                                                                                 // beijo para a tela... e o dela?
                    yield return Beijo(); yield return Quadros("frente", 0, .1); yield return Esperar(2); yield return Esperar(3);
                    Dizer("toma o seu!", 2); Coracoes(3); yield return Quadros("beijo", 1, .5, 2, .6, 3, .6); Coracoes(4); yield return Esperar(4); yield return Gesto(); break;
                case "gameboy": Dir = 1; yield return GameBoy(1, 10); yield return Esperar(2); yield return Gesto(); break;
                case "soneca":
                    Dir = -1; Dizer("que soninho...", 2); yield return Quadros("bocejo", 0, 1.4, 1, .8); yield return Cochilo(4); yield return Esperar(2);
                    yield return Cochilo(2); yield return Esperar(3); Dizer("ei!", 1.5); yield return Quadros("susto", 0, 1.5); yield return Esperar(4); yield return Quadros("susto", 1, 1.4, 0, .6); break;
                case "monster":                                                                               // ela oferece, ele toma
                    yield return Esperar(2); Sabor = Eu.Vez * 7 % Sabores; Dizer("opa, quero!", 2); yield return Quadros("monster", 0, 2.2); yield return Esperar(3);
                    yield return Beber(); yield return Esperar(4); Dizer("obrigado amor!", 2.5); yield return Gesto(); break;
                case "maquiagem": yield return Esperar(2); Dizer("que linda!", 2.5); yield return Gesto(); break;
                case "selfie":
                    yield return Esperar(2); yield return Quadros("fala", 3, .1); yield return Esperar(3); yield return Quadros("nerd", 1, .1); yield return Esperar(4); yield return Quadros("beijo", 1, .1);
                    yield return Esperar(5); yield return Gesto(); break;
            }
        }
        protected override IEnumerator Alegre(int vezes) { return Repetir(vezes, "fala", 1, .18, 0, .16, 2, .16, 0, .14); }
        protected override void Jogou() { Anim = "fala"; Quadro = 3; Dir = 1; }
        protected override IEnumerator Posar(int i) { return Quadros(i == 0 ? "fala" : i == 1 ? "nerd" : "beijo", i == 0 ? 3 : 1, .1); }
        void Gota() { Soltar("gota", 20, 62, .7); Particulas[Particulas.Count - 1].V = -38 * Escala; Particulas[Particulas.Count - 1].Dura = 1; }

        // ---------- cenas ----------
        IEnumerator Fala()
        {
            Dizer(Carinho(), 4.5); yield return Repetir(6, "fala", 1, .16, 0, .1, 2, .14, 0, .12);
            Coracoes(4); yield return Quadros("fala", 3, .8, 0, .8);
        }
        IEnumerator Gesto() { Coracoes(4); yield return Repetir(5, "fala", 1, .18, 0, .16, 2, .16, 0, .14); }      // carinho sem palavras
        IEnumerator Nerd()                          // o emoji: óculos, dentões e dedo para cima
        {
            yield return Quadros("nerd", 0, .5); Dizer("tecnicamente...", 3);
            for (int i = 0; i < 7; i++) yield return Quadros("nerd", 1, .2, 2, .18, 0, .16, 2, .18);
            yield return Quadros("nerd", 0, 1);
        }
        IEnumerator Musica()
        {
            for (int i = 0; i < 22; i++) { Soltar(sorte.Next(2) == 0 ? "nota" : "notas", (i % 2 == 0 ? -1 : 1) * Sorteia(30, 44), Sorteia(80, 105)); yield return Quadros("musica", 0, .15, 1, .13, 2, .15, 3, .13); }
        }
        IEnumerator Beijo()                         // manda o beijo e o coração vem na direção da tela
        {
            yield return Quadros("beijo", 0, .45, 1, .55);
            for (int i = 0; i < 2; i++)
            {
                Particulas.Add(new Particula { Nome = "coracao", X = X - 30 * Escala, Y = Y + 72 * Escala, NaTela = true, Dura = 1.3 });
                yield return Quadros("beijo", 2, .55, 3, .75); if (i == 0) yield return Quadros("beijo", 1, .4);
            }
        }
        IEnumerator Monster()                       // um dos 15 sabores, sorteado
        {
            Sabor = sorte.Next(Sabores); Dizer("hora do monster!", 2.2); yield return Quadros("monster", 0, 2.2);
            yield return Beber(); Dizer("energia!", 2); for (int i = 0; i < 2; i++) { Vy = 260 * Escala; yield return Quadros("fala", 1, .5); } yield return Quadros("fala", 0, .8);
        }
        IEnumerator Beber()
        {
            Anim = "monster"; Dir = 1; Quadro = 1; yield return Pausa(.6); Dizer("tsss!", 1.2); for (int i = 0; i < 9; i++) { Soltar("bolha", Sorteia(-6, 10), Sorteia(60, 68), Sorteia(.7, 1.2)); yield return Pausa(.08); }
            yield return Pausa(.5); yield return Repetir(3, "monster", 2, 1.2, 1, .7); Dizer("ahhh!", 1.8); yield return Quadros("monster", 3, 1.8);
        }
        IEnumerator GameBoy() { return GameBoy(sorte.Next(2) * 2 - 1, 20); }
        IEnumerator GameBoy(int lado, int vezes)
        {
            Dir = lado;
            for (int i = 0; i < vezes; i++) yield return Quadros("gameboy", 0, .2, 2, .12, 1, .2, 2, .1, 3, .2);
            yield return ComFrase("passei de fase!", 2.2, "gameboy");
        }
        IEnumerator ComFrase(string texto, double s, string anim) { Dizer(texto, s); yield return Quadros(anim, 0, .4, 2, .4, 0, .4, 2, .4); }
        IEnumerator Dormir()
        {
            yield return Ir(Limitar(X, Mundo.Em(X).Ini + 90 * Escala, Mundo.Em(X).Fim - 90 * Escala), false); Dir = sorte.Next(2) * 2 - 1;
            Calar(); yield return Quadros("bocejo", 0, 1.2, 1, .8);
            yield return Cochilo(12); yield return Quadros("bocejo", 1, .5, 0, 1);
        }
        IEnumerator Cochilo(int vezes) { for (int i = 0; i < vezes; i++) { Soltar("z", Dir * -20, 62, i % 2 == 0 ? .8 : 1.1); yield return Quadros("dorme", 0, 1.1, 1, 1.1); } }

        // ---------- lembretes ----------
        IEnumerator Lembrete(string tipo, string texto)
        {
            CenaAtual = tipo;
            var onde = Foco != null && Foco.Ini >= Min && Foco.Fim <= Max ? Foco : Mundo.Em(X); double quarto = onde.Area.Width / 4.0;      // corre para o monitor em que ela está mexendo
            if (X < onde.Ini + quarto || X > onde.Fim - quarto) yield return Ir(onde.Ini + Sorteia(1.4, 2.6) * quarto, true);
            Dizer(texto, 9999); Vy = 260 * Escala;                                                             // dá um pulinho para chamar atenção
            for (int i = 0; i < 18; i++)
                if (tipo == "agua") yield return Quadros("agua", 0, 1.1, 1, .5, 2, .9, 1, .3, 3, .7);
                else yield return Quadros("comer", 0, .9, 1, .4, 2, .22, 3, .22, 2, .22, 3, .22, 2, .22, 3, .22, 2, .22, 0, .4);
            Encerrar(false); Dizer("depois eu\nlembro de novo", 3); Anim = "frente"; yield return Pausa(3);
            yield return Roteiro(null);
        }
        IEnumerator Obrigado()
        {
            CenaAtual = "obrigado"; Dizer("boa!", 3.5); Coracoes(8); yield return Quadros("fala", 1, .2, 0, .2, 1, .2, 0, 1); yield return Beijo(); yield return Roteiro(null);
        }
    }
}
