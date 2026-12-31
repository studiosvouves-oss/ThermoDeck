using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using ThermoDeck;

[assembly: AssemblyTitle("Instalador do ThermoDeck")]
[assembly: AssemblyDescription("Instala, atualiza e remove o ThermoDeck")]
[assembly: AssemblyProduct("ThermoDeck")]
[assembly: AssemblyCompany("Studio Vouves")]
[assembly: AssemblyCopyright("Lucas Wendesson | Studio Vouves")]
[assembly: AssemblyVersion("3.4.0.0")]
[assembly: AssemblyFileVersion("3.4.0.0")]

// Um arquivo so: leva o ThermoDeck.exe dentro. A copia dele na pasta do programa e o desinstalador.
// Nao baixa nada e nao usa a internet: quem baixa a versao nova e o programa. Opcoes: /silencioso /pasta=... /desinstalar /tudo /atualizar /painel
public static class Instalador
{
    const string Chave = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\ThermoDeck", Atalho = "ThermoDeck.lnk";
    static readonly string Versao = Curta(Assembly.GetExecutingAssembly().GetName().Version);
    static string Curta(Version v) { return v.ToString(v.Build > 0 ? 3 : 2); } // 3.0, 3.1, 3.1.2
    static Window jan; static string pasta; static bool remover, silencioso, tudo, atualizar, painel;

    static T P<T>(string n) where T : class { return jan.FindName(n) as T; }

