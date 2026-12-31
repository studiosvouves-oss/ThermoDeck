// Mede engasgos com uma janela que imita um jogo. Usado por teste-leve.ps1.
using System; using System.Collections.Generic; using System.Diagnostics; using System.IO; using System.Linq; using System.Runtime.InteropServices; using System.Threading; using System.Windows.Forms; using ThermoDeck;
static class P {
 [StructLayout(LayoutKind.Sequential)] struct SCD { public int W,H,Rn,Rd,F,So,Sc,Sm,Sq,Usage,Count; public IntPtr Hwnd; public int Win,Eff,Fl; }
 [DllImport("d3d11.dll")] static extern int D3D11CreateDeviceAndSwapChain(IntPtr a,int t,IntPtr s,uint f,IntPtr l,uint n,uint v,ref SCD d,out IntPtr sc,out IntPtr dev,IntPtr fl,out IntPtr ctx);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Pres(IntPtr t,uint s,uint f);
 [DllImport("winmm.dll")] static extern int timeBeginPeriod(int p); [DllImport("kernel32.dll")] static extern IntPtr GetCurrentThread(); [DllImport("kernel32.dll")] static extern IntPtr SetThreadAffinityMask(IntPtr h,IntPtr m);
 static volatile bool fim; static double lixo;
 static void Trabalho(int n){ double x=1; for(int i=0;i<n;i++) x=Math.Sqrt(x+i); lixo=x; }
 static double Q(double[] o,double q){ return o[Math.Min(o.Length-1,(int)(o.Length*q))]; }
 [STAThread] static void Main(string[] a){ timeBeginPeriod(1); if(a[0]=="so") So(a[1]); else if(a[0]=="partes") Partes(a[1]); else Jogo(a[1],double.Parse(a[2],System.Globalization.CultureInfo.InvariantCulture)); }
 static void So(string n){ Action f=null; if(n=="confere"){var x=new Acer(); f=()=>x.Confere(-1);} if(n=="sensores"){var x=new Acer(); f=()=>x.Ler(new Leitura());} if(n=="uso"){var x=new Uso(); f=()=>x.Ler(new Leitura());} if(n=="video"){var x=new Video(true); f=()=>x.Ler(new Leitura());} if(n=="zona"){var x=new Zona(); f=()=>x.Ler();} if(n=="planilha"){ string q=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"x.csv"); f=()=>File.AppendAllText(q,new string('a',120)); }
  while(true){ f(); Thread.Sleep(1000); } }
 // cada parte isolada: quanto demora, quanto gasta e se faz outros nucleos pararem
 static void Partes(string arq){ var log=new List<string>(); try{
  var ac=new Acer(); var uso=new Uso(); var cat=new PerformanceCounterCategory("Processor Information"); var cons=new Consumo(); var v=new Video(true); var z=new Zona();
  var l=new Leitura(); var fila=new List<KeyValuePair<string,Action>>(); Action<string,Action> mais=(n,f)=>fila.Add(new KeyValuePair<string,Action>(n,f));
  mais("nada (referencia)",()=>{}); mais("sensores da Acer",()=>ac.Ler(new Leitura())); mais("contadores do processador",()=>cat.ReadCategory()); mais("watts do processador",()=>cons.Ler()); mais("NVIDIA+contadores (Uso completo)",()=>uso.Ler(new Leitura())); mais("video integrado (caminho do Lenovo)",()=>v.Ler(new Leitura())); mais("zona termica (Lenovo)",()=>z.Ler()); mais("nada de novo",()=>{});
  foreach(var f in fila){ try{f.Value();}catch(Exception e){log.Add(f.Key+" ERRO "+e.Message);continue;}
   fim=false; var pausas=new List<double>[4]; var fios=new Thread[4]; for(int k=0;k<4;k++){ int n=k; pausas[n]=new List<double>(); fios[n]=new Thread(()=>{ Thread.BeginThreadAffinity(); SetThreadAffinityMask(GetCurrentThread(),(IntPtr)(1L<<(2+n*4))); long u=Stopwatch.GetTimestamp(); double fq=Stopwatch.Frequency/1000.0; while(!fim){ long t=Stopwatch.GetTimestamp(); double d=(t-u)/fq; if(d>.3) pausas[n].Add(d); u=t; } }){Priority=ThreadPriority.Highest}; fios[n].Start(); }
   var s=Stopwatch.StartNew(); var dur=new List<double>(); while(s.Elapsed.TotalSeconds<4){ var x=Stopwatch.StartNew(); f.Value(); dur.Add(x.Elapsed.TotalMilliseconds); Thread.Sleep(100); }
   fim=true; foreach(var t in fios)t.Join(); var tp=pausas.SelectMany(p=>p).ToArray(); dur.Sort();
   log.Add(string.Format("{0,-38} mediana {1,7:0.00} ms  pior {2,7:0.00} ms | chamadas {3,3} | pausas>0,3ms nos nucleos: {4,4}  soma {5,6:0.0} ms  maior {6,5:0.00} ms",f.Key,dur[dur.Count/2],dur[dur.Count-1],dur.Count,tp.Length,tp.Sum(),tp.Length==0?0:tp.Max())); }
 }catch(Exception e){log.Add("ERRO "+e);} File.WriteAllLines(arq,log.ToArray()); }
 // imita um jogo em janela sem borda: trabalho fixo por quadro + 3 fios ocupados
 static void Jogo(string arq,double seg){
  var j=new Form{Text="Peso",FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.Manual,Bounds=Screen.PrimaryScreen.Bounds,BackColor=System.Drawing.Color.Black}; j.Show(); j.WindowState=FormWindowState.Minimized; Application.DoEvents(); j.WindowState=FormWindowState.Normal; j.Bounds=Screen.PrimaryScreen.Bounds; j.Activate(); Application.DoEvents();
  var d=new SCD{W=j.Width,H=j.Height,F=87,Sm=1,Usage=32,Count=3,Hwnd=j.Handle,Win=1,Eff=4}; IntPtr sc,dev,ctx; int r=D3D11CreateDeviceAndSwapChain(IntPtr.Zero,1,IntPtr.Zero,0,IntPtr.Zero,0,7,ref d,out sc,out dev,IntPtr.Zero,out ctx); if(r<0){File.WriteAllText(arq,"falha 0x"+r.ToString("X"));return;}
  var f=(Pres)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(sc),8*IntPtr.Size),typeof(Pres));
  fim=false; int fios=Environment.GetCommandLineArgs().Length>4?6:3; for(int k=0;k<fios;k++) new Thread(()=>{ double x=1; while(!fim){ for(int i=0;i<200000;i++) x=Math.Sqrt(x+i); Thread.Sleep(1);} }){IsBackground=true}.Start();
  var quando=new List<string>(); var q=new List<double>(); double fq=Stopwatch.Frequency/1000.0; var s=Stopwatch.StartNew(); while(s.Elapsed.TotalSeconds<1.5){ Trabalho(400000); f(sc,0,0); Application.DoEvents(); }
  s.Restart(); long u=Stopwatch.GetTimestamp(); int c=0; while(s.Elapsed.TotalSeconds<seg){ Trabalho(400000); f(sc,0,0); long t=Stopwatch.GetTimestamp(); q.Add((t-u)/fq); if((t-u)/fq>7) quando.Add(DateTime.Now.ToString("ss.fff")+"="+((t-u)/fq).ToString("0.0")); u=t; if(++c%30==0){ Application.DoEvents(); u=Stopwatch.GetTimestamp(); } }
  fim=true; var seg1=new List<double>(); double ac=0,n1=0; foreach(var z in q){ ac+=z;n1++; if(ac>=1000){seg1.Add(ac/n1);ac=0;n1=0;} } var o=q.OrderBy(x=>x).ToArray(); double med=Q(o,.5); File.WriteAllText(arq,string.Format("quadros {0} media {1:0.000} med {2:0.000} p99 {3:0.000} p99,9 {4:0.000} pior {5:0.00} | engasgos (>1,5x) {6} (>2x) {7}",o.Length,o.Average(),med,Q(o,.99),Q(o,.999),o[o.Length-1],o.Count(x=>x>med*1.5),o.Count(x=>x>med*2))+" ["+string.Join(" ",quando)+"]"); }
}
