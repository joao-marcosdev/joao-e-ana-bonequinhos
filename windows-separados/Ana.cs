using System;
using System.Collections;
using System.Linq;

namespace JoaoEAna
{
    /// <summary>As cenas da Ana.</summary>
    class Ana : Vida
    {
        public override string Nome { get { return "Ana"; } }
        public override string[,] Menu { get { return new[,] { { "Fazer maquiagem", "maquiagem" }, { "Ouvir música", "musica" }, { "Beber uma coca", "coca" }, { "Comer chocolate", "chocolate" }, { "Tirar selfies", "selfie" }, { "Chamar o Gucci", "chamar" }, { "Jogar a bolinha", "bolinha" }, { "Passear", "passeio" } }; } }

        public Ana(int? semente = null) : base(semente)
        {
            cenas["maquiagem"] = Maquiagem; cenas["musica"] = Musica; cenas["coca"] = Coca; cenas["chocolate"] = Chocolate; cenas["selfie"] = Selfie;
            Cao = new Cao(this, sorte, "Gucci", 1, 9, 17);
        }
        // ---------- os dois juntos ----------
        int ultimaVez;
        protected override int Lado { get { return 1; } }
        public override void PedirJunto(int cena) { Eu.PedidoCena = cena; Eu.Pedido++; }         // quem convida é ele
        protected override void UmPasso(double segundos)
        {
            bool convite = Outro.Vivo && Outro.Vez != 0 && Outro.Vez != ultimaVez && Outro.Passo == 0;
            if (convite && !ComOOutro && !NoAr && CenaAtual != "chegando" && (Outro.Urgente || Disponivel) && Outro.Cena >= 0 && Outro.Cena < CenasJuntos.GetLength(0))
            {
                var j = Junto(Outro.Cena, Outro.Meio); Recomecar(Depois(j)); ultimaVez = Eu.Vez = Outro.Vez; if (Outro.Cena >= PrimeiraComCaes && !Cao.Ligado) TrazerCao();
            }
            base.UmPasso(segundos);
        }
        protected override IEnumerator Parte(string cena)
        {
            switch (cena)
            {
                case "bolinha": yield return BolinhaJuntos(); break;
                case "pegapega": yield return PegaPega(); break;
                case "fotocaes": yield return FotoDosCaes(); break;
                case "musica": yield return Esperar(2); yield return Musica(); Coracoes(4); break;
                case "chocolate":
                    yield return Esperar(2); Dizer("obrigada\namor!", 2); Coracoes(3); yield return Quadros("chocolate", 0, 2.2); yield return Esperar(3);
                    yield return Quadros("chocolate", 1, 4.6); yield return Morder(); yield return Esperar(4); break;
                case "coca":
                    yield return Esperar(2); Dizer("obrigada\namor!", 2); Coracoes(3); yield return Quadros("coca", 6, 2.2); yield return Esperar(3);
                    yield return Quadros("coca", 6, 4.8, 2, .6); yield return Beber(); yield return Esperar(4); break;
                case "roda":
                    yield return Repetir(4, "feliz", 0, .17, 1, .17); yield return Esperar(2); yield return Roda(8); Dizer("fiquei tonta!", 2); yield return Repetir(6, "feliz", 0, .17, 1, .17); break;
                case "dormir":
                    yield return Quadros("frente", 0, 1.5); Dir = 1; Quadro = 0; Anim = "sono"; yield return Esperar(2);
                    for (int i = 0; i < 12; i++) { yield return Quadros("sono", 1, 1.1); Soltar("z", 12, 84, i % 2 == 0 ? 1.1 : .8); yield return Quadros("sono", 0, 1.1); }
                    break;
                case "pizza":
                case "hamburguer":
                    yield return Esperar(2); yield return Quadros(cena, 0, .35);
                    for (int i = 0; i < 6; i++) { if (i == 2) Dizer("que delícia!", 2); yield return Quadros(cena, 0, .7, 1, .45, 2, .22, 3, .22, 2, .22, 3, .22, 2, .22, 3, .22); }
                    yield return Esperar(3); yield return Repetir(5, "feliz", 0, .17, 1, .17); break;
                case "raiva":
                    Dizer("hunf!", 1.8); for (int i = 0; i < 2; i++) { Raivinha(); yield return Quadros("raiva", 0, .5, 1, .5); } yield return Esperar(2);
                    yield return Esperar(3); Dizer("você sabe!", 1.8); Raivinha(); Raivinha(); yield return Repetir(3, "raiva", 2, .45, 0, .2); yield return Esperar(4);
                    yield return Quadros("raiva", 0, .1); yield return Esperar(5); Dizer("não!", 1.5); Raivinha(); yield return Quadros("raiva", 2, .9, 0, .8); yield return Esperar(6);
                    yield return Quadros("raiva", 1, .1); yield return Esperar(7);
                    Dizer("haha bobo!\neu te perdoo", 3); Coracoes(5); yield return Repetir(7, "ri", 0, .11, 1, .11, 2, .11, 3, .11); yield return Esperar(8);
                    yield return Repetir(12, "ri", 0, .12, 1, .12, 2, .12, 3, .12); yield return Repetir(6, "feliz", 0, .17, 1, .17); Coracoes(6); break;
                case "declaracao": yield return Esperar(2); Dizer("eu te amo mais!", 3); yield return Feliz(); break;
                case "nerd": yield return Esperar(2); Dizer("haha bobo!", 3); yield return Rir(8); Coracoes(4); break;
                case "ciume":
                    yield return Esperar(2); Dizer("e o meu?", 2); Raivinha(); yield return Quadros("raiva", 2, .8, 0, 1.2); yield return Esperar(3); yield return Esperar(4); yield return Feliz(); break;
                case "gameboy": Dizer("você consegue!", 2); yield return Repetir(3, "feliz", 0, .17, 1, .17); yield return Quadros("frente", 0, .1); yield return Esperar(2); Dizer("boa amor!", 2); yield return Feliz(); break;
                case "soneca":                                                                                // tira uma foto dele dormindo
                    yield return Esperar(2); Dizer("vou tirar foto", 2); yield return Quadros("selfie", 0, 2.2, 1, .12, 0, .1, 1, .14, 0, 1.4); yield return Esperar(3);
                    yield return Quadros("frente", 0, .1); yield return Esperar(4); Dizer("que fofo!", 2.5); Coracoes(4); yield return Rir(6); break;
                case "monster":
                    Sabor = Eu.Vez * 7 % Sabores; Dizer("quer um monster?", 2.6); yield return Repetir(4, "damonster", 0, .35, 1, .35); yield return Esperar(2);
                    yield return Repetir(4, "feliz", 0, .17, 1, .17); yield return Quadros("frente", 0, .1); yield return Esperar(3); yield return Esperar(4); yield return Feliz(); break;
                case "maquiagem": yield return Maquiagem(); yield return Esperar(2); Coracoes(4); for (int i = 0; i < 4; i++) { Brilhar(3); yield return Quadros("pronta", i % 2, .6); } break;
                case "selfie":
                    Dizer("vem tirar foto!", 1.8); yield return Repetir(5, "feliz", 0, .17, 1, .17); yield return Esperar(2);
                    for (int i = 0; i < 3; i++) { if (i == 0) Dizer("xis!", 1.6); yield return Foto(i); yield return Esperar(3 + i); }
                    Dizer("ficou linda!", 2); yield return Feliz(); break;
            }
        }
        protected override IEnumerator Alegre(int vezes) { return Repetir(vezes * 2, "feliz", 0, .17, 1, .17); }
        protected override void Jogou() { Anim = "feliz"; Quadro = 0; Dir = 1; }
        protected override IEnumerator Posar(int i) { if (i == 0) Dizer("xis!", 1.6); return Foto(i); }
        IEnumerator Rir(int vezes) { return Repetir(vezes, "ri", 0, .11, 1, .11, 2, .11, 3, .11); }
        IEnumerator Foto(int pose) { return Quadros("selfie", pose * 2, 1.3, pose * 2 + 1, .12, pose * 2, .1, pose * 2 + 1, .14, pose * 2, .8); }
        void Raivinha() { Soltar("raivinha", Sorteia(34, 46), Sorteia(76, 96)); }

