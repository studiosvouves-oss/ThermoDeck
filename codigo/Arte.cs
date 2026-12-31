using System;
using System.Windows;
using System.Windows.Media;

namespace ThermoDeck
{
    // Ilustracoes vetoriais em vidro (Y2K). Tudo e tingido pela cor da temperatura.
    public static class Arte
    {
        public static Color Mix(Color a, Color b, double k)
        { return Color.FromRgb((byte)(a.R + (b.R - a.R) * k), (byte)(a.G + (b.G - a.G) * k), (byte)(a.B + (b.B - a.B) * k)); }
        static Color Al(Color c, double a) { return Color.FromArgb((byte)(a * 255), c.R, c.G, c.B); }
        static readonly Color W = Colors.White, K = Color.FromRgb(0x12, 0x0D, 0x0B);

        static Brush Lin(double x1, double y1, double x2, double y2, params object[] s)
        {
            var b = new LinearGradientBrush { StartPoint = new Point(x1, y1), EndPoint = new Point(x2, y2) };
            for (int i = 0; i < s.Length; i += 2) b.GradientStops.Add(new GradientStop((Color)s[i + 1], Convert.ToDouble(s[i])));
            b.Freeze(); return b;
        }
        static Brush Rad(params object[] s)
        {
            var b = new RadialGradientBrush();
            for (int i = 0; i < s.Length; i += 2) b.GradientStops.Add(new GradientStop((Color)s[i + 1], Convert.ToDouble(s[i])));
            b.Freeze(); return b;
        }
        static Brush Sol(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }
        static Brush Iris(double a)
        {
            a *= .45; // reflexo discreto, para nao lavar a cor da temperatura
            return Lin(0, 0, 1, 1, 0, Al(Color.FromRgb(0xFF, 0x9A, 0xE0), a), .3, Al(Color.FromRgb(0x9A, 0xD8, 0xFF), a), .55, Al(Color.FromRgb(0xC8, 0xFF, 0xD9), a * .5), .8, Al(Color.FromRgb(0xFF, 0xE7, 0x9A), a), 1, Al(Color.FromRgb(0xE0, 0xA0, 0xFF), a));
        }

        const double Ix = .866, Iy = .5;
        static Point P(double x, double y, double z) { return new Point((x - y) * Ix, (x + y) * Iy - z); }
        static Geometry R(double cx, double cy, double w, double d, double r, double z)
        { var g = new RectangleGeometry(new Rect(cx - w / 2, cy - d / 2, w, d), r, r, new MatrixTransform(Ix, Iy, -Ix, Iy, 0, -z)); g.Freeze(); return g; }
        static Geometry C(double cx, double cy, double r, double z)
        { var g = new EllipseGeometry(new Point(cx, cy), r, r, new MatrixTransform(Ix, Iy, -Ix, Iy, 0, -z)); g.Freeze(); return g; }

        static void Bloco(DrawingContext dc, double cx, double cy, double w, double d, double r, double z0, double z1, Color baixo, Color cima, double brilho)
        {
            for (double z = z0; z <= z1; z += .75)
            {
                double k = (z - z0) / Math.Max(.01, z1 - z0); Color m = Mix(baixo, cima, k);
                dc.DrawGeometry(Lin(0, .5, 1, .5, 0, Mix(m, W, brilho * .55), .22, m, .5, Mix(m, K, .38), .56, Mix(m, W, brilho * .75), .8, m, 1, Mix(m, K, .3)), null, R(cx, cy, w, d, r, z));
            }
        }

        static void Pino(DrawingContext dc, double cx, double cy, double w, double d, double z)
        {
            Color a = Color.FromRgb(0x5B, 0x55, 0x55), b = Color.FromRgb(0xE9, 0xE4, 0xE2);
            Bloco(dc, cx, cy, w, d, 1.6, z, z + 4, a, Color.FromRgb(0xA9, 0xA2, 0xA2), .7);
            dc.DrawGeometry(Lin(0, 0, 1, 1, 0, W, .5, b, .55, Color.FromRgb(0x9C, 0x95, 0x97), 1, b), null, R(cx, cy, w, d, 1.6, z + 4));
        }

        static DrawingImage Fechar(Action<DrawingContext> desenha, double w, double h)
        {
            var g = new DrawingGroup();
            using (var dc = g.Open()) { dc.PushClip(new RectangleGeometry(new Rect(-w / 2, -h / 2, w, h))); dc.DrawRectangle(Brushes.Transparent, null, new Rect(-w / 2, -h / 2, w, h)); desenha(dc); dc.Pop(); }
            var i = new DrawingImage(g); i.Freeze(); return i;
        }

        public const double Larg = 258, Alt = 160;

