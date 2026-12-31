using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ThermoDeck;

// Gera ThermoDeck.ico, os SVG finais (contornos, sem mascara) e a folha de conferencia
static class GeraIcone
{
    static string Hex(Color c) { return "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2"); }
    [STAThread]
    static void Main(string[] a)
    {
        int[] t = { 16, 20, 24, 32, 40, 48, 64, 256 }; var png = new List<byte[]>(); foreach (int s in t) png.Add(Marca.Png(3, false, true, s));
        using (var w = new BinaryWriter(File.Create(a[0])))
        {
            w.Write((short)0); w.Write((short)1); w.Write((short)t.Length); int pos = 6 + 16 * t.Length;
            for (int i = 0; i < t.Length; i++) { w.Write((byte)(t[i] % 256)); w.Write((byte)(t[i] % 256)); w.Write((short)0); w.Write((short)1); w.Write((short)32); w.Write(png[i].Length); w.Write(pos); pos += png[i].Length; }
            foreach (var p in png) w.Write(p);
        }
        Directory.CreateDirectory(a[1]);
        var g = Marca.Pecas(26); var d = new string[4];
        for (int i = 0; i < 4; i++) d[i] = PathGeometry.CreateFromGeometry(g[i]).ToString(CultureInfo.InvariantCulture).Replace("F1", "");
        Action<string, Color[]> svg = (nome, c) =>
        {
            string s = "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 512 512\"><title>ThermoDeck</title>";
            if (c[0] == c[3])
            {   // uma cor so: barra do T e curva viram um contorno unico, sem fio na emenda
                Geometry u = g[0]; for (int i = 1; i < 4; i++) u = Geometry.Combine(u, g[i], GeometryCombineMode.Union, null);
                s += "<path fill=\"" + Hex(c[0]) + "\" d=\"" + PathGeometry.CreateFromGeometry(u).ToString(CultureInfo.InvariantCulture).Replace("F1", "") + "\"/>";
            }
            else foreach (int i in new[] { 1, 2, 3, 0 }) s += "<path fill=\"" + Hex(c[i]) + "\" d=\"" + d[i] + "\"/>";
            File.WriteAllText(Path.Combine(a[1], "ThermoDeck - " + nome + ".svg"), s + "</svg>");
        };
        svg("fundo escuro", new[] { Marca.Creme, Marca.Agua, Marca.Amarelo, Marca.Vermelho });
        svg("fundo claro", new[] { Marca.Preto, Color.FromRgb(0, 0xB5, 0xA6), Color.FromRgb(0xF2, 0xB2, 0), Marca.Vermelho });
        svg("branco", new[] { Colors.White, Colors.White, Colors.White, Colors.White }); svg("preto", new[] { Colors.Black, Colors.Black, Colors.Black, Colors.Black });
        File.WriteAllBytes(Path.Combine(a[1], "ThermoDeck - icone 1024.png"), Marca.Png(3, false, true, 1024));
        File.WriteAllBytes(Path.Combine(a[1], "ThermoDeck - transparente 1024.png"), Marca.Png(3, false, false, 1024));

        // Folha: tamanho real em cima, ampliado 6x embaixo
        var v = new DrawingVisual(); RenderOptions.SetBitmapScalingMode(v, BitmapScalingMode.NearestNeighbor);
        using (var dc = v.RenderOpen())
        {
            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(0x20, 0x20, 0x20)), null, new Rect(0, 0, 1000, 300)); dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE8)), null, new Rect(1000, 0, 560, 300));
            Action<byte[], int, double> poe = (p, s, x) => { var f = BitmapFrame.Create(new MemoryStream(p), BitmapCreateOptions.None, BitmapCacheOption.OnLoad); dc.DrawImage(f, new Rect(x, 20, s, s)); dc.DrawImage(f, new Rect(x, 90, s * 6, s * 6)); };
            for (int n = 0; n < 4; n++) poe(Marca.Png(n, false, false, 20), 20, 20 + n * 135); poe(Marca.Png(3, false, true, 16), 16, 570); poe(Marca.Png(3, false, true, 32), 32, 700);
            for (int n = 1; n < 4; n++) poe(Marca.Png(n, true, false, 20), 20, 1020 + (n - 1) * 135); poe(Marca.Png(3, false, true, 20), 20, 1430);
        }
        var b = new RenderTargetBitmap(1560, 300, 96, 96, PixelFormats.Pbgra32); b.Render(v);
        var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b)); using (var fs = File.Create(a[2])) e.Save(fs);
    }
}
