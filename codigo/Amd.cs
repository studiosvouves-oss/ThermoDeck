using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace ThermoDeck
{
    // Consumo da placa AMD pela biblioteca que vem com o driver dela (ADL, atiadlxx.dll). So leitura, nada extra para instalar.
    // Formatos conferidos no cabecalho oficial: github.com/GPUOpen-LibrariesAndSDKs/display-library
    // Nunca testado numa placa de verdade: qualquer falha desliga esta leitura e o resto continua pelo Windows (classe Video).
    public class Amd
    {
        const string Dll = "atiadlxx.dll"; const int Ok = 0, Sensores = 256, TamInfo = 1572;
        public const int Clock = 1, Borda = 8, Asic = 23, Placa = 73;
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate IntPtr Aloca(int n);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern int ADL2_Main_Control_Create(Aloca a, int conectados, out IntPtr ctx);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern int ADL2_Adapter_NumberOfAdapters_Get(IntPtr ctx, out int n);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern int ADL2_Adapter_AdapterInfo_Get(IntPtr ctx, IntPtr info, int bytes);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern int ADL2_New_QueryPMLogData_Get(IntPtr ctx, int placa, IntPtr dados);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)] static extern int ADL2_Overdrive6_CurrentPower_Get(IntPtr ctx, int placa, int tipo, out int valor);
        static readonly Aloca memoria = Marshal.AllocHGlobal; // estatico: o driver guarda o endereco

        IntPtr ctx; int qual = -1; bool nova = true, antiga = true;

        public static Amd Abrir(string nome)
        {
            try { var a = new Amd(); return a.Achar(nome) ? a : null; }
            catch (DllNotFoundException) { } catch (EntryPointNotFoundException) { } catch (BadImageFormatException) { }
            return null;
        }

        bool Achar(string nome)
        {
            int n; if (ADL2_Main_Control_Create(memoria, 1, out ctx) != Ok || ADL2_Adapter_NumberOfAdapters_Get(ctx, out n) != Ok || n <= 0 || n > 250) return false;
            var b = new byte[n * TamInfo]; IntPtr p = Marshal.AllocHGlobal(b.Length);
            try { Marshal.Copy(b, 0, p, b.Length); if (ADL2_Adapter_AdapterInfo_Get(ctx, p, b.Length) != Ok) return false; Marshal.Copy(p, b, 0, b.Length); }
            finally { Marshal.FreeHGlobal(p); }
            qual = Escolher(b, nome); return qual >= 0;
        }

        // A placa com o mesmo nome que o Windows deu. Sem nome igual, so vale se houver um modelo AMD: melhor sem consumo do que com o do video integrado
        public static int Escolher(byte[] b, string nome)
        {
            var modelos = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int o = 0; o + TamInfo <= b.Length; o += TamInfo)
            {
                int fab = BitConverter.ToInt32(b, o + 276); if (fab != 1002 && fab != 0x1002) continue; // o driver responde 1002 em decimal
                string m = Encoding.Default.GetString(b, o + 280, 256).Split('\0')[0].Trim(); if (!modelos.ContainsKey(m)) modelos[m] = BitConverter.ToInt32(b, o + 4);
            }
            int i; if (modelos.TryGetValue(nome.Trim(), out i)) return i;
            if (modelos.Count == 1) foreach (int v in modelos.Values) return v;
            return -1;
        }

        // Cada sensor sao dois inteiros: existe e valor
        public static int Sensor(byte[] b, int s, int max) { int o = 4 + s * 8; if (BitConverter.ToInt32(b, o) == 0) return 0; int v = BitConverter.ToInt32(b, o + 4); return v > 0 && v <= max ? v : 0; }
        public static int Watts(byte[] b) { int w = Sensor(b, Placa, 1200); return w > 0 ? w : Sensor(b, Asic, 1200); }

        public void Ler(Leitura l)
        {
            if (nova) try
            {
                var b = new byte[4 + Sensores * 8]; IntPtr p = Marshal.AllocHGlobal(b.Length); int r;
                try { Marshal.Copy(b, 0, p, b.Length); r = ADL2_New_QueryPMLogData_Get(ctx, qual, p); Marshal.Copy(p, b, 0, b.Length); } finally { Marshal.FreeHGlobal(p); }
                if (r == Ok)
                {
                    l.GpuWatts = Watts(b); if (l.GpuTemp <= 0) l.GpuTemp = Sensor(b, Borda, 120); if (l.GpuMhz <= 0) l.GpuMhz = Sensor(b, Clock, 5000);
                    if (l.GpuWatts > 0) return;
                }
            }
            catch (EntryPointNotFoundException) { nova = false; }
            if (antiga) try { int v; if (ADL2_Overdrive6_CurrentPower_Get(ctx, qual, 0, out v) == Ok && v > 0 && v >> 8 <= 1200) l.GpuWatts = v >> 8; } // placas antigas: watts vezes 256
            catch (EntryPointNotFoundException) { antiga = false; }
        }
    }
}
