using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using WF = System.Windows.Forms;
using GD = System.Drawing;

[assembly: AssemblyTitle("ThermoDeck")]
[assembly: AssemblyDescription("Temperatura, clock, consumo e FPS no Windows")]
[assembly: AssemblyProduct("ThermoDeck")]
[assembly: AssemblyCompany("Studio Vouves")]
[assembly: AssemblyCopyright("Lucas Wendesson | Studio Vouves")]
[assembly: AssemblyVersion("3.2.0.0")]
[assembly: AssemblyFileVersion("3.2.0.0")]

namespace ThermoDeck
{
    public static partial class Programa
    {
        public const string NomeApp = "ThermoDeck";
#if TESTE
        public const string Versao = "0.1"; // para o teste de atualizacao
#else
        public const string Versao = "3.2";
#endif
        public static string Pasta = AppDomain.CurrentDomain.BaseDirectory;
        public static string Estado = System.IO.Path.Combine(Pasta, "estado.txt");
        static string Config = System.IO.Path.Combine(Pasta, "config.txt");
        static CultureInfo BR { get { return Lingua.Cultura; } }

        static Window jan, rec, sis, op; static List<Sistema.Aba> infos; static int marcas = Recurso.Padrao, formato = 2, tamanho = 1, estilo = 0, marcasAntes = Recurso.Padrao; static Quadros quadros; static WF.NotifyIcon bandeja;
        static readonly object trava = new object();
        static readonly Cerebro cerebro = new Cerebro();
        static int mhz = 2300, modo = 0; static bool montando, saindo, avisouBandeja, avisouFps;
        static Leitura atual = new Leitura(); static string erroVent = "", erroClock = ""; static int alvoVent = -3;
        static Thread obreiro; static readonly ManualEvent parar = new ManualEvent();
        class ManualEvent { public readonly ManualResetEvent E = new ManualResetEvent(false); }
        static readonly AutoResetEvent acorda = new AutoResetEvent(false);
        static readonly Freio freio = new Freio(); static Registro registro; static bool previa;
        static Flutuante flut; static int flutPos, flutUltima = 2; static double flutX = 200, flutY = 200;
        static readonly RotateTransform giro = new RotateTransform(); static DispatcherTimer motor; static readonly Desenho[] helices = new Desenho[3];
        static readonly List<int[]> historia = new List<int[]>();

        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);
        [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint tecla);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int s);

        [STAThread]
        public static int Main(string[] args)
        {
            if (args.Length == 2 && args[0] == "--guarda") return Guarda(int.Parse(args[1]));
            if (args.Length == 3 && args[0] == "--previa") { Lingua.Ingles = args[2] == "en"; return Previa(args[1]); }
            if (args.Length == 1 && args[0] == "--ligar-inicio") { Inicio.Ligar(Assembly.GetExecutingAssembly().Location); return 0; }
            if (args.Length == 1 && args[0] == "--desligar-inicio") { Inicio.Desligar(); return 0; }
            try { Opcoes.Ler(File.Exists(Config) ? File.ReadAllLines(Config) : new string[0]); } catch (Exception) { }
            if (args.Length == 1 && args[0] == "--restaurar") { if (Acer.Controla()) try { new Acer().Ventoinha(-1); } catch { } try { Energia.Restaurar(Estado, 0); } catch { } return 0; }
            Maquina.Generico = args.Length == 1 && args[0] == "--teste-generico"; bool teste = Maquina.Generico || args.Length == 1 && args[0] == "--teste";
            bool novo; var unico = new Mutex(true, "ThermoDeck", out novo);
            // ja aberto: mostra o painel dele
            if (!novo) { EventWaitHandle v; AllowSetForegroundWindow(-1); if (EventWaitHandle.TryOpenExisting("ThermoDeckAbrir", out v)) v.Set(); return 0; }
            try { Energia.Restaurar(Estado, 0); } catch { }
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.DispatcherUnhandledException += delegate(object s, DispatcherUnhandledExceptionEventArgs e)
            { Registrar(e.Exception); e.Handled = true; };
            app.SessionEnding += delegate { Encerrar(); };
            registro = new Registro(System.IO.Path.Combine(Pasta, teste ? "testes\\registros" : "registros"));
            Maquina.Processador(); obreiro = new Thread(Trabalhar) { IsBackground = true }; obreiro.Start(); detectou.WaitOne(8000); // a tela ja abre do jeito certo
            Montar(); pronta = true;
            Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, "--guarda " + Process.GetCurrentProcess().Id) { UseShellExecute = false, CreateNoWindow = true });
            OuvirSaida(); ConferirInicio(); Microsoft.Win32.SystemEvents.PowerModeChanged += delegate(object s, Microsoft.Win32.PowerModeChangedEventArgs e) { if (e.Mode == Microsoft.Win32.PowerModes.Resume) { reaplicar = true; acorda.Set(); } }; // a fabrica pode retomar a ventoinha na volta da suspensao
            bool atualizou = args.Length == 1 && args[0].StartsWith("--atualizado"); // aberto pelo instalador: volta como estava
            if (atualizou) { if (args[0] == "--atualizado-painel") jan.Show(); ContarAtualizacao(); }
            else if (!Opcoes.Minimizado || teste) jan.Show(); else if (!(args.Length == 1 && args[0] == "--inicio")) { avisouBandeja = true; bandeja.ShowBalloonTip(4000, NomeApp, Lingua.T("Aberto ao lado do relógio. Clique no ícone para ver o painel."), WF.ToolTipIcon.Info); }
            if (teste) Teste(); else LigarAtualizacao();
            app.Run();
            GC.KeepAlive(unico);
            return 0;
        }

        // Processo vigia: se o painel travar ou for encerrado a forca, devolve tudo ao normal
        static int Guarda(int pid)
        {
            try { Process.GetProcessById(pid).WaitForExit(); } catch { }
            try { Quadros.Limpar(); } catch { }
            if (!File.Exists(Estado)) return 0;
            string[] l = File.ReadAllLines(Estado);
            if (l.Length == 0 || l[0] != pid.ToString()) return 0;
            if (Acer.Controla()) try { new Acer().Ventoinha(-1); } catch { }
            try { Energia.Restaurar(Estado, pid); } catch { }
            return 1;
        }

        static void Registrar(Exception e)
        { try { File.AppendAllText(System.IO.Path.Combine(Pasta, "erros.txt"), DateTime.Now.ToString("s") + " " + e + "\r\n"); } catch { } }

        static T Peca<T>(string n) where T : class { return jan.FindName(n) as T; }

        static readonly ManualResetEvent detectou = new ManualResetEvent(false); static volatile bool pronta; static bool desobedece;

        // O instalador avisa por aqui que vai atualizar ou remover: o programa sai do jeito normal
        static void OuvirSaida()
        {
            var e = new EventWaitHandle(false, EventResetMode.AutoReset, "ThermoDeckSair"); e.Reset(); // um "sair" antigo, de antes desta abertura, nao vale
            new Thread(delegate() { e.WaitOne(); jan.Dispatcher.BeginInvoke(new Action(Encerrar)); }) { IsBackground = true }.Start();
            var a = new EventWaitHandle(false, EventResetMode.AutoReset, "ThermoDeckAbrir");
            new Thread(delegate() { while (true) { a.WaitOne(); jan.Dispatcher.BeginInvoke(new Action(delegate { if (!saindo) Abrir(); })); } }) { IsBackground = true }.Start();
        }

        // Programa mudou de pasta: a tarefa do Windows passa a apontar para ca
        static void ConferirInicio()
        {
            string eu = Assembly.GetExecutingAssembly().Location;
            Task.Run(() => { try { string a = Inicio.Alvo(); if (a != null && !File.Exists(a)) Inicio.Ligar(eu); } catch (Exception e) { Registrar(e); } });
        }

        static T Op<T>(string n) where T : class { return op.FindName(n) as T; }
        static void JanelaOpcoes()
        {
            Peca<Button>("AbrirOpcoes").Click += delegate { MostrarOpcoes(); AbrirJanelinha(op); };
            for (int i = 0; i < 2; i++) { int n = i; Op<RadioButton>("L" + i).Click += delegate { Opcoes.Idioma = n == 0 ? "pt" : "en"; Lingua.Ingles = n == 1; Salvar(); Traduzir(); }; }
            for (int i = 0; i < 3; i++) { int n = i; Op<RadioButton>("K" + i).Click += delegate { Opcoes.Atalho = n; LigarAtalho(); Salvar(); MostrarRecursos(); }; }
            Action<string, Action<bool>> marca = (nome, poe) => { var c = Op<CheckBox>(nome); c.Click += delegate { poe(c.IsChecked == true); Salvar(); }; };
            marca("OpMinimizado", v => Opcoes.Minimizado = v); marca("OpBandeja", v => Opcoes.Bandeja = v); marca("OpGravar", v => Opcoes.Gravar = v); marca("OpAvisar", v => Opcoes.Avisar = v); marca("OpAtualizar", v => { Opcoes.Atualizar = v; MostrarSobre(); }); marca("OpLeve", v => { Opcoes.Leve = v; MostrarRecursos(); });
            Op<CheckBox>("OpInicio").Click += delegate
            {
                bool liga = Op<CheckBox>("OpInicio").IsChecked == true; Op<TextBlock>("ErroInicio").Visibility = Visibility.Collapsed;
                try { if (liga) Inicio.Ligar(Assembly.GetExecutingAssembly().Location); else Inicio.Desligar(); }
                catch (Exception e) { Registrar(e); Op<CheckBox>("OpInicio").IsChecked = !liga; Op<TextBlock>("ErroInicio").Visibility = Visibility.Visible; }
            };
        }

        static void MostrarOpcoes()
        {
            Op<RadioButton>(Lingua.Ingles ? "L1" : "L0").IsChecked = true; Op<RadioButton>("K" + Opcoes.Atalho).IsChecked = true;
            Op<CheckBox>("OpMinimizado").IsChecked = Opcoes.Minimizado; Op<CheckBox>("OpBandeja").IsChecked = Opcoes.Bandeja; Op<CheckBox>("OpGravar").IsChecked = Opcoes.Gravar; Op<CheckBox>("OpAvisar").IsChecked = Opcoes.Avisar; Op<CheckBox>("OpLeve").IsChecked = Opcoes.Leve; Op<CheckBox>("OpAtualizar").IsChecked = Opcoes.Atualizar;
            Op<CheckBox>("OpAvisar").Visibility = previa || atual.Preciso || Maquina.Da(Tem.WattsGpu) ? Visibility.Visible : Visibility.Collapsed; // sem sensor confiavel nao ha o que avisar
            Op<TextBlock>("OpVersao").Text = Lingua.F("Versão {0}", Versao); if (previa) return;
            try { Op<CheckBox>("OpInicio").IsChecked = Inicio.Alvo() != null; } catch (Exception e) { Registrar(e); }
        }

        static IntPtr alca;
        static void LigarAtalho()
        {
            UnregisterHotKey(alca, 7); bool ok = Opcoes.Atalho > 1 || RegisterHotKey(alca, 7, 0x4006, (uint)(0x79 - Opcoes.Atalho)); // F10 ou F9, com Ctrl + Shift
            Op<TextBlock>("ErroAtalho").Visibility = ok ? Visibility.Collapsed : Visibility.Visible;
        }

        static void MenuBandeja()
        {
            var menu = new WF.ContextMenuStrip();
            menu.Items.Add(Lingua.T("Abrir painel"), null, delegate { Abrir(); });
            for (int i = 0; i < 4; i++) { int n = i; menu.Items.Add(Lingua.F("Modo {0}", Modo.Todos[i].Nome), null, delegate { UsarModo(n); }); }
            menu.Items.Add(Lingua.T("Mostrar ou esconder dados na tela"), null, delegate { Alternar(); });
            menu.Items.Add(Lingua.T("Sobre o ThermoDeck"), null, delegate { AbrirSobre(); });
            menu.Items.Add(Lingua.T("Sair e voltar ao normal"), null, delegate { Encerrar(); });
            var velho = bandeja.ContextMenuStrip; bandeja.ContextMenuStrip = menu; if (velho != null) velho.Dispose();
        }

        // Troca o idioma com tudo aberto
        static void Traduzir()
        {
            LinguaTela.Aplicar(); Adaptar(); Mostrar(); MostrarOpcoes(); MostrarSobre(); if (registro != null) registro.MudouIdioma(); if (flut != null) flut.Refazer(); if (bandeja != null) MenuBandeja();
            infos = null; if (sis.IsVisible) Informar(); Pintar();
        }

        static DateTime ultimoBalao;
        static void Balao(string t)
        {
            if (!Opcoes.Avisar || !(freio.Cpu || freio.Gpu) || (DateTime.Now - ultimoBalao).TotalMinutes < 5) return; ultimoBalao = DateTime.Now;
            jan.Dispatcher.BeginInvoke(new Action(delegate { if (!saindo) bandeja.ShowBalloonTip(5000, NomeApp, t, WF.ToolTipIcon.Warning); }));
        }

        static void Anotar(Leitura l)
        {
            Tem t = Tem.Nada; if (l.SensorOk) t |= Tem.TempCpu; if (l.GpuTemp > 0) t |= Tem.TempGpu; if (l.CpuRpm > 0 || l.GpuRpm > 0) t |= Tem.Rpm; if (l.CpuWatts >= 0) t |= Tem.WattsCpu; if (l.GpuWatts > 0) t |= Tem.WattsGpu; if (l.GpuMhz > 0) t |= Tem.ClockGpu; if (l.VramTotal > 0) t |= Tem.Vram;
            Maquina.Possui |= t;
        }

        static void Trabalhar()
        {
            Acer acer = null; Zona zona = null; Uso uso = null; int lento = 0;
            if (Acer.Marca()) try { var a = new Acer(); a.Ler(new Leitura()); acer = a; Maquina.FonteTemp = "sensores da Acer"; if (Acer.Controla()) Maquina.Possui |= Tem.Ventoinha | Tem.Rpm; } catch (Exception) { }
            if (acer == null) try { zona = new Zona(); } catch (Exception e) { Registrar(e); }
            int volta = 0; bool emAntes = false; string evAntes = "";
            var energia = new Energia(Estado, Process.GetCurrentProcess().Id);
            try { uso = new Uso(); } catch (Exception e) { Registrar(e); }
            while (!parar.E.WaitOne(0))
            {
                var l = new Leitura(); string ev = "", ec = ""; int m, alvo; bool nossa = false; if (pronta) Olhar(out nossa); if (reaplicar) { reaplicar = false; alvoVent = -3; }
                if (Dormindo) { Leve(acer, energia, quadros); continue; }
                if (acer != null) try { acer.Ler(l); } catch (Exception e) { l.SensorOk = false; ev = e.Message; if (volta == 0) Registrar(e); }
                if (zona != null) try { l.Preciso = false; l.CpuTemp = zona.Ler(); l.SensorOk = l.CpuTemp > 0; if (l.SensorOk) Maquina.FonteTemp = "zona térmica do Windows, aproximada"; } catch (Exception e) { if (volta < 3) Registrar(e); }
                try { if (uso != null) uso.Ler(l); } catch (Exception e) { if (volta < 3) Registrar(e); }
                try
                {
                    if (flutPos > 0 && (marcas & 6144) != 0) { if (quadros == null) quadros = new Quadros(); if (quadros.Ligar()) quadros.Ler(l); else if (volta % 30 == 0) throw new Exception("FPS: o Windows recusou a leitura (" + quadros.Erro + ")"); }
                    else if (quadros != null) quadros.Desligar();
                }
                catch (Exception e) { if (!avisouFps) { avisouFps = true; Registrar(e); } }
                Anotar(l); if (volta >= 2) detectou.Set();
                if (!pronta) { volta++; Thread.Sleep(250); continue; } // a tela ainda esta sendo montada: so leitura
                lock (trava) { m = mhz; alvo = cerebro.Decidir(l.SensorOk, l.CpuTemp, l.GpuTemp); }
                try { energia.Limitar(m); lento = l.NaTomada && m < Energia.Livre && l.CpuMhz > m * 1.15 ? lento + 1 : 0; if (lento >= 15) desobedece = true; else if (lento == 0) desobedece = false; } catch (Exception e) { ec = e.Message; }
                try
                {
                    if (acer != null && Maquina.Da(Tem.Ventoinha) && alvo != -2 && (alvo != alvoVent || (nossa && volta % 5 == 0 && !acer.Confere(alvo)))) { acer.Ventoinha(alvo); alvoVent = alvo; }
                }
                catch (Exception e) { ev = e.Message; alvoVent = -3; }
                if (acer != null && Maquina.Da(Tem.Ventoinha)) l.VentPct = Rotacao.Pct(l.GpuRpm, alvoVent);
                lock (trava)
                {
                    atual = l; erroVent = ev; erroClock = ec;
                    if (l.CpuUso + l.CpuMhz > 0 && (l.SensorOk || acer == null)) { historia.Add(new[] { l.CpuTemp, l.GpuTemp, l.CpuUso, l.GpuUso, l.CpuMhz, Math.Max(l.CpuRpm, l.GpuRpm), l.RamUso, Math.Max(0, l.Fps) }); if (historia.Count > 120) historia.RemoveAt(0); }
                }
                try
                {
                    string f; bool em; lock (trava) { f = freio.Ver(l, m); em = cerebro.EmEmergencia; }
                    if (f != null) { registro.Aviso(f); Balao(f); }
                    if (em && !emAntes && Maquina.Da(Tem.Ventoinha)) registro.Aviso(Lingua.F("Passou de {0} °C: ventoinhas no máximo", Cerebro.Emergencia)); emAntes = em;
                    if (ev != "" && ev != evAntes) registro.Aviso(Lingua.T("Ventoinha: ") + ev); evAntes = ev;
                    registro.Medida(l, Modo.Todos[modo].Nome, m, alvoVent, freio);
                }
                catch (Exception e) { if (volta < 3) Registrar(e); }
                volta++;
                jan.Dispatcher.BeginInvoke(new Action(Pintar));
                WaitHandle.WaitAny(new WaitHandle[] { parar.E, acorda }, 1000);
            }
            try { if (quadros != null) quadros.Desligar(); } catch (Exception e) { Registrar(e); }
            if (acer != null && Maquina.Da(Tem.Ventoinha)) try { acer.Ventoinha(-1); } catch (Exception e) { Registrar(e); }
            try { Energia.Restaurar(Estado, 0); } catch (Exception e) { Registrar(e); }
        }

        // O minimo para o modo continuar valendo: uma volta a cada 5 s, sem tocar na tela, nos contadores nem no disco
        static void Leve(Acer acer, Energia energia, Quadros q)
        {
            int m, alvo; bool precisa; var l = new Leitura(); lock (trava) precisa = cerebro.Modo != ModoVent.Automatica;
            if (q != null) q.Desligar(); // nao faz nada se ja estiver desligado
            if (acer != null && precisa) try { acer.Ler(l); } catch (Exception) { l.SensorOk = false; }
            lock (trava) { m = mhz; alvo = !precisa ? -1 : cerebro.Decidir(l.SensorOk, l.CpuTemp, l.GpuTemp); }
            try { energia.Limitar(m); erroClock = ""; } catch (Exception e) { erroClock = e.Message; }
            try { if (acer != null && Maquina.Da(Tem.Ventoinha) && alvo != -2 && alvo != alvoVent) { acer.Ventoinha(alvo); alvoVent = alvo; } } catch (Exception e) { erroVent = e.Message; alvoVent = -3; }
            bool n; for (int i = 0; i < 5; i++) if (WaitHandle.WaitAny(new WaitHandle[] { parar.E, acorda }, 1000) != WaitHandle.WaitTimeout || Olhar(out n)) return;
        }

        static Window Carregar(string xaml)
        {
            Window w; using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(xaml)) w = (Window)XamlReader.Load(s); LinguaTela.Preparar(w); return w;
        }
        static void Escura(Window w) { w.SourceInitialized += delegate { int um = 1; DwmSetWindowAttribute(new WindowInteropHelper(w).Handle, 20, ref um, 4); }; }
        static T Rec<T>(string n) where T : class { return rec.FindName(n) as T; }

        // Janelas pequenas: Monitorar recursos e Informacoes do sistema
        static void Janelinhas()
        {
            rec = Carregar("Recursos.xaml"); sis = Carregar("Sistema.xaml"); op = Carregar("Opcoes.xaml"); sob = Carregar("Sobre.xaml"); JanelaOpcoes(); JanelaSobre();
            foreach (var w in new[] { rec, sis, op, sob })
            {
                var x = w; Escura(x); x.Icon = jan.Icon; x.Closing += delegate(object s, System.ComponentModel.CancelEventArgs e) { if (!saindo) { e.Cancel = true; x.Hide(); jan.Activate(); } };
                x.PreviewKeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Escape) x.Close(); };
            }
            Peca<Button>("AbrirRecursos").Click += delegate { AbrirJanelinha(rec); };
            Peca<Button>("AbrirSistema").Click += delegate { AbrirJanelinha(sis); Informar(); };
            Rec<CheckBox>("Mostrar").Click += delegate { Flutuar(Rec<CheckBox>("Mostrar").IsChecked == true ? flutUltima : 0); Salvar(); };
            foreach (var r in Recurso.Todos) { int n = r.Id; Rec<CheckBox>("R" + n).Click += delegate { if (Rec<CheckBox>("R" + n).IsChecked == true) marcas |= 1 << n; else marcas &= ~(1 << n); Escolheu(); }; }
            for (int i = 0; i < 3; i++) { int n = i; Rec<RadioButton>("F" + i).Click += delegate { formato = n; Escolheu(); }; Rec<RadioButton>("T" + i).Click += delegate { tamanho = n; Escolheu(); }; }
            for (int i = 0; i < 4; i++) { int n = i; Rec<RadioButton>("S" + i).Click += delegate { estilo = n; marcas |= 2048; Escolheu(); }; }
            Rec<Button>("SoFps").Click += delegate { if (marcas == 2048) marcas = marcasAntes; else { marcasAntes = marcas; marcas = 2048; } Escolheu(); };
            for (int i = 1; i < 6; i++) { int n = i; Rec<RadioButton>("P" + i).Click += delegate { Flutuar(n); Salvar(); }; }
            for (int i = 0; i < 6; i++) { int n = i; ((RadioButton)sis.FindName("A" + i)).Click += delegate { MostrarAba(n); }; }
            ((Button)sis.FindName("Copiar")).Click += delegate
            {
                if (infos == null) return; string ok = Lingua.T("Copiado"); try { Clipboard.SetText(Sistema.EmTexto(infos) + "\r\n" + Maquina.Diagnostico() + "\r\n"); } catch (Exception) { ok = Lingua.T("Não deu, tente de novo"); }
                var tx = (TextBlock)sis.FindName("CopiarTexto"); tx.Text = ok; var d = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) }; d.Tick += delegate { d.Stop(); tx.Text = Lingua.T("Copiar tudo"); }; d.Start();
            };
            ((Button)sis.FindName("CpuZ")).Click += delegate { string f = Sistema.CpuZ(); if (f != null) try { Process.Start(f); } catch (Exception) { } }; // recusar o aviso do Windows nao e erro
        }

        static void AbrirJanelinha(Window w)
        {
            if (w.Owner == null) w.Owner = jan; w.Show(); w.Activate();
            // cabe sempre dentro da tela
            w.Left = Math.Max(SystemParameters.VirtualScreenLeft, w.Left); w.Top = Math.Max(SystemParameters.WorkArea.Top, Math.Min(w.Top, Math.Max(SystemParameters.WorkArea.Bottom, w.Top < 0 ? 0 : SystemParameters.WorkArea.Bottom) - w.ActualHeight));
            Pintar();
        }

        // Mexer em qualquer opcao ja mostra o resultado na tela
        static void Escolheu() { if (flutPos == 0) Flutuar(flutUltima); else { flut.Arrumar(marcas, formato, tamanho, estilo); Pintar(); MostrarRecursos(); } Salvar(); acorda.Set(); }

        static void MostrarRecursos()
        {
            int da = Maquina.Itens(); foreach (var r in Recurso.Todos) Rec<CheckBox>("R" + r.Id).Visibility = (da >> r.Id & 1) == 1 ? Visibility.Visible : Visibility.Collapsed;
            foreach (var r in Recurso.Todos) Rec<CheckBox>("R" + r.Id).IsChecked = (marcas >> r.Id & 1) == 1;
            Rec<CheckBox>("Mostrar").IsChecked = flutPos > 0; Rec<RadioButton>("F" + formato).IsChecked = true; Rec<RadioButton>("T" + tamanho).IsChecked = true; Rec<RadioButton>("S" + estilo).IsChecked = true; Rec<TextBlock>("SoFpsTexto").Text = marcas == 2048 ? Lingua.T("Voltar os outros") : Lingua.T("Só o FPS"); Rec<RadioButton>("P" + flutUltima).IsChecked = true;
            Rec<TextBlock>("Dica").Text = flutUltima == 5 && flutPos > 0 ? Lingua.T("Arraste os dados para onde quiser. Eles travam quando você fecha o painel.") : Opcoes.Leve ? (Opcoes.Atalho > 1 ? Lingua.T("No jogo, os dados somem para não pesar. Para mostrar, escolha um atalho em Opções.") : Lingua.F("No jogo, os dados somem para não pesar. {0} mostra de novo. Se não aparecer, use o jogo em \"janela em tela cheia\".", Opcoes.Teclas[Opcoes.Atalho])) : Opcoes.Atalho > 1 ? Lingua.T("Se não aparecer no jogo, use o jogo em \"janela em tela cheia\".") : Lingua.F("{0} mostra e esconde, até dentro do jogo. Se não aparecer, use o jogo em \"janela em tela cheia\".", Opcoes.Teclas[Opcoes.Atalho]);
            Peca<Ellipse>("LuzRecursos").Visibility = flutPos > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        static async void Informar()
        {
            ((Button)sis.FindName("CpuZ")).Visibility = Sistema.CpuZ() == null ? Visibility.Collapsed : Visibility.Visible;
            if (infos != null) return; var p = (StackPanel)sis.FindName("Linhas"); ((RadioButton)sis.FindName("A0")).IsChecked = true;
            p.Children.Clear(); p.Children.Add(new TextBlock { Text = Lingua.T("Lendo as peças..."), Foreground = new SolidColorBrush(Color.FromRgb(0xB3, 0xA8, 0x9D)) });
            try { infos = await Task.Run(() => Sistema.Ler()); for (int i = 0; i < 6; i++) if (((RadioButton)sis.FindName("A" + i)).IsChecked == true) MostrarAba(i); }
            catch (Exception e) { Registrar(e); ((TextBlock)p.Children[0]).Text = Lingua.T("Não consegui ler as peças. Feche e abra esta janela."); }
        }

        // So em notebook: verde na tomada, laranja fora dela
        static readonly Brush Verde = new SolidColorBrush(Color.FromRgb(0x6F, 0xE0, 0x8A)), Laranja = new SolidColorBrush(Color.FromRgb(0xFF, 0xA9, 0x3D));
        static void Carregador(Leitura l)
        {
            var c = Peca<Border>("Carregador"); c.Visibility = Maquina.Notebook ? Visibility.Visible : Visibility.Collapsed; if (!Maquina.Notebook) return;
            Brush cor = l.NaTomada ? Verde : Laranja; var i = Peca<TextBlock>("CarregadorIco"); i.Text = Maquina.IconeBateria(l.NaTomada, l.Bateria < 0 ? 100 : l.Bateria); i.Foreground = cor; c.BorderBrush = cor;
            Peca<TextBlock>("CarregadorTexto").Text = Lingua.T(l.NaTomada ? "Carregador conectado" : "Carregador desconectado");
            string d = (l.Bateria < 0 ? "" : Lingua.F("Bateria em {0}%.", l.Bateria) + " ") + Lingua.T(l.NaTomada ? "O notebook está na tomada." : "Fora da tomada o notebook costuma perder desempenho e o limite de clock não vale."); if (!d.Equals(c.ToolTip)) c.ToolTip = d;
        }

        static void MostrarAba(int n)
        {
            if (infos == null) return; ((RadioButton)sis.FindName("A" + n)).IsChecked = true; var p = (StackPanel)sis.FindName("Linhas"); p.Children.Clear();
            foreach (var d in infos[n].Discos) p.Children.Add(CartaoDisco(d));
            foreach (var x in infos[n].Linhas)
            {
                var g = new Grid { Margin = new Thickness(0, 0, 0, 10) }; g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(140) }); g.ColumnDefinitions.Add(new ColumnDefinition());
                var v = new TextBlock { Text = x[1], TextWrapping = TextWrapping.Wrap }; Grid.SetColumn(v, 1);
                g.Children.Add(new TextBlock { Text = x[0], Foreground = new SolidColorBrush(Color.FromRgb(0xB3, 0xA8, 0x9D)) }); g.Children.Add(v); p.Children.Add(g);
            }
        }

        // Um cartao por disco, com as unidades dentro e a barra de espaco, como no Windows
        static UIElement CartaoDisco(Sistema.Disco d)
        {
            Brush fraco = new SolidColorBrush(Color.FromRgb(0xB3, 0xA8, 0x9D)); var p = new StackPanel();
            Func<string, string, double, Brush, DockPanel> linha = (a, b, corpo, cor) => { var k = new DockPanel(); var y = new TextBlock { Text = b, FontSize = 13, Foreground = fraco, VerticalAlignment = VerticalAlignment.Bottom }; DockPanel.SetDock(y, Dock.Right); k.Children.Add(y); k.Children.Add(new TextBlock { Text = a, FontSize = corpo, Foreground = cor, TextTrimming = TextTrimming.CharacterEllipsis }); return k; };
            p.Children.Add(linha(d.Titulo, d.Tipo, 16, Brushes.White)); p.Children.Add(new TextBlock { Text = d.Modelo, FontSize = 13, Foreground = fraco, Margin = new Thickness(0, 2, 0, 0) });
            foreach (var u in d.Unidades)
            {
                double livre, total; if (!Sistema.Espaco(u, out livre, out total)) continue; double usado = total - livre, k = usado / total;
                var t = linha(Lingua.F("Unidade {0}:", u), Lingua.F("{0}% cheio", Math.Round(k * 100)), 14, Brushes.White); t.Margin = new Thickness(0, 12, 0, 5); p.Children.Add(t);
                var g = new Grid { Height = 14 }; g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(k, GridUnitType.Star) }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - k, GridUnitType.Star) });
                g.Children.Add(new Border { Background = k >= .9 ? Vermelho : AzulGpu, CornerRadius = new CornerRadius(4) }); p.Children.Add(new Border { Background = new SolidColorBrush(Color.FromRgb(0x4A, 0x40, 0x39)), CornerRadius = new CornerRadius(4), Child = g });
                var e = linha(Lingua.F("{0} usados", Sistema.Gb(usado)), Lingua.F("{0} livres de {1}", Sistema.Gb(livre), Sistema.Gb(total)), 13, Brushes.White); ((TextBlock)e.Children[0]).Foreground = Brushes.White; e.Margin = new Thickness(0, 5, 0, 0); p.Children.Add(e);
            }
            if (d.Unidades.Count == 0) p.Children.Add(new TextBlock { Text = Lingua.T("Sem unidade com letra no Windows"), FontSize = 13, Margin = new Thickness(0, 10, 0, 0) });
            return new Border { Child = p, Background = new SolidColorBrush(Color.FromRgb(0x2B, 0x25, 0x21)), CornerRadius = new CornerRadius(10), Padding = new Thickness(14, 11, 14, 12), Margin = new Thickness(0, 0, 0, 10) };
        }

        static void Montar()
        {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Janela.xaml")) jan = (Window)XamlReader.Load(s); LinguaTela.Preparar(jan);
            Escura(jan);
            jan.Closing += delegate(object s, System.ComponentModel.CancelEventArgs e)
            {
                if (saindo) return; e.Cancel = true; if (!Opcoes.Bandeja) { jan.Dispatcher.BeginInvoke(new Action(Encerrar)); return; }
                rec.Hide(); sis.Hide(); op.Hide(); sob.Hide(); jan.Hide();
                if (!avisouBandeja) { avisouBandeja = true; bandeja.ShowBalloonTip(5000, NomeApp, Lingua.T("Continuo ligado ao lado do relógio. Para sair, clique com o botão direito no ícone."), WF.ToolTipIcon.Info); }
            };
            jan.Title = NomeApp; using (var ic = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("ThermoDeck.ico")) jan.Icon = System.Windows.Media.Imaging.BitmapFrame.Create(ic, System.Windows.Media.Imaging.BitmapCreateOptions.None, System.Windows.Media.Imaging.BitmapCacheOption.OnLoad); Peca<TextBlock>("Nome").Text = NomeApp;
            for (int i = 0; i < 4; i++) { int n = i; Peca<RadioButton>("M" + i).Click += delegate { UsarModo(n); }; }
            for (int i = 0; i < 3; i++) { int n = i; Peca<RadioButton>("V" + i).Click += delegate { lock (trava) cerebro.Modo = (ModoVent)n; Mudou(); }; }
            Janelinhas();
            Peca<Slider>("Clock").ValueChanged += delegate(object s, RoutedPropertyChangedEventArgs<double> e) { if (!montando) { lock (trava) mhz = (int)e.NewValue; Mudou(); } };
            Peca<Slider>("Limite").ValueChanged += delegate(object s, RoutedPropertyChangedEventArgs<double> e) { if (!montando) { lock (trava) cerebro.Limite = (int)e.NewValue; Mudou(); } };
            Peca<Slider>("Pct").ValueChanged += delegate(object s, RoutedPropertyChangedEventArgs<double> e) { if (!montando) { lock (trava) cerebro.Pct = (int)e.NewValue; Mudou(); } };
            Digitar("ClockCampo", t => { int v; if (Texto.Clock(t, out v)) { lock (trava) mhz = v; return true; } return false; });
            Digitar("LimiteCampo", t => { int v; if (Texto.Inteiro(t, 55, 90, out v)) { lock (trava) cerebro.Limite = v; return true; } return false; });
            Digitar("PctCampo", t => { int v; if (Texto.Inteiro(t, 40, 100, out v)) { lock (trava) cerebro.Pct = v; return true; } return false; });
            Peca<Button>("Sair").Click += delegate { Encerrar(); };
            Peca<Button>("Pasta").Click += delegate { Process.Start("explorer.exe", "\"" + System.IO.Path.Combine(Pasta, "registros") + "\""); };
            string[] nh = { "Helice0", "Helice1", "HeliceGrande" };
            for (int i = 0; i < 3; i++)
            {
                helices[i] = new Desenho(); var b = Peca<Border>(nh[i]); b.Child = helices[i];
                var g = new TransformGroup(); g.Children.Add(giro); g.Children.Add(i < 2 ? (Transform)new MatrixTransform(Arte.PlanoCooler(i)) : new TranslateTransform(Arte.Larg / 2, Arte.Alt / 2)); b.RenderTransform = g;
            }
            Peca<Image>("ArteGpuBrilho").Source = Arte.BrilhoPlaca(); Peca<Image>("ArteAroBrilho").Source = Arte.BrilhoAro();
            motor = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(33) };
            motor.Tick += delegate { giro.Angle = (giro.Angle + Math.Max(atual.CpuRpm, atual.GpuRpm) / 12.0 * .033) % 360; };
            foreach (var w in new[] { jan, rec, sis, op, sob }) { w.Activated += delegate { Motor(); }; w.Deactivated += delegate { jan.Dispatcher.BeginInvoke(new Action(Motor)); }; } jan.IsVisibleChanged += delegate { Motor(); }; jan.StateChanged += delegate { Motor(); };
            jan.Loaded += delegate { Pintar(); }; Peca<Slider>("Clock").Minimum = Energia.Minimo; Peca<Slider>("Clock").Maximum = Energia.Livre; op.MaxHeight = rec.MaxHeight = SystemParameters.WorkArea.Height;
            if (previa) Maquina.Possui = Tem.Tudo; Adaptar();
            if (previa) { UsarModo(1); return; }
            IntPtr hw = new WindowInteropHelper(jan).EnsureHandle();
            alca = hw; LigarAtalho();
            HwndSource.FromHwnd(hw).AddHook(delegate(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool ok) { if (msg == 0x312 && w.ToInt32() == 7) { Alternar(); ok = true; } return IntPtr.Zero; });

            bandeja = new WF.NotifyIcon { Visible = true, Text = NomeApp, Icon = GD.SystemIcons.Application }; MenuBandeja();
            bandeja.MouseClick += delegate(object s, WF.MouseEventArgs e) { if (e.Button == WF.MouseButtons.Left) Abrir(); };
            Carregar();
            var guarda = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) }; guarda.Tick += delegate { guarda.Stop(); Salvar(); };
            jan.SizeChanged += delegate { if (jan.WindowState == WindowState.Normal && jan.IsVisible) { janW = jan.Width; janH = jan.Height; guarda.Stop(); guarda.Start(); } };
        }

        static bool EmUso { get { return jan.IsActive || rec.IsActive || sis.IsActive || op.IsActive || sob.IsActive; } } // o ThermoDeck e a janela em uso: fora disso a animacao congela, os numeros nao
        static void Motor()
        {
            bool ver = jan.IsVisible && jan.WindowState != WindowState.Minimized;
            if (ver && EmUso && !leve && SystemParameters.ClientAreaAnimation) motor.Start(); else motor.Stop();
            if (flut != null) flut.Travar(flutPos != 5 || !ver);
        }

        static void Digitar(string nome, Func<string, bool> aplica)
        {
            var c = Peca<TextBox>(nome);
            Action ok = delegate { if (aplica(c.Text)) Mudou(); Mostrar(); };
            c.GotKeyboardFocus += delegate { c.Dispatcher.BeginInvoke(new Action(c.SelectAll)); };
            c.LostKeyboardFocus += delegate { ok(); };
            c.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Enter) { ok(); c.SelectAll(); e.Handled = true; }
                else if (e.Key == Key.Escape) { Mostrar(); c.SelectAll(); e.Handled = true; }
            };
        }

        static void Flutuar(int p)
        {
            flutPos = p; if (p > 0) flutUltima = p;
            MostrarRecursos(); acorda.Set();
            if (p == 0) { if (flut != null) flut.Hide(); return; }
            if (flut == null) { flut = new Flutuante { Lx = flutX, Ly = flutY }; flut.Moveu = delegate { flutX = flut.Lx; flutY = flut.Ly; Salvar(); }; }
            flut.Arrumar(marcas, formato, tamanho, estilo); flut.Pos = p; Pintar(); if (!Dormindo) { flut.Show(); flut.Colocar(); } Motor(); Pintar();
        }

        // Modo leve: com um jogo em tela cheia na frente, so o clock e a ventoinha continuam. O atalho mostra os dados mesmo assim.
        static volatile bool leve, dadosNoJogo, reaplicar; static bool eraEscondido; static int pidJogo;
        static bool Dormindo { get { return leve && !dadosNoJogo; } }
        static void Alternar()
        {
            if (!leve) { Flutuar(flutPos == 0 ? flutUltima : 0); Salvar(); return; }
            dadosNoJogo = !dadosNoJogo; if (dadosNoJogo) { eraEscondido = flutPos == 0; if (eraEscondido) { Flutuar(flutUltima); return; } } else if (eraEscondido) { Flutuar(0); return; }
            Leveza(); acorda.Set();
        }
        static void Leveza()
        {
            if (saindo) return; if (flut != null && flutPos > 0) { if (Dormindo) flut.Hide(); else { flut.Show(); flut.Colocar(); } } Motor();
        }
        // Verdadeiro quando entrou ou saiu do jogo
        static bool Olhar(out bool nossa)
        {
            int pid; bool cheia = Frente.Cheia(out pid, out nossa) && Opcoes.Leve; if (pid == 0 || cheia == leve && (!cheia || pid == pidJogo)) return false;
            if (cheia && pid != pidJogo) { pidJogo = pid; dadosNoJogo = false; registro.Aviso(Lingua.T("Tela cheia: modo leve ligado")); }
            leve = cheia; jan.Dispatcher.BeginInvoke(new Action(Leveza)); return true;
        }

        static void Abrir() { jan.Show(); jan.WindowState = WindowState.Normal; jan.Activate(); Pintar(); }

        static void UsarModo(int n)
        {
            var m = Modo.Todos[n]; modo = n;
            lock (trava) { mhz = m.Mhz; cerebro.Modo = m.Vent; cerebro.Limite = m.Limite; cerebro.Pct = m.Pct; }
            Mudou();
        }

        static void Mudou() { Mostrar(); Salvar(); acorda.Set(); Pintar(); }

        static void Salvar()
        {
            if (previa) return;
            try { File.WriteAllLines(Config, new[] { modo.ToString(), mhz.ToString(), ((int)cerebro.Modo).ToString(), cerebro.Limite.ToString(), cerebro.Pct.ToString(), flutPos.ToString(), ((int)flutX).ToString(), ((int)flutY).ToString(), flutUltima.ToString(), marcas.ToString(), formato.ToString(), tamanho.ToString(), ((int)janW).ToString(), ((int)janH).ToString(), estilo.ToString() }.Concat(Opcoes.Linhas())); } catch { }
        }

        static double janW = 985, janH = 645; // tamanho de abertura; lembra o ultimo
        static void Tamanho(string[] c)
        {
            if (c.Length >= 14) { marcas = int.Parse(c[9]) & 8191; formato = Math.Max(0, Math.Min(2, int.Parse(c[10]))); tamanho = Math.Max(0, Math.Min(2, int.Parse(c[11]))); janW = int.Parse(c[12]); janH = int.Parse(c[13]); }
            if (c.Length >= 15) estilo = Math.Max(0, Math.Min(3, int.Parse(c[14])));
            jan.Width = janW = Math.Max(jan.MinWidth, Math.Min(SystemParameters.WorkArea.Width, janW)); jan.Height = janH = Math.Max(jan.MinHeight, Math.Min(SystemParameters.WorkArea.Height, janH));
        }

        static void Carregar()
        {
            try
            {
                string[] c = File.ReadAllLines(Config); int m = int.Parse(c[0]); Tamanho(c);
                if (c.Length >= 9) { flutX = int.Parse(c[6]); flutY = int.Parse(c[7]); flutUltima = Math.Max(1, Math.Min(5, int.Parse(c[8]))); int fp = Math.Max(0, Math.Min(5, int.Parse(c[5]))); jan.Dispatcher.BeginInvoke(new Action(delegate { Flutuar(fp); })); }
                else MostrarRecursos();
                if (m == 3) UsarModo(1); // nunca reabre direto na Fritadeira
                else
                {
                    modo = Math.Max(0, Math.Min(2, m));
                    mhz = Math.Max(Energia.Minimo, Math.Min(Energia.Livre, int.Parse(c[1])));
                    cerebro.Modo = (ModoVent)Math.Max(0, Math.Min(2, int.Parse(c[2])));
                    cerebro.Limite = Math.Max(55, Math.Min(90, int.Parse(c[3]))); cerebro.Pct = Math.Max(40, Math.Min(100, int.Parse(c[4])));
                    Mostrar();
                }
            }
            catch { MostrarRecursos(); UsarModo(1); }
        }

        static bool Ajustado()
        {
            var m = Modo.Todos[modo];
            return mhz != m.Mhz || Maquina.Da(Tem.Ventoinha) && (cerebro.Modo != m.Vent || (m.Vent == ModoVent.Limite && cerebro.Limite != m.Limite) || (m.Vent == ModoVent.Fixa && cerebro.Pct != m.Pct));
        }

        static void Mostrar()
        {
            montando = true;
            Peca<RadioButton>("M" + modo).IsChecked = true;
            Peca<RadioButton>("V" + (int)cerebro.Modo).IsChecked = true;
            Peca<Slider>("Clock").Value = mhz; Peca<Slider>("Limite").Value = cerebro.Limite; Peca<Slider>("Pct").Value = cerebro.Pct;
            montando = false;
            Peca<StackPanel>("PainelLimite").Visibility = cerebro.Modo == ModoVent.Limite ? Visibility.Visible : Visibility.Hidden;
            Peca<StackPanel>("PainelPct").Visibility = cerebro.Modo == ModoVent.Fixa ? Visibility.Visible : Visibility.Hidden;
            Peca<TextBox>("ClockCampo").Text = mhz >= Energia.Livre ? Lingua.T("Livre") : (mhz / 1000.0).ToString("0.0", BR);
            Peca<TextBlock>("ClockCampoUni").Visibility = mhz >= Energia.Livre ? Visibility.Collapsed : Visibility.Visible;
            Peca<TextBox>("LimiteCampo").Text = cerebro.Limite.ToString(); Peca<TextBox>("PctCampo").Text = cerebro.Pct.ToString();
            Peca<TextBlock>("ClockInfo").Text = mhz >= Energia.Livre ? Lingua.T("Sem limite: usa todo o turbo que tiver.") : mhz <= Energia.Base ? Lingua.T("Sem turbo: menos calor e menos barulho.") : Lingua.F("Turbo liberado até {0} GHz.", (mhz / 1000.0).ToString("0.0", BR));
        }

        static Color Calor(int t)
        {
            // o verde-limao no meio evita o oliva apagado entre a agua e o amarelo
            int[] p = { 42, 54, 64, 78, 90 };
            Color[] c = { Color.FromRgb(0x0F, 0xE0, 0xCF), Color.FromRgb(0x7C, 0xEB, 0x3C), Color.FromRgb(0xFF, 0xD0, 0x0F), Color.FromRgb(0xFF, 0x7A, 0x14), Color.FromRgb(0xFF, 0x33, 0x26) };
            int u = p.Length - 1; if (t <= p[0]) return c[0]; if (t >= p[u]) return c[u];
            int i = 0; while (t >= p[i + 1]) i++; float k = (t - p[i]) / (float)(p[i + 1] - p[i]);
            return Color.FromRgb((byte)(c[i].R + (c[i + 1].R - c[i].R) * k), (byte)(c[i].G + (c[i + 1].G - c[i].G) * k), (byte)(c[i].B + (c[i + 1].B - c[i].B) * k));
        }

        static Color artC, artG, artM; static readonly Brush AzulGpu = new SolidColorBrush(Color.FromRgb(0x4D, 0xA6, 0xFF));
        static int nivelLogo = -1;
        static void Icone(int t)
        {
            int n = Marca.Nivel(t); if (n == nivelLogo) return; nivelLogo = n;
            Peca<Image>("Logo").Source = Marca.Imagem(n, false, false, 30);
            if (previa) return;
            object tema = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", 0);
            using (var m = new MemoryStream(Marca.Png(n, tema is int && (int)tema == 1, false, WF.SystemInformation.SmallIconSize.Width))) using (var b = new GD.Bitmap(m))
            {
                IntPtr h = b.GetHicon(); var velho = bandeja.Icon;
                bandeja.Icon = (GD.Icon)GD.Icon.FromHandle(h).Clone(); DestroyIcon(h);
                if (velho != null && velho != GD.SystemIcons.Application) velho.Dispose();
            }
        }

        // Esconde o que este computador nao informa e reaproveita o espaco
        static Tem adaptado = Tem.Nada; static bool adaptou;
        static void Ver(string n, bool v) { ((UIElement)jan.FindName(n)).Visibility = v ? Visibility.Visible : Visibility.Collapsed; }
        static void Adaptar()
        {
            adaptado = Maquina.Possui; adaptou = true; Peca<TextBlock>("ClockMin").Text = (Energia.Minimo / 1000.0).ToString("0.0", BR); Modo.Arrumar(); Func<Tem, bool> da = Maquina.Da;
            var cols = Peca<Grid>("Colunas").ColumnDefinitions; Ver("ColGpu", da(Tem.Video)); cols[1].Width = new GridLength(da(Tem.Video) ? 1 : 0, GridUnitType.Star); Ver("ColVent", da(Tem.Rpm)); cols[3].Width = new GridLength(da(Tem.Rpm) ? 1 : 0, GridUnitType.Star);
            Ver("VentControles", da(Tem.Ventoinha)); Ver("VentLeitura", !da(Tem.Ventoinha)); Peca<TextBlock>("ColGpuTitulo").Text = da(Tem.Placa) ? Lingua.T("Placa de vídeo") : Lingua.T("Vídeo integrado");
            Ver("CpuLeg", !da(Tem.TempCpu)); Ver("CpuUsoCx", da(Tem.TempCpu)); Ver("CpuWattsCx", da(Tem.WattsCpu)); Ver("GpuLeg", !da(Tem.TempGpu)); Ver("GpuUsoCx", da(Tem.TempGpu)); Ver("GpuClockCx", da(Tem.ClockGpu)); Ver("GpuWattsCx", da(Tem.WattsGpu));
            foreach (string p in new[] { "Cpu", "Gpu" }) { int n = 0; foreach (UIElement e in Peca<UniformGrid>(p + "Nums").Children) if (e.Visibility == Visibility.Visible) n++; Peca<UniformGrid>(p + "Nums").Columns = Math.Max(1, n); }
            foreach (string n in new[] { "Helice0", "Helice1", "ArteGpuBrilho" }) Ver(n, da(Tem.Placa)); Peca<TextBlock>("GpuMiniRot").Text = da(Tem.Placa) ? Lingua.T("Uso da placa") : Lingua.T("Uso do vídeo"); artG = default(Color); // integrado: desenho de chip
            Ver("VramCx", da(Tem.Vram)); bool temp = da(Tem.TempCpu), dois = temp ? da(Tem.TempGpu) : da(Tem.Video); Peca<TextBlock>("GraficoTitulo").Text = Lingua.T(temp ? "Temperatura nos últimos 2 minutos" : "Uso nos últimos 2 minutos");
            Peca<TextBlock>("GraficoLegGpu").Text = da(Tem.Placa) ? Lingua.T("Placa de vídeo") : Lingua.T("Vídeo"); foreach (string n in new[] { "GraficoLegGpu", "CorGpu", "CorGpu2", "PicoGpu", "MenorGpu" }) Ver(n, dois);
            MostrarRecursos(); if (flut != null && flutPos > 0) flut.Arrumar(marcas, formato, tamanho, estilo);
        }

        static void Pintar()
        {
            if (saindo || jan == null) return; if (adaptou && adaptado != Maquina.Possui) { Adaptar(); Mostrar(); }
            Leitura l; string ev, ec; bool acel, emer; int[][] h;
            lock (trava) { l = atual; ev = erroVent; ec = erroClock; acel = cerebro.Acelerada; emer = cerebro.EmEmergencia; h = historia.ToArray(); }
            bool temC = Maquina.Da(Tem.TempCpu), temG = Maquina.Da(Tem.TempGpu); // sem temperatura, a cor acompanha o uso
            int calC = temC ? (l.SensorOk ? l.CpuTemp : 45) : 42 + l.CpuUso * 2 / 5, calG = temG ? (l.GpuTemp > 0 ? l.GpuTemp : 45) : 42 + l.GpuUso * 2 / 5; Color cor = Calor(calC);
            Icone(temC && !l.SensorOk ? 0 : calC);
            if (!previa) bandeja.Text = temC && !l.SensorOk ? NomeApp + Lingua.T(": sem leitura") : "CPU " + (temC ? l.CpuTemp + " °C" : l.CpuUso + "%") + (temG ? Lingua.T(", vídeo ") + l.GpuTemp + " °C" : "") + Lingua.T(", modo ") + Modo.Todos[modo].Nome;
            Color cg = Calor(calG), cm = Calor(Maquina.Da(Tem.Video) ? Math.Max(calC, calG) : calC);
            if (flut != null && flutPos > 0) flut.Atualizar(l, cor, cg, freio.Cpu || freio.Gpu, h);
            if (!jan.IsVisible || jan.WindowState == WindowState.Minimized) return;
            Brush bc = new SolidColorBrush(cor), bg = new SolidColorBrush(cg), bm = new SolidColorBrush(cm);
            jan.Resources["Destaque"] = rec.Resources["Destaque"] = sis.Resources["Destaque"] = op.Resources["Destaque"] = sob.Resources["Destaque"] = bm; Peca<Border>("ColCpu").Resources["Destaque"] = bc; Peca<Border>("ColGpu").Resources["Destaque"] = bg; Peca<Border>("ColClock").Resources["Destaque"] = bc;
            if (cor != artC) { artC = cor; Peca<Image>("ArteCpu").Source = Arte.Processador(cor); }
            if (cg != artG) { artG = cg; Peca<Image>("ArteGpu").Source = Maquina.Da(Tem.Placa) ? Arte.Placa(cg) : Arte.Processador(cg); var d = Arte.Helice(cg, Arte.RaioCooler, 9); helices[0].Trocar(d); helices[1].Trocar(d); }
            if (cm != artM) { artM = cm; Peca<Image>("ArteAro").Source = Arte.Aro(cm); helices[2].Trocar(Arte.Helice(cm, 62, 9)); }
            Peca<Image>("ArteClock").Source = Arte.Mostrador(cor, Math.Min(1, l.CpuMhz / (double)Energia.Livre), mhz / (double)Energia.Livre);
            Func<double, string> ghz = v => (v / 1000).ToString("0.0", BR);
            var ct = Peca<TextBlock>("CpuTemp"); ct.Text = !temC ? l.CpuUso + "%" : l.SensorOk ? l.CpuTemp + "°" : "--"; ct.Foreground = bc;
            var gt = Peca<TextBlock>("GpuTemp"); gt.Text = !temG ? l.GpuUso + "%" : l.GpuTemp > 0 ? l.GpuTemp + "°" : "--"; gt.Foreground = bg;
            Peca<TextBlock>("CpuClock").Text = ghz(l.CpuMhz) + " GHz"; Peca<TextBlock>("CpuUso").Text = l.CpuUso + "%";
            Memoria("Ram", l.RamGb, l.RamTotal); Memoria("Vram", l.VramGb, l.VramTotal);
            Peca<TextBlock>("GpuClock").Text = l.GpuMhz > 0 ? ghz(l.GpuMhz) + " GHz" : "--"; Peca<TextBlock>("GpuUso").Text = l.GpuUso + "%"; Peca<TextBlock>("CpuWatts").Text = l.CpuWatts >= 0 ? l.CpuWatts + " W" : "--"; Peca<TextBlock>("GpuWatts").Text = l.GpuWatts > 0 ? l.GpuWatts + " W" : "--";
            Peca<TextBlock>("ClockAgora").Text = ghz(l.CpuMhz);
            Peca<Border>("CpuAvisoCaixa").Visibility = freio.Cpu ? Visibility.Visible : Visibility.Hidden; Peca<TextBlock>("CpuAviso").Text = Lingua.T("Freando pelo calor");
            Peca<Border>("GpuAvisoCaixa").Visibility = freio.Gpu ? Visibility.Visible : Visibility.Hidden; Peca<TextBlock>("GpuAviso").Text = Lingua.T("Freando pelo calor");
            string vi;
            if (!Maquina.Da(Tem.Ventoinha)) vi = "";
            else if (cerebro.Modo == ModoVent.Automatica) vi = Lingua.T("A fábrica decide a velocidade.");
            else if (cerebro.Modo == ModoVent.Limite) vi = acel ? Lingua.F("No máximo agora. Soltam aos {0} °C.", cerebro.Limite - Cerebro.Folga) : Lingua.F("No automático até chegar a {0} °C.", cerebro.Limite);
            else if (emer) vi = Lingua.F("Passou de {0} °C: no máximo até {1} °C.", Cerebro.Emergencia, Cerebro.FimEmergencia);
            else vi = cerebro.Pct >= 100 ? Lingua.T("No talo. Reduza aqui sem mexer no clock.") : Lingua.F("Acima de {0} °C, vão ao máximo sozinhas.", Cerebro.Emergencia);
            Peca<TextBlock>("VentInfo").Text = vi;
            Carregador(l);
            Peca<TextBlock>("Aviso").Text = ev != "" ? Lingua.T("Ventoinha: ") + ev : ec != "" ? Lingua.T("Clock: ") + ec : !l.NaTomada ? Lingua.T("Fora da tomada rende menos e não limita o clock.") : desobedece ? Lingua.T("Este computador não está seguindo o limite de clock.") : Ajustado() ? Lingua.F("Modo {0}, ajustado por você", Modo.Todos[modo].Nome) : Modo.Todos[modo].Info;
            Peca<TextBlock>("CpuMiniVal").Text = l.CpuUso + "%"; Peca<TextBlock>("GpuMiniVal").Text = l.GpuUso + "%"; Peca<TextBlock>("ClockMiniVal").Text = ghz(l.CpuMhz) + " GHz";
            Peca<TextBlock>("VentMiniVal").Text = Lingua.F("{0} e {1} rpm", l.CpuRpm.ToString("N0", BR), l.GpuRpm.ToString("N0", BR));
            Grafico.Linhas(Peca<Canvas>("CpuMini"), h, new[] { 2 }, new[] { bc }, 0, 100, true, 0);
            Grafico.Linhas(Peca<Canvas>("GpuMini"), h, new[] { 3 }, new[] { bg }, 0, 100, true, 0);
            Grafico.Linhas(Peca<Canvas>("ClockMini"), h, new[] { 4 }, new[] { bc }, Math.Min(800, Energia.Minimo), Energia.Livre, true, mhz >= Energia.Livre ? 0 : mhz);
            Grafico.Linhas(Peca<Canvas>("VentMini"), h, new[] { 5 }, new[] { bm }, 0, 6800, true, 0);
            // com temperatura mostra graus; sem ela, o uso
            bool duas = temC ? temG : Maquina.Da(Tem.Video); int c0 = temC ? 0 : 2; int[] cs = duas ? new[] { c0, c0 + 1 } : new[] { c0 }; Brush[] bs = duas ? new[] { bc, AzulGpu } : new[] { bc }; double min = temC ? 35 : 0; string uni = temC ? "°" : "%";
            Grafico.Linhas(Peca<Canvas>("Grafico"), h, cs, bs, min, 100, false, Maquina.Da(Tem.Ventoinha) && cerebro.Modo == ModoVent.Limite ? cerebro.Limite : 0);
            Regua.Marcar(Peca<Canvas>("GraficoRegua"), Peca<Canvas>("GraficoNumeros"), h, cs, bs, min, 100, temC ? 40 : 0, temC ? 20 : 25, uni);
            for (int i = 0; i < 2; i++) { int p = Regua.Pico(h, c0 + i), n = Regua.Menor(h, c0 + i); string q = i == 0 ? "Cpu" : "Gpu"; Peca<TextBlock>("Pico" + q).Text = p < 0 ? "--" : h[p][c0 + i] + uni; Peca<TextBlock>("Menor" + q).Text = n < 0 ? "--" : n + uni; }
            Peca<Rectangle>("CorCpu2").Fill = Peca<Rectangle>("CorCpu").Fill = bc;
            if (registro != null) lock (registro.Ultimos) Peca<TextBlock>("Eventos").Text = registro.Ultimos.Count == 0 ? (temC ? Lingua.T("Nenhum aviso desde que abriu. Se o calor frear o desempenho, aparece aqui.") : Lingua.T("Este computador não libera a temperatura do processador para os programas.")) : string.Join("\n", registro.Ultimos.GetRange(0, Math.Min(5, registro.Ultimos.Count)));
        }

        static void Memoria(string n, double usa, double total)
        {
            bool tem = total > 0 && usa >= 0; Peca<TextBlock>(n + "Val").Text = tem ? Lingua.F("{0} de {1} GB", usa.ToString("0.0", BR), total.ToString("0", BR)) : "--";
            double k = tem ? Math.Min(1, usa / total) : 0; var b = Peca<Border>(n + "Barra"); b.Width = k * Peca<Border>(n + "Fundo").ActualWidth; b.Background = k >= .9 ? Vermelho : AzulGpu;
        }
        static readonly Brush Vermelho = new SolidColorBrush(Color.FromRgb(0xFF, 0x33, 0x26));

        static void Encerrar()
        {
            if (saindo) return; saindo = true;
            parar.E.Set(); if (obreiro != null) obreiro.Join(8000);
            motor.Stop(); if (flut != null) flut.Close(); rec.Close(); sis.Close(); op.Close(); sob.Close(); bandeja.Visible = false; bandeja.Dispose(); jan.Close(); Application.Current.Shutdown();
        }

        // Teste real: passa pelos modos com carga leve, anota e fotografa a janela
        static async void Teste()
        {
            var log = new List<string>(); string dir = System.IO.Path.Combine(Pasta, "testes"); Directory.CreateDirectory(dir);
            Action<string> nota = t => { uint[] e = Energia.Ler(Energia.Ativo()); Leitura l = atual; log.Add(string.Format("{0}: {1} MHz uso {2}% {12} W | cpu {3} gpu {4} | rpm {5}/{6} | alvo vent {7} | plano turbo {8} freq {9} | {10}{11}", t, l.CpuMhz, l.CpuUso, l.CpuTemp, l.GpuTemp, l.CpuRpm, l.GpuRpm, alvoVent, e[0], e[1], erroVent, erroClock, l.CpuWatts)); };
            bool carga = true;
            for (int i = 0; i < 4; i++) new Thread(delegate() { double x = 1; while (Volatile.Read(ref carga)) x = Math.Sqrt(x + 1); }) { IsBackground = true, Priority = ThreadPriority.BelowNormal }.Start();
            try
            {
                await Task.Delay(2500); nota("inicio"); log.Add("tem: " + Maquina.Possui); foreach (var x in Maquina.Suporte()) log.Add("  " + x[0] + ": " + x[1]);
                for (int i = 0; i < 4; i++) { UsarModo(i); await Task.Delay(Maquina.Generico ? 3500 : 6000); nota(Modo.Todos[i].Nome); Foto(System.IO.Path.Combine(dir, "tela-" + i + ".png"), jan); }
                Peca<TextBox>("PctCampo").Focus(); Peca<TextBox>("PctCampo").Text = "47%"; Peca<TextBox>("ClockCampo").Focus(); await Task.Delay(5000); nota("digitado 47% (pct " + cerebro.Pct + ")");
                Peca<TextBox>("ClockCampo").Text = "2,9"; Peca<TextBox>("ClockCampo").RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(jan), 0, Key.Enter) { RoutedEvent = Keyboard.KeyDownEvent }); await Task.Delay(4000); nota("digitado 2,9 (limite " + mhz + ")");
                for (int i = 1; i <= 5; i++) { Flutuar(i); await Task.Delay(400); log.Add("flutuante " + i + ": " + (int)flut.Left + "," + (int)flut.Top + " tam " + (int)flut.ActualWidth + "x" + (int)flut.ActualHeight + " visivel " + flut.IsVisible); }
                marcas = 8191; Flutuar(2); for (int i = 0; i < 3; i++) { formato = i; Escolheu(); await Task.Delay(4500); Leitura q = atual; log.Add("formato " + i + ": " + (int)flut.ActualWidth + "x" + (int)flut.ActualHeight + " em " + (int)flut.Left + "," + (int)flut.Top + " | fps " + q.Fps + " baixo " + q.FpsBaixo + " (" + q.FpsNome + ") | RAM " + q.RamGb.ToString("0.0") + "/" + q.RamTotal.ToString("0.0") + " VRAM " + q.VramGb.ToString("0.0") + "/" + q.VramTotal.ToString("0.0") + " | leitura de fps ligada " + (quadros != null && quadros.Ligado)); Foto(System.IO.Path.Combine(dir, "flutuante-" + i + ".png"), flut); }
                for (int i = 1; i < 4; i++) { estilo = i; formato = 0; Escolheu(); await Task.Delay(1200); log.Add("estilo de fps " + i + ": " + (int)flut.ActualWidth + "x" + (int)flut.ActualHeight + " em " + (int)flut.Left + "," + (int)flut.Top); Foto(System.IO.Path.Combine(dir, "fps-" + i + ".png"), flut); }
                AbrirJanelinha(rec); await Task.Delay(500); Foto(System.IO.Path.Combine(dir, "janela-recursos.png"), rec); rec.Hide(); AbrirJanelinha(sis); Informar(); for (int i = 0; i < 40 && infos == null; i++) await Task.Delay(250); await Task.Delay(300);
                for (int i = 0; i < 6; i++) { MostrarAba(i); await Task.Delay(100); Foto(System.IO.Path.Combine(dir, "sistema-" + i + ".png"), sis); } sis.Hide(); log.Add("janela " + (int)jan.Width + "x" + (int)jan.Height + " | cpu-z: " + Sistema.CpuZ()); Foto(System.IO.Path.Combine(dir, "tela-4.png"), jan);
                bool era = Lingua.Ingles; string tarefa = Inicio.Alvo(); MostrarOpcoes(); AbrirJanelinha(op); await Task.Delay(300); Foto(System.IO.Path.Combine(dir, "opcoes-0.png"), op); Lingua.Ingles = !era; Traduzir(); await Task.Delay(1200); Foto(System.IO.Path.Combine(dir, "opcoes-1.png"), op); op.Hide(); Foto(System.IO.Path.Combine(dir, "tela-outro-idioma.png"), jan); Foto(System.IO.Path.Combine(dir, "flutuante-outro-idioma.png"), flut);
                log.Add("trocou de idioma aberto: " + Peca<TextBlock>("GraficoTitulo").Text + " | menu " + bandeja.ContextMenuStrip.Items[0].Text); Lingua.Ingles = era; Traduzir(); log.Add("voltou: " + Peca<TextBlock>("GraficoTitulo").Text + " | atalho livre: " + (Op<TextBlock>("ErroAtalho").Visibility != Visibility.Visible) + " | inicia com o Windows: " + (tarefa ?? "nao"));
                jan.Hide(); await Task.Delay(1500); log.Add("painel escondido, flutuante visivel: " + flut.IsVisible); jan.Show(); Flutuar(0); await Task.Delay(1500); log.Add("fps desligado com os dados escondidos: " + (quadros != null && !quadros.Ligado));
                log.Add(Maquina.Diagnostico()); log.Add("video uso " + atual.GpuUso + "% | tem no fim: " + Maquina.Possui); log.Add("avisos: " + string.Join(" / ", registro.Ultimos));
                UsarModo(0);
            }
            catch (Exception e) { log.Add("ERRO " + e); }
            Volatile.Write(ref carga, false);
            Encerrar();
            uint[] f = Energia.Ler(Energia.Ativo()); log.Add("depois de sair: turbo " + f[0] + " freq " + f[1] + " | estado.txt existe: " + File.Exists(Estado));
            File.WriteAllLines(System.IO.Path.Combine(dir, "teste-real.txt"), log.ToArray());
        }

        static void Foto(string arq, Window j)
        {
            var c = (FrameworkElement)j.Content; var v = new DrawingVisual(); double w = c.ActualWidth, h = c.ActualHeight, W = w + c.Margin.Left + c.Margin.Right, H = h + c.Margin.Top + c.Margin.Bottom;
            using (var d = v.RenderOpen()) { if (j != flut) d.DrawRectangle(jan.Background, null, new Rect(0, 0, W, H)); d.DrawRectangle(new VisualBrush(c) { Stretch = Stretch.None }, null, new Rect(c.Margin.Left, c.Margin.Top, w, h)); }
            var b = new RenderTargetBitmap((int)Math.Ceiling(W * 1.25), (int)Math.Ceiling(H * 1.25), 120, 120, PixelFormats.Pbgra32); b.Render(v);
            var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b)); using (var s = File.Create(arq)) e.Save(s);
        }

        // Previa com numeros inventados: nao toca no hardware
        static int Previa(string dir)
        {
            previa = true; new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }; Montar();
            jan.ShowActivated = false; jan.ShowInTaskbar = false; jan.WindowStartupLocation = WindowStartupLocation.Manual; jan.Left = -4000; jan.Show();
            registro = new Registro(System.IO.Path.Combine(dir, "previa-registros"));
            int[][] casos = { new[] { 52, 47, 2300, 12, 3488, 0, 9 }, new[] { 74, 66, 3200, 48, 5357, 1, 38 }, new[] { 93, 84, 3700, 88, 6382, 3, 76 } };
            foreach (var k in casos)
            {
                UsarModo(k[5]); if (k[5] == 3) { cerebro.Pct = 70; Mudou(); registro.Aviso(Lingua.F("Processador freou pelo calor: {0} °C", 93)); }
                historia.Clear(); var al = new Random(4);
                for (int i = 0; i < 120; i++) { double o = Math.Sin(i / 9.0) * 4 + al.Next(-2, 3); historia.Add(new[] { (int)(k[0] - 8 + i / 15.0 + o * .6), (int)(k[1] - 3 + i / 40.0 + o * .3), (int)Math.Max(2, k[3] + o * 3), (int)Math.Max(2, k[3] + 5 - o * 2), (int)(k[2] - Math.Abs(o) * 40), k[4] - (i < 60 ? 900 : 0), 54, (int)(140 + o * 5) }); }
                atual = new Leitura { SensorOk = true, CpuTemp = k[0], GpuTemp = k[1], CpuMhz = k[2], CpuUso = k[3], GpuMhz = 1500, GpuUso = k[3] + 5, GpuWatts = 55, CpuWatts = k[6], RamUso = 54, RamGb = 17.2, RamTotal = 31.7, VramGb = 2.6, VramTotal = 4, Fps = 144, FpsBaixo = 98, CpuRpm = k[4] - 900, GpuRpm = k[4], VentPct = Rotacao.Pct(k[4], -1), Bateria = 100 }; Maquina.Notebook = true;
                for (int i = 0; i < 3; i++) freio.Ver(atual, mhz); alvoVent = k[5] == 3 ? 70 : k[5] == 1 ? 100 : -1;
                Pintar(); jan.UpdateLayout(); Pintar(); jan.Dispatcher.Invoke(new Action(delegate { }), DispatcherPriority.ApplicationIdle);
                Foto(System.IO.Path.Combine(dir, "previa-" + k[5] + ".png"), jan);
            }
            var res = new List<string>(); var fonte = PresentationSource.FromVisual(jan);
            Action<string, string, bool> digita = (campo, txt, enter) =>
            {
                var c = Peca<TextBox>(campo); c.Text = txt;
                if (enter) c.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, fonte, 0, Key.Enter) { RoutedEvent = Keyboard.KeyDownEvent });
                else c.RaiseEvent(new KeyboardFocusChangedEventArgs(Keyboard.PrimaryDevice, 0, c, null) { RoutedEvent = Keyboard.LostKeyboardFocusEvent });
                res.Add(campo + " '" + txt + "' " + (enter ? "enter" : "sair do campo") + " -> " + mhz + " MHz, " + cerebro.Limite + " C, " + cerebro.Pct + "% | campo mostra '" + c.Text + "' | barra " + Peca<Slider>("Clock").Value);
            };
            foreach (bool en in new[] { true, false }) { digita("ClockCampo", "2,9", en); digita("ClockCampo", "abc", en); digita("ClockCampo", "3400", en); digita("PctCampo", "47%", en); digita("LimiteCampo", "77", en); digita("ClockCampo", Lingua.Ingles ? "unlimited" : Lingua.T("livre"), en); }
            File.WriteAllLines(System.IO.Path.Combine(dir, "previa-digitar.txt"), res.ToArray());
            Action calma = delegate { jan.Dispatcher.Invoke(new Action(delegate { }), DispatcherPriority.ApplicationIdle); }; flutX = flutY = -3000;
            foreach (int m in new[] { Recurso.Padrao, 8191 }) for (int i = 0; i < 3; i++) { marcas = m; formato = i; Flutuar(5); calma(); Pintar(); calma(); Foto(System.IO.Path.Combine(dir, "previa-dados-" + i + (m == 8191 ? "-tudo" : "") + ".png"), flut); }
            foreach (int m in new[] { 3703, 2048 | 4096 }) for (int e = 1; e < 4; e++) for (int i = 0; i < (m == 3703 ? 3 : 1); i++) { marcas = m; formato = i; estilo = e; Flutuar(5); calma(); Pintar(); calma(); Foto(System.IO.Path.Combine(dir, "previa-fps-" + e + (m == 3703 ? "-" + i : "-so") + ".png"), flut); }
            estilo = 1; formato = 0; marcas = Recurso.Padrao; MostrarRecursos(); rec.WindowStartupLocation = sis.WindowStartupLocation = WindowStartupLocation.Manual; rec.Left = sis.Left = -4000; rec.ShowActivated = sis.ShowActivated = false; rec.Show(); sis.Show(); infos = Sistema.Ler(); MostrarAba(0); calma();
            Foto(System.IO.Path.Combine(dir, "previa-recursos.png"), rec); Foto(System.IO.Path.Combine(dir, "previa-sistema.png"), sis); MostrarAba(4); calma(); Foto(System.IO.Path.Combine(dir, "previa-discos.png"), sis);
            foreach (bool chips in new[] { true, false })
            {
                var ab = new Sistema.Aba { Nome = infos[2].Nome }; var guarda = infos[2]; var pl = new List<Sistema.Pente>(); for (int i = 0; i < 8; i++) pl.Add(new Sistema.Pente { Gb = 2, Mts = 4800, Tipo = chips ? "LPDDR5" : "DDR5", Marca = "Micron Technology MT62F1G32D4DR-031" });
                Sistema.Memoria(ab, pl); infos[2] = ab; MostrarAba(2); calma(); Foto(System.IO.Path.Combine(dir, chips ? "previa-memoria-chips.png" : "previa-memoria-rolagem.png"), sis); infos[2] = guarda;
            }
            // outros computadores, com numeros inventados
            rec.Hide(); sis.Hide(); flutPos = 0; flut.Hide(); jan.Show(); Tem basico = Tem.Video | Tem.WattsCpu;
            var maquinas = new[] {
                new { N = "notebook-fino", T = basico | Tem.TempCpu, Base = 1700, Turbo = 4700 }, new { N = "sem-temperatura", T = basico, Base = 1300, Turbo = 4400 },
                new { N = "pc-nvidia", T = basico | Tem.Placa | Tem.TempGpu | Tem.WattsGpu | Tem.ClockGpu | Tem.Vram, Base = 3700, Turbo = 4800 }, new { N = "so-leitura", T = Tem.Tudo & ~Tem.Ventoinha, Base = 2500, Turbo = 4500 }, new { N = "sem-video", T = Tem.Nada, Base = 2000, Turbo = 0 } };
            foreach (var q in maquinas)
            {
                Maquina.Possui = q.T; Maquina.Faixa(q.Base, q.Turbo, ""); Peca<Slider>("Clock").Minimum = Energia.Minimo; Peca<Slider>("Clock").Maximum = Energia.Livre; UsarModo(1); historia.Clear(); registro.Ultimos.Clear(); freio.Cpu = freio.Gpu = false; var al = new Random(7); bool tc = Maquina.Da(Tem.TempCpu), tg = Maquina.Da(Tem.TempGpu);
                for (int i = 0; i < 120; i++) { double o = Math.Sin(i / 9.0) * 6 + al.Next(-3, 4); historia.Add(new[] { tc ? (int)(58 + o) : 0, tg ? (int)(49 + o / 2) : 0, (int)(24 + o * 2), (int)(17 + o), (int)(mhz * .8 + o * 30), 2600, 48, 60 }); }
                atual = new Leitura { SensorOk = tc, Preciso = false, CpuTemp = tc ? 58 : 0, GpuTemp = tg ? 49 : 0, CpuMhz = mhz - 200, CpuUso = 24, GpuUso = 17, GpuMhz = tg ? 1200 : 0, GpuWatts = tg ? 60 : 0, CpuWatts = 11, RamUso = 48, RamGb = 7.4, RamTotal = 15.7, VramGb = tg ? 1.8 : -1, VramTotal = tg ? 8 : 0, Fps = 60, FpsBaixo = 52, CpuRpm = 2400, GpuRpm = 2600, NaTomada = q.N != "sem-temperatura", Bateria = 63 }; Maquina.Notebook = q.N != "pc-nvidia";
                Pintar(); jan.UpdateLayout(); Pintar(); calma(); Foto(System.IO.Path.Combine(dir, "previa-maquina-" + q.N + ".png"), jan);
            }
            marcas = 8191; formato = 2; estilo = 0; Maquina.Possui = basico; Flutuar(5); calma(); Pintar(); calma(); Foto(System.IO.Path.Combine(dir, "previa-maquina-dados.png"), flut); rec.Show(); calma(); Foto(System.IO.Path.Combine(dir, "previa-maquina-recursos.png"), rec);
            op.WindowStartupLocation = WindowStartupLocation.Manual; op.Left = -4000; op.ShowActivated = false; MostrarOpcoes(); op.Show(); calma(); Foto(System.IO.Path.Combine(dir, "previa-opcoes.png"), op);
            for (int i = 0; i < 6; i++) MostrarAba(i); Lingua.Ingles = !Lingua.Ingles; Traduzir(); Lingua.Ingles = !Lingua.Ingles; Traduzir(); calma(); Foto(System.IO.Path.Combine(dir, "previa-opcoes-volta.png"), op);
            sob.WindowStartupLocation = WindowStartupLocation.Manual; sob.Left = -4000; sob.ShowActivated = false; sob.Show(); calma(); Foto(System.IO.Path.Combine(dir, "previa-sobre.png"), sob);
            Maquina.Possui = Tem.Tudo; Adaptar(); nova = new Atualiza.Nova { Versao = new Version(3, 3, 0) }; MostrarSobre(); Pintar(); calma(); Foto(System.IO.Path.Combine(dir, "previa-sobre-nova.png"), sob); Foto(System.IO.Path.Combine(dir, "previa-nova.png"), jan);
            foreach (string r in new[] { "Procurando...", "Você já tem a versão mais nova", "O GitHub não respondeu. Tente mais tarde.", "Baixando...", "Instalando...", "Não deu para atualizar. Tente de novo." }) { recado = r; MostrarSobre(); } recado = ""; nova = null; Opcoes.Atualizar = false; MostrarSobre(); Lingua.F("Atualizado para a versão {0}", Versao); Lingua.T("Sobre o ThermoDeck");
            Maquina.Diagnostico(); File.WriteAllLines(System.IO.Path.Combine(dir, "previa-sem-traducao.txt"), LinguaTela.SemTraducao.Concat(Lingua.Faltando).ToArray());
            return 0;
        }
    }
}