        public static DrawingImage Processador(Color c)
        {
            return Fechar(dc =>
            {
                dc.PushTransform(new TranslateTransform(0, 12));
                Color esc = Mix(c, K, .72), med = Mix(c, K, .25), cla = Mix(c, W, .45);
                dc.DrawEllipse(Rad(0, Al(c, .55), .6, Al(c, .16), 1, Al(c, 0)), null, new Point(0, 24), 126, 43);
                double L = 104;
                for (int i = -3; i <= 3; i++) { Pino(dc, -L / 2 - 4, i * 13, 12, 6, 3); Pino(dc, i * 13, -L / 2 - 4, 6, 12, 3); }
                Bloco(dc, 0, 0, L, L, 13, 0, 13, esc, med, .55);
                for (int i = -3; i <= 3; i++) { Pino(dc, L / 2 + 4, i * 13, 12, 6, 3); Pino(dc, i * 13, L / 2 + 4, 6, 12, 3); }
                var topo = R(0, 0, L, L, 13, 13.5);
                dc.DrawGeometry(Lin(.5, 0, .5, 1, 0, Mix(c, W, .3), .45, c, 1, Mix(c, K, .45)), null, topo);
                dc.DrawGeometry(Iris(.42), null, topo);
                // trilhas gravadas no vidro
                var tr = new Pen(Sol(Al(W, .5)), 1.1) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }; tr.Freeze();
                foreach (int q in new[] { -14, -5, 5, 14 })
                {
                    double f = q * 2.35;
                    dc.DrawLine(tr, P(q, 26, 13.5), P(q, 34, 13.5)); dc.DrawLine(tr, P(q, 34, 13.5), P(f, 43, 13.5)); dc.DrawEllipse(Sol(Al(W, .9)), null, P(f, 43, 13.5), 1.8, 1.2);
                    dc.DrawLine(tr, P(26, q, 13.5), P(34, q, 13.5)); dc.DrawLine(tr, P(34, q, 13.5), P(43, f, 13.5)); dc.DrawEllipse(Sol(Al(W, .9)), null, P(43, f, 13.5), 1.8, 1.2);
                    dc.DrawLine(tr, P(q, -26, 13.5), P(q, -34, 13.5)); dc.DrawLine(tr, P(q, -34, 13.5), P(f, -43, 13.5));
                    dc.DrawLine(tr, P(-26, q, 13.5), P(-34, q, 13.5)); dc.DrawLine(tr, P(-34, q, 13.5), P(-43, f, 13.5));
                }
                dc.DrawGeometry(null, new Pen(Lin(0, 0, 1, 1, 0, Al(W, .95), .4, Al(W, .35), .7, Al(W, .8), 1, Al(W, .3)), 1.3), topo);
                // nucleo
                dc.DrawGeometry(Rad(0, Al(K, .5), .7, Al(K, .3), 1, Al(K, 0)), null, R(3, 3, 70, 70, 16, 13.6));
                Bloco(dc, 0, 0, 50, 50, 10, 13.5, 33, med, cla, .9);
                var nuc = R(0, 0, 50, 50, 10, 33.5);
                dc.DrawGeometry(Lin(.5, 0, .5, 1, 0, Mix(c, W, .85), .5, cla, 1, c), null, nuc);
                dc.DrawGeometry(Iris(.55), null, nuc);
                dc.PushClip(nuc); // reflexo curvo
                dc.DrawEllipse(Lin(0, 0, 0, 1, 0, Al(W, .95), 1, Al(W, .12)), null, new Point(-7, -46), 42, 17); dc.Pop();
                dc.DrawGeometry(null, new Pen(Lin(0, 0, 1, 1, 0, W, .5, Al(W, .55), 1, W), 1.4), nuc);
                dc.PushClip(topo);
                dc.DrawEllipse(Lin(0, 0, 1, 1, 0, Al(W, .5), 1, Al(W, 0)), null, new Point(-58, -28), 50, 21); dc.Pop();
                
                dc.Pop();
            }, Larg, Alt);
        }

        // Posicao dos coolers da placa, em coordenadas do plano
        public static readonly Point[] Coolers = { new Point(-41, 0), new Point(41, 0) };
        public const double RaioCooler = 33, AltCooler = 21;
        const double GpuDx = -6, GpuDy = 6;

        public static Matrix PlanoCooler(int i)
        {
            Point p = P(Coolers[i].X, Coolers[i].Y, AltCooler);
            return new Matrix(Ix, Iy, -Ix, Iy, p.X + GpuDx + Larg / 2, p.Y + GpuDy + Alt / 2);
        }

