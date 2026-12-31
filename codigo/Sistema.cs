using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;

namespace ThermoDeck
{
    // Informacoes das pecas, pelo proprio Windows (WMI). Sem numero de serie, para poder copiar e mandar a alguem.
    public static class Sistema
    {
        [DllImport("kernel32.dll")] static extern bool IsProcessorFeaturePresent(uint f);
        public class Aba { public string Nome; public readonly List<Disco> Discos = new List<Disco>(); public readonly List<string[]> Linhas = new List<string[]>(); public void Por(string r, string v) { if (!string.IsNullOrWhiteSpace(v)) Linhas.Add(new[] { r, v.Trim() }); } }
        public class Disco { public string Titulo, Modelo, Tipo; public List<string> Unidades = new List<string>(); }
        public static bool Espaco(string letra, out double livre, out double total)
        { livre = total = 0; try { var u = new DriveInfo(letra); if (!u.IsReady) return false; livre = u.TotalFreeSpace; total = u.TotalSize; return total > 0; } catch (Exception) { return false; } }
        public static string Gb(double b) { b /= 1073741824.0; return b >= 1000 ? (b / 1024).ToString("0.0", BR) + " TB" : b.ToString("0", BR) + " GB"; }
        static CultureInfo BR { get { return Lingua.Cultura; } }

        static IEnumerable<ManagementObject> Buscar(string classe, string espaco = @"root\cimv2")
        {
            var l = new List<ManagementObject>();
            try { using (var b = new ManagementObjectSearcher(espaco, "SELECT * FROM " + classe)) foreach (ManagementObject o in b.Get()) l.Add(o); } catch (Exception) { }
            return l;
        }
        static string T(ManagementObject o, string c) { try { object v = o[c]; return v == null ? "" : System.Text.RegularExpressions.Regex.Replace(v.ToString(), @"\s+", " ").Trim(); } catch (ManagementException) { return ""; } }
        static double N(ManagementObject o, string c) { double v; return double.TryParse(T(o, c), NumberStyles.Any, CultureInfo.InvariantCulture, out v) ? v : 0; }
        static string Data(string d) { try { return ManagementDateTimeConverter.ToDateTime(d).ToString(Lingua.FormatoData, BR); } catch (Exception) { return ""; } }
        static string Cache(double kb) { return kb <= 0 ? "" : kb >= 1024 ? (kb / 1024).ToString("0.##", BR) + " MB" : kb.ToString("0", BR) + " KB"; }
        static string Mhz(double m) { return m > 0 ? m.ToString("N0", BR) + " MHz" : ""; }
        public static string Tipo(int t) { switch (t) { case 24: return "DDR3"; case 26: return "DDR4"; case 29: return "LPDDR3"; case 30: return "LPDDR4"; case 34: return "DDR5"; case 35: return "LPDDR5"; default: return ""; } }

        // LPDDR vem em chips, nao em pentes: o Windows lista cada parte como se fosse um pente
        public class Pente { public double Gb, Mts; public string Tipo, Marca; }
        public static void Memoria(Aba a, List<Pente> l)
        {
            double total = 0; bool chips = l.Count > 0, iguais = true; foreach (var p in l) { total += p.Gb; chips &= p.Tipo.StartsWith("LPDDR"); iguais &= p.Gb == l[0].Gb && p.Mts == l[0].Mts && p.Marca == l[0].Marca && p.Tipo == l[0].Tipo; }
            Func<Pente, string> tipo = p => p.Tipo + Lingua.T(" a ") + p.Mts.ToString("0") + " MT/s"; string gb = total.ToString("0.#", BR);
            if (chips && iguais) { a.Por(Lingua.T("Total"), gb + " GB"); a.Por(Lingua.T("Tipo"), tipo(l[0])); if (l.Count > 1) a.Por("Chips", Lingua.F("{0} de {1} GB", l.Count, l[0].Gb.ToString("0.#", BR))); a.Por(Lingua.T("Fabricante"), l[0].Marca); return; }
            a.Por(Lingua.T("Total"), chips ? gb + " GB" : Lingua.F(l.Count == 1 ? "{0} GB em {1} pente" : "{0} GB em {1} pentes", gb, l.Count)); // sem o total de encaixes: a BIOS deste Acer informa 8
            for (int i = 0; i < l.Count; i++) a.Por(chips ? "Chip " + (i + 1) : Lingua.F("Pente {0}", i + 1), l[i].Gb.ToString("0.#", BR) + " GB " + tipo(l[i]) + "\n" + l[i].Marca);
        }