        protected override IEnumerator Oi() { return Feliz(); }
        /// <summary>Clique nela: fica feliz e solta corações.</summary>
        public override void Tocar() { if (NoAr) return; Calar(); CenaAtual = "feliz"; Recomecar(DepoisDoClique()); }
        IEnumerator DepoisDoClique() { yield return Feliz(); yield return Roteiro(null); }
        IEnumerator Feliz() { Coracoes(8); for (int i = 0; i < 6; i++) yield return Quadros("feliz", 0, .17, 1, .17); yield return Quadros("feliz", 0, .8); }

        IEnumerator Maquiagem()                     // base, pincel, delineador e pronto
        {
            yield return Quadros("base", 0, 1);
            for (int i = 0; i < 4; i++) yield return Quadros("base", 1, .28, 0 + 1, .1, 2, .28, 1, .2);
            for (int i = 0; i < 4; i++) yield return Quadros("pincel", i == 0 ? 0 : 1, .22, 2, .22, 1, .22, 2, .22);
            for (int i = 0; i < 3; i++) yield return Quadros("delineador", 0, .7, 1, .55);
            Dizer("pronta!", 3);
            for (int i = 0; i < 5; i++) { Brilhar(3); yield return Quadros("pronta", i % 2, .6); }
        }
        void Brilhar(int n) { for (int i = 0; i < n; i++) Soltar("brilho", Sorteia(-38, 38), Sorteia(55, 105), Sorteia(.7, 1.2)); }

