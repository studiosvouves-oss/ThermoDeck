using System;

namespace ThermoDeck
{
    // Opcoes gravadas no config.txt, da linha 16 em diante. So acrescentar no fim.
    public static class Opcoes
    {
        public const int Linha = 15;
        public static string Idioma = ""; // vazio = segue o Windows
        public static bool Minimizado, Bandeja = true, Gravar = true, Avisar, Leve = true, Atualizar = true; public static int Atalho; // atalho: 0 e 1 = Teclas, 2 = desligado
        public static readonly string[] Teclas = { "Ctrl + Shift + F10", "Ctrl + Shift + F9" };
        public static void Ler(string[] c)
        {
            Func<int, string, string> v = (i, padrao) => c.Length > Linha + i ? c[Linha + i].Trim() : padrao; int a;
            Idioma = v(0, ""); if (Idioma != "pt" && Idioma != "en") Idioma = ""; Lingua.Ingles = Idioma == "" ? Lingua.Automatica() : Idioma == "en";
            Minimizado = v(1, "0") == "1"; Bandeja = v(2, "1") != "0"; Atalho = int.TryParse(v(3, "0"), out a) && a >= 0 && a <= 2 ? a : 0; Gravar = v(4, "1") != "0"; Avisar = v(5, "0") == "1"; Leve = v(6, "1") != "0"; Atualizar = v(7, "1") != "0";
        }
        public static string[] Linhas() { return new[] { Idioma, Minimizado ? "1" : "0", Bandeja ? "1" : "0", Atalho.ToString(), Gravar ? "1" : "0", Avisar ? "1" : "0", Leve ? "1" : "0", Atualizar ? "1" : "0" }; }
    }
}
