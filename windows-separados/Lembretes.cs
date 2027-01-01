using System;
using System.Collections.Generic;

namespace JoaoEAna
{
    /// <summary>Cuida dos horários de beber água e de comer. Não desenha nada: só responde "está na hora?".</summary>
    class Lembretes
    {
        public const int NasRefeicoes = -1;
        static readonly int[] Refeicoes = { 8, 12, 16, 19 };
        int agua, comer; DateTime proximaAgua, proximaComida, ultima;
        readonly Dictionary<string, DateTime> adiados = new Dictionary<string, DateTime>();

        public Lembretes(DateTime agora) { ultima = agora; }

        /// <param name="minAgua">a cada quantos minutos; 0 = desligado</param>
        /// <param name="minComer">a cada quantos minutos; 0 = desligado; NasRefeicoes = 8h, 12h, 16h e 19h</param>
        public void Ajustar(int minAgua, int minComer, DateTime agora)
        {
            if (minAgua != agua) { agua = minAgua; proximaAgua = agora.AddMinutes(agua); adiados.Remove("agua"); }
            if (minComer != comer) { comer = minComer; proximaComida = agora.AddMinutes(Math.Max(0, comer)); adiados.Remove("comer"); }
        }
        /// <summary>Ela não clicou: tenta de novo em 10 minutos.</summary>
        public void Adiar(string tipo, DateTime agora) { if (tipo == "agua" ? agua != 0 : comer != 0) adiados[tipo] = agora.AddMinutes(10); }
        public void Feito(string tipo, DateTime agora) { adiados.Remove(tipo); if (tipo == "agua") proximaAgua = agora.AddMinutes(agua); else if (comer > 0) proximaComida = agora.AddMinutes(comer); }

        public List<string> Verificar(DateTime agora)
        {
            var hora = new List<string>();
            if (agora < ultima) { ultima = agora; if (agua > 0 && proximaAgua > agora.AddMinutes(agua)) proximaAgua = agora.AddMinutes(agua); if (comer > 0 && proximaComida > agora.AddMinutes(comer)) proximaComida = agora.AddMinutes(comer); adiados.Clear(); }   // o relógio do Windows foi atrasado
            if (agua > 0 && agora >= proximaAgua) { proximaAgua = agora.AddMinutes(agua); hora.Add("agua"); }
            if (comer > 0 && agora >= proximaComida) { proximaComida = agora.AddMinutes(comer); hora.Add("comer"); }
            if (comer == NasRefeicoes)
                foreach (int h in Refeicoes) { var r = agora.Date.AddHours(h); if (ultima < r && agora >= r && agora < r.AddMinutes(45)) hora.Add("comer"); }      // computador ligado muito depois não conta
            foreach (var tipo in new List<string>(adiados.Keys))
                if (hora.Contains(tipo)) adiados.Remove(tipo); else if (agora >= adiados[tipo]) { adiados.Remove(tipo); hora.Add(tipo); }
            ultima = agora;
            return hora;
        }
        public static string Texto(string tipo, DateTime agora, bool nasRefeicoes, string apelido)
        {
            if (tipo == "agua") return "bebe água\n" + apelido + "!\nclica em mim";
            if (!nasRefeicoes) return "já comeu\n" + apelido + "?\nclica em mim";
            double h = agora.TimeOfDay.TotalHours;
            return "hora " + (h < 11 ? "do café" : h < 15 ? "do almoço" : h < 18 ? "do lanche" : "da janta") + "\n" + apelido + "!\nclica em mim";
        }
    }
}
