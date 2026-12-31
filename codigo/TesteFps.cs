using System; using System.Collections.Generic; using System.Diagnostics; using System.IO; using System.Reflection; using System.Runtime.InteropServices; using System.Threading; using System.Windows.Forms; using ThermoDeck;
static class T {
 [StructLayout(LayoutKind.Sequential)] struct SCD { public int W,H,Rn,Rd,F,So,Sc,Sm,Sq,Usage,Count; public IntPtr Hwnd; public int Win,Eff,Fl; }
 [DllImport("d3d11.dll")] static extern int D3D11CreateDeviceAndSwapChain(IntPtr a,int t,IntPtr s,uint f,IntPtr l,uint n,uint v,ref SCD d,out IntPtr sc,out IntPtr dev,IntPtr fl,out IntPtr ctx);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Pres(IntPtr t,uint s,uint f);
 [StructLayout(LayoutKind.Sequential)] struct PFD { public short Size,Ver; public int Flags; public byte Type,Bits,a,b,c,d,e,f,g,h,i,j,k,l,m,Depth,St,Aux,Lay,Res; public int x,y,z; }
 [DllImport("gdi32.dll")] static extern int ChoosePixelFormat(IntPtr h,ref PFD p); [DllImport("gdi32.dll")] static extern bool SetPixelFormat(IntPtr h,int n,ref PFD p); [DllImport("gdi32.dll")] static extern bool SwapBuffers(IntPtr h);
 [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h); [DllImport("opengl32.dll")] static extern IntPtr wglCreateContext(IntPtr h); [DllImport("opengl32.dll")] static extern bool wglMakeCurrent(IntPtr h,IntPtr c); [DllImport("opengl32.dll")] static extern void glClear(int m);
 [DllImport("opengl32.dll")] static extern IntPtr wglGetProcAddress(string n); [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate bool SwapInt(int i); [DllImport("winmm.dll")] static extern int timeBeginPeriod(int p);
 [STAThread] static void Main(string[] a) {
  if (a[0]=="desenha") { Desenha(a[1], double.Parse(a[2]), a[3], int.Parse(a[4]), a.Length>5); return; }
  var log=new List<string>(); string dir=AppDomain.CurrentDomain.BaseDirectory; string eu=Assembly.GetExecutingAssembly().Location;
  try { var q=new Quadros(); log.Add("ligou "+q.Ligar()+" erro "+q.Erro);
   var ps=new List<Process>(); int i=0; foreach (var c in new[]{"dx 60","dx 144","dxflip 240","gl 60","gl 144"}) ps.Add(Process.Start(new ProcessStartInfo(eu,"desenha "+c+" \""+dir+"real"+i+".txt\" "+(i++)){UseShellExecute=false}));
   Thread.Sleep(9000); long ag=DateTime.UtcNow.ToFileTimeUtc(); i=0; foreach (var p in ps) { double f,b; bool ok=q.Processo(p.Id,ag,out f,out b); log.Add(p.StartInfo.Arguments.Split('"')[0]+"-> medido "+f.ToString("0.0")+" baixo "+b.ToString("0.0")+" ok "+ok); }
   var l=new Leitura(); q.Ler(l); log.Add("na frente: "+l.FpsNome+" "+l.Fps);
   var campo=typeof(Quadros).GetField("porPid",BindingFlags.NonPublic|BindingFlags.Instance); var dic=(System.Collections.IDictionary)campo.GetValue(q);
   lock(dic) foreach (System.Collections.DictionaryEntry e in dic) { string n="?"; try{n=Process.GetProcessById((int)e.Key).ProcessName;}catch{} foreach (System.Collections.DictionaryEntry s in (System.Collections.IDictionary)e.Value) { var t=s.Value.GetType(); log.Add("  "+n+" "+e.Key+" direto "+t.GetField("Direto").GetValue(s.Value)+" eventos "+((List<long>)t.GetField("T").GetValue(s.Value)).Count); } }
   foreach (var p in ps) p.WaitForExit(8000); q.Desligar(); i=0; foreach (var p in ps) { string r=dir+"real"+(i++)+".txt"; log.Add("real: "+(File.Exists(r)?File.ReadAllText(r):"sem arquivo")); }
   var cpu=Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds; log.Add("processador gasto "+cpu.ToString("0")+" ms");
  } catch(Exception e){ log.Add("ERRO "+e); } File.WriteAllLines(dir+"saida.txt",log.ToArray()); }
 static void Desenha(string tipo,double alvo,string arq,int n,bool frente=false) {
  timeBeginPeriod(1); var j=new Form{Text=tipo+alvo,Width=260,Height=180,StartPosition=FormStartPosition.Manual,Left=40+n*270,Top=300}; j.Show(); if(frente){ Application.DoEvents(); j.WindowState=FormWindowState.Minimized; Application.DoEvents(); j.WindowState=FormWindowState.Normal; j.Activate(); Application.DoEvents(); } Action quadro;
  if (tipo.StartsWith("dx")) { var d=new SCD{W=240,H=140,F=87,Sm=1,Usage=32,Count=2,Hwnd=j.Handle,Win=1,Eff=tipo=="dxflip"?4:0}; if(tipo=="dx")d.Count=1; IntPtr sc,dev,ctx; int r=D3D11CreateDeviceAndSwapChain(IntPtr.Zero,1,IntPtr.Zero,0,IntPtr.Zero,0,7,ref d,out sc,out dev,IntPtr.Zero,out ctx); if(r<0){File.WriteAllText(arq,"falha 0x"+r.ToString("X"));return;}
   var f=(Pres)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(sc),8*IntPtr.Size),typeof(Pres)); quadro=delegate{f(sc,0,0);}; }
  else { var h=GetDC(j.Handle); var p=new PFD{Size=40,Ver=1,Flags=0x25,Bits=32,Depth=24}; SetPixelFormat(h,ChoosePixelFormat(h,ref p),ref p); wglMakeCurrent(h,wglCreateContext(h)); var w=wglGetProcAddress("wglSwapIntervalEXT"); if(w!=IntPtr.Zero)((SwapInt)Marshal.GetDelegateForFunctionPointer(w,typeof(SwapInt)))(0); quadro=delegate{glClear(0x4000);SwapBuffers(h);}; }
  var s=Stopwatch.StartNew(); int c=0; double prox=0; while(s.Elapsed.TotalSeconds<11){ quadro(); c++; prox+=1000/alvo; while(s.Elapsed.TotalMilliseconds<prox){ if(prox-s.Elapsed.TotalMilliseconds>2)Thread.Sleep(1); } if(c%20==0)Application.DoEvents(); }
  File.WriteAllText(arq,tipo+" "+(c/s.Elapsed.TotalSeconds).ToString("0.0")); }
}
