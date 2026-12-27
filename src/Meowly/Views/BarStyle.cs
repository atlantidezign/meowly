using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Meowly.Services;

namespace Meowly.Views;

/// <summary>Misure e stili del testo e dei riquadri della barra, in un solo posto: li usano sia la barra (BarWindow) sia le anteprime dell'editor delle skin,
/// così le anteprime mostrano esattamente le stesse cose (stessi calcoli, non copie).</summary>
internal static class BarStyle
{
    public static Brush Alpha(byte a, string hex)
    {
        var c = ColorHelper.Parse(hex, Colors.Black);
        var b = new SolidColorBrush(Color.FromArgb(a, c.R, c.G, c.B)); b.Freeze(); return b;
    }

    /// <summary>Sfondo di una voce sotto il mouse (0x38) o selezionata (0x55): il colore di evidenziazione della skin.</summary>
    public const byte HoverAlpha = 0x38, SelectedAlpha = 0x55;

    /// <summary>Campo di testo senza bordo né sfondo: il campo lo disegna l'immagine della skin.</summary>
    public static ControlTemplate BareTextBoxTemplate()
    {
        var host = new FrameworkElementFactory(typeof(ScrollViewer)) { Name = "PART_ContentHost" };
        host.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        var bd = new FrameworkElementFactory(typeof(Border));
        bd.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        bd.AppendChild(host);
        return new ControlTemplate(typeof(TextBox)) { VisualTree = bd };
    }

    /// <summary>Stile del campo di ricerca e del suo segnaposto: dimensioni, carattere, colore, selezione e posizione verticale del segnaposto.</summary>
    public static void StyleSearch(Skin s, TextBox box, TextBlock hint)
    {
        var sd = s.Def.Search; double k = s.Scale;
        bool hasField = s.SearchFieldImage != null && s.SearchFieldSize.Width >= 1 && s.SearchFieldSize.Height >= 1;
        box.Width = hasField ? Math.Max(10, s.SearchFieldSize.Width - (sd.PaddingLeft + sd.PaddingRight) * k) : 10;
        box.Height = hasField ? s.SearchFieldSize.Height : 20;
        var font = new FontFamily(s.Item.FontFamily);
        var ink = ColorHelper.Solid(string.IsNullOrWhiteSpace(sd.TextColor) ? s.Item.TextColor : sd.TextColor, Colors.Black);
        box.FontFamily = font; box.FontSize = Math.Max(6, sd.FontSize); box.Foreground = ink; box.CaretBrush = ink;
        box.SelectionBrush = Alpha(0x90, s.Item.Accent);
        hint.Width = box.Width; hint.Height = box.Height;
        hint.FontFamily = font; hint.FontSize = box.FontSize; hint.Foreground = Alpha(0x88, s.Item.TextColor);
        hint.Text = Loc.T("bar.search"); hint.FontStyle = FontStyles.Italic;
        // centrata in verticale come il testo del campo (niente LineHeight: spingeva la scritta in basso)
        hint.LineHeight = double.NaN; hint.LineStackingStrategy = LineStackingStrategy.MaxHeight;
        hint.Padding = new Thickness(0, Math.Max(0, (box.Height - font.LineSpacing * hint.FontSize) / 2), 0, 0);
    }

    /// <summary>Come in una barra vera: le finestre della barra sono trasparenti a livelli, dove WPF disegna il testo in scala di grigi (niente ClearType).</summary>
    public static void BarTextRendering(DependencyObject o) { TextOptions.SetTextRenderingMode(o, TextRenderingMode.Grayscale); TextOptions.SetTextFormattingMode(o, TextFormattingMode.Ideal); }

    /// <summary>Misure di una colonna di cartelle: righe per colonna, altezza di riga, intervallo tra righe, altezza dell'icona e moltiplicatori di testo e spazi.</summary>
    public readonly record struct FolderMetrics(int Rows, double RowH, double RowGap, double Icon, double TextScale, double SpaceScale, double ColumnGap);

    public static FolderMetrics Folders(Skin s, double band)
    {
        var f = s.Def.Folders; double ts = f.TextScale, ss = f.SpaceScale, rowGap = f.RowGap * ss;
        int rows = Math.Max(1, f.Rows);
        double rowH = Math.Max(10, (band - rowGap * (rows - 1)) / rows);
        return new FolderMetrics(rows, rowH, rowGap, rowH * Math.Clamp(f.IconPercent, 20, 100) / 100, ts, ss, f.ColumnGap * ss);
    }

    /// <summary>Il nome di una voce di cartella: carattere, dimensione, grassetto, colore, troncamento e margini.</summary>
    public static TextBlock FolderName(Skin s, string text, FolderMetrics m)
    {
        var f = s.Def.Folders;
        return new TextBlock
        {
            Text = text, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center,
            FontFamily = new FontFamily(s.Item.FontFamily), FontSize = f.FontSize * m.TextScale, FontWeight = f.Bold ? FontWeights.SemiBold : FontWeights.Normal,
            Foreground = ColorHelper.Solid(s.Item.TextColor, Colors.Black), MaxWidth = f.MaxNameWidth * m.TextScale, Margin = new Thickness(f.IconNameGap * m.TextScale, 0, 4 * m.TextScale, 0),
        };
    }

    /// <summary>Misure di un'icona dei launcher di file: altezza dell'icona e larghezza del riquadro (icona + margine). <paramref name="iconScale"/> = % scelta dall'utente per il launcher (100 = nessuna riduzione).</summary>
    public static (double Icon, double TileW) FileIcon(Skin s, double band, double iconScale = 100)
    {
        var f = s.Def.Files; double pad = f.Padding;
        double icon = Math.Max(12, (band - 2 * pad) * Math.Clamp(f.IconPercent, 10, 100) / 100 * iconScale / 100);
        return (icon, icon + 2 * pad);
    }
}