    [STAThread]
    public static int Main(string[] a)
    {
        string previa = null;
        foreach (string x in a) { string m = x.ToLowerInvariant(); if (m == "/desinstalar") remover = true; else if (m == "/silencioso") silencioso = true; else if (m == "/tudo") tudo = true; else if (m == "/atualizar") atualizar = true; else if (m == "/painel") painel = true; else if (m.StartsWith("/pasta=")) pasta = x.Substring(7).Trim('"'); else if (m.StartsWith("/idioma=")) Lingua.Ingles = m == "/idioma=en"; else if (m.StartsWith("/previa=")) previa = x.Substring(8).Trim('"'); }
        string eu = Assembly.GetExecutingAssembly().Location;
        if (Path.GetFileName(eu).Equals("Desinstalar.exe", StringComparison.OrdinalIgnoreCase)) { remover = true; pasta = Path.GetDirectoryName(eu); }
        if (pasta == null) { using (var k = Base().OpenSubKey(Chave)) if (k != null) pasta = k.GetValue("InstallLocation") as string; }
        pasta = Ajeitar(string.IsNullOrWhiteSpace(pasta) ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "ThermoDeck") : pasta);
        if (previa != null) { Previa(previa); return 0; }
        string falta = Requisito(); if (falta != null) { if (!silencioso) MessageBox.Show(falta, "ThermoDeck"); return 3; }
        if (silencioso) { try { if (remover) Remover(tudo); else Instalar(!atualizar || File.Exists(Mesa)); Reabrir(true); return 0; } catch (Exception e) { Reabrir(false); Console.Error.WriteLine(e.Message); File.WriteAllText(Path.Combine(Path.GetTempPath(), "ThermoDeck-instalador.txt"), e.ToString()); return 1; } }
        var app = new Application(); Montar(); app.Run(jan); return 0;
    }

    static RegistryKey Base() { return RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64); }

    // Sempre dentro de uma pasta chamada ThermoDeck: nunca espalha nem apaga arquivo na pasta dos outros
    static string Ajeitar(string p) { p = Path.GetFullPath(p).TrimEnd('\\'); return Path.GetFileName(p).Equals("ThermoDeck", StringComparison.OrdinalIgnoreCase) ? p : Path.Combine(p + "\\", "ThermoDeck"); }

    static string Requisito()
    {
        if (!Environment.Is64BitOperatingSystem || Environment.OSVersion.Version.Major < 10) return Lingua.T("O ThermoDeck precisa do Windows 10 ou 11 de 64 bits.");
        using (var k = Base().OpenSubKey(@"SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full")) if (k == null || Convert.ToInt32(k.GetValue("Release", 0)) < 461808) return Lingua.T("Falta o .NET Framework 4.7.2 ou mais novo. Rode o Windows Update e tente de novo.");
        return null;
    }

    // Pede para o programa sair do jeito normal, para ele devolver clock e ventoinhas. Nunca encerra a forca.
    static void Fechar()
    {
        EventWaitHandle e; if (EventWaitHandle.TryOpenExisting("ThermoDeckSair", out e)) { e.Set(); e.Dispose(); }
        for (int i = 0; i < 60; i++) { var p = Process.GetProcessesByName("ThermoDeck"); if (p.Length == 0) return; foreach (var x in p) x.Dispose(); Thread.Sleep(250); }
        throw new Exception(Lingua.T("O ThermoDeck está aberto. Clique em Sair no painel dele e tente de novo."));
    }

    static void Teimar(Action a) { for (int i = 0; ; i++) try { a(); return; } catch (IOException) { if (i > 20) throw; Thread.Sleep(300); } catch (UnauthorizedAccessException) { if (i > 20) throw; Thread.Sleep(300); } }

    static void CriarAtalho(string onde, string alvo)
    {
        Type t = Type.GetTypeFromProgID("WScript.Shell"); object s = Activator.CreateInstance(t); object l = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, s, new object[] { onde });
        foreach (var p in new[] { new[] { "TargetPath", alvo }, new[] { "WorkingDirectory", Path.GetDirectoryName(alvo) }, new[] { "Description", Lingua.T("Temperatura, clock, consumo e FPS") } }) l.GetType().InvokeMember(p[0], BindingFlags.SetProperty, null, l, new object[] { p[1] });
        l.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, l, null);
    }

    static string Mesa { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), Atalho); } }
    static string Menu { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), Atalho); } }

    static void Instalar(bool naMesa)
    {
        Fechar(); Directory.CreateDirectory(pasta); string exe = Path.Combine(pasta, "ThermoDeck.exe"), des = Path.Combine(pasta, "Desinstalar.exe"), eu = Assembly.GetExecutingAssembly().Location;
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("ThermoDeck.exe")) { var b = new byte[s.Length]; int n = 0; while (n < b.Length) n += s.Read(b, n, b.Length - n); Teimar(() => File.WriteAllBytes(exe, b)); }
        if (!eu.Equals(des, StringComparison.OrdinalIgnoreCase)) Teimar(() => File.Copy(eu, des, true));
        CriarAtalho(Menu, exe); if (naMesa) CriarAtalho(Mesa, exe);
        using (var k = Base().CreateSubKey(Chave))
        {
            k.SetValue("DisplayName", "ThermoDeck"); k.SetValue("DisplayVersion", Versao); k.SetValue("Publisher", "Studio Vouves"); k.SetValue("DisplayIcon", exe); k.SetValue("InstallLocation", pasta);
            k.SetValue("UninstallString", "\"" + des + "\" /desinstalar"); k.SetValue("QuietUninstallString", "\"" + des + "\" /desinstalar /silencioso"); k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1);
            k.SetValue("EstimatedSize", (int)((new FileInfo(exe).Length + new FileInfo(des).Length) / 1024));
        }
    }

    // Atualizacao pedida pelo programa: abre de novo como estava. Se deu errado, volta o que estava antes.
    static void Reabrir(bool certo)
    {
        if (!atualizar) return; string exe = Path.Combine(pasta, "ThermoDeck.exe"); if (!File.Exists(exe) || Process.GetProcessesByName("ThermoDeck").Length > 0) return;
        try { Process.Start(new ProcessStartInfo(exe, !certo ? "--inicio" : painel ? "--atualizado-painel" : "--atualizado") { UseShellExecute = false, WorkingDirectory = pasta }).Dispose(); } catch (Exception) { }
    }

    static void Remover(bool dados)
    {
        Fechar(); string exe = Path.Combine(pasta, "ThermoDeck.exe");
        // sobra de um desligamento no meio: devolve clock e ventoinhas antes de apagar o programa
        if (File.Exists(exe) && File.Exists(Path.Combine(pasta, "estado.txt"))) using (var p = Process.Start(new ProcessStartInfo(exe, "--restaurar") { UseShellExecute = false })) p.WaitForExit(15000);
        string inicia = Inicio.Alvo(); if (inicia != null && inicia.Equals(exe, StringComparison.OrdinalIgnoreCase)) Inicio.Desligar();
        // so o que e do ThermoDeck, pelo nome
        var l = new List<string> { exe, Path.Combine(pasta, "ThermoDeck-Atualizacao.exe"), Path.Combine(pasta, "atualizacao.txt") }; if (dados) foreach (string n in new[] { "config.txt", "erros.txt" }) l.Add(Path.Combine(pasta, n));
        string reg = Path.Combine(pasta, "registros"); if (dados && Directory.Exists(reg)) { l.AddRange(Directory.GetFiles(reg, "medidas-*.csv")); l.AddRange(Directory.GetFiles(reg, "avisos-*.txt")); }
        foreach (string f in l) { string x = f; if (File.Exists(x)) Teimar(() => File.Delete(x)); }
        if (Directory.Exists(reg) && Directory.GetFileSystemEntries(reg).Length == 0) Directory.Delete(reg);
        foreach (string f in new[] { Mesa, Menu }) if (File.Exists(f)) File.Delete(f);
        Base().DeleteSubKeyTree(Chave, false);
        // o desinstalador nao apaga a si mesmo rodando: o Windows faz isso em seguida; rmdir so tira a pasta se estiver vazia
        string des = Path.Combine(pasta, "Desinstalar.exe"); if (!File.Exists(des)) return;
        Process.Start(new ProcessStartInfo("cmd.exe", "/c ping -n 4 127.0.0.1 >nul & del \"" + des + "\" & rmdir \"" + pasta + "\"") { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Environment.SystemDirectory });
    }

    static void Montar()
    {
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Instalador.xaml")) jan = (Window)XamlReader.Load(s); LinguaTela.Preparar(jan);
        jan.Resources["Destaque"] = new SolidColorBrush(Color.FromRgb(0xFF, 0x7A, 0x14));
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo.png")) P<Image>("Logo").Source = BitmapFrame.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("ThermoDeck.ico")) jan.Icon = BitmapFrame.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        bool atualiza = !remover && File.Exists(Path.Combine(pasta, "ThermoDeck.exe")); P<TextBlock>("Versao").Text = Lingua.F("Versão {0}", Versao); P<TextBox>("Caminho").Text = pasta; P<CheckBox>("NaMesa").IsChecked = true;
        P<TextBlock>("Frase").Text = Lingua.T(remover ? "Remover o ThermoDeck deste computador? Clock e ventoinhas voltam ao normal." : atualiza ? "Já existe um ThermoDeck aqui. Suas configurações e registros continuam." : "Temperatura, clock, consumo e FPS num painel só. O programa mostra o que o seu computador permite ler e controlar.");
        P<StackPanel>("Onde").Visibility = remover ? Visibility.Collapsed : Visibility.Visible; P<CheckBox>("Apagar").Visibility = remover ? Visibility.Visible : Visibility.Collapsed; P<TextBlock>("AcaoTexto").Text = Lingua.T(remover ? "Remover" : atualiza ? "Atualizar" : "Instalar");
        P<Button>("Escolher").Click += delegate { using (var d = new System.Windows.Forms.FolderBrowserDialog { SelectedPath = Path.GetDirectoryName(pasta), Description = Lingua.T("Onde instalar o ThermoDeck") }) if (d.ShowDialog() == System.Windows.Forms.DialogResult.OK) P<TextBox>("Caminho").Text = pasta = Ajeitar(d.SelectedPath); };
        P<Button>("Fechar").Click += delegate { jan.Close(); }; bool pronto = false;
        P<Button>("Acao").Click += async delegate
        {
            if (pronto) { Process.Start(Path.Combine(pasta, "ThermoDeck.exe")); jan.Close(); return; }
            bool mesa = P<CheckBox>("NaMesa").IsChecked == true, apagar = P<CheckBox>("Apagar").IsChecked == true;
            P<Button>("Acao").IsEnabled = P<Button>("Fechar").IsEnabled = P<Button>("Escolher").IsEnabled = false; P<TextBlock>("Estado").Text = Lingua.T(remover ? "Removendo..." : "Instalando...");
            string erro = null; try { await Task.Run(() => { if (remover) Remover(apagar); else Instalar(mesa); }); } catch (Exception e) { erro = e.Message; }
            P<Button>("Fechar").IsEnabled = true; if (erro != null) { P<TextBlock>("Estado").Text = erro; P<Button>("Acao").IsEnabled = P<Button>("Escolher").IsEnabled = true; return; }
            Terminou(); pronto = !remover;
        };
        jan.Closing += delegate(object s, System.ComponentModel.CancelEventArgs e) { if (!P<Button>("Fechar").IsEnabled) e.Cancel = true; };
    }

    static void Terminou()
    {
        P<StackPanel>("Onde").Visibility = P<CheckBox>("Apagar").Visibility = Visibility.Collapsed; P<TextBlock>("Estado").Text = ""; P<TextBlock>("FecharTexto").Text = Lingua.T("Fechar");
        P<TextBlock>("Frase").Text = remover ? Lingua.T("ThermoDeck removido.") : Lingua.T(P<CheckBox>("NaMesa").IsChecked == true ? "Pronto. O atalho está no menu Iniciar e na área de trabalho." : "Pronto. O atalho está no menu Iniciar.") + " " + Lingua.T("Ao abrir, o Windows pede permissão: o programa precisa dela para ajustar o clock e ler o FPS.");
        P<Button>("Acao").IsEnabled = true; P<TextBlock>("AcaoTexto").Text = Lingua.T("Abrir o ThermoDeck"); if (remover) P<Button>("Acao").Visibility = Visibility.Collapsed;
    }

    static void Previa(string dir)
    {
        new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        for (int i = 0; i < 3; i++)
        {
            remover = i == 2; Montar(); jan.WindowStartupLocation = WindowStartupLocation.Manual; jan.Left = -4000; jan.ShowActivated = false; jan.Show(); if (i == 1) Terminou(); jan.UpdateLayout(); jan.Dispatcher.Invoke(new Action(delegate { }), System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            var c = (FrameworkElement)jan.Content; var v = new DrawingVisual(); double w = c.ActualWidth, h = c.ActualHeight; using (var d = v.RenderOpen()) { d.DrawRectangle(jan.Background, null, new Rect(0, 0, w, h)); d.DrawRectangle(new VisualBrush(c), null, new Rect(0, 0, w, h)); }
            var b = new RenderTargetBitmap((int)(w * 1.25), (int)(h * 1.25), 120, 120, PixelFormats.Pbgra32); b.Render(v); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b)); using (var s = File.Create(Path.Combine(dir, "previa-instalador-" + i + ".png"))) e.Save(s); jan.Hide();
        }
    }
}