        public static List<Aba> Ler()
        {
            var r = new List<Aba>(); Aba a = new Aba { Nome = Lingua.T("Processador") }; r.Add(a);
            foreach (var o in Buscar("Win32_Processor"))
            {
                a.Por(Lingua.T("Nome"), T(o, "Name").Replace("(R)", "®").Replace("(TM)", "™")); a.Por(Lingua.T("Núcleos e threads"), Lingua.F("{0} núcleos, {1} threads", T(o, "NumberOfCores"), T(o, "NumberOfLogicalProcessors")));
                a.Por(Lingua.T("Clock base"), Mhz(N(o, "MaxClockSpeed"))); a.Por(Lingua.T("Barramento"), Mhz(N(o, "ExtClock")));
                if (T(o, "Name").Contains("i7-11800H")) a.Por("TDP", Lingua.T("45 W, referência da Intel")); // o Windows nao informa o TDP
                double l1 = 0; foreach (var c in Buscar("Win32_CacheMemory")) if (N(c, "Level") == 3) l1 += N(c, "InstalledSize"); a.Por("Cache L1", Cache(l1));
                a.Por("Cache L2", Cache(N(o, "L2CacheSize"))); a.Por("Cache L3", Cache(N(o, "L3CacheSize")));
                a.Por(Lingua.T("Soquete"), T(o, "SocketDesignation")); a.Por(Lingua.T("Identificação"), T(o, "Description"));
            }
            var ins = new List<string>(); uint[] ids = { 13, 36, 37, 38, 39, 40, 41 }; string[] ns = { "SSE3", "SSSE3", "SSE4.1", "SSE4.2", "AVX", "AVX2", "AVX-512" };
            for (int i = 0; i < ids.Length; i++) if (IsProcessorFeaturePresent(ids[i])) ins.Add(ns[i]); a.Por(Lingua.T("Instruções"), string.Join(", ", ins));

            r.Add(a = new Aba { Nome = Lingua.T("Placa-mãe") });
            foreach (var o in Buscar("Win32_ComputerSystem")) a.Por(Lingua.T("Computador"), T(o, "Manufacturer") + " " + T(o, "Model"));
            foreach (var o in Buscar("Win32_BaseBoard")) { a.Por(Lingua.T("Placa-mãe"), T(o, "Manufacturer") + " " + T(o, "Product")); a.Por(Lingua.T("Versão"), T(o, "Version")); }
            foreach (var o in Buscar("Win32_BIOS")) { a.Por("BIOS", T(o, "Manufacturer") + " " + T(o, "SMBIOSBIOSVersion")); a.Por(Lingua.T("Data da BIOS"), Data(T(o, "ReleaseDate"))); }

            r.Add(a = new Aba { Nome = Lingua.T("Memória") }); int k = 0; var pentes = new List<Pente>();
            foreach (var o in Buscar("Win32_PhysicalMemory"))
            {
                double gb = N(o, "Capacity") / 1073741824; k++;
                double pede = N(o, "Speed"), usa = N(o, "ConfiguredClockSpeed");
                pentes.Add(new Pente { Gb = gb, Tipo = Tipo((int)N(o, "SMBIOSMemoryType")), Mts = usa > 0 ? usa : pede, Marca = T(o, "Manufacturer") + " " + T(o, "PartNumber") });
            }
            Memoria(a, pentes);

            r.Add(a = new Aba { Nome = Lingua.T("Vídeo") }); int v = 0;
            foreach (var o in Buscar("Win32_VideoController"))
            {
                a.Por(Lingua.F("Placa {0}", ++v), T(o, "Name").Replace("(R)", "®")); string d = Data(T(o, "DriverDate"));
                a.Por(Lingua.T("Driver"), T(o, "DriverVersion") + (d == "" ? "" : Lingua.T(", de ") + d)); if (N(o, "CurrentHorizontalResolution") > 0) a.Por(Lingua.T("Tela"), Lingua.F("{0} x {1} a {2} Hz", T(o, "CurrentHorizontalResolution"), T(o, "CurrentVerticalResolution"), T(o, "CurrentRefreshRate")));
            }
            foreach (var p in Uso.InfoPlaca()) a.Por(p[0], p[1]);

            r.Add(a = new Aba { Nome = Lingua.T("Discos") }); k = 0;
            var letras = new List<string>(); var onde = new Dictionary<string, string>(); double z1, z2; // letra -> numero do disco
            foreach (var u in DriveInfo.GetDrives()) { string n = u.Name.Substring(0, 1); if (u.DriveType == DriveType.Fixed && Espaco(n, out z1, out z2)) letras.Add(n); }
            foreach (var o in Buscar("MSFT_Partition", @"root\Microsoft\Windows\Storage")) { string n = T(o, "DriveLetter").Trim('\0'); if (n != "") onde[n] = T(o, "DiskNumber"); }
            foreach (var o in Buscar("MSFT_PhysicalDisk", @"root\Microsoft\Windows\Storage"))
            {
                string m = N(o, "MediaType") == 4 ? "SSD" : N(o, "MediaType") == 3 ? "HD" : "", b = N(o, "BusType") == 17 ? "NVMe" : N(o, "BusType") == 11 ? "SATA" : N(o, "BusType") == 7 ? "USB" : "";
                var d = new Disco { Modelo = T(o, "FriendlyName"), Tipo = ((m + " " + b).Trim() + ", " + (N(o, "Size") / 1e9).ToString("0", BR) + " GB").TrimStart(',', ' '), Titulo = Lingua.F("Disco {0}", ++k) };
                string id = T(o, "DeviceId"); d.Unidades = letras.FindAll(n => onde.ContainsKey(n) && onde[n] == id); letras.RemoveAll(n => d.Unidades.Contains(n)); a.Discos.Add(d);
            }
            if (letras.Count > 0) a.Discos.Add(new Disco { Titulo = Lingua.T("Outras unidades"), Modelo = "", Tipo = "", Unidades = letras }); // o que nao deu para ligar a um disco

            r.Add(a = new Aba { Nome = "Windows" });
            foreach (var o in Buscar("Win32_OperatingSystem")) { a.Por(Lingua.T("Sistema"), T(o, "Caption") + " " + T(o, "OSArchitecture")); a.Por(Lingua.T("Versão"), T(o, "Version")); a.Por(Lingua.T("Instalado em"), Data(T(o, "InstallDate"))); a.Por(Lingua.T("Ligado desde"), Data(T(o, "LastBootUpTime"))); }
            a.Por("ThermoDeck", Programa.Versao); foreach (var x in Maquina.Suporte()) a.Por(x[0], x[1]);
            return r;
        }

