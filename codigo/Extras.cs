using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace ThermoDeck
{
    // Le o que a pessoa digita: 3,2 / 3.2 / 3200 / livre
    public static class Texto
    {
        static bool Num(string t, out double v)
        {
            var b = new StringBuilder(); foreach (char c in t ?? "") if (char.IsDigit(c) || c == ',' || c == '.') b.Append(c == ',' ? '.' : c);
            return double.TryParse(b.ToString(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out v);
        }
        public static bool Clock(string t, out int mhz)
        {
            mhz = 0; string m = (t ?? "").Trim().ToLowerInvariant();
            if (m == "livre" || m == "max" || m == "máx" || m == "unlimited" || m == "free" || m == "no limit" || m == "sem limite") { mhz = Energia.Livre; return true; }
            double v; if (!Num(t, out v) || v <= 0) return false;
            if (v < 100) v *= 1000;
            mhz = (int)Math.Max(Energia.Minimo, Math.Min(Energia.Livre, Math.Round(v / 100, MidpointRounding.AwayFromZero) * 100)); return true;
        }
        public static bool Inteiro(string t, int min, int max, out int v)
        { double d; v = 0; if (!Num(t, out d)) return false; v = (int)Math.Max(min, Math.Min(max, Math.Round(d))); return true; }
    }

    // Janela que cobre a tela inteira: quase sempre um jogo. So pergunta ao Windows, nao encosta no jogo.
    public static class Frente
    {
        struct Ret { public int e, c, d, b; } struct Mon { public int tam; public Ret tela, util; public uint f; }
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h, out int pid);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out Ret r);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h, uint f);
        [DllImport("user32.dll")] static extern bool GetMonitorInfoW(IntPtr m, ref Mon i);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassNameW(IntPtr h, StringBuilder s, int n);
        static readonly int eu = System.Diagnostics.Process.GetCurrentProcess().Id;

        public static bool Cobre(int e, int c, int d, int b, int te, int tc, int td, int tb) { return d > e && b > c && e <= te && c <= tc && d >= td && b >= tb; }
        // area de trabalho, Alt+Tab e visao de tarefas tambem ocupam a tela toda
        public static bool DoWindows(string classe) { return classe == "Progman" || classe == "WorkerW" || classe == "XamlExplorerHostIslandWindow" || classe == "MultitaskingViewFrame" || classe == "ForegroundStaging"; }

        // pid: quem esta na frente; 0 quando o Windows esta trocando de janela
        public static bool Cheia(out int pid, out bool nossa)
        {
            pid = 0; nossa = false; IntPtr h = GetForegroundWindow(); if (h == IntPtr.Zero) return false; GetWindowThreadProcessId(h, out pid); if (pid == eu) { nossa = true; return false; }
            Ret r; var m = new Mon(); m.tam = Marshal.SizeOf(typeof(Mon)); if (!GetWindowRect(h, out r) || !GetMonitorInfoW(MonitorFromWindow(h, 2), ref m)) return false;
            if (!Cobre(r.e, r.c, r.d, r.b, m.tela.e, m.tela.c, m.tela.d, m.tela.b)) return false;
            var s = new StringBuilder(64); GetClassNameW(h, s, 64); return !DoWindows(s.ToString());
        }
    }

    // Uma planilha por dia (CSV) e um arquivo de avisos. Guarda 30 dias.
    public class Registro
    {
        static string Cabecalho { get { return Lingua.T("hora;modo;processador °C;processador MHz;processador uso %;processador W;limite MHz;vídeo °C;vídeo MHz;vídeo uso %;vídeo W;ventoinha 1 rpm;ventoinha 2 rpm;ventoinha pedida;memória %;memória da placa GB;fps;fps 1% baixo;programa;freio por calor"); } }
        bool conferido; public void MudouIdioma() { conferido = false; } readonly string pasta; DateTime ultimo = DateTime.MinValue;
        public readonly List<string> Ultimos = new List<string>();
        public Registro(string p)
        {
            pasta = p; Directory.CreateDirectory(p);
            foreach (string pad in new[] { "medidas-*.csv", "avisos-*.txt" })
                foreach (string f in Directory.GetFiles(p, pad)) if (File.GetLastWriteTime(f) < DateTime.Now.AddDays(-30)) try { File.Delete(f); } catch { }
        }
        public void Medida(Leitura l, string modo, int limite, int vent, Freio f)
        {
            if (!Opcoes.Gravar || l.CpuMhz == 0 || (DateTime.Now - ultimo).TotalSeconds < 5) return; ultimo = DateTime.Now;
            string a = Path.Combine(pasta, "medidas-" + ultimo.ToString("yyyy-MM-dd") + ".csv"); var s = new StringBuilder();
            // versao anterior no mesmo dia tinha outras colunas: guarda o arquivo antigo a parte
            if (!conferido && File.Exists(a)) { string p; using (var r = new StreamReader(a)) p = r.ReadLine(); if (p != Cabecalho) File.Move(a, Path.Combine(pasta, "medidas-" + ultimo.ToString("yyyy-MM-dd-HHmmss") + "-antigo.csv")); }
            conferido = true;
            if (!File.Exists(a)) s.AppendLine(Cabecalho);
            s.AppendLine(string.Join(";", ultimo.ToString("HH:mm:ss"), modo, l.SensorOk ? l.CpuTemp.ToString() : "", l.CpuMhz, l.CpuUso, l.CpuWatts < 0 ? "" : l.CpuWatts.ToString(), limite >= Energia.Livre ? Lingua.T("livre") : limite.ToString(), l.GpuTemp > 0 ? l.GpuTemp.ToString() : "", l.GpuMhz > 0 ? l.GpuMhz.ToString() : "", l.GpuUso, l.GpuWatts > 0 ? l.GpuWatts.ToString() : "", l.CpuRpm, l.GpuRpm, vent < 0 ? Lingua.T("automática") : vent + "%", l.RamUso, l.VramGb < 0 ? "" : l.VramGb.ToString("0.0", Lingua.Cultura), l.Fps < 0 ? "" : l.Fps.ToString(), l.FpsBaixo < 0 ? "" : l.FpsBaixo.ToString(), l.FpsNome, (f.Cpu ? Lingua.T("processador") + " " : "") + (f.Gpu ? Lingua.T("vídeo") : "")));
            File.AppendAllText(a, s.ToString(), new UTF8Encoding(true));
        }
        public void Aviso(string t)
        {
            var h = DateTime.Now; lock (Ultimos) { Ultimos.Insert(0, h.ToString("HH:mm") + "  " + t); if (Ultimos.Count > 5) Ultimos.RemoveAt(5); }
            if (Opcoes.Gravar) File.AppendAllText(Path.Combine(pasta, "avisos-" + h.ToString("yyyy-MM-dd") + ".txt"), h.ToString("HH:mm:ss") + "  " + t + "\r\n", new UTF8Encoding(true));
        }
    }
}
