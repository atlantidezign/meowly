using System;
using System.Windows;
using System.Windows.Media;

namespace Meowly;

public static class ColorHelper
{
    public static Color Parse(string? hex, Color fallback) => TryParse(hex, out var c) ? c : fallback;

    public static bool TryParse(string? hex, out Color c)
    {
        c = Colors.Transparent;
        if (string.IsNullOrWhiteSpace(hex)) return false;
        try { c = (Color)ColorConverter.ConvertFromString(hex.Trim()); return true; }
        catch { return false; }
    }

    public static string ToHex(Color c) => $"#{c.R:x2}{c.G:x2}{c.B:x2}";

    static Color WithOpacity(Color c, double o) => Color.FromArgb((byte)Math.Clamp(c.A * o, 0, 255), c.R, c.G, c.B);

    /// <summary>Pennello pieno o gradiente lineare (angolo in stile CSS: 0 = verso l'alto, 135 = verso basso-destra).</summary>
    public static Brush Make(string c1, string c2, bool gradient, double angle = 135, double opacity = 1)
    {
        var a = WithOpacity(Parse(c1, Colors.Black), opacity);
        if (!gradient) { var s = new SolidColorBrush(a); s.Freeze(); return s; }
        var b = WithOpacity(Parse(c2, Colors.Black), opacity);
        double rad = angle * Math.PI / 180, dx = Math.Sin(rad), dy = -Math.Cos(rad);
        var g = new LinearGradientBrush(a, b, new Point(0.5 - dx / 2, 0.5 - dy / 2), new Point(0.5 + dx / 2, 0.5 + dy / 2));
        g.Freeze();
        return g;
    }

    public static Brush Solid(string hex, Color fallback)
    {
        var s = new SolidColorBrush(Parse(hex, fallback)); s.Freeze(); return s;
    }
}
