using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ThermoDeck
{
    // Logo: monograma TD em tela de 512. A curva do D e a escala de calor em tres trechos.
    // A barra do T entra direto na curva: a perna com o topo forma um P, e o simbolo le TDP (Thermal Design Power).
    public static class Marca
    {
        public static readonly Color Creme = Color.FromRgb(0xFF, 0xF8, 0xEA), Preto = Color.FromRgb(0x0E, 0x0B, 0x0A), Fundo = Color.FromRgb(0x16, 0x13, 0x11);
        public static readonly Color Agua = Color.FromRgb(0x0F, 0xE0, 0xCF), Amarelo = Color.FromRgb(0xFF, 0xD0, 0x0F), Vermelho = Color.FromRgb(0xFF, 0x33, 0x26);
        const double Cx = 270, Cy = 256;

        // Quantos trechos acendem: 0 sem leitura, 1 frio, 2 morno, 3 quente
        public static int Nivel(int t) { return t <= 0 ? 0 : t < 60 ? 1 : t < 80 ? 2 : 3; }

        static Point P(double g, double r) { return new Point(Cx + r * Math.Cos(g * Math.PI / 180), Cy + r * Math.Sin(g * Math.PI / 180)); }

        // Devolve T, trecho de baixo, do meio e de cima. A folga cresce nos tamanhos pequenos.
        public static Geometry[] Pecas(double folga)
        {
            var t = Geometry.Parse("M36,64 H270 V152 H232 V448 H144 V152 H36 Z");
            var d = Geometry.Parse("M268,64 H270 A192,192 0 0 1 270,448 H220 V360 H270 A104,104 0 0 0 270,152 H268 Z");
            Geometry corte = new RectangleGeometry(new Rect(144, 153, 88 + folga, 320)); // vao so entre a perna do T e a base do D
            foreach (double g in new[] { -24.0, 28 }) corte = Geometry.Combine(corte, new LineGeometry(new Point(Cx, Cy), P(g, 260)).GetWidenedPathGeometry(new Pen(Brushes.Black, folga)), GeometryCombineMode.Union, null);
            Geometry escala = Geometry.Combine(d, corte, GeometryCombineMode.Exclude, null);
            var r = new Geometry[4]; r[0] = t; double[] a = { 28, 100, -24, 28, -100, -24 };
            for (int i = 0; i < 3; i++)
            {
                var s = new StreamGeometry();
                using (var x = s.Open()) { x.BeginFigure(new Point(Cx, Cy), true, true); x.LineTo(P(a[i * 2], 400), true, false); x.ArcTo(P(a[i * 2 + 1], 400), new Size(400, 400), 0, false, SweepDirection.Clockwise, true, false); }
                r[i + 1] = Geometry.Combine(escala, s, GeometryCombineMode.Intersect, null);
            }
            foreach (var g in r) if (g.CanFreeze) g.Freeze();
            return r;
        }

        static Brush Sol(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }

        // caixa = quadrado escuro atras, para o icone do programa funcionar em fundo claro
        public static DrawingImage Imagem(int nivel, bool claro, bool caixa, double folga)
        {
            var g = new DrawingGroup(); Rect tela = caixa ? new Rect(-56, -56, 624, 624) : new Rect(32, 39, 434, 434);
            using (var dc = g.Open())
            {
                dc.DrawRectangle(Brushes.Transparent, null, tela);
                if (caixa) { dc.DrawRoundedRectangle(Sol(Fundo), null, tela, 136, 136); dc.PushTransform(new TranslateTransform(7, 0)); }
                var p = Pecas(folga); Color[] c = { Agua, Amarelo, Vermelho }; Color apagado = claro ? Color.FromRgb(0xB9, 0xB0, 0xA8) : Color.FromRgb(0x5A, 0x50, 0x4B);
                for (int i = 0; i < 3; i++) dc.DrawGeometry(Sol(i < nivel ? c[i] : apagado), null, p[i + 1]);
                dc.DrawGeometry(Sol(claro ? Preto : Creme), null, p[0]);
                if (caixa) dc.Pop();
            }
            var im = new DrawingImage(g); im.Freeze(); return im;
        }

        public static byte[] Png(int nivel, bool claro, bool caixa, int px)
        {
            var im = Imagem(nivel, claro, caixa, px <= 24 ? 42 : px <= 40 ? 34 : 26); var v = new DrawingVisual();
            using (var dc = v.RenderOpen()) dc.DrawImage(im, new Rect(0, 0, px, px));
            var b = new RenderTargetBitmap(px, px, 96, 96, PixelFormats.Pbgra32); b.Render(v);
            var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b)); using (var m = new MemoryStream()) { e.Save(m); return m.ToArray(); }
        }
    }
}