        public static string EmTexto(List<Aba> l)
        {
            var s = new StringBuilder(); foreach (var a in l) { s.AppendLine(a.Nome.ToUpper(BR)); foreach (var d in a.Discos) { s.AppendLine(d.Titulo + ": " + (d.Modelo + ", " + d.Tipo).Trim(',', ' ')); foreach (var u in d.Unidades) { double l1, t1; if (Espaco(u, out l1, out t1)) s.AppendLine("  " + Lingua.F("Unidade {0}:", u) + " " + Lingua.F("{0} usados", Gb(t1 - l1)) + ", " + Lingua.F("{0} livres de {1}", Gb(l1), Gb(t1))); } }
                foreach (var x in a.Linhas) s.AppendLine(x[0] + ": " + x[1].Replace("\n", ", ")); s.AppendLine(); }
            return s.ToString().TrimEnd() + "\r\n";
        }

        // CPU-Z instalado (qualquer edicao)
        public static string CpuZ()
        {
            foreach (var p in new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 })
                try { string d = Path.Combine(Environment.GetFolderPath(p), "CPUID"); if (Directory.Exists(d)) foreach (string f in Directory.GetFiles(d, "cpuz*.exe", SearchOption.AllDirectories)) return f; } catch (Exception) { }
            return null;
        }
    }
}
