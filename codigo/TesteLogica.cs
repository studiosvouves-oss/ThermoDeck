using System;
using ThermoDeck;

public static class TesteLogica
{
    static int erros, total;
    static void Igual(string nome, int veio, int quer) { total++; if (veio != quer) { erros++; Console.WriteLine("FALHOU " + nome + ": veio " + veio + ", esperado " + quer); } }
    public static int Main()
    {
        var c = new Cerebro { Modo = ModoVent.Limite, Limite = 80 };
        Igual("abaixo do limite", c.Decidir(true, 79, 60), -1);
        Igual("chega no limite", c.Decidir(true, 80, 60), 100);
        Igual("segura entre 70 e 80", c.Decidir(true, 75, 60), 100);
        Igual("video segura", c.Decidir(true, 65, 74), 100);
        Igual("volta em 70", c.Decidir(true, 70, 60), -1);
        Igual("nao religa em 75", c.Decidir(true, 75, 60), -1);
        Igual("video aciona", c.Decidir(true, 60, 81), 100);
        c.Modo = ModoVent.Automatica; Igual("automatica", c.Decidir(true, 99, 90), -1);
        c.Modo = ModoVent.Fixa; c.Pct = 50;
        Igual("fixa", c.Decidir(true, 85, 60), 50);
        Igual("emergencia", c.Decidir(true, 92, 60), 100);
        Igual("emergencia segura", c.Decidir(true, 85, 60), 100);
        Igual("fim da emergencia", c.Decidir(true, 82, 60), 50);
        Igual("falha 1", c.Decidir(false, 0, 0), -2);
        Igual("falha 2", c.Decidir(false, 0, 0), -2);
        Igual("falha 3 vai ao automatico", c.Decidir(false, 0, 0), -1);
        Igual("volta apos falha", c.Decidir(true, 60, 60), 50);
        Igual("video com leitura absurda e ignorado", c.Decidir(true, 60, 65535), 50);
        var fr = new Freio(); var q = new Leitura { SensorOk = true, CpuTemp = 92, CpuUso = 80, CpuMhz = 3700 };
        fr.Ver(q, 4600); fr.Ver(q, 4600); Igual("freio espera 3 leituras", fr.Cpu ? 1 : 0, 0);
        fr.Ver(q, 4600); Igual("freio detectado", fr.Cpu ? 1 : 0, 1);
        q.CpuMhz = 3200; for (int i = 0; i < 5; i++) fr.Ver(q, 3200); Igual("limite pedido nao e freio", fr.Cpu ? 1 : 0, 0);
        q.CpuMhz = 2300; q.CpuTemp = 70; for (int i = 0; i < 5; i++) fr.Ver(q, 4600); Igual("frio nao e freio", fr.Cpu ? 1 : 0, 0);
        q.GpuFreio = 4; for (int i = 0; i < 5; i++) fr.Ver(q, 4600); Igual("limite de energia da placa nao e calor", fr.Gpu ? 1 : 0, 0);
        q.GpuFreio = 0x24; for (int i = 0; i < 3; i++) fr.Ver(q, 4600); Igual("placa freou", fr.Gpu ? 1 : 0, 1);
        int v;
        Igual("digita 3,2", Texto.Clock("3,2", out v) ? v : 0, 3200); Igual("digita 3.25", Texto.Clock("3.25 GHz", out v) ? v : 0, 3300);
        Igual("digita 2800", Texto.Clock("2800", out v) ? v : 0, 2800); Igual("digita 9", Texto.Clock("9", out v) ? v : 0, 4600);
        Igual("digita livre", Texto.Clock("livre", out v) ? v : 0, 4600); Igual("digita abc", Texto.Clock("abc", out v) ? 1 : 0, 0);
        Igual("digita 47%", Texto.Inteiro("47%", 40, 100, out v) ? v : 0, 47); Igual("digita 10", Texto.Inteiro("10", 40, 100, out v) ? v : 0, 40); Igual("digita vazio", Texto.Inteiro("", 40, 100, out v) ? 1 : 0, 0);
        // 1 W por 1 s = 1 J = 277.777.778 pWh; 1 s = 10.000.000 x 100 ns
        Igual("45 W", (int)Math.Round(Consumo.Watts(0, 0, 277777778UL * 45, 10000000)), 45); Igual("contador zerado", (int)Consumo.Watts(500, 0, 100, 10000000), -1); Igual("tempo parado", (int)Consumo.Watts(0, 5, 100, 5), -1);
        // outros processadores
        Maquina.Faixa(2304, 5000, "11th Gen Intel(R) Core(TM) i7-11800H"); int[] acer = { 2300, 3200, 4000, 4600 }; for (int i = 0; i < 4; i++) Igual("i7-11800H modo " + i, Modo.Todos[i].Mhz, acer[i]);
        foreach (var x in new[] { new[] { 1700, 4700 }, new[] { 1300, 4400 }, new[] { 3700, 4800 }, new[] { 2000, 0 }, new[] { 3600, 3600 }, new[] { 0, 0 }, new[] { 800, 65535 } })
        {
            Maquina.Faixa(x[0], x[1], "outro"); bool sobe = Modo.Todos[0].Mhz >= Energia.Base && Energia.Minimo <= Energia.Base; for (int i = 1; i < 4; i++) sobe &= Modo.Todos[i].Mhz > Modo.Todos[i - 1].Mhz;
            Igual("modos em ordem com base " + x[0] + " e turbo " + x[1], sobe ? 1 : 0, 1); Igual("digitar 9 vira livre", Texto.Clock("9", out v) ? v : 0, Energia.Livre);
        }
        Maquina.Faixa(1300, 4400, ""); Igual("notebook fino nao fica arrastado no Silencioso", Modo.Todos[0].Mhz, 2200);
        Igual("base do i7-1260P", Maquina.EscolherBase(2100, 2496), 2100); Igual("base igual nos dois", Maquina.EscolherBase(2304, 2304), 2304); Igual("Windows sem base", Maquina.EscolherBase(0, 2496), 2496); Igual("base absurda", Maquina.EscolherBase(4700, 2496), 2496);
        Maquina.Faixa(2100, 4700, "i7-1260P"); Igual("i7-1260P Silencioso", Modo.Todos[0].Mhz, 2400); Igual("i7-1260P Equilibrio", Modo.Todos[1].Mhz, 3300); Igual("i7-1260P base", Energia.Base, 2100);
        Igual("notebook", Maquina.EhNotebook(2, 1) ? 1 : 0, 1); Igual("PC de mesa", Maquina.EhNotebook(1, 128) ? 1 : 0, 0); Igual("PC com nobreak", Maquina.EhNotebook(1, 1) ? 1 : 0, 0); Igual("bateria desconhecida", Maquina.EhNotebook(2, 255) ? 1 : 0, 0); Igual("este computador e notebook", Maquina.Notebook ? 1 : 0, 1);
        var sg = new Segura(); Igual("clock do video", sg.Ver(700), 700); int sz = 0; for (int i = 0; i < 10; i++) sz = sg.Ver(0); Igual("segura 10 leituras", sz, 700); Igual("depois solta", sg.Ver(0), 0);
        Maquina.Faixa(2304, 5000, "i7-11800H");
        var z = new Zona(); Func<double, double, int> zn = (a, b) => z.Escolher(new System.Collections.Generic.Dictionary<string, double> { { "TZ00", a }, { "TZ01", b } });
        Igual("zona parada nao vale", zn(56, 27.8), 0); Igual("zona ainda parada", zn(56, 27.8), 0); Igual("salto pequeno nao vale", zn(61, 30), 0); Igual("vai e volta pequeno nao vale", zn(56, 33), 0); var lenta = new Zona(); int le = 0; for (int i = 0; i < 100; i++) le += lenta.Escolher(new System.Collections.Generic.Dictionary<string, double> { { "TZ00", 50 + i * .2 } }); Igual("zona que sobe devagar nao vale", le, 0); Igual("zona que varia vale", zn(56, 41), 41); Igual("segue so a viva", zn(56, 44), 44); Igual("valor absurdo fora", zn(56, 200), 0);
        var ad = new byte[2 * 1572]; Action<int, int, string> por = (k, id, nm) => { BitConverter.GetBytes(id).CopyTo(ad, k * 1572 + 4); BitConverter.GetBytes(1002).CopyTo(ad, k * 1572 + 276); System.Text.Encoding.ASCII.GetBytes(nm + "\0").CopyTo(ad, k * 1572 + 280); };
        por(0, 3, "AMD Radeon(TM) Graphics"); por(1, 7, "AMD Radeon RX 6600"); Igual("AMD: acha pelo nome", Amd.Escolher(ad, "AMD Radeon RX 6600"), 7); Igual("AMD: na duvida entre duas nao escolhe", Amd.Escolher(ad, "Outra"), -1);
        por(0, 7, "AMD Radeon RX 6600"); Igual("AMD: um modelo so", Amd.Escolher(ad, "Outra"), 7); Igual("AMD: sem placa", Amd.Escolher(new byte[1572], "AMD Radeon RX 6600"), -1);
        var se = new byte[2052]; Action<int, int> sn = (k, v0) => { BitConverter.GetBytes(1).CopyTo(se, 4 + k * 8); BitConverter.GetBytes(v0).CopyTo(se, 8 + k * 8); };
        Igual("AMD: sem sensor", Amd.Watts(se), 0); sn(23, 95); Igual("AMD: watts do chip", Amd.Watts(se), 95); sn(73, 132); Igual("AMD: watts da placa inteira", Amd.Watts(se), 132); sn(73, 65535); Igual("AMD: valor absurdo nao vale", Amd.Watts(se), 95);
        Igual("AMD: sem driver nao quebra", Amd.Abrir("AMD Radeon RX 6600") == null ? 1 : 0, 1);
        Igual("Radeon Graphics e integrada", Video.EhDedicada(0x1002, "AMD Radeon(TM) Graphics", 2) ? 1 : 0, 0); Igual("Radeon 780M e integrada", Video.EhDedicada(0x1002, "AMD Radeon 780M", 4) ? 1 : 0, 0); Igual("RX 6600M e placa", Video.EhDedicada(0x1002, "AMD Radeon RX 6600M", 8) ? 1 : 0, 1); Igual("Iris Xe e integrada", Video.EhDedicada(0x8086, "Intel(R) Iris(R) Xe Graphics", .12) ? 1 : 0, 0); Igual("Arc A750 e placa", Video.EhDedicada(0x8086, "Intel(R) Arc(TM) A750 Graphics", 8) ? 1 : 0, 1);
        Maquina.Possui = Tem.Video; Igual("itens sem sensores", Maquina.Itens(), 1 << 1 | 1 << 2 | 1 << 5 | 1 << 9 | 1 << 11 | 1 << 12); Maquina.Possui = Tem.Tudo; Igual("itens completos", Maquina.Itens(), 8191);
        Igual("ventoinha no automatico", Rotacao.Pct(3191, -1), 29); Igual("ventoinha a 60", Rotacao.Pct(5000, -1), 60); Igual("ventoinha no maximo", Rotacao.Pct(6382, 100), 100); Igual("ventoinha parada", Rotacao.Pct(0, -1), 0); Igual("perto da pedida vale a pedida", Rotacao.Pct(5000, 65), 65); Igual("acelerando mostra a real", Rotacao.Pct(3191, 100), 29);
        Igual("jogo cobre a tela", Frente.Cobre(0, 0, 1920, 1080, 0, 0, 1920, 1080) ? 1 : 0, 1); Igual("jogo no segundo monitor", Frente.Cobre(1920, 0, 3840, 1080, 1920, 0, 3840, 1080) ? 1 : 0, 1); Igual("maximizada com barra de tarefas nao cobre", Frente.Cobre(-8, -8, 1928, 1040, 0, 0, 1920, 1080) ? 1 : 0, 0); Igual("janela vazia nao cobre", Frente.Cobre(0, 0, 0, 0, 0, 0, 1920, 1080) ? 1 : 0, 0); Igual("area de trabalho nao e jogo", Frente.DoWindows("Progman") ? 1 : 0, 1);
        Opcoes.Ler(new string[0]); Igual("modo leve ligado de fabrica", Opcoes.Leve ? 1 : 0, 1); Opcoes.Leve = false; var gr = new string[Opcoes.Linha]; for (int i = 0; i < gr.Length; i++) gr[i] = "0"; var lin = new System.Collections.Generic.List<string>(gr); lin.AddRange(Opcoes.Linhas()); Opcoes.Ler(lin.ToArray()); Igual("modo leve desligado fica gravado", Opcoes.Leve ? 1 : 0, 0); Opcoes.Leve = true;
        string ha = "sha256:" + new string('a', 64), og = Atualiza.Pagina + "/releases/download/";
        Func<string, string, string, string, string, string> js = (tag, nome, url, dig, extra) => "{\"tag_name\":\"" + tag + "\",\"draft\":false,\"prerelease\":false" + extra + ",\"assets\":[{\"name\":\"outro.txt\",\"browser_download_url\":\"x\",\"digest\":null},{\"name\":\"" + nome + "\",\"browser_download_url\":\"" + url + "\",\"digest\":\"" + dig + "\"}]}";
        Func<string, string, int> tem = (j, eu) => Atualiza.Ler(j, eu, og) == null ? 0 : 1; string n10 = "ThermoDeck-Instalador-3.10.exe", bom = js("v3.10", n10, og + "v3.10/" + n10, ha, "");
        Igual("3.10 e mais nova que 3.2", tem(bom, "3.2"), 1); Igual("mesma versao nao atualiza", tem(bom, "3.10"), 0); Igual("nunca volta versao", tem(bom, "4.0"), 0); Igual("rascunho nao conta", tem(bom.Replace("\"draft\":false", "\"draft\":true"), "3.2"), 0); Igual("versao de teste nao conta", tem(bom.Replace("\"prerelease\":false", "\"prerelease\":true"), "3.2"), 0);
        Igual("sem sha256 nao baixa", tem(js("v3.10", n10, og + "v3.10/" + n10, "", ""), "3.2"), 0); Igual("outro endereco nao baixa", tem(js("v3.10", n10, "https://exemplo.com/" + n10, ha, ""), "3.2"), 0); Igual("nome de outra versao nao serve", tem(js("v3.11", n10, og + "v3.10/" + n10, ha, ""), "3.2"), 0); Igual("etiqueta sem numero nao serve", tem(js("teste", n10, og + n10, ha, ""), "3.2"), 0); Igual("sem anexos nao serve", tem("{\"tag_name\":\"v9.0\"}", "3.2"), 0);
        Version vn; Igual("3.2 e 3.2.0.0 iguais", Atualiza.Numero("3.2.0.0", out vn) && vn == new Version(3, 2, 0) && Atualiza.Curta(vn) == "3.2" ? 1 : 0, 1);
        Opcoes.Ler(new string[0]); Igual("atualizacao ligada de fabrica", Opcoes.Atualizar ? 1 : 0, 1); Opcoes.Atualizar = false; lin.Clear(); lin.AddRange(gr); lin.AddRange(Opcoes.Linhas()); Opcoes.Ler(lin.ToArray()); Igual("atualizacao desligada fica gravada", Opcoes.Atualizar ? 1 : 0, 0); Opcoes.Atualizar = true;
        double fps, baixo; var q60 = new System.Collections.Generic.List<long>(); for (int i = 0; i < 300; i++) q60.Add(i * 166667L);
        Quadros.Contas(q60, out fps, out baixo); Igual("60 fps", (int)Math.Round(fps), 60); Igual("60 fps, 1% baixo", (int)Math.Round(baixo), 60);
        for (int i = 0; i < 10; i++) q60.Add(q60[q60.Count - 1] + 500000); Quadros.Contas(q60, out fps, out baixo); Igual("travadas aparecem no 1% baixo", (int)Math.Round(baixo), 20);
        q60.RemoveRange(1, q60.Count - 1); Quadros.Contas(q60, out fps, out baixo); Igual("um quadro nao e fps", (int)fps, -1);
        var l = new Leitura(); var u = new Uso(); u.Ler(l); System.Threading.Thread.Sleep(1000); u.Ler(l);
        Console.WriteLine("uso real: cpu {0} MHz {1}% | gpu {2} MHz {3}% | ram {4}% | tomada {5} | placa {6} W | freio 0x{7:X} | processador {8} W | RAM {9:0.0} de {10:0.0} GB | VRAM {11:0.0} de {12:0.0} GB", l.CpuMhz, l.CpuUso, l.GpuMhz, l.GpuUso, l.RamUso, l.NaTomada, l.GpuWatts, l.GpuFreio, l.CpuWatts, l.RamGb, l.RamTotal, l.VramGb, l.VramTotal);
        Console.WriteLine((total - erros) + " de " + total + " certos"); return erros;
    }
}
