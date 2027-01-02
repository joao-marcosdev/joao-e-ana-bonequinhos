using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace JoaoEAna
{
    /// <summary>Todas as cenas do casal. Para criar uma: escreva o método, registre em "cenas" e coloque no Menu.</summary>
    partial class Historia
    {
        /// <summary>O que aparece no menu: cada grupo é um submenu, com texto e nome da cena. Todas as cenas têm de estar aqui.</summary>
        public static readonly KeyValuePair<string, string[,]>[] Menu =
        {
            new KeyValuePair<string, string[,]>("Amor", new[,] { { "Dizer \"eu te amo\"", "fala" }, { "Beijar", "beijo" }, { "Abraçar", "abraco" }, { "Entregar a rosa", "flor" }, { "Girar no colo", "colo" }, { "Rodar de mãos dadas", "roda" },
                { "Passear de mãos dadas", "maos" }, { "Ficar juntinhos", "frente" }, { "Juntinhos de costas", "costas" }, { "Ana com raiva, João pede perdão", "raiva" } }),
            new KeyValuePair<string, string[,]>("Brincar", new[,] { { "Ouvir música", "musica" }, { "Tirar selfies", "selfie" }, { "Fazer maquiagem", "maquiagem" }, { "Jogar Game Boy", "gameboy" }, { "João nerd, Ana rindo", "nerd" },
                { "Beijo na tela e ciúme", "beijinho" }, { "Fazer caretas", "palhacada" }, { "Correr atrás dela", "corrida" }, { "Dar uma voltinha", "passeio" } }),
            new KeyValuePair<string, string[,]>("Comer e dormir", new[,] { { "Comer pizza", "pizza" }, { "Comer hambúrguer", "hamburguer" }, { "João entregar chocolate", "chocolate" }, { "João entregar coca", "coca" }, { "João tomar Monster", "monster" },
                { "Ana oferecer Monster", "oferta" }, { "Sentar juntos", "sentar" }, { "Dormir sentados", "dormir" }, { "Foto do João dormindo", "soneca" } }),
            new KeyValuePair<string, string[,]>("Gucci e Thor", new[,] { { "Chamar o Gucci", "gucci" }, { "Chamar o Thor", "thor" }, { "Jogar a bolinha", "bolinha" }, { "Brincar de pega-pega", "pegapega" }, { "Foto com os cachorros", "fotocaes" } }),
        };
        public static readonly string[] Apelidos = { "princesa", "neném", "meu amor", "churrinhos", "minha artesã" };
        const double CadaCarinho = 300;             // de quantos em quantos segundos ele se declara sozinho
        public const int Sabores = 15;              // latas de Monster
        /// <summary>Cenas em que cada um tem o seu desenho, e a distância entre os dois.</summary>
        static readonly Dictionary<string, double> distancia = new Dictionary<string, double>
        {
            ["fala"] = 84, ["nerd"] = 88, ["beijinho"] = 88, ["gameboy"] = 92, ["soneca"] = 124, ["maquiagem"] = 88, ["selfie"] = 92, ["musica"] = 84, ["chocolate"] = 92, ["coca"] = 92,
            ["monster"] = 92, ["oferta"] = 92, ["roda"] = 46, ["dormir"] = 66, ["pizza"] = 84, ["hamburguer"] = 84, ["raiva"] = 90, ["gucci"] = 124, ["thor"] = 124, ["bolinha"] = 84, ["pegapega"] = 84, ["fotocaes"] = 160,
        };
        readonly Dictionary<string, Func<IEnumerator>> cenas;
        List<string> vistas = new List<string>(); string apelido; double semCarinho = CadaCarinho;

        public Historia(int? semente = null)
        {
            sorte = semente.HasValue ? new Random(semente.Value) : new Random();
            cenas = new Dictionary<string, Func<IEnumerator>>
            {
                ["abraco"] = Abraco, ["flor"] = Flor, ["palhacada"] = Palhacada, ["maos"] = Maos, ["colo"] = Colo, ["sentar"] = Sentar,
                ["corrida"] = Corrida, ["costas"] = Costas, ["beijo"] = Beijo, ["frente"] = Frente, ["passeio"] = Passeio,
                ["fala"] = Fala, ["nerd"] = Nerd, ["beijinho"] = Beijinho, ["gameboy"] = GameBoy, ["soneca"] = Soneca, ["maquiagem"] = Maquiagem, ["selfie"] = Selfie, ["musica"] = Musica,
                ["chocolate"] = Chocolate, ["coca"] = Coca, ["monster"] = Monster, ["oferta"] = Oferta, ["roda"] = Roda, ["dormir"] = Dormir,
                ["pizza"] = () => Lanche("bora comer\numa pizza?", "pizza", "pizza"), ["hamburguer"] = () => Lanche("bora comer um\nhambúrguer?", "comer", "hamburguer"), ["raiva"] = Raiva,
                ["gucci"] = () => Chamar(Gucci), ["thor"] = () => Chamar(Thor), ["bolinha"] = Bolinha, ["pegapega"] = PegaPega, ["fotocaes"] = FotoDosCaes,
            };
        }
        public IEnumerable<string> Cenas { get { return cenas.Keys; } }

        // ---------- a ordem das cenas ----------
        IEnumerator Roteiro(string pedida, bool chegando)
        {
            while (NoAr) yield return null;         // pediram uma cena com alguém ainda caindo
            yield return Encontrar(chegando || pedida != null || sorte.Next(2) == 0, pedida != null);      // se você pediu, eles vão correndo
            if (pedida != null) yield return Apresentar(pedida);
            while (true)
            {
                if (semCarinho >= CadaCarinho) yield return Apresentar("fala");      // a declaração tem hora certa, fora do sorteio
                var faltam = cenas.Keys.Where(c => c != "passeio" && c != "fala" && !vistas.Contains(c) && Pode(c)).ToList();
                if (faltam.Count == 0) { vistas = vistas.Skip(vistas.Count - 3).ToList(); continue; }      // viu todas: recomeça, sem repetir as últimas
                yield return Apresentar(faltam[sorte.Next(faltam.Count)]);
                if (sorte.Next(4) == 0) yield return Apresentar("passeio");
                if (Mundo.Telas.Count > 1 && sorte.Next(4) == 0) yield return Mudar();      // de vez em quando eles vão para o outro monitor
            }
        }
        IEnumerator Apresentar(string nome)
        {
            CenaAtual = nome; vistas.Remove(nome); vistas.Add(nome); double d;
            if (distancia.TryGetValue(nome, out d)) yield return Posicionar(d); else if (nome != "passeio") yield return Pertinho();
            yield return cenas[nome]();
            Limpar(); Olhar(); yield return Pausa(.3);
        }

        // ---------- cenas em que os dois são um desenho só ----------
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
            yield return Ir(Par, Par.X + Math.Sign(alvo - Par.X) * Math.Min(420 * Escala, Math.Abs(alvo - Par.X))); yield return Ir(Par, NaTela(Par.X, 80));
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
                double longe = Math.Abs(i / (total - 1.0) - .5) * 2;
                yield return Quadros(.13, 1 + i % 4, .085 + .1 * longe * longe);
            }
            yield return Quadros(.25, 0, .4, 5, .4, 0, .4, 5, .4);
            Par.Anim = "abraca"; yield return Quadros(.3, 1, .6); Soltar(); yield return Pausa(.3);
        }
        IEnumerator Corrida()                       // ela foge correndo, ele vai atrás e abraça
        {
            int lado = Ela.X > Largura / 2 ? -1 : 1;
            double alvo = NaTela(Ela.X + lado * Math.Min(Largura * .6, 700 * Escala), 95);
            yield return AoMesmoTempo(Ir(Ela, alvo, true), Atras(alvo - lado * 50 * Escala));
            Olhar(); yield return Pausa(.25); yield return Abraco();
        }
        IEnumerator Atras(double alvo) { yield return Pausa(.45); yield return Ir(Ele, alvo, true); }
        IEnumerator Passeio()                       // cada um dá uma voltinha e depois se encontram
        {
            double m = (Ele.X + Ela.X) / 2, d = 260 * Escala; int lado = Lado;
            yield return AoMesmoTempo(Ir(Ele, NaTela(m - lado * Sorteia(.5, 1) * d, 45)), Ir(Ela, NaTela(m + lado * Sorteia(.5, 1) * d, 45)));
            yield return Pausa(1.2); yield return Encontrar(sorte.Next(2) == 0);
        }

        // ---------- cenas: um faz, o outro reage ----------
        IEnumerator Fala()
        {
            var outros = Apelidos.Where(a => a != apelido).ToArray(); apelido = outros[sorte.Next(outros.Length)]; semCarinho = 0;
            Dizer(Ele, "eu te amo\n" + apelido + " \u2665", 4); yield return Falando(5); Festa(Ele, 4); Ele.Quadro = 3; yield return Pausa(.6);
            Dizer(Ela, "eu te amo mais!", 3); Festa(Ela, 5); yield return Cada(Falando(3), Pulinhos(8));
        }
        IEnumerator Nerd()                          // o emoji: óculos, dentões e dedo para cima
        {
            yield return Anima(Ele, "nerd", 0, .5); Dizer(Ele, "tecnicamente...", 3);
            yield return Vezes(4, Ele, "nerd", 1, .2, 2, .18, 0, .16, 2, .18); Dizer(Ela, "haha bobo!", 3);
            yield return Cada(Vezes(5, Ele, "nerd", 1, .2, 2, .18, 0, .16, 2, .18), Rindo(8)); Festa(Ela, 4); yield return Pausa(.5);
        }
        IEnumerator Beijinho()                      // ele manda beijo para a tela, ela fica com ciúme e ganha o dela
        {
            yield return Anima(Ele, "beijo", 0, .45, 1, .55);
            for (int i = 0; i < 2; i++)
            {
                Particulas.Add(new Particula { Nome = "coracao", X = Ele.X - 30 * Escala, Y = 72 * Escala, Dura = 1.3, NaTela = true });
                yield return Anima(Ele, "beijo", 2, .55, 3, .75); if (i == 0) yield return Anima(Ele, "beijo", 1, .4);
            }
            Ele.Anim = "frente"; Dizer(Ela, "e o meu?", 2); Raivinha(); yield return Anima(Ela, "raiva", 2, .8, 0, 1.2);
            Dizer(Ele, "vem cá!", 1.5); Ela.Anim = "frente"; yield return Falando(2); Calar(); yield return Pertinho(); Festa(Ela, 4); yield return Beijo();
        }
        IEnumerator GameBoy()
        {
            Ele.Dir = 1; Dizer(Ela, "você consegue!", 2);
            yield return Cada(Vezes(8, Ele, "gameboy", 0, .2, 2, .12, 1, .2, 2, .1, 3, .2), Pulinhos(3));
            Dizer(Ele, "passei de fase!", 2.2); yield return Anima(Ele, "gameboy", 0, .4, 2, .4, 0, .4, 2, .4);
            Dizer(Ela, "boa amor!", 2); Festa(Ela, 5); yield return Cada(Falando(3), Pulinhos(7));
        }
        IEnumerator Soneca()                        // ele dorme deitado e ela tira uma foto escondida
        {
            Ele.Dir = -1; Dizer(Ele, "que soninho...", 2); yield return Anima(Ele, "bocejo", 0, 1.4, 1, .8);
            yield return Cochilo(4); Dizer(Ela, "vou tirar foto", 2);
            yield return AoMesmoTempo(Cochilo(2), Anima(Ela, "selfie", 0, 2.2, 1, .12, 0, .1, 1, .14, 0, 1.4));
            Dizer(Ele, "ei!", 1.5); yield return Anima(Ele, "susto", 0, 1.3);
            Dizer(Ela, "que fofo!", 2.5); Festa(Ela, 4); yield return Cada(Anima(Ele, "susto", 1, 1.6, 0, .6), Rindo(6));
        }
        IEnumerator Cochilo(int n) { for (int i = 0; i < n; i++) { SoltarUm(Ele, "z", 20, 62, i % 2 == 0 ? .8 : 1.1); yield return Anima(Ele, "dorme", 0, 1.1, 1, 1.1); } }
        IEnumerator Maquiagem()                     // base, pincel, delineador... e o elogio
        {
            yield return Anima(Ela, "base", 0, 1); yield return Vezes(3, Ela, "base", 1, .38, 2, .28, 1, .2);
            yield return Vezes(4, Ela, "pincel", 1, .22, 2, .22, 0, .22, 2, .22); yield return Vezes(2, Ela, "delineador", 0, .7, 1, .55);
            Dizer(Ela, "pronta!", 2); yield return Pronta(3);
            Dizer(Ele, "que linda!", 2.5); Festa(Ele, 5); yield return Cada(Falando(4), Pronta(4));
        }
        IEnumerator Pronta(int n) { for (int i = 0; i < n; i++) { Brilhar(3); yield return Anima(Ela, "pronta", i % 2, .6); } }
        IEnumerator Selfie()                        // três fotos, cada uma com uma pose dele
        {
            Dizer(Ela, "vem tirar foto!", 1.8); yield return Pulinhos(5); string[] pose = { "fala", "nerd", "beijo" }; int[] qual = { 3, 1, 1 };
            for (int i = 0; i < 3; i++)
            {
                Ele.Anim = pose[i]; Ele.Quadro = qual[i]; if (i == 0) Dizer(Ela, "xis!", 1.6);
                yield return Anima(Ela, "selfie", i * 2, 1.3, i * 2 + 1, .12, i * 2, .1, i * 2 + 1, .14, i * 2, .8);
            }
            Dizer(Ela, "ficou linda!", 2); Festa(Ela, 4); yield return Cada(Falando(3), Pulinhos(6));
        }

        // ---------- cenas: os dois juntos ----------
        IEnumerator Musica()
        {
            Dizer(Ele, "bora dançar?", 2); yield return Falando(3); yield return Cada(Dancar(Ele, 30), Dancar(Ela, 34));
            Festa(Ele, 3); Festa(Ela, 3); yield return Cada(Falando(2), Pulinhos(4));
        }
        IEnumerator Dancar(Boneco b, double d)
        {
            for (int i = 0; i < 20; i++) { SoltarUm(b, sorte.Next(2) == 0 ? "nota" : "notas", (i % 2 == 0 ? -1 : 1) * Sorteia(d, d + 13), Sorteia(78, 102)); yield return Anima(b, "musica", 0, .15, 1, .13, 2, .15, 3, .13); }
        }
        IEnumerator Entregar(string mostra, IEnumerator agradece)
        {
            Dizer(Ele, "pra você!", 2.6); yield return Vezes(4, Ele, mostra, 0, .35, 1, .35);
            Dizer(Ela, "obrigada\namor!", 2); Festa(Ela, 3); yield return Cada(Anima(Ele, "fala", 0, .4), agradece);
        }
        IEnumerator Chocolate()
        {
            yield return Entregar("dachoco", Anima(Ela, "chocolate", 0, 2.2));
            Calar(); Festa(Ele, 3); yield return AoMesmoTempo(Falando(3), Anima(Ela, "chocolate", 1, 2.1)); Ele.Anim = "frente";
            yield return Anima(Ela, "chocolate", 2, .6); yield return Vezes(4, Ela, "chocolate", 3, .22, 4, .22); Dizer(Ela, "hmmm!", 2); yield return Vezes(8, Ela, "chocolate", 3, .22, 4, .22);
            Festa(Ele, 2); Festa(Ela, 3); yield return Cada(Falando(2), Anima(Ela, "chocolate", 3, 1));
        }
        IEnumerator Coca()
        {
            yield return Entregar("dacoca", Anima(Ela, "coca", 6, 2.2));
            Calar(); Festa(Ele, 3); yield return AoMesmoTempo(Falando(3), Anima(Ela, "coca", 6, 2.1)); Ele.Anim = "frente";
            Ela.Quadro = 2; yield return Pausa(.5); yield return Abrir(Ela, -14, 4, 56, 64);
            yield return Vezes(3, Ela, "coca", 3, .5, 4, 1.1, 3, .3, 5, .9);
            Dizer(Ela, "ahhh!", 2); Festa(Ele, 3); yield return Cada(Falando(2), Anima(Ela, "coca", 5, 1.8));
        }
        IEnumerator Abrir(Boneco b, double x1, double x2, double y1, double y2)      // tsss! e as bolhinhas
        {
            Dizer(b, "tsss!", 1.2); for (int i = 0; i < 9; i++) { SoltarUm(b, "bolha", Sorteia(x1, x2), Sorteia(y1, y2), Sorteia(.7, 1.2)); yield return Pausa(.08); }
            yield return Pausa(.5);
        }
        IEnumerator Beber()
        {
            yield return Anima(Ele, "monster", 1, .6); yield return Abrir(Ele, -6, 10, 60, 68);
            yield return Vezes(3, Ele, "monster", 2, 1.2, 1, .7); Dizer(Ele, "ahhh!", 1.8); yield return Anima(Ele, "monster", 3, 1.8);
        }
        IEnumerator Monster()                       // um dos 15 sabores, sorteado
        {
            Ele.Sabor = sorte.Next(Sabores); Dizer(Ele, "hora do monster!", 2.2); yield return Anima(Ele, "monster", 0, 2.2);
            Dizer(Ela, "outro monster?", 2); yield return Pausa(1.2); yield return Beber(); Dizer(Ele, "energia!", 2); yield return Cada(Saltos(), Rindo(5));
        }
        IEnumerator Saltos() { for (int i = 0; i < 3; i++) { Ele.Vy = 260 * Escala; yield return Anima(Ele, "fala", 1, .5); } yield return Anima(Ele, "fala", 0, .6); }
        IEnumerator Oferta()                        // ela oferece um Monster, ele aceita
        {
            Ele.Sabor = Ela.Sabor = sorte.Next(Sabores); Dizer(Ela, "quer um monster?", 2.6); yield return Vezes(4, Ela, "damonster", 0, .35, 1, .35);
            Dizer(Ele, "opa, quero!", 2); Festa(Ele, 3); yield return Cada(Anima(Ele, "monster", 0, 2.2), Pulinhos(4)); yield return Beber();
            Dizer(Ele, "obrigado amor!", 2.5); Festa(Ele, 3); Festa(Ela, 3); yield return Cada(Falando(4), Pulinhos(7));
        }
        IEnumerator Roda()                          // giram em volta do meio, sempre em lados opostos
        {
            const double raio = 23, volta = 1.5; Dizer(Ele, "segura minha mão!", 2); yield return Falando(3); Calar();
            meio = (Ele.X + Ela.X) / 2; int feitas = -1;
            for (double t = 0; t < 8 * volta; t += dt)
            {
                double r = t / volta; if ((int)r != feitas) { feitas = (int)r; Festa(Ele, 1); Festa(Ela, 1); }
                foreach (var b in new[] { Ele, Ela })
                {
                    int lado = b == Ele ? -1 : 1; double c = lado * Math.Cos(r * 2 * Math.PI), s = lado * Math.Sin(r * 2 * Math.PI); b.Anim = "roda"; b.X = meio + c * raio * Escala;
                    if (Math.Abs(c) > .6) { b.Quadro = (int)(r * 8) % 2; b.Dir = c < 0 ? 1 : -1; b.Plano = 0; }
                    else { b.Quadro = s < 0 ? 2 : 3; b.Dir = 1; b.Plano = s < 0 ? -1 : 1; }      // de frente lá atrás, de costas aqui na frente
                }
                yield return null;
            }
            Ele.Plano = Ela.Plano = 0; Ele.X = meio - raio * Escala; Ela.X = meio + raio * Escala; DeFrente();
            yield return Posicionar(70); Dizer(Ela, "fiquei tonta!", 2); yield return Cada(Falando(3), Pulinhos(6));
        }
        IEnumerator Dormir()                        // dormem sentados, encostados
        {
            Ele.Dir = -1; Dizer(Ele, "que soninho...", 2); yield return Anima(Ele, "bocejo", 0, 1.4, 1, .8);
            Calar(); Ele.Anim = Ela.Anim = "sono"; Ela.Dir = 1;
            for (int i = 0; i < 10; i++)
            {
                SoltarUm(Ele, "z", -12, 84, i % 2 == 0 ? .8 : 1.1); Ele.Quadro = 0; Ela.Quadro = 1; yield return Pausa(1.1);
                SoltarUm(Ela, "z", 12, 84, i % 2 == 0 ? 1.1 : .8); Ele.Quadro = 1; Ela.Quadro = 0; yield return Pausa(1.1);
            }
            yield return Cada(Anima(Ele, "bocejo", 1, .6, 0, 1), Anima(Ela, "sono", 0, 1.2)); Festa(Ela, 3); yield return Pausa(.5);
        }
        IEnumerator Lanche(string convite, string dele, string dela)
        {
            double[] come = { 0, .7, 1, .45, 2, .22, 3, .22, 2, .22, 3, .22, 2, .22, 3, .22 };
            Dizer(Ele, convite, 2.4); yield return Falando(3);
            for (int i = 0; i < 5; i++) { if (i == 2) Dizer(Ela, "que delícia!", 2); yield return AoMesmoTempo(Anima(Ele, dele, come), Anima(Ela, dela, come)); }
            Dizer(Ele, "bom demais!", 2); Festa(Ela, 3); yield return Cada(Falando(3), Pulinhos(6));
        }
        IEnumerator Raiva()                         // ela fica brava, ele pede perdão de joelhos e ela acaba rindo
        {
            Ele.Anim = "susto"; Ele.Quadro = 1; Dizer(Ela, "hunf!", 1.8); for (int i = 0; i < 2; i++) { Raivinha(); yield return Anima(Ela, "raiva", 0, .5, 1, .5); }
            Dizer(Ele, "o que eu fiz?", 2); yield return Anima(Ele, "susto", 0, 2.1); Ele.Quadro = 1;
            Dizer(Ela, "você sabe!", 1.8); Raivinha(); Raivinha(); yield return Vezes(3, Ela, "raiva", 2, .45, 0, .2);
            Ele.Dir = 1; Dizer(Ele, "me perdoa!", 3); for (int i = 0; i < 4; i++) { Gota(); yield return Anima(Ele, "perdao", 0, .4, 1, .4); }
            Dizer(Ela, "não!", 1.5); Raivinha(); yield return Anima(Ela, "raiva", 2, .9, 0, .8);
            Dizer(Ele, "por favorzinho!", 3); Ela.Quadro = 1; for (int i = 0; i < 3; i++) { Gota(); yield return Anima(Ele, "perdao", 2, .7, 0, .3, 1, .3); }
            Dizer(Ela, "haha bobo!\neu te perdoo", 3); Festa(Ela, 5); yield return Rindo(7);
            Calar(); Festa(Ele, 4); yield return Cada(Falando(4), Pulinhos(8)); yield return Pertinho(); yield return Abraco();
        }
    }
}