        IEnumerator Musica()
        {
            for (int i = 0; i < 22; i++) { Soltar(sorte.Next(2) == 0 ? "nota" : "notas", (i % 2 == 0 ? -1 : 1) * Sorteia(34, 46), Sorteia(75, 100)); yield return Quadros("musica", 0, .15, 1, .13, 2, .15, 3, .13); }
        }
        IEnumerator Coca()                          // puxa a latinha de trás das costas, abre e bebe
        {
            yield return Quadros("coca", 0, .9, 1, 1.3, 2, .6);
            yield return Beber();
        }
        IEnumerator Beber()
        {
            Anim = "coca"; Quadro = 2; Dizer("tsss!", 1.2); for (int i = 0; i < 9; i++) { Soltar("bolha", Sorteia(-14, 4), Sorteia(56, 64), Sorteia(.7, 1.2)); yield return Pausa(.08); }
            yield return Pausa(.5);
            for (int i = 0; i < 3; i++) yield return Quadros("coca", 3, .5, 4, 1.1, 3, .3, 5, .9);
            Dizer("ahhh!", 2); yield return Quadros("coca", 5, 2);
        }
        IEnumerator Chocolate()                     // mostra o Diamante Negro, abre, morde e mastiga
        {
            Brilhar(3); yield return Quadros("chocolate", 0, 1.8, 1, .9); yield return Morder();
        }
        IEnumerator Morder()
        {
            for (int i = 0; i < 4; i++)
            {
                if (i == 0) yield return Quadros("chocolate", 2, .6);
                if (i == 1) Dizer("hmmm!", 2);
                for (int k = 0; k < 4; k++) yield return Quadros("chocolate", 3, .22, 4, .22);
            }
            Coracoes(3); yield return Quadros("chocolate", 3, 1);
        }
        IEnumerator Selfie()                        // três poses, com flash
        {
            for (int pose = 0; pose < 3; pose++)
            {
                if (pose == 0) Dizer("xis!", 1.8);
                yield return Foto(pose);
            }
            Coracoes(4); yield return Quadros("selfie", 0, .8);
        }
    }
}
