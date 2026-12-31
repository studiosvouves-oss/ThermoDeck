using System;

namespace ThermoDeck
{
    public class Modo
    {
        public string Nome, Info; public int Mhz, Limite, Pct; public ModoVent Vent;
        public Modo(string n, string i, int m, ModoVent v, int l, int p) { Nome = n; Info = i; Mhz = m; Vent = v; Limite = l; Pct = p; }
        public static readonly Modo[] Todos = {
            new Modo("Silencioso", "", 0, ModoVent.Automatica, 80, 60), new Modo("Equilíbrio", "", 0, ModoVent.Limite, 80, 70),
            new Modo("Jogo", "", 0, ModoVent.Limite, 72, 85), new Modo("Fritadeira", "", 0, ModoVent.Fixa, 80, 100) };
        static readonly string[] Nomes = { "Silencioso", "Equilíbrio", "Jogo", "Fritadeira" };
        // Clocks proporcionais ao processador. No i7-11800H dao 2,3 / 3,2 / 4,0 / livre.
        public static void Arrumar()
        {
            // base muito baixa (notebook fino) deixaria o Silencioso arrastado: usa metade do turbo
            int b = Math.Max(Energia.Base, (int)Math.Round(Energia.Livre * .005) * 100), f = Energia.Livre - b; int[] m = { b, b + (int)Math.Round(f * .0039) * 100, b + (int)Math.Round(f * .0074) * 100, Energia.Livre };
            bool v = Maquina.Da(Tem.Ventoinha); string[] c = { "Sem turbo e ventoinha no automático da Acer.", "Turbo moderado. Ventoinhas no máximo aos 80 °C.", "Turbo alto. Ventoinhas no máximo já aos 72 °C.", "Tudo liberado: clock sem limite e ventoinhas no talo." },
                s = { "Clock baixo: menos calor, menos barulho e menos consumo.", "Turbo moderado, bom para o dia a dia.", "Turbo alto, para jogos e trabalho pesado.", "Tudo liberado: clock sem limite." };
            for (int i = 0; i < 4; i++) { Todos[i].Mhz = m[i]; Todos[i].Info = Lingua.T(v ? c[i] : s[i]); Todos[i].Nome = Lingua.T(Nomes[i]); }
        }
    }
}
