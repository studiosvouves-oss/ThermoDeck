using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace ThermoDeck
{
    // FPS pelo registro de eventos do Windows (ETW), o mesmo caminho do PresentMon.
    // So le os avisos de quadro que o Windows publica: nao entra no jogo, nao usa driver. Precisa de administrador.
    public class Quadros : IDisposable
    {
        const string Nome = "ThermoDeckFPS";
        static readonly Guid Dxgi = new Guid("ca11c036-0102-4a2d-a6ad-f03cfed5d3c9"), D3d9 = new Guid("783aca0a-790e-4d7f-8451-aa850511c6b9"), Kernel = new Guid("802ec45a-1e99-4b83-9920-87c98277ba9d");

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern int StartTraceW(out ulong h, string n, IntPtr p);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern int ControlTraceW(ulong h, string n, IntPtr p, uint c);
        [DllImport("advapi32.dll")] static extern int EnableTraceEx2(ulong h, ref Guid g, uint c, byte nivel, ulong algum, ulong todos, uint espera, IntPtr p);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern ulong OpenTraceW(IntPtr l);
        [DllImport("advapi32.dll")] static extern int ProcessTrace(ulong[] h, uint n, IntPtr a, IntPtr b);
        [DllImport("advapi32.dll")] static extern int CloseTrace(ulong h);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h, out int pid);
        delegate void Evento(IntPtr r);

        class Fluxo { public bool Direto; public readonly List<long> T = new List<long>(); }
        readonly Dictionary<int, Dictionary<long, Fluxo>> porPid = new Dictionary<int, Dictionary<long, Fluxo>>();
        readonly Evento chamada; ulong sessao, leitor; Thread fio; int ultimoPid; string ultimoNome = "";
        readonly int eu = Process.GetCurrentProcess().Id;
        public bool Ligado { get; private set; }
        public int Erro { get; private set; }

        public Quadros() { chamada = Chegou; }

        static IntPtr Propriedades()
        {
            const int n = 120 + 256; IntPtr p = Marshal.AllocHGlobal(n); for (int i = 0; i < n; i += 4) Marshal.WriteInt32(p, i, 0);
            Marshal.WriteInt32(p, 0, n); Marshal.WriteInt32(p, 40, 1); Marshal.WriteInt32(p, 44, 0x20000); // relogio preciso
            Marshal.WriteInt32(p, 48, 64); Marshal.WriteInt32(p, 52, 8); Marshal.WriteInt32(p, 56, 32);
            Marshal.WriteInt32(p, 64, 0x100); Marshal.WriteInt32(p, 68, 1); Marshal.WriteInt32(p, 116, 120); // tempo real, entrega a cada 1 s
            return p;
        }

        // Uma sessao esquecida continuaria gastando: por isso o vigia tambem chama
        public static void Limpar() { IntPtr p = Propriedades(); try { ControlTraceW(0, Nome, p, 1); } finally { Marshal.FreeHGlobal(p); } }

        int Assinar(Guid g, ulong chave, params ushort[] ids)
        {
            IntPtr f = Marshal.AllocHGlobal(4 + ids.Length * 2), d = Marshal.AllocHGlobal(16), e = Marshal.AllocHGlobal(48);
            try
            {
                Marshal.WriteByte(f, 0, 1); Marshal.WriteByte(f, 1, 0); Marshal.WriteInt16(f, 2, (short)ids.Length); for (int i = 0; i < ids.Length; i++) Marshal.WriteInt16(f, 4 + i * 2, (short)ids[i]);
                Marshal.WriteInt64(d, 0, f.ToInt64()); Marshal.WriteInt32(d, 8, 4 + ids.Length * 2); Marshal.WriteInt32(d, 12, unchecked((int)0x80000200)); // so estes eventos
                for (int i = 0; i < 48; i += 4) Marshal.WriteInt32(e, i, 0); Marshal.WriteInt32(e, 0, 2); Marshal.WriteIntPtr(e, 32, d); Marshal.WriteInt32(e, 40, 1);
                return EnableTraceEx2(sessao, ref g, 1, 5, chave, 0, 0, e);
            }
            finally { Marshal.FreeHGlobal(f); Marshal.FreeHGlobal(d); Marshal.FreeHGlobal(e); }
        }

        public bool Ligar()
        {
            if (Ligado) return true; if (Erro != 0) return false;
            Limpar(); IntPtr p = Propriedades(); int r; try { r = StartTraceW(out sessao, Nome, p); } finally { Marshal.FreeHGlobal(p); }
            if (r == 0) { r = Assinar(Dxgi, 0, 42, 55); Assinar(D3d9, 0, 1); Assinar(Kernel, 0x8000000, 184); }
            if (r != 0) { Erro = r; Limpar(); return false; }
            IntPtr l = Marshal.AllocHGlobal(448), nome = Marshal.StringToHGlobalUni(Nome);
            for (int i = 0; i < 448; i += 4) Marshal.WriteInt32(l, i, 0);
            Marshal.WriteIntPtr(l, 8, nome); Marshal.WriteInt32(l, 28, 0x10000100); Marshal.WriteIntPtr(l, 424, Marshal.GetFunctionPointerForDelegate(chamada));
            leitor = OpenTraceW(l); int falha = Marshal.GetLastWin32Error(); Marshal.FreeHGlobal(l); Marshal.FreeHGlobal(nome);
            if (leitor == ulong.MaxValue) { Erro = falha == 0 ? -1 : falha; Limpar(); return false; }
            fio = new Thread(delegate() { ProcessTrace(new[] { leitor }, 1, IntPtr.Zero, IntPtr.Zero); }) { IsBackground = true, Name = "fps" }; fio.Start();
            return Ligado = true;
        }

        public void Desligar()
        {
            if (!Ligado) return; Ligado = false; Limpar(); CloseTrace(leitor); if (fio != null) fio.Join(3000);
            lock (porPid) porPid.Clear();
        }
        public void Dispose() { Desligar(); }

        void Chegou(IntPtr r)
        {
            try
            {
                int pid = Marshal.ReadInt32(r, 12); if (pid <= 4 || pid == eu) return;
                int id = (ushort)Marshal.ReadInt16(r, 40), tam = (ushort)Marshal.ReadInt16(r, 86); IntPtr u = Marshal.ReadIntPtr(r, 96);
                long t = Marshal.ReadInt64(r, 16), chave; bool direto = id != 184;
                if (direto)
                {
                    bool t32 = (Marshal.ReadInt16(r, 4) & 0x20) != 0; int pt = t32 ? 4 : 8; if (tam < pt + 4) return;
                    if (id != 1 && (Marshal.ReadInt32(u, pt) & 1) != 0) return; // so teste, nao mostra quadro
                    chave = t32 ? (uint)Marshal.ReadInt32(u) : Marshal.ReadInt64(u);
                }
                else { if (tam < 12) return; chave = ~Marshal.ReadInt64(u, 4); }
                Anotar(pid, chave, direto, t);
            }
            catch (Exception) { }
        }

        public void Anotar(int pid, long chave, bool direto, long t)
        {
            lock (porPid)
            {
                Dictionary<long, Fluxo> d; if (!porPid.TryGetValue(pid, out d)) porPid[pid] = d = new Dictionary<long, Fluxo>();
                Fluxo f; if (!d.TryGetValue(chave, out f)) d[chave] = f = new Fluxo { Direto = direto };
                f.T.Add(t); if (f.T.Count > 12000) f.T.RemoveRange(0, 4000);
            }
        }

        // Quadros por segundo no ultimo segundo e o "1% baixo" (o ritmo dos quadros mais lentos) em 10 s
        public static void Contas(List<long> t, out double fps, out double baixo)
        {
            fps = baixo = -1; int n = t.Count; if (n < 2) return; long fim = t[n - 1]; int i = n - 1;
            while (i > 0 && fim - t[i - 1] <= 10000000) i--;
            if (n - 1 - i < 1) return; fps = (n - 1 - i) * 1e7 / (fim - t[i]);
            int j = n - 1; while (j > 0 && fim - t[j - 1] <= 100000000) j--;
            int q = n - 1 - j; if (q < 100) return; var d = new long[q]; for (int k = 0; k < q; k++) d[k] = t[j + k + 1] - t[j + k]; Array.Sort(d);
            baixo = 1e7 / d[(int)Math.Ceiling(q * .99) - 1];
        }

        // direto: contado na chamada do jogo; o do nucleo do Windows cobre OpenGL e Vulkan
        public bool Processo(int pid, long agora, out double fps, out double baixo)
        {
            fps = baixo = -1; lock (porPid)
            {
                Dictionary<long, Fluxo> d; if (!porPid.TryGetValue(pid, out d)) return false;
                Fluxo m = null; int melhor = 0;
                foreach (var par in new List<KeyValuePair<long, Fluxo>>(d))
                {
                    var f = par.Value; if (agora - f.T[f.T.Count - 1] > 30000000) { d.Remove(par.Key); continue; }
                    int c = 0; for (int i = f.T.Count - 1; i >= 0 && agora - f.T[i] < 30000000; i--) c++;
                    if (m == null || (f.Direto && !m.Direto) || (f.Direto == m.Direto && c > melhor)) { m = f; melhor = c; }
                }
                if (d.Count == 0) porPid.Remove(pid); if (m == null) return false;
                Contas(m.T, out fps, out baixo); return fps > 0;
            }
        }

        // Mede o programa da frente. Com o ThermoDeck na frente, continua no ultimo jogo.
        public void Ler(Leitura l)
        {
            long agora = DateTime.UtcNow.ToFileTimeUtc(); int pid; GetWindowThreadProcessId(GetForegroundWindow(), out pid);
            if (pid != 0 && pid != eu && pid != ultimoPid) { ultimoPid = pid; try { using (var p = Process.GetProcessById(pid)) ultimoNome = p.ProcessName; } catch { ultimoNome = ""; } }
            if (ultimoPid == 0) return; double f, b; bool ok = Processo(ultimoPid, agora, out f, out b);
            if (!ok && ultimoNome != "") // navegador e alguns jogos desenham em outro processo com o mesmo nome
                foreach (var p in Process.GetProcessesByName(ultimoNome)) using (p) { double f2, b2; if (p.Id != ultimoPid && Processo(p.Id, agora, out f2, out b2) && f2 > f) { f = f2; b = b2; ok = true; } }
            if (!ok) return; l.Fps = (int)Math.Round(f); l.FpsBaixo = b > 0 ? (int)Math.Round(b) : -1; l.FpsNome = ultimoNome;
        }
    }
}
