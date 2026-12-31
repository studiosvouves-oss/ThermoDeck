using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ThermoDeck
{
    public class Desenho : FrameworkElement
    {
        DrawingGroup d; public void Trocar(DrawingGroup n) { d = n; InvalidateVisual(); }
        protected override void OnRender(DrawingContext dc) { if (d != null) dc.DrawDrawing(d); }
    }

    public static class Grafico
    {
        // Desenha series numa Canvas reaproveitando as linhas. area = preenche embaixo
        public static void Linhas(Canvas c, IList<int[]> h, int[] campos, Brush[] cores, double min, double max, bool area, double limite)
        {
            double w = c.ActualWidth, a = c.ActualHeight; if (w < 2 || a < 2) return;
            int precisa = campos.Length + 2;
            if (c.Children.Count != precisa)
            {
                c.Children.Clear();
                c.Children.Add(new Polygon { Opacity = .22 });
                c.Children.Add(new Line { Stroke = new SolidColorBrush(Color.FromRgb(0xD8, 0xCF, 0xC8)), StrokeThickness = 1, StrokeDashArray = new DoubleCollection(new[] { 5.0, 4 }) });
                foreach (int x in campos) c.Children.Add(new Polyline { StrokeThickness = 2.2, StrokeLineJoin = PenLineJoin.Round });
            }
            Func<double, double> y = v => a - 4 - (Math.Max(min, Math.Min(max, v)) - min) / (max - min) * (a - 8);
            for (int s = 0; s < campos.Length; s++)
            {
                var p = new PointCollection();
                for (int i = 0; i < h.Count; i++) p.Add(new Point(w - (h.Count - 1 - i) * w / 119, y(h[i][campos[s]])));
                var l = (Polyline)c.Children[2 + s]; l.Points = p; l.Stroke = cores[s];
                if (s == 0)
                {
                    var g = (Polygon)c.Children[0]; g.Visibility = area && p.Count > 1 ? Visibility.Visible : Visibility.Hidden;
                    if (area && p.Count > 1) { var q = new PointCollection(p); q.Add(new Point(w, a)); q.Add(new Point(p[0].X, a)); g.Points = q; g.Fill = cores[0]; }
                }
            }
            var k = (Line)c.Children[1]; k.Visibility = limite > 0 ? Visibility.Visible : Visibility.Hidden; k.X2 = w; k.Y1 = k.Y2 = y(limite);
        }
    }

    // O que da para mostrar por cima do jogo. A posicao na lista e o numero gravado no config: so acrescentar no fim.
    public class Recurso
    {
        public string Grupo, Nome, Legenda; public double Larg; public int Id;
        Recurso(int id, string g, string n, string leg, double l) { Id = id; Grupo = g; Nome = n; Legenda = leg; Larg = l; }
        public static readonly Recurso[] Todos = {
            new Recurso(0, "CPU", "Temperatura", "temp.", 32), new Recurso(1, "CPU", "Uso", "uso", 40), new Recurso(2, "CPU", "Clock", "clock", 60), new Recurso(3, "CPU", "Consumo em watts", "consumo", 42),
            new Recurso(4, "GPU", "Temperatura", "temp.", 32), new Recurso(5, "GPU", "Uso", "uso", 40), new Recurso(6, "GPU", "Clock", "clock", 60), new Recurso(7, "GPU", "Consumo em watts", "consumo", 42), new Recurso(8, "GPU", "Memória (VRAM)", "VRAM", 52),
            new Recurso(9, "RAM", "Memória RAM", "em uso", 60), new Recurso(10, "FAN", "Ventoinhas", "rotação", 112),
            new Recurso(11, "FPS", "FPS", "agora", 34), new Recurso(12, "FPS", "1% baixo", "1% baixo", 34) };
        public const int Padrao = 1 | 2 | 4 | 16 | 32 | 64 | 512 | 1024 | 2048;
        static CultureInfo BR { get { return Lingua.Cultura; } }
        public static string Quadro(Leitura l) { return l.Fps > 0 ? (1000.0 / l.Fps).ToString("0.0", BR) : "--"; } // milissegundos por quadro
        public static string Valor(int id, Leitura l)
        {
            switch (id)
            {
                case 0: return l.SensorOk ? l.CpuTemp + "°" : "--"; case 1: return l.CpuUso + "%"; case 2: return (l.CpuMhz / 1000.0).ToString("0.0", BR) + " GHz"; case 3: return l.CpuWatts >= 0 ? l.CpuWatts + " W" : "--";
                case 4: return l.GpuTemp > 0 ? l.GpuTemp + "°" : "--"; case 5: return l.GpuUso + "%"; case 6: return l.GpuMhz > 0 ? (l.GpuMhz / 1000.0).ToString("0.0", BR) + " GHz" : "--"; case 7: return l.GpuWatts > 0 ? l.GpuWatts + " W" : "--";
                case 8: return l.VramGb >= 0 ? l.VramGb.ToString("0.0", BR) + " GB" : "--"; case 9: return l.RamGb.ToString("0.0", BR) + " GB"; case 10: return (l.VentPct >= 0 ? l.VentPct + "%  " : "") + Math.Max(l.CpuRpm, l.GpuRpm).ToString("N0", BR) + " rpm";
                case 11: return l.Fps >= 0 ? l.Fps.ToString() : "--"; default: return l.FpsBaixo >= 0 ? l.FpsBaixo.ToString() : "--";
            }
        }
    }

    public static class Regua
    {
        // Linhas de referencia com o numero ao lado e uma bolinha no pico de cada serie
        public static void Marcar(Canvas c, Canvas nums, IList<int[]> h, int[] campos, Brush[] cores, double min, double max, int de, int passo, string sufixo)
        {
            double w = c.ActualWidth, a = c.ActualHeight; c.Children.Clear(); nums.Children.Clear(); if (w < 2 || a < 2) return;
            Func<double, double> y = v => a - 4 - (Math.Max(min, Math.Min(max, v)) - min) / (max - min) * (a - 8);
            for (int g = de; g <= 100; g += passo)
            {
                c.Children.Add(new Line { X2 = w, Y1 = y(g), Y2 = y(g), Stroke = Brushes.White, StrokeThickness = 1, Opacity = .09 });
                var t = new TextBlock { Text = g + sufixo, FontSize = 11, Width = 32, TextAlignment = TextAlignment.Right, Foreground = new SolidColorBrush(Color.FromRgb(0xB3, 0xA8, 0x9D)) }; Canvas.SetLeft(t, -4); Canvas.SetTop(t, y(g) - 7); nums.Children.Add(t);
            }
            for (int s = 0; s < cores.Length; s++)
            {
                int p = Pico(h, campos[s]); if (p < 0) continue; double x = Math.Max(4, Math.Min(w - 4, w - (h.Count - 1 - p) * w / 119));
                var b = new Ellipse { Width = 8, Height = 8, Fill = cores[s], Stroke = Brushes.White, StrokeThickness = 1.5 }; Canvas.SetLeft(b, x - 4); Canvas.SetTop(b, y(h[p][campos[s]]) - 4); c.Children.Add(b);
            }
        }
        public static int Pico(IList<int[]> h, int campo) { int p = -1; for (int i = 0; i < h.Count; i++) if (h[i][campo] > 0 && (p < 0 || h[i][campo] >= h[p][campo])) p = i; return p; }
        public static int Menor(IList<int[]> h, int campo) { int m = -1; foreach (var x in h) if (x[campo] > 0 && (m < 0 || x[campo] < m)) m = x[campo]; return m; }
    }

    // Texto com contorno preto: da para ler em cima de qualquer cena, sem caixa atras
    public class Letreiro : FrameworkElement
    {
        readonly double corpo, traco; FormattedText f; string s = null;
        public Letreiro(double c) { corpo = c; traco = Math.Max(3, c / 9); Texto = ""; }
        public string Texto
        {
            set
            {
                if (s == value) return; s = value;
                f = new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(new FontFamily("Bahnschrift, Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal), corpo, Brushes.White, 1.25);
                InvalidateMeasure(); InvalidateVisual();
            }
        }
        public double Base { get { return f.Baseline; } }
        protected override Size MeasureOverride(Size d) { return new Size(f.WidthIncludingTrailingWhitespace + traco, f.Height); }
        protected override void OnRender(DrawingContext dc)
        {
            var g = f.BuildGeometry(new Point(traco / 2, 0));
            dc.DrawGeometry(null, new Pen(Brushes.Black, traco) { LineJoin = PenLineJoin.Round }, g); dc.DrawGeometry(Brushes.White, null, g);
        }
    }

    // Dados por cima do jogo. E so uma janela sempre na frente: nao entra no processo do jogo.
    public class Flutuante : Window
    {
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int i, int v);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr d, int x, int y, int w, int a, uint f);
        static readonly string[] Ordem = { "FPS", "CPU", "GPU", "RAM", "FAN" };
        static readonly double[] Escala = { .82, 1, 1.3 };
        static readonly Brush Cinza = new SolidColorBrush(Color.FromRgb(0xC9, 0xC0, 0xB8)), Fio = new SolidColorBrush(Color.FromArgb(0x38, 255, 255, 255));
        readonly Dictionary<int, TextBlock> t = new Dictionary<int, TextBlock>(); readonly Dictionary<string, Canvas> graf = new Dictionary<string, Canvas>();
        TextBlock freio; readonly Border fundo, caixaFps; readonly StackPanel pilha; Action<Leitura> pintaFps; int marcas = -1, formato = -1, tamanho = -1, estilo = -1;
        public int Pos; public double Lx = 200, Ly = 200; public Action Moveu; bool passa;

        public Flutuante()
        {
            WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; Topmost = true; ShowInTaskbar = false; ShowActivated = false;
            SizeToContent = SizeToContent.WidthAndHeight; ResizeMode = ResizeMode.NoResize; FontFamily = new FontFamily("Bahnschrift, Segoe UI"); FontSize = 15; Foreground = Brushes.White; Title = "ThermoDeck";
            fundo = new Border { Background = new SolidColorBrush(Color.FromArgb(0xB4, 0x10, 0x0D, 0x0B)), CornerRadius = new CornerRadius(8) };
            caixaFps = new Border { CornerRadius = new CornerRadius(8) }; pilha = new StackPanel(); pilha.Children.Add(fundo); pilha.Children.Add(caixaFps);
            Content = new Grid { Children = { pilha } };
            SourceInitialized += delegate { Estilo(); };
            MouseLeftButtonDown += delegate { if (Pos == 5 && !passa) { DragMove(); Lx = Left; Ly = Top; if (Moveu != null) Moveu(); } };
            SizeChanged += delegate { Colocar(); };
        }

        TextBlock Numero(Recurso r, double corpo) { var b = new TextBlock { FontSize = corpo, TextAlignment = TextAlignment.Right }; t[r.Id] = b; return b; }
        static TextBlock Rotulo(string s, double corpo) { return new TextBlock { Text = s, FontSize = corpo, Foreground = Cinza, VerticalAlignment = VerticalAlignment.Center }; }

        // Formatos: 0 coluna fininha, 1 faixa deitada, 2 painel com graficos
        // Estilos do FPS: 0 normal, junto dos outros; 1 grande; 2 completo; 3 contorno, sem caixa. De 1 a 3 ele sai da lista e vai para baixo.
        public void Refazer() { int m = marcas; if (m < 0) return; marcas = -1; Arrumar(m, formato, tamanho, estilo); }
        public void Arrumar(int m, int f, int tam, int est)
        {
            m &= Maquina.Itens(); if ((m >> 11 & 1) == 0) est = 0;
            if (m == marcas && f == formato && tam == tamanho && est == estilo) return; marcas = m; formato = f; tamanho = tam; estilo = est; t.Clear(); graf.Clear();
            var tudo = new StackPanel { Orientation = f == 1 ? Orientation.Horizontal : Orientation.Vertical }; bool primeiro = true;
            foreach (string g in Ordem)
            {
                if (g == "FPS" && est > 0) continue;
                var l = new List<Recurso>(); foreach (var r in Recurso.Todos) if (r.Grupo == g && (m >> r.Id & 1) == 1) l.Add(r);
                if (l.Count == 0) continue;
                if (!primeiro) tudo.Children.Add(f == 1 ? new Border { Width = 1, Background = Fio, Margin = new Thickness(9, 2, 9, 2) } : new Border { Height = 1, Background = Fio, Margin = new Thickness(0, f == 0 ? 3 : 7, 0, f == 0 ? 3 : 6) });
                primeiro = false;
                if (f == 0) foreach (var r in l)
                    {
                        var d = new DockPanel { MinWidth = g == "FAN" ? 0 : 92, LastChildFill = true }; bool um = r == l[0]; string rot = um ? g : r.Id == 8 ? "VRAM" : r.Id == 12 ? "1%" : "";
                        var a = Rotulo(rot, 11); a.Margin = new Thickness(0, 0, 6, 0); DockPanel.SetDock(a, Dock.Left); d.Children.Add(a); d.Children.Add(Numero(r, 14)); tudo.Children.Add(d);
                    }
                else if (f == 1)
                {
                    var a = Rotulo(g, 11.5); tudo.Children.Add(a);
                    foreach (var r in l) { if (r.Id == 8 || r.Id == 12) { var x = Rotulo(r.Id == 8 ? "VRAM" : "1%", 11.5); x.Margin = new Thickness(14, 0, 0, 0); tudo.Children.Add(x); } var n = Numero(r, 14.5); n.MinWidth = r.Larg; n.Margin = new Thickness(5, 0, 0, 0); tudo.Children.Add(n); }
                }
                else
                {
                    var c = new DockPanel { Width = 280 }; var a = Rotulo(g, 14); a.Width = 38; DockPanel.SetDock(a, Dock.Left); c.Children.Add(a);
                    var u = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1 };
                    foreach (var r in l) { var p = new StackPanel(); var n = Numero(r, l.Count > 4 ? 13 : 16); n.TextAlignment = TextAlignment.Center; p.Children.Add(n); var leg = Rotulo(Lingua.T(r.Legenda), 10.5); leg.HorizontalAlignment = HorizontalAlignment.Center; p.Children.Add(leg); u.Children.Add(p); }
                    c.Children.Add(u); tudo.Children.Add(c); if (g == "RAM" || g == "FAN") continue; // mudam devagar: sem grafico
                    var cv = new Canvas { Height = 24, ClipToBounds = true }; graf[g] = cv;
                    tudo.Children.Add(new Border { Background = new SolidColorBrush(Color.FromArgb(0x40, 0, 0, 0)), CornerRadius = new CornerRadius(5), Margin = new Thickness(0, 5, 0, 0), Child = cv });
                }
            }
            if (primeiro && est == 0) tudo.Children.Add(Rotulo(Lingua.T("Nada marcado"), 13));
            freio = new TextBlock { Text = Lingua.T(f == 0 ? "Calor!" : "Freando pelo calor"), Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x8A, 0x7A)), FontSize = 13, Visibility = Visibility.Collapsed, Margin = f == 1 ? new Thickness(12, 0, 0, 0) : new Thickness(0, 5, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            tudo.Children.Add(freio);
            fundo.Padding = f == 2 ? new Thickness(13, 10, 13, 12) : f == 1 ? new Thickness(11, 5, 11, 6) : new Thickness(9, 6, 9, 7);
            pilha.LayoutTransform = new ScaleTransform(Escala[tam], Escala[tam]); fundo.Child = tudo;
            pilha.Children.Clear(); if (!primeiro || est == 0) pilha.Children.Add(fundo); pilha.Children.Add(caixaFps);
            Destacar(est, (m >> 12 & 1) == 1, primeiro);
        }

        static TextBlock Unidade(string s) { return new TextBlock { Text = s, FontSize = 14, Foreground = Cinza, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(4, 5, 0, 0) }; }
        static TextBlock Gordo(double corpo) { var b = new TextBlock { FontSize = corpo, FontWeight = FontWeights.SemiBold, LineHeight = corpo * .9, LineStackingStrategy = LineStackingStrategy.BlockLineHeight }; System.Windows.Documents.Typography.SetNumeralAlignment(b, FontNumeralAlignment.Tabular); return b; }

        void Destacar(int est, bool baixo, bool sozinho)
        {
            pintaFps = null; caixaFps.Child = null; caixaFps.Visibility = est > 0 ? Visibility.Visible : Visibility.Collapsed; if (est == 0) return;
            caixaFps.Margin = new Thickness(0, sozinho ? 0 : 6, 0, 0);
            caixaFps.Background = est == 3 ? new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)) : fundo.Background; // quase invisivel, mas da para arrastar
            var p = new StackPanel(); caixaFps.Child = p; TextBlock leg = null;
            if (est == 3)
            {
                caixaFps.Padding = new Thickness(0); var n = new Letreiro(60) { Texto = "0" }; var u = new Letreiro(17) { Texto = "FPS" }; u.Margin = new Thickness(2, n.Base - u.Base, 0, 0); u.VerticalAlignment = VerticalAlignment.Top;
                var l = new StackPanel { Orientation = Orientation.Horizontal, Children = { n, u } }; p.Children.Add(l); Letreiro b = null; if (baixo) { b = new Letreiro(17) { Margin = new Thickness(3, -8, 0, 2) }; p.Children.Add(b); }
                pintaFps = x => { n.Texto = Recurso.Valor(11, x); if (b != null) b.Texto = Lingua.T("1% baixo") + " " + Recurso.Valor(12, x); }; return;
            }
            caixaFps.Padding = est == 1 ? new Thickness(13, 16, 13, baixo ? 9 : 1) : new Thickness(13, 14, 13, 11);
            if (est == 1)
            {
                var n = new System.Windows.Documents.Run { FontSize = 60, FontWeight = FontWeights.SemiBold }; var b = Gordo(60); b.HorizontalAlignment = HorizontalAlignment.Center;
                b.Inlines.Add(n); b.Inlines.Add(new System.Windows.Documents.Run(" FPS") { FontSize = 15, FontWeight = FontWeights.Normal, Foreground = Cinza }); p.Children.Add(b);
                if (baixo) { leg = Rotulo("", 12.5); leg.HorizontalAlignment = HorizontalAlignment.Center; p.Children.Add(leg); }
                pintaFps = x => { n.Text = Recurso.Valor(11, x); if (leg != null) leg.Text = Lingua.T("1% baixo") + "  " + Recurso.Valor(12, x); };
            }
            else
            {
                var n = Gordo(38); var ms = Gordo(38); ms.Margin = new Thickness(16, 0, 0, 0);
                p.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Children = { n, Unidade("FPS"), ms, Unidade("ms") } });
                var cv = new Canvas { Height = 30, ClipToBounds = true, MinWidth = 170 }; graf["FPS"] = cv; p.Children.Add(new Border { Background = new SolidColorBrush(Color.FromArgb(0x40, 0, 0, 0)), CornerRadius = new CornerRadius(5), Margin = new Thickness(0, 5, 0, 0), Child = cv });
                if (baixo) { leg = Rotulo("", 12.5); leg.Margin = new Thickness(0, 5, 0, 0); leg.HorizontalAlignment = HorizontalAlignment.Center; p.Children.Add(leg); }
                pintaFps = x => { n.Text = Recurso.Valor(11, x); ms.Text = Recurso.Quadro(x); if (leg != null) leg.Text = Lingua.T("1% baixo") + "  " + Recurso.Valor(12, x); };
            }
        }

        void Estilo()
        {
            IntPtr h = new WindowInteropHelper(this).Handle; if (h == IntPtr.Zero) return;
            int e = GetWindowLong(h, -20) | 0x08000000 | 0x80; // nao ativa e nao aparece no Alt+Tab
            SetWindowLong(h, -20, passa ? e | 0x20 : e & ~0x20); // 0x20 = clique atravessa
        }

        public void Travar(bool atravessa)
        {
            if (passa != atravessa) { passa = atravessa; Estilo(); }
            Cursor = passa ? null : Cursors.SizeAll;
            fundo.BorderThickness = caixaFps.BorderThickness = new Thickness(1); fundo.BorderBrush = caixaFps.BorderBrush = passa ? Brushes.Transparent : Brushes.White;
        }

        public void Colocar()
        {
            double w = SystemParameters.PrimaryScreenWidth, a = SystemParameters.PrimaryScreenHeight, m = 12;
            // na faixa e no contorno o FPS encosta no lado da tela; nos outros ocupa a largura toda
            var lado = Pos == 2 || Pos == 4 ? HorizontalAlignment.Right : HorizontalAlignment.Left; caixaFps.HorizontalAlignment = formato == 1 || estilo == 3 ? lado : HorizontalAlignment.Stretch;
            if (Pos == 5)
            {
                double vx = SystemParameters.VirtualScreenLeft, vy = SystemParameters.VirtualScreenTop;
                Left = Math.Max(vx, Math.Min(vx + SystemParameters.VirtualScreenWidth - Math.Max(40, ActualWidth), Lx)); Top = Math.Max(vy, Math.Min(vy + SystemParameters.VirtualScreenHeight - Math.Max(30, ActualHeight), Ly)); return;
            }
            Left = Pos == 1 || Pos == 3 ? m : w - ActualWidth - m; Top = Pos == 1 || Pos == 2 ? m : a - ActualHeight - m;
        }

        public void Atualizar(Leitura l, Color cc, Color cg, bool freando, IList<int[]> h)
        {
            foreach (var p in t) { p.Value.Text = Recurso.Valor(p.Key, l); if (p.Key == 0) p.Value.Foreground = new SolidColorBrush(cc); else if (p.Key == 4) p.Value.Foreground = new SolidColorBrush(cg); }
            if (pintaFps != null) pintaFps(l);
            foreach (var p in graf)
            {
                int campo = p.Key == "CPU" ? 2 : p.Key == "GPU" ? 3 : 7; double max = 100;
                if (p.Key == "FPS") { max = 60; foreach (var x in h) max = Math.Max(max, x[7] * 1.1); }
                Grafico.Linhas(p.Value, h, new[] { campo }, new Brush[] { p.Key == "CPU" ? new SolidColorBrush(cc) : p.Key == "GPU" ? new SolidColorBrush(cg) : Brushes.White }, 0, max, true, 0);
            }
            freio.Visibility = freando ? Visibility.Visible : Visibility.Collapsed;
            IntPtr j = new WindowInteropHelper(this).Handle; if (j != IntPtr.Zero) SetWindowPos(j, new IntPtr(-1), 0, 0, 0, 0, 0x13);
        }
    }
}
