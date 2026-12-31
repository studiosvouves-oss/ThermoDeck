using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace ThermoDeck
{
    // Consumo do processador em watts pela interface EMI (Energy Meter Interface) do proprio Windows.
    // Le o contador de energia do processador (RAPL) sem driver de terceiros.
    public class Consumo : IDisposable
    {
        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_Interface_List_SizeW(out uint n, ref Guid g, string id, uint f);
        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_Interface_ListW(ref Guid g, string id, char[] b, uint n, uint f);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern SafeFileHandle CreateFileW(string n, uint a, uint s, IntPtr sa, uint c, uint f, IntPtr t);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool DeviceIoControl(SafeFileHandle h, uint c, IntPtr i, uint ni, byte[] o, uint no, out uint lido, IntPtr ov);
        const uint Versao = 0x224000, TamMeta = 0x224004, Meta = 0x224008, Medicao = 0x22400C;

        SafeFileHandle dev; int versao; public readonly List<string> Canais = new List<string>(); int pacote = -1;
        ulong eAntes, tAntes; bool tem;

        public bool Pronto { get { return pacote >= 0; } }

        static byte[] Pedir(SafeFileHandle h, uint c, int n)
        { var b = new byte[n]; uint l; if (!DeviceIoControl(h, c, IntPtr.Zero, 0, b, (uint)n, out l, IntPtr.Zero)) throw new IOException("EMI recusou 0x" + c.ToString("X") + " erro " + Marshal.GetLastWin32Error()); return b; }

        public Consumo()
        {
            var g = new Guid("45bd8344-7ed6-49cf-a440-c276c933b053"); uint n;
            if (CM_Get_Device_Interface_List_SizeW(out n, ref g, null, 0) != 0 || n < 2) return;
            var b = new char[n]; if (CM_Get_Device_Interface_ListW(ref g, null, b, n, 0) != 0) return;
            foreach (string nome in new string(b).Split(new[] { '\0' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var h = CreateFileW(nome, 0x80000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero); if (h.IsInvalid) { h.Dispose(); continue; }
                try
                {
                    versao = BitConverter.ToUInt16(Pedir(h, Versao, 2), 0); int tam = BitConverter.ToInt32(Pedir(h, TamMeta, 4), 0); var m = Pedir(h, Meta, tam); Canais.Clear();
                    if (versao == 1) { int k = BitConverter.ToUInt16(m, 70); Canais.Add(Encoding.Unicode.GetString(m, 72, k).TrimEnd('\0')); }
                    else { int q = BitConverter.ToUInt16(m, 66), o = 68; for (int i = 0; i < q; i++) { int k = BitConverter.ToUInt16(m, o + 4); Canais.Add(Encoding.Unicode.GetString(m, o + 6, k).TrimEnd('\0')); o += 6 + k; } }
                    for (int i = 0; i < Canais.Count; i++) if (Canais[i].IndexOf("PKG", StringComparison.OrdinalIgnoreCase) >= 0) { pacote = i; dev = h; return; }
                }
                catch (IOException) { }
                h.Dispose();
            }
        }

        public ulong[] Bruto() { var b = Pedir(dev, Medicao, 16 * Canais.Count); var r = new ulong[2 * Canais.Count]; Buffer.BlockCopy(b, 0, r, 0, b.Length); return r; }

        // Energia em picowatt-hora e tempo em 100 ns: W = dE / dt * 0,036
        public static double Watts(ulong e0, ulong t0, ulong e1, ulong t1) { return t1 <= t0 || e1 < e0 ? -1 : (e1 - e0) / (double)(t1 - t0) * .036; }

        // Media desde a leitura anterior; -1 sem leitura
        public double Ler()
        {
            if (!Pronto) return -1; var m = Bruto(); ulong e = m[pacote * 2], t = m[pacote * 2 + 1];
            double w = tem ? Watts(eAntes, tAntes, e, t) : -1; eAntes = e; tAntes = t; tem = true; return w > 400 ? -1 : w;
        }
        public void Dispose() { if (dev != null) dev.Dispose(); }
    }
}