        public static DrawingImage Placa(Color c)
        {
            return Fechar(dc =>
            {
                dc.PushTransform(new TranslateTransform(GpuDx, GpuDy));
                Color esc = Mix(c, K, .72), med = Mix(c, K, .25);
                dc.DrawEllipse(Rad(0, Al(c, .5), .6, Al(c, .15), 1, Al(c, 0)), null, new Point(6, 26), 128, 47);
                double L = 170, D = 84;
                // placa de circuito e conector dourado
                Bloco(dc, 2, 3, L, D, 5, -5, 0, Mix(K, c, .15), Mix(K, c, .4), .3);
                Color o1 = Color.FromRgb(0x8E, 0x62, 0x1E), o2 = Color.FromRgb(0xFF, 0xD9, 0x7C);
                for (int i = 0; i < 11; i++) Bloco(dc, -38 + i * 7.4, D / 2 + 7, 5, 9, .8, -4, -2, o1, o2, .7);
                Bloco(dc, 0, 0, L, D, 15, 2, 19, esc, med, .6);
                var topo = R(0, 0, L, D, 15, 19.5);
                dc.DrawGeometry(Lin(.2, 0, .8, 1, 0, Mix(c, W, .5), .45, c, 1, Mix(c, K, .5)), null, topo);
                dc.DrawGeometry(Iris(.45), null, topo);
                dc.PushClip(topo);
                dc.DrawEllipse(Lin(0, 0, 1, 1, 0, Al(W, .6), 1, Al(W, 0)), null, new Point(-52, -60), 74, 34); dc.Pop();
                dc.DrawGeometry(null, new Pen(Lin(0, 0, 1, 1, 0, Al(W, .95), .4, Al(W, .35), .7, Al(W, .85), 1, Al(W, .3)), 1.4), topo);
                foreach (var f in Coolers)
                {
                    dc.DrawGeometry(Lin(0, 0, 0, 1, 0, Color.FromRgb(0x8D, 0x86, 0x88), .3, W, .55, Color.FromRgb(0x7A, 0x73, 0x76), 1, Color.FromRgb(0xF2, 0xEC, 0xEA)), null, C(f.X, f.Y, RaioCooler + 4, 20.5));
                    dc.DrawGeometry(Lin(0, 0, 0, 1, 0, Mix(c, K, .9), 1, Mix(c, K, .6)), null, C(f.X, f.Y, RaioCooler + .5, 20.5));
                }
                // aletas entre os coolers
                var al = new Pen(Sol(Al(W, .45)), 1.6) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }; al.Freeze();
                for (int i = -1; i <= 1; i++) { dc.DrawLine(al, P(i * 5, -36, 19.5), P(i * 5, -27, 19.5)); dc.DrawLine(al, P(i * 5, 27, 19.5), P(i * 5, 36, 19.5)); }
                dc.Pop();
            }, Larg, Alt);
        }

        public static DrawingImage BrilhoPlaca()
        {
            return Fechar(dc =>
            {
                dc.PushTransform(new TranslateTransform(GpuDx, GpuDy));
                foreach (var f in Coolers)
                {
                    var g = C(f.X, f.Y, RaioCooler, AltCooler); Point p = P(f.X, f.Y, AltCooler);
                    dc.PushClip(g);
                    dc.DrawEllipse(Lin(0, 0, 0, 1, 0, Al(W, .55), 1, Al(W, .04)), null, new Point(p.X - 6, p.Y - 14), 34, 12); dc.Pop();
                }
                
                dc.Pop();
            }, Larg, Alt);
        }

        // Pas da ventoinha, centradas em 0,0
        public static DrawingGroup Helice(Color c, double r, int pas)
        {
            var g = new DrawingGroup();
            using (var dc = g.Open())
            {
                dc.DrawEllipse(Brushes.Transparent, null, new Point(0, 0), r, r);
                Func<double, double, Point> q = (raio, gr) => new Point(raio * Math.Cos(gr * Math.PI / 180), raio * Math.Sin(gr * Math.PI / 180));
                double passo = 360.0 / pas, hub = r * .27;
                var borda = new Pen(Sol(Al(W, .75)), r * .022); borda.Freeze();
                for (int k = 0; k < pas; k++)
                {
                    double a = k * passo; var s = new StreamGeometry();
                    using (var x = s.Open())
                    {
                        x.BeginFigure(q(hub * .9, a), true, true);
                        x.QuadraticBezierTo(q(r * .62, a + 4), q(r * .97, a + passo * .75), true, true);
                        x.ArcTo(q(r * .97, a + passo * 1.42), new Size(r * .97, r * .97), 0, false, SweepDirection.Clockwise, true, true);
                        x.QuadraticBezierTo(q(r * .62, a + passo * .95), q(hub * .9, a + passo * .8), true, true);
                    }
                    s.Freeze();
                    Point p1 = q(hub, a), p2 = q(r, a + passo);
                    var b = new LinearGradientBrush { MappingMode = BrushMappingMode.Absolute, StartPoint = p1, EndPoint = p2 };
                    b.GradientStops.Add(new GradientStop(Al(Mix(c, K, .35), .95), 0)); b.GradientStops.Add(new GradientStop(Al(c, .85), .5)); b.GradientStops.Add(new GradientStop(Al(Mix(c, W, .7), .9), 1)); b.Freeze();
                    dc.DrawGeometry(b, borda, s);
                }
                dc.DrawEllipse(Lin(0, 0, 1, 1, 0, W, .4, Mix(c, W, .55), .6, c, 1, Mix(c, K, .4)), new Pen(Sol(Al(W, .9)), r * .03), new Point(0, 0), hub, hub);
            }
            g.Freeze(); return g;
        }

        public static DrawingImage Aro(Color c)
        {
            return Fechar(dc =>
            {
                double r = 70; var o = new Point(0, 0);
                dc.DrawEllipse(Rad(0, Al(c, .5), .75, Al(c, .22), 1, Al(c, 0)), null, o, 96, 80);
                dc.DrawEllipse(Lin(0, 0, 1, 1, 0, W, .25, Color.FromRgb(0x8D, 0x86, 0x88), .5, Color.FromRgb(0xF4, 0xEF, 0xEE), .75, Color.FromRgb(0x75, 0x6E, 0x72), 1, W), null, o, r, r);
                dc.DrawEllipse(Iris(.4), null, o, r, r);
                dc.DrawEllipse(Lin(0, 0, 0, 1, 0, Mix(c, K, .92), 1, Mix(c, K, .6)), new Pen(Sol(Al(K, .6)), 1), o, r - 7, r - 7);
            }, Larg, Alt);
        }
        public static DrawingImage BrilhoAro()
        {
            return Fechar(dc =>
            {
                dc.PushClip(new EllipseGeometry(new Point(0, 0), 63, 63));
                dc.DrawEllipse(Lin(0, 0, 0, 1, 0, Al(W, .5), 1, Al(W, .02)), null, new Point(0, -44), 62, 34); dc.Pop();
                
            }, Larg, Alt);
        }

        static Geometry Arco(double r, double g1, double g2)
        {
            Func<double, Point> q = g => new Point(r * Math.Cos(g * Math.PI / 180), 14 + r * Math.Sin(g * Math.PI / 180));
            var s = new StreamGeometry();
            using (var x = s.Open()) { x.BeginFigure(q(g1), false, false); x.ArcTo(q(g2), new Size(r, r), 0, g2 - g1 > 180, SweepDirection.Clockwise, true, false); }
            s.Freeze(); return s;
        }

        // Mostrador do clock: quanto o processador atinge agora e onde esta o limite
        public static DrawingImage Mostrador(Color c, double atual, double limite)
        {
            return Fechar(dc =>
            {
                double r = 66, a0 = 150, va = 240; atual = Math.Max(0.01, Math.Min(1, atual)); limite = Math.Max(0, Math.Min(1, limite));
                dc.DrawEllipse(Rad(0, Al(c, .35), .7, Al(c, .12), 1, Al(c, 0)), null, new Point(0, 12), 104, 67);
                Func<Brush, double, Pen> pn = (b, w) => { var p = new Pen(b, w) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }; p.Freeze(); return p; };
                var todo = Arco(r, a0, a0 + va);
                dc.DrawGeometry(null, pn(Lin(0, 0, 1, 1, 0, W, .3, Color.FromRgb(0x86, 0x7F, 0x82), .6, Color.FromRgb(0xEE, 0xE8, 0xE6), 1, Color.FromRgb(0x7A, 0x73, 0x76)), 21), todo);
                dc.DrawGeometry(null, pn(Sol(Mix(c, K, .85)), 17), todo);
                var cheio = Arco(r, a0, a0 + va * atual);
                dc.DrawGeometry(null, pn(Lin(0, 1, 1, 0, 0, Mix(c, K, .2), .4, c, 1, Mix(c, W, .3)), 15), cheio);
                dc.DrawGeometry(null, pn(Iris(.45), 15), cheio);
                dc.DrawGeometry(null, pn(Sol(Al(W, .55)), 3.2), Arco(r + 4, a0, a0 + va * atual));
                double g = (a0 + va * limite) * Math.PI / 180;
                Func<double, Point> q = k => new Point(k * Math.Cos(g), 14 + k * Math.Sin(g));
                dc.DrawLine(pn(Sol(K), 6), q(r - 12), q(r + 12)); dc.DrawLine(pn(Brushes.White, 3), q(r - 12), q(r + 12));
                
            }, Larg, Alt);
        }
    }
}
