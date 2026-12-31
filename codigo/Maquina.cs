using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Management;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace ThermoDeck
{
    // O que da para ler e controlar neste computador. A tela mostra so o que estiver aqui.
    [Flags] public enum Tem { Nada = 0, TempCpu = 1, TempGpu = 2, Rpm = 4, Ventoinha = 8, WattsCpu = 16, WattsGpu = 32, ClockGpu = 64, Vram = 128, Placa = 256, Video = 512, Tudo = 1023 }

    public static class Maquina
    {
        public static Tem Possui = Tem.Nada;
        public static bool Generico; // teste: ignora Acer e NVIDIA para imitar um notebook comum
        public static string FonteTemp = "nenhum sensor liberado pelo fabricante", NomeVideo = "";
        public static bool Da(Tem t) { return (Possui & t) == t; }

        [DllImport("kernel32.dll")] static extern uint GetSystemFirmwareTable(uint p, uint id, byte[] b, uint n);

        // Turbo declarado pela placa-mae (SMBIOS tipo 4); 0 se nao houver
        static int TurboDaBios()
        {
            try
            {
                uint t = GetSystemFirmwareTable(0x52534D42, 0, null, 0); if (t < 12) return 0; var b = new byte[t]; GetSystemFirmwareTable(0x52534D42, 0, b, t); int o = 8;
                while (o + 4 < b.Length)
                {
                    int tipo = b[o], tam = b[o + 1]; if (tam < 4 || tipo == 127) break; if (tipo == 4 && tam > 0x16) return BitConverter.ToUInt16(b, o + 0x14);
                    int k = o + tam; while (k + 1 < b.Length && (b[k] != 0 || b[k + 1] != 0)) k++; o = k + 2;
                }
            }
            catch (Exception) { }
            return 0;
        }

        // Faixa de clock: base do processador, turbo declarado e o ponto "sem turbo"
        public static void Faixa(int nominal, int turbo, string nome)
        {
            if (nome.Contains("i7-11800H")) turbo = 4600; // a BIOS deste Acer declara 5000
            if (nominal < 400) nominal = 2000;
            if (turbo < nominal * 1.1 || turbo > 7000) turbo = Math.Max(3000, Math.Min(6000, nominal * 2));
            Energia.Base = nominal / 100 * 100; Energia.Livre = (turbo + 50) / 100 * 100; Energia.Minimo = Math.Min(1500, Energia.Base);
            Modo.Arrumar();
        }

        // A base que o Windows usa na conta do desempenho. O "~MHz" do Registro e outro numero nos Intel de nucleos mistos (i7-1260P: 2496, base 2100)
        [DllImport("powrprof.dll")] static extern int CallNtPowerInformation(int nivel, IntPtr e, int ne, IntPtr s, int ns);
        static int[] basesNt;
        static int[] BasesNt()
        {
            if (basesNt != null) return basesNt; int n = Environment.ProcessorCount; var r = new int[n]; IntPtr p = Marshal.AllocHGlobal(24 * n);
            try { if (CallNtPowerInformation(11, IntPtr.Zero, 0, p, 24 * n) == 0) for (int i = 0; i < n; i++) r[i] = Marshal.ReadInt32(p, 24 * i + 4); } catch (Exception) { } finally { Marshal.FreeHGlobal(p); }
            return basesNt = r;
        }
        public static int EscolherBase(int windows, int registro) { return windows >= 400 && (registro < 400 || windows <= registro * 1.05) ? windows : registro; }

        // Notebook = o Windows diz que e portatil e ha bateria. PC de mesa com nobreak tambem mostra bateria, por isso o tipo conta
        [DllImport("powrprof.dll")] static extern int PowerDeterminePlatformRoleEx(int versao);
        [DllImport("kernel32.dll")] static extern bool GetSystemPowerStatus(byte[] s);
        public static bool EhNotebook(int papel, int bateria) { return bateria != 255 && (bateria & 128) == 0 && (papel == 0 || papel == 2 || papel == 8); }
        static bool Detectar() { var s = new byte[12]; int papel = 0; try { papel = PowerDeterminePlatformRoleEx(2); } catch (Exception) { } return GetSystemPowerStatus(s) && EhNotebook(papel, s[1]); }
        public static bool Notebook = Detectar();
        // Desenho da bateria na fonte de icones do Windows, com ou sem o raio
        public static string IconeBateria(bool tomada, int pct)
        { int n = Math.Max(0, Math.Min(10, (int)Math.Round(pct / 10.0))); return ((char)(tomada ? (n == 10 ? 0xEA93 : n == 9 ? 0xE83E : 0xE85A + n) : n == 10 ? 0xE83F : 0xE850 + n)).ToString(); }

        public static void Processador()
        {
            int nominal = 0; string nome = "";
            using (var c = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0")) if (c != null) { nominal = Convert.ToInt32(c.GetValue("~MHz", 0)); nome = Convert.ToString(c.GetValue("ProcessorNameString", "")); }
            int w = 0; foreach (int b in BasesNt()) w = Math.Max(w, b); Faixa(EscolherBase(w, nominal), TurboDaBios(), nome);
        }

        // Em processador com nucleos diferentes, cada um tem a sua base
        public static double BaseDe(string instancia)
        {
            string[] p = instancia.Split(','); int n; if (p.Length == 2 && p[0] == "0" && int.TryParse(p[1], out n))
                using (var c = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\" + n)) if (c != null) { int m = Convert.ToInt32(c.GetValue("~MHz", 0)); if (n < BasesNt().Length) m = EscolherBase(BasesNt()[n], m); if (m >= 400) return m; }
            return Energia.Base;
        }

        // Itens de "Monitorar recursos" que fazem sentido aqui
        public static int Itens()
        {
            int m = 1 << 1 | 1 << 2 | 1 << 9 | 1 << 11 | 1 << 12; if (Da(Tem.Video)) m |= 1 << 5;
            if (Da(Tem.TempCpu)) m |= 1; if (Da(Tem.WattsCpu)) m |= 1 << 3; if (Da(Tem.TempGpu)) m |= 1 << 4; if (Da(Tem.ClockGpu)) m |= 1 << 6; if (Da(Tem.WattsGpu)) m |= 1 << 7; if (Da(Tem.Vram)) m |= 1 << 8; if (Da(Tem.Rpm)) m |= 1 << 10;
            return m;
        }

        // Para a janela Sistema e para quem for relatar um problema
        public static List<string[]> Suporte()
        {
            Func<Tem, string, string> s = (t, sim) => Lingua.T(Da(t) ? sim : "não disponível neste computador");
            return new List<string[]> {
                new[] { Lingua.T("Tipo"), Lingua.T(Notebook ? "notebook" : "PC de mesa") },
                new[] { Lingua.T("Temperatura"), Da(Tem.TempCpu) ? Lingua.T(FonteTemp) : Lingua.F("não disponível: {0}", Lingua.T(FonteTemp)) }, new[] { Lingua.T("Ventoinhas"), Da(Tem.Ventoinha) ? Lingua.T("leitura e controle") : s(Tem.Rpm, "só leitura") },
                new[] { Lingua.T("Consumo"), s(Tem.WattsCpu, Da(Tem.WattsGpu) ? "processador e placa de vídeo" : "processador") }, new[] { Lingua.T("Vídeo lido"), NomeVideo == "" ? Lingua.T("nenhum") : NomeVideo },
                new[] { "Clock", Lingua.T("de {0} a {1} MHz, base {2}").Replace("{0}", Energia.Minimo.ToString()).Replace("{1}", Energia.Livre.ToString()).Replace("{2}", Energia.Base.ToString()) } };
        }

        // Nomes das interfaces do fabricante e das zonas termicas: serve para dar suporte a novos modelos
        public static string Diagnostico()
        {
            var r = new List<string>();
            try
            {
                using (var b = new ManagementObjectSearcher(@"root\wmi", "SELECT * FROM meta_class")) foreach (ManagementObject o in b.Get())
                    { string n = o["__CLASS"].ToString(), u = n.ToUpperInvariant(); foreach (string m in new[] { "ACER", "LENOVO", "ASUS", "HPQ", "HPBIOS", "DELL", "MSI_", "FAN", "THERMALZONETEMP" }) if (u.Contains(m)) { r.Add(n); break; } }
            }
            catch (Exception e) { r.Add("erro " + e.Message); }
            return Lingua.T("Interfaces do fabricante") + ": " + (r.Count == 0 ? Lingua.T("nenhuma") : string.Join(", ", r)) + "\r\n" + Lingua.T("Zonas térmicas") + ": " + (Lingua.Conhece(Zona.Resumo) ? Lingua.T(Zona.Resumo) : Zona.Resumo);
        }
    }

    // Temperatura pela zona termica do Windows. Em muitos notebooks ela e um numero parado (no Acer, sempre 56 graus):
    // ou so anda aos saltos (no Acer, 56 para 61 com o processador a 90): so vale a zona que reagir rapido, como um processador: 8 graus em 30 leituras.
    public class Zona
    {
        public static string Resumo = "não consultadas";
        readonly Dictionary<string, List<double>> ultimas = new Dictionary<string, List<double>>(); readonly HashSet<string> viva = new HashSet<string>(); PerformanceCounterCategory cat; ManagementObjectSearcher wmi;
        public Zona()
        {
            try { cat = new PerformanceCounterCategory("Thermal Zone Information"); if (cat.GetInstanceNames().Length == 0) cat = null; } catch (Exception) { cat = null; }
            if (cat == null) wmi = new ManagementObjectSearcher(@"root\wmi", "SELECT InstanceName, CurrentTemperature FROM MSAcpi_ThermalZoneTemperature");
        }
        Dictionary<string, double> Brutas()
        {
            var r = new Dictionary<string, double>();
            if (cat != null) { foreach (InstanceData i in cat.ReadCategory()["High Precision Temperature"].Values) r[i.InstanceName] = i.RawValue / 10.0 - 273.15; }
            else if (wmi != null) try { foreach (ManagementObject o in wmi.Get()) r[o["InstanceName"].ToString()] = Convert.ToDouble(o["CurrentTemperature"]) / 10 - 273.15; } catch (ManagementException) { wmi = null; }
            return r;
        }
        public int Ler() { return Escolher(Brutas()); }
        // 0 = nenhuma zona confiavel ainda
        public int Escolher(Dictionary<string, double> agora)
        {
            double maior = 0; var s = new List<string>();
            foreach (var p in agora)
            {
                List<double> u; if (!ultimas.TryGetValue(p.Key, out u)) ultimas[p.Key] = u = new List<double>(); if (p.Value > 0 && p.Value < 116) u.Add(p.Value); if (u.Count > 30) u.RemoveAt(0);
                double a = 999, b = -999; foreach (double x in u) { a = Math.Min(a, x); b = Math.Max(b, x); } if (b - a >= 8) viva.Add(p.Key);
                s.Add(p.Key + " " + p.Value.ToString("0") + "°" + (viva.Contains(p.Key) ? "" : " " + Lingua.T("parada"))); if (viva.Contains(p.Key) && p.Value > 15 && p.Value < 116) maior = Math.Max(maior, p.Value);
            }
            Resumo = s.Count == 0 ? "nenhuma" : string.Join(", ", s); return (int)Math.Round(maior);
        }
    }

    // Placa de video sem NVIDIA: AMD, Intel e integradas, pelos contadores do Windows (os mesmos do Gerenciador de Tarefas)
    public class Video
    {
        [DllImport("dxgi.dll")] static extern int CreateDXGIFactory1(ref Guid g, out IntPtr f);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Enumera(IntPtr t, uint i, out IntPtr a);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Descreve(IntPtr t, IntPtr d);
        [StructLayout(LayoutKind.Sequential)] struct Abre { public long Luid; public uint H; }
        [StructLayout(LayoutKind.Sequential)] struct Pergunta { public uint H; public int Tipo; public IntPtr P; public uint N; }
        [DllImport("gdi32.dll")] static extern int D3DKMTOpenAdapterFromLuid(ref Abre a);
        [DllImport("gdi32.dll")] static extern int D3DKMTQueryAdapterInfo(ref Pergunta q);

        public string Nome = ""; public uint Fabricante; public bool Dedicada, Achou; double total; string luid; uint h; PerformanceCounterCategory motores, memoria;
        Dictionary<string, CounterSample> antes = new Dictionary<string, CounterSample>();
        static T Metodo<T>(IntPtr o, int i) where T : class { return Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(o), i * IntPtr.Size), typeof(T)) as T; }

        // Integrada: Intel com pouca memoria propria ou AMD sem numero de modelo ("Radeon Graphics")
        public static bool EhDedicada(uint fabricante, string nome, double gb)
        {
            string n = nome.Replace("(TM)", "").Replace("(R)", "").Trim(); if (fabricante == 0x10DE) return true;
            if (fabricante == 0x1002) return !(n.EndsWith("Graphics") || System.Text.RegularExpressions.Regex.IsMatch(n, @"\s\d{3}M$") || n.Contains("Vega")); return gb >= 2;
        }

        public Video(bool semNvidia)
        {
            var g = new Guid("770aae78-f26f-4dba-a829-253c83d1b387"); IntPtr f; if (CreateDXGIFactory1(ref g, out f) != 0) return; IntPtr d = Marshal.AllocHGlobal(312); double melhor = -1; long id = 0;
            try
            {
                var en = Metodo<Enumera>(f, 12);
                for (uint i = 0; i < 16; i++)
                {
                    IntPtr a; if (en(f, i, out a) != 0) break;
                    try
                    {
                        if (Metodo<Descreve>(a, 10)(a, d) != 0) continue; uint fab = (uint)Marshal.ReadInt32(d, 256); if ((Marshal.ReadInt32(d, 304) & 2) != 0 || fab == 0x1414 || (semNvidia && fab == 0x10DE)) continue;
                        string n = Marshal.PtrToStringUni(d); double gb = Marshal.ReadInt64(d, 272) / 1073741824.0; bool ded = EhDedicada(fab, n, gb); double nota = gb + (ded ? 1000 : 0);
                        if (nota > melhor) { melhor = nota; Nome = n; Fabricante = fab; Dedicada = ded; total = gb; id = Marshal.ReadInt64(d, 296); Achou = true; }
                    }
                    finally { Marshal.Release(a); }
                }
            }
            finally { Marshal.FreeHGlobal(d); Marshal.Release(f); }
            if (!Achou) return; luid = "luid_0x" + ((uint)(id >> 32)).ToString("X8") + "_0x" + ((uint)id).ToString("X8");
            var k = new Abre { Luid = id }; try { if (D3DKMTOpenAdapterFromLuid(ref k) == 0) h = k.H; } catch (EntryPointNotFoundException) { }
            try { motores = new PerformanceCounterCategory("GPU Engine"); motores.ReadCategory(); } catch (Exception) { motores = null; }
            if (Dedicada) try { memoria = new PerformanceCounterCategory("GPU Adapter Memory"); memoria.ReadCategory(); } catch (Exception) { memoria = null; }
        }

        byte[] Perguntar(int tipo, int n, int no = 0)
        {
            IntPtr p = Marshal.AllocHGlobal(n); try { for (int i = 0; i < n; i++) Marshal.WriteByte(p, i, 0); Marshal.WriteInt32(p, no); var q = new Pergunta { H = h, Tipo = tipo, P = p, N = (uint)n }; if (D3DKMTQueryAdapterInfo(ref q) != 0) return null; var b = new byte[n]; Marshal.Copy(p, b, 0, n); return b; }
            finally { Marshal.FreeHGlobal(p); }
        }

        public void Ler(Leitura l)
        {
            if (!Achou) return;
            if (motores != null)
            {
                var soma = new Dictionary<string, double>(); var novo = new Dictionary<string, CounterSample>();
                foreach (InstanceData i in motores.ReadCategory()["Utilization Percentage"].Values)
                {
                    int o = i.InstanceName.IndexOf(luid, StringComparison.OrdinalIgnoreCase); if (o < 0) continue; string motor = i.InstanceName.Substring(o); novo[i.InstanceName] = i.Sample;
                    CounterSample a; if (antes.TryGetValue(i.InstanceName, out a)) { double v; soma.TryGetValue(motor, out v); soma[motor] = v + CounterSample.Calculate(a, i.Sample); }
                }
                antes = novo; double maior = 0; foreach (double v in soma.Values) maior = Math.Max(maior, v); l.GpuUso = (int)Math.Round(Math.Min(100, maior)); // o motor mais ocupado, como no Gerenciador
            }
            if (memoria != null) foreach (InstanceData i in memoria.ReadCategory()["Dedicated Usage"].Values) if (i.InstanceName.StartsWith(luid, StringComparison.OrdinalIgnoreCase)) { l.VramGb = i.RawValue / 1073741824.0; l.VramTotal = total; }
            if (h == 0) return;
            var b = Perguntar(62, 64); if (b != null) { double t = BitConverter.ToUInt32(b, 56) / 10.0; if (t > 10 && t < 120) l.GpuTemp = (int)Math.Round(t); }
            l.GpuMhz = segura.Ver(Clock());
        }

        // O video integrado dorme entre um quadro e outro e, dormindo, informa zero. Uma foto so quase sempre cai no zero: tira varias e fica com a maior
        int Clock()
        {
            int tres = 0, outros = 0;
            for (int t = 0; t < 6; t++)
            {
                for (int no = 0; no < 8; no++) { var b = Perguntar(61, 56, no); if (b == null) break; int m = (int)(BitConverter.ToUInt64(b, 8) / 1000000); if (no == 0) tres = Math.Max(tres, m); else outros = Math.Max(outros, m); }
                if (tres > 0 && Dedicada) break; if (t < 5 && !Dedicada) System.Threading.Thread.Sleep(10);
            }
            return tres > 0 ? tres : outros;
        }
        readonly Segura segura = new Segura();
    }

    // Segura o ultimo clock por ate 10 leituras zeradas, para o numero nao piscar
    public class Segura
    {
        int ultimo, zeros;
        public int Ver(int m) { if (m > 0) { ultimo = m; zeros = 0; } else if (++zeros > 10) ultimo = 0; return ultimo;
        }
    }
}
