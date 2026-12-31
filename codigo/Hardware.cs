using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;

namespace ThermoDeck
{
    public class Leitura
    {
        public bool SensorOk, Preciso = true; // Preciso: sensor do fabricante, nao a zona termica
        public int CpuTemp, GpuTemp, CpuRpm, GpuRpm, VentPct = -1; // -1: sem escala medida para este modelo
        public int CpuMhz, CpuUso, GpuMhz, GpuUso, RamUso, GpuWatts, CpuWatts = -1, Fps = -1, FpsBaixo = -1; // -1 = sem leitura
        public double RamGb, RamTotal, VramGb = -1, VramTotal; public string FpsNome = "";
        public ulong GpuFreio; // motivos informados pela NVIDIA
        public bool NaTomada = true; public int Bateria = -1;
    }

    // Funcoes de ventoinha e sensores da propria Acer (WMI). Nao usa driver de terceiros.
    public class Acer
    {
        // O controle so foi testado no AN515-57. Outros Acer mostram a leitura, sem comandar a ventoinha.
        public static bool Marca() { return !Maquina.Generico && Fabrica("SystemManufacturer").IndexOf("Acer", StringComparison.OrdinalIgnoreCase) >= 0; }
        public static bool Controla() { return Marca() && Fabrica("SystemProductName").Contains("AN515-57"); }
        static string Fabrica(string c) { return Convert.ToString(Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\BIOS", c, "")); }

        const ulong Auto = 0x410009, Maximo = 0x820009, Fixo = 0xC30009;
        ManagementObject alvo;

        ulong Chamar(string metodo, object valor)
        {
            if (alvo == null)
            {
                using (var c = new ManagementClass(@"root\wmi", "AcerGamingFunction", null))
                    foreach (ManagementObject o in c.GetInstances()) { alvo = o; break; }
                if (alvo == null) throw new Exception(Lingua.T("Função da Acer não encontrada"));
            }
            using (var p = alvo.GetMethodParameters(metodo))
            {
                p["gmInput"] = valor;
                using (var r = alvo.InvokeMethod(metodo, p, null)) return Convert.ToUInt64(r["gmOutput"]);
            }
        }

        int Sensor(uint id)
        {
            ulong r = Chamar("GetGamingSysInfo", (uint)(1 + id * 256));
            if ((r & 0xFF) != 0) throw new Exception(Lingua.F("Sensor {0} não respondeu", id));
            return (int)((r >> 8) & 0xFFFF);
        }

        public void Ler(Leitura l)
        {
            l.CpuTemp = Sensor(1); l.CpuRpm = Sensor(2); l.GpuRpm = Sensor(6); l.GpuTemp = Sensor(10);
            l.SensorOk = l.CpuTemp > 0 && l.CpuTemp < 116;
        }

        void Enviar(string metodo, ulong valor)
        {
            if ((Chamar(metodo, valor) & 0xFF) != 0) throw new Exception(Lingua.T("A ventoinha recusou o comando"));
        }

        // -1 = automatico da Acer; 100 = maximo; outros = porcentagem fixa
        public void Ventoinha(int pct)
        {
            if (pct < 0) { Enviar("SetGamingFanBehavior", Auto); return; }
            if (pct >= 100) { Enviar("SetGamingFanBehavior", Maximo); return; }
            Enviar("SetGamingFanBehavior", Fixo);
            Enviar("SetGamingFanSpeed", (ulong)(1 + pct * 256));
            Enviar("SetGamingFanSpeed", (ulong)(4 + pct * 256));
        }

        // Confere se outro programa (NitroSense) trocou o comportamento
        public bool Confere(int pct)
        {
            ulong b = Chamar("GetGamingFanBehavior", (uint)9);
            ulong quer = pct < 0 ? 1UL : pct >= 100 ? 2UL : 3UL;
            return ((b >> 8) & 3) == quer && ((b >> 14) & 3) == quer;
        }
    }

    // Rotacao em porcentagem, na mesma escala do controle. Medido no AN515-57 em 30/12/2026, ventoinha da placa: nao e proporcional ao rpm.
    public static class Rotacao
    {
        static readonly int[] P = { 0, 40, 50, 60, 70, 80, 90, 100 }, R = { 0, 4411, 4687, 5000, 5357, 5660, 5900, 6382 };
        // pedido: porcentagem mandada (-1 = automatico). Ja perto dela, vale a pedida: a ventoinha anda em degraus
        public static int Pct(int rpm, int pedido)
        {
            if (rpm <= 0) return 0; int v = 100;
            for (int i = 1; i < R.Length; i++) if (rpm <= R[i]) { v = (int)Math.Round(P[i - 1] + (P[i] - P[i - 1]) * (rpm - R[i - 1]) / (double)(R[i] - R[i - 1])); break; }
            return pedido > 0 && Math.Abs(v - pedido) <= 15 ? pedido : v;
        }
    }

    // Decide a velocidade da ventoinha. Sem hardware aqui, para poder testar.
    public enum ModoVent { Automatica, Limite, Fixa }

    public class Cerebro
    {
        public const int Emergencia = 92, FimEmergencia = 82, Folga = 10;
        public ModoVent Modo = ModoVent.Automatica;
        public int Limite = 80, Pct = 100;
        public bool Acelerada, EmEmergencia;
        int falhas;

        public int Decidir(bool ok, int cpu, int gpu)
        {
            if (!ok)
            {
                falhas++;
                if (falhas >= 3) { Acelerada = false; EmEmergencia = false; return -1; }
                return -2; // mantem o que estava
            }
            falhas = 0;
            int t = Math.Max(cpu, gpu < 116 ? gpu : 0);
            if (Modo == ModoVent.Limite)
            {
                EmEmergencia = false;
                if (t >= Limite) Acelerada = true;
                else if (t <= Limite - Folga) Acelerada = false;
                return Acelerada ? 100 : -1;
            }
            Acelerada = false;
            if (Modo == ModoVent.Fixa)
            {
                if (t >= Emergencia) EmEmergencia = true;
                else if (t <= FimEmergencia) EmEmergencia = false;
                return EmEmergencia ? 100 : Pct;
            }
            EmEmergencia = false;
            return -1;
        }
    }

    // Percebe quando o calor esta segurando o desempenho (throttling)
    public class Freio
    {
        const ulong Termico = 0x20 | 0x40; // limite termico por software e por hardware, segundo a NVIDIA
        int simCpu, naoCpu, simGpu, naoGpu;
        public bool Cpu, Gpu;

        // Processador: estimativa (quente, com carga e abaixo do clock pedido). Placa: informado pelo driver.
        public string Ver(Leitura l, int limite)
        {
            bool c = l.SensorOk && l.Preciso && l.CpuTemp >= 90 && l.CpuUso >= 40 && l.CpuMhz > 0 && l.CpuMhz < .93 * Math.Min(limite, .91 * Energia.Livre);
            bool g = (l.GpuFreio & Termico) != 0; string s = null;
            if (c) { simCpu++; naoCpu = 0; } else { naoCpu++; simCpu = 0; }
            if (g) { simGpu++; naoGpu = 0; } else { naoGpu++; simGpu = 0; }
            if (!Cpu && simCpu >= 3) { Cpu = true; s = Lingua.F("Processador freou pelo calor: {0} °C", l.CpuTemp); }
            else if (Cpu && naoCpu >= 5) { Cpu = false; s = Lingua.T("Processador voltou ao normal"); }
            if (!Gpu && simGpu >= 3) { Gpu = true; s = (s == null ? "" : s + ". ") + Lingua.F("Placa de vídeo freou pelo calor: {0} °C", l.GpuTemp); }
            else if (Gpu && naoGpu >= 5) { Gpu = false; s = (s == null ? "" : s + ". ") + Lingua.T("Placa de vídeo voltou ao normal"); }
            return s;
        }
    }

    // Limite de clock pelo plano de energia do Windows (so na tomada)
    public class Energia
    {
        [DllImport("powrprof.dll")] static extern uint PowerGetActiveScheme(IntPtr r, out IntPtr g);
        [DllImport("powrprof.dll")] static extern uint PowerSetActiveScheme(IntPtr r, ref Guid g);
        [DllImport("powrprof.dll")] static extern uint PowerReadACValueIndex(IntPtr r, ref Guid s, ref Guid sub, ref Guid k, out uint v);
        [DllImport("powrprof.dll")] static extern uint PowerWriteACValueIndex(IntPtr r, ref Guid s, ref Guid sub, ref Guid k, uint v);
        [DllImport("kernel32.dll")] static extern IntPtr LocalFree(IntPtr p);

        static Guid Sub = new Guid("54533251-82be-4824-96c1-47b60b740d00");
        static Guid Freq = new Guid("75b0ae3f-bce0-45a7-8c89-c9611c25e100");
        static Guid Turbo = new Guid("be337238-0d82-4146-a960-4f3749d470c7");
        static Guid Freq1 = new Guid("75b0ae3f-bce0-45a7-8c89-c9611c25e101"); // nucleos de desempenho nos processadores hibridos
        public static int Base = 2300, Livre = 4600, Minimo = 1500; // ajustados por Maquina

        readonly string arquivo; readonly int pid;
        readonly Dictionary<Guid, uint[]> originais = new Dictionary<Guid, uint[]>();
        Guid aplicado; int mhzAplicado = -1;

        public Energia(string arquivoEstado, int pidDono) { arquivo = arquivoEstado; pid = pidDono; }

        static void Ok(uint r) { if (r != 0) throw new Exception(Lingua.F("O Windows recusou o limite de clock ({0})", r)); }

        public static Guid Ativo()
        {
            IntPtr p; Ok(PowerGetActiveScheme(IntPtr.Zero, out p));
            var g = (Guid)Marshal.PtrToStructure(p, typeof(Guid)); LocalFree(p); return g;
        }
        public static uint[] Ler(Guid s)
        {
            uint t, f; Ok(PowerReadACValueIndex(IntPtr.Zero, ref s, ref Sub, ref Turbo, out t));
            Ok(PowerReadACValueIndex(IntPtr.Zero, ref s, ref Sub, ref Freq, out f));
            uint f1; if (PowerReadACValueIndex(IntPtr.Zero, ref s, ref Sub, ref Freq1, out f1) != 0) f1 = uint.MaxValue; // nem todo Windows tem
            return new[] { t, f, f1 };
        }
        static void Gravar(Guid s, uint turbo, uint freq, uint freq1)
        {
            Ok(PowerWriteACValueIndex(IntPtr.Zero, ref s, ref Sub, ref Turbo, turbo));
            Ok(PowerWriteACValueIndex(IntPtr.Zero, ref s, ref Sub, ref Freq, freq));
            if (freq1 != uint.MaxValue) PowerWriteACValueIndex(IntPtr.Zero, ref s, ref Sub, ref Freq1, freq1);
        }

        public void Limitar(int mhz)
        {
            Guid s = Ativo();
            if (s == aplicado && mhz == mhzAplicado) return;
            if (!originais.ContainsKey(s)) { originais[s] = Ler(s); Salvar(); }
            uint f = mhz >= Livre ? 0u : (uint)mhz; Gravar(s, mhz > Base ? 2u : 0u, f, originais[s][2] == uint.MaxValue ? uint.MaxValue : f);
            Ok(PowerSetActiveScheme(IntPtr.Zero, ref s));
            aplicado = s; mhzAplicado = mhz;
        }

        void Salvar()
        {
            var l = new List<string>(); l.Add(pid.ToString());
            foreach (var o in originais) l.Add(o.Key + "|" + o.Value[0] + "|" + o.Value[1] + "|" + o.Value[2]);
            File.WriteAllLines(arquivo, l.ToArray());
        }

        // Devolve o que o Windows tinha antes. donoEsperado 0 = qualquer.
        public static bool Restaurar(string arquivo, int donoEsperado)
        {
            if (!File.Exists(arquivo)) return false;
            string[] l = File.ReadAllLines(arquivo);
            if (l.Length == 0) { File.Delete(arquivo); return false; }
            if (donoEsperado != 0 && l[0] != donoEsperado.ToString()) return false;
            for (int i = 1; i < l.Length; i++)
            {
                string[] p = l[i].Split('|');
                try { Gravar(new Guid(p[0]), uint.Parse(p[1]), uint.Parse(p[2]), p.Length > 3 ? uint.Parse(p[3]) : uint.MaxValue); } catch { }
            }
            Guid a = Ativo(); PowerSetActiveScheme(IntPtr.Zero, ref a);
            File.Delete(arquivo);
            return true;
        }
    }

    public class Uso
    {
        [StructLayout(LayoutKind.Sequential)] struct Mem { public uint len, carga; public ulong a, b, c, d, e, f, g; }
        [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref Mem m);
        [StructLayout(LayoutKind.Sequential)] struct Forca { public byte ac, bat, pct, flag; public int vida, cheia; }
        [DllImport("kernel32.dll")] static extern bool GetSystemPowerStatus(out Forca f);
        [StructLayout(LayoutKind.Sequential)] struct Util { public uint gpu, mem; }
        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)] static extern int nvmlInit_v2();
        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)] static extern int nvmlDeviceGetHandleByIndex_v2(uint i, out IntPtr d);
        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)] static extern int nvmlDeviceGetUtilizationRates(IntPtr d, out Util u);
        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)] static extern int nvmlDeviceGetClockInfo(IntPtr d, int t, out uint mhz);

        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)] static extern int nvmlDeviceGetPowerUsage(IntPtr d, out uint mw);
        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)] static extern int nvmlDeviceGetCurrentClocksThrottleReasons(IntPtr d, out ulong r);

        [StructLayout(LayoutKind.Sequential)] struct MemPlaca { public ulong total, livre, usada; }
        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)] static extern int nvmlDeviceGetMemoryInfo(IntPtr d, out MemPlaca m);
        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)] static extern int nvmlDeviceGetEnforcedPowerLimit(IntPtr d, out uint mw);
        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)] static extern int nvmlDeviceGetTemperature(IntPtr d, int s, out uint c);
        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)] static extern int nvmlDeviceGetName(IntPtr d, byte[] b, uint n);
        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)] static extern int nvmlSystemGetDriverVersion(byte[] b, uint n);

        // Linhas extras da janela Sistema. Sem NVIDIA, devolve vazio.
        public static List<string[]> InfoPlaca()
        {
            var r = new List<string[]>();
            try
            {
                IntPtr d; if (nvmlInit_v2() != 0 || nvmlDeviceGetHandleByIndex_v2(0, out d) != 0) return r;
                MemPlaca m; if (nvmlDeviceGetMemoryInfo(d, out m) == 0) r.Add(new[] { Lingua.T("Memória NVIDIA"), Math.Round(m.total / 1073741824.0) + " GB" });
                uint w; if (nvmlDeviceGetEnforcedPowerLimit(d, out w) == 0) r.Add(new[] { Lingua.T("Limite de energia"), Math.Round(w / 1000.0) + " W" });
                var b = new byte[80]; if (nvmlSystemGetDriverVersion(b, 80) == 0) r.Add(new[] { Lingua.T("Driver NVIDIA"), System.Text.Encoding.ASCII.GetString(b).Split('\0')[0] });
            }
            catch (Exception) { }
            return r;
        }

        readonly PerformanceCounterCategory cat = new PerformanceCounterCategory("Processor Information");
        readonly Dictionary<string, CounterSample> antes = new Dictionary<string, CounterSample>();
        CounterSample usoAntes; bool temUso;
        IntPtr gpu; bool temGpu;
        readonly Dictionary<string, double> bases = new Dictionary<string, double>(); readonly Consumo consumo; readonly Video video; readonly Amd amd;

        public Uso()
        {
            try { consumo = new Consumo(); } catch { }
            if (!Maquina.Generico) try { temGpu = nvmlInit_v2() == 0 && nvmlDeviceGetHandleByIndex_v2(0, out gpu) == 0; } catch { }
            if (temGpu) { var b = new byte[96]; Maquina.NomeVideo = nvmlDeviceGetName(gpu, b, 96) == 0 ? System.Text.Encoding.ASCII.GetString(b).Split('\0')[0] : "NVIDIA"; Maquina.Possui |= Tem.Placa | Tem.Video; }
            else try { video = new Video(Maquina.Generico); if (video.Achou) { Maquina.NomeVideo = video.Nome; Maquina.Possui |= Tem.Video | (video.Dedicada ? Tem.Placa : Tem.Nada); } else video = null; if (video != null && video.Dedicada && video.Fabricante == 0x1002) amd = Amd.Abrir(video.Nome); } catch (Exception) { video = null; }
        }

        public void Ler(Leitura l)
        {
            var dados = cat.ReadCategory();
            double maior = 0;
            foreach (InstanceData d in dados["% Processor Performance"].Values)
            {
                if (d.InstanceName.IndexOf("_Total", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                CounterSample a;
                if (antes.TryGetValue(d.InstanceName, out a)) { double b; if (!bases.TryGetValue(d.InstanceName, out b)) bases[d.InstanceName] = b = Maquina.BaseDe(d.InstanceName); maior = Math.Max(maior, b * CounterSample.Calculate(a, d.Sample) / 100); }
                antes[d.InstanceName] = d.Sample;
            }
            l.CpuMhz = (int)Math.Round(maior);
            foreach (InstanceData d in dados["% Processor Utility"].Values)
                if (string.Equals(d.InstanceName, "_Total", StringComparison.OrdinalIgnoreCase))
                {
                    if (temUso) l.CpuUso = (int)Math.Round(Math.Min(100, Math.Max(0, CounterSample.Calculate(usoAntes, d.Sample))));
                    usoAntes = d.Sample; temUso = true;
                }
            if (temGpu)
            {
                Util u; uint c;
                if (nvmlDeviceGetUtilizationRates(gpu, out u) == 0) l.GpuUso = (int)u.gpu;
                if (nvmlDeviceGetClockInfo(gpu, 0, out c) == 0) l.GpuMhz = (int)c;
                MemPlaca mp; if (nvmlDeviceGetMemoryInfo(gpu, out mp) == 0) { l.VramGb = mp.usada / 1073741824.0; l.VramTotal = mp.total / 1073741824.0; }
                uint mw, gt; ulong fr; if (l.GpuTemp <= 0 && nvmlDeviceGetTemperature(gpu, 0, out gt) == 0) l.GpuTemp = (int)gt;
                if (nvmlDeviceGetPowerUsage(gpu, out mw) == 0) l.GpuWatts = (int)Math.Round(mw / 1000.0);
                if (nvmlDeviceGetCurrentClocksThrottleReasons(gpu, out fr) == 0) l.GpuFreio = fr;
            }
            else if (video != null) { video.Ler(l); if (amd != null) amd.Ler(l); }
            if (consumo != null) try { double w = consumo.Ler(); if (w >= 0) l.CpuWatts = (int)Math.Round(w); } catch (IOException) { }
            var m = new Mem(); m.len = (uint)Marshal.SizeOf(typeof(Mem));
            if (GlobalMemoryStatusEx(ref m)) { l.RamUso = (int)m.carga; l.RamTotal = m.a / 1073741824.0; l.RamGb = (m.a - m.b) / 1073741824.0; }
            Forca f; if (GetSystemPowerStatus(out f)) { l.NaTomada = f.ac != 0; l.Bateria = f.pct <= 100 ? f.pct : -1; }
        }
    }
}
