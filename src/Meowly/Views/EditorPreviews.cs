#if EDITOR_BUILD
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Meowly.Services;

namespace Meowly.Views;

/// <summary>Prova di visualizzazione (non interattiva) dei pallini della paginazione: N = maxDots, da sinistra a destra, quello centrale «acceso»;
/// usa le immagini on/off della skin o il disegno di riserva, con le stesse dimensioni, scala e spaziatura che userebbe la barra.</summary>
public sealed class DotsPreview : Border
{
    readonly Func<Skin?> _read;
    public DotsPreview(Func<Skin?> read)
    {
        _read = read; Padding = new Thickness(8); Margin = new Thickness(0, 4, 0, 8); BorderThickness = new Thickness(1); HorizontalAlignment = HorizontalAlignment.Left;
        SetResourceReference(BorderBrushProperty, "ThemeBorder"); SetResourceReference(BackgroundProperty, "ThemePanel");
        ToolTip = "Anteprima di prova: non interattiva. Il pallino centrale è quello della pagina corrente.";
        Reload();
    }

    public void Reload()
    {
        var s = _read();
        if (s == null) { Child = null; Visibility = Visibility.Collapsed; return; }
        Visibility = Visibility.Visible;
        int n = Math.Clamp(s.Def.Pages.MaxDots, 2, 50), cur = n / 2;
        double gap = s.Def.Pages.Spacing * s.Scale;
        double cw = Math.Max(s.PageOnSize.Width, s.PageOffSize.Width), ch = Math.Max(s.PageOnSize.Height, s.PageOffSize.Height);
        var accent = ColorHelper.Solid(s.Item.Accent, Colors.Gray);
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        for (int i = 0; i < n; i++)
        {
            bool on = i == cur;
            var sz = on ? s.PageOnSize : s.PageOffSize; var src = on ? s.PageOnImage : s.PageOffImage ?? s.PageOnImage;
            double alpha = !on && s.PageOffImage == null && s.PageOnImage != null ? Skin.PageOffAlpha : 1;
            FrameworkElement dot;
            if (src != null) { var im = new Image { Source = src, Width = sz.Width, Height = sz.Height, Stretch = Stretch.Fill, Opacity = alpha }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); dot = im; }
            else dot = new Ellipse { Width = sz.Width, Height = sz.Height, Fill = on ? accent : null, Stroke = accent, StrokeThickness = Math.Max(1, sz.Width / 8) };
            var cell = new Grid { Width = cw, Height = ch, Margin = new Thickness(0, 0, i < n - 1 ? gap : 0, 0) };
            dot.HorizontalAlignment = HorizontalAlignment.Center; dot.VerticalAlignment = VerticalAlignment.Center;
            cell.Children.Add(dot); row.Children.Add(cell);
        }
        Child = new ScrollViewer { Content = row, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, MaxWidth = 900 };
    }
}

internal static class Previews
{
    /// <summary>Il corpo della skin largo <paramref name="w"/> (parte iniziale, tratto ripetuto specchiato a giri alterni come in BarWindow, coda), alla scala reale.</summary>
    public static Canvas BodyCanvas(Skin s, double w)
    {
        double bodyH = s.BodyH;
        var c = new Canvas { Width = w, Height = bodyH, ClipToBounds = true };
        void Pic(System.Windows.Media.ImageSource src, double x, double width, bool flip)
        {
            var im = new Image { Source = src, Width = width, Height = bodyH, Stretch = Stretch.Fill };
            RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality);
            if (flip) { im.RenderTransformOrigin = new Point(0.5, 0.5); im.RenderTransform = new ScaleTransform(-1, 1); }
            Canvas.SetLeft(im, x); Canvas.SetTop(im, 0); c.Children.Add(im);
        }
        double mid = Math.Max(0, w - s.CapLeft - s.CapRight), tw = Math.Max(1, s.TileW);
        for (double x = 0; x < mid; x += tw) Pic(s.TileImage, s.CapLeft + x, tw, ((int)Math.Round(x / tw)) % 2 == 1);
        Pic(s.CapLeftImage, 0, s.CapLeft, false); Pic(s.CapRightImage, w - s.CapRight, s.CapRight, false);
        return c;
    }

    public static Brush LineBrush(SkinLine l)
    {
        var col = ColorHelper.Parse(l.Color, Colors.Black);
        var b = new SolidColorBrush(Color.FromArgb((byte)Math.Clamp(l.Alpha * 255, 0, 255), col.R, col.G, col.B)); b.Freeze(); return b;
    }
}

/// <summary>Disegnino di una riga (<c>separators</c>) su una porzione di corpo, con le misure reali. Orizzontale: tra due voci di una colonna di cartelle (spessore e margine seguono
/// <c>folders.spaceScale</c>). Verticale: tra due icone di un launcher di file (separatore, senza scala). Non interattivo.</summary>
public sealed class LinePreview : Border
{
    readonly Func<Skin?> _read; readonly bool _horizontal;
    public LinePreview(Func<Skin?> read, bool horizontal)
    {
        _read = read; _horizontal = horizontal; Margin = new Thickness(0, 4, 0, 8); HorizontalAlignment = HorizontalAlignment.Left;
        ToolTip = "Anteprima di prova: non interattiva, con le misure reali.";
        Reload();
    }

    public void Reload()
    {
        var s = _read();
        if (s == null || s.BodyH <= 0) { Child = null; Visibility = Visibility.Collapsed; return; }
        Visibility = Visibility.Visible;
        var sep = _horizontal ? s.Def.Separators.Horizontal : s.Def.Separators.Vertical;
        double band = s.BandHeight, ink = 0xE0;
        var soft = new SolidColorBrush(Color.FromArgb(0x40, (byte)ink, (byte)ink, (byte)ink));
        double inL = s.InsetLeft + (_horizontal ? s.Def.Folders.PaddingLeft : s.Def.Files.PaddingLeft) * s.BodyK;
        Canvas c = null!;   // creato sotto, quando la larghezza è nota
        void Add(UIElement e, double x, double y) { Canvas.SetLeft(e, x); Canvas.SetTop(e, y); c.Children.Add(e); }
        Rectangle Box(double w, double h, Brush f) => new() { Width = Math.Max(0.5, w), Height = Math.Max(0.5, h), Fill = f, RadiusX = 3, RadiusY = 3 };
        double need;
        var items = new System.Collections.Generic.List<(UIElement e, double x, double y)>();
        if (_horizontal)
        {
            var f = s.Def.Folders; var fm = BarStyle.Folders(s, band); double ss = fm.SpaceScale, rowGap = fm.RowGap, colW = 190, rowH = fm.RowH, ico = fm.Icon;
            need = inL + colW + s.InsetRight;
            for (int r = 0; r < 2; r++)
            {
                double y = s.InsetTop + r * (rowH + rowGap);
                items.Add((Box(colW, rowH, soft), inL, y));
                items.Add((Box(ico, ico, r == 0 ? Brushes.IndianRed : Brushes.SteelBlue), inL + 4, y + (rowH - ico) / 2));
                items.Add((Box(colW * 0.5, Math.Max(3, ico * 0.25), Brushes.Gray), inL + 8 + ico + f.IconNameGap, y + (rowH - Math.Max(3, ico * 0.25)) / 2));
            }
            if (sep.Enabled)
                items.Add((new Rectangle { Width = Math.Max(1, colW - 2 * sep.Inset * ss), Height = Math.Max(0.5, sep.Thickness * ss), Fill = Previews.LineBrush(sep) }, inL + sep.Inset * ss, s.InsetTop + rowH + rowGap / 2 - Math.Max(0.5, sep.Thickness * ss) / 2));
        }
        else
        {
            var f = s.Def.Files; double pad = f.Padding; var (ico, tileW) = BarStyle.FileIcon(s, band); double sw = Math.Max(4, f.SeparatorWidth), gap = 2;
            need = inL + 2 * tileW + sw + 3 * gap + s.InsetRight;
            double y = s.InsetTop + (band - tileW) / 2;
            items.Add((Box(ico, ico, Brushes.IndianRed), inL + pad, s.InsetTop + (band - ico) / 2));
            double sx = inL + tileW + gap;
            if (sep.Enabled)
                items.Add((new Rectangle { Width = Math.Max(0.5, sep.Thickness), Height = Math.Max(1, band - 2 * sep.Inset), Fill = Previews.LineBrush(sep) }, sx + sw / 2 - Math.Max(0.5, sep.Thickness) / 2, s.InsetTop + sep.Inset));
            items.Add((Box(ico, ico, Brushes.SteelBlue), sx + sw + gap + pad, s.InsetTop + (band - ico) / 2));
            _ = y;
        }
        double w = Math.Max(s.CapLeft + s.CapRight + 20, need);
        c = Previews.BodyCanvas(s, w);
        foreach (var (e, x, y) in items) Add(e, x, y);
        var caption = new TextBlock { FontSize = 11, Margin = new Thickness(0, 4, 0, 0), Text = sep.Enabled ? (_horizontal ? "Prova: due voci di una colonna di cartelle con la riga in mezzo." : "Prova: due icone di un launcher di file con il separatore in mezzo.") : "Riga disattivata: non si vede." };
        Ui.Dim(caption);
        Child = new StackPanel { Children = { new ScrollViewer { Content = c, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, MaxWidth = 900 }, caption } };
    }
}

/// <summary>Anteprima del testo dei launcher di cartelle: una colonna di voci sul corpo vero, con carattere, dimensione, grassetto, colori e misure reali
/// (<c>item.*</c>, <c>folders.*</c>). La prima voce è a riposo, la seconda «sotto il mouse» e la terza «selezionata» (sfondo del colore di evidenziazione, come nella barra). Non interattiva.</summary>
public sealed class TextPreview : Border
{
    readonly Func<Skin?> _read;
    static readonly string[] Names = { "Documenti", "Progetti di lavoro con un nome molto lungo", "Immagini", "Download" };
    public TextPreview(Func<Skin?> read)
    {
        _read = read; Margin = new Thickness(0, 4, 0, 8); HorizontalAlignment = HorizontalAlignment.Left;
        ToolTip = "Anteprima di prova: non interattiva. Voci: a riposo, sotto il mouse, selezionata.";
        Reload();
    }

    public void Reload()
    {
        var s = _read();
        if (s == null || s.BodyH <= 0) { Child = null; Visibility = Visibility.Collapsed; return; }
        Visibility = Visibility.Visible;
        var f = s.Def.Folders; var m = BarStyle.Folders(s, s.BandHeight);   // le stesse misure della barra
        var accent = s.Item.Accent;
        var col = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        for (int r = 0; r < m.Rows; r++)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            sp.Children.Add(new Rectangle { Width = m.Icon, Height = m.Icon, RadiusX = 3, RadiusY = 3, Fill = new SolidColorBrush(Color.FromRgb(0x90, 0xA4, 0xAE)), VerticalAlignment = VerticalAlignment.Center });
            sp.Children.Add(BarStyle.FolderName(s, Names[r % Names.Length], m));
            Brush bg = r == 1 ? BarStyle.Alpha(BarStyle.HoverAlpha, accent) : r == 2 ? BarStyle.Alpha(BarStyle.SelectedAlpha, accent) : Brushes.Transparent;   // sotto il mouse / selezionata
            col.Children.Add(new Border { Height = m.RowH, CornerRadius = new CornerRadius(6), Child = sp, Margin = new Thickness(0, 0, 0, r < m.Rows - 1 ? m.RowGap : 0), Background = bg });
        }
        double inL = s.InsetLeft + f.PaddingLeft * s.BodyK;
        col.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        double colW = col.DesiredSize.Width;
        double w = Math.Max(s.CapLeft + s.CapRight + 20, inL + colW + s.InsetRight);
        var c = Previews.BodyCanvas(s, w);
        Canvas.SetLeft(col, inL); Canvas.SetTop(col, s.InsetTop); col.Width = colW; col.Height = s.BandHeight;
        c.Children.Add(col);
        BarStyle.BarTextRendering(c);
        var caption = new TextBlock { FontSize = 11, Margin = new Thickness(0, 4, 0, 0), Text = "Prova: voce a riposo, sotto il mouse e selezionata, con carattere, dimensione, grassetto e colori reali (la seconda voce è lunga apposta, per vedere il troncamento)." };
        caption.TextWrapping = TextWrapping.Wrap; Ui.Dim(caption);
        Child = new StackPanel { Children = { new ScrollViewer { Content = c, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, MaxWidth = 900 }, caption } };
    }
}

/// <summary>Anteprima del testo della ricerca: l'immagine del campo con un testo d'esempio scrivibile (carattere, dimensione, colore e margini reali)
/// e, a campo vuoto, il segnaposto. Il testo d'esempio resta tra un aggiornamento e l'altro ma non viene salvato.</summary>
public sealed class SearchTextPreview : Border
{
    readonly Func<Skin?> _read;
    string _sample = "Esempio di testo";
    public SearchTextPreview(Func<Skin?> read)
    {
        _read = read; Margin = new Thickness(0, 4, 0, 8); HorizontalAlignment = HorizontalAlignment.Left;
        Reload();
    }

    public void Reload()
    {
        var s = _read();
        if (s == null || s.SearchFieldImage == null || s.SearchFieldSize.Width < 1 || s.SearchFieldSize.Height < 1) { Child = null; Visibility = Visibility.Collapsed; return; }
        Visibility = Visibility.Visible;
        var sd = s.Def.Search; double k = s.Scale; var fs = s.SearchFieldSize;
        double pl = sd.PaddingLeft * k;
        var bg = new Image { Source = s.SearchFieldImage, Width = fs.Width, Height = fs.Height, Stretch = Stretch.Fill, IsHitTestVisible = false };
        RenderOptions.SetBitmapScalingMode(bg, BitmapScalingMode.HighQuality);
        // stesso campo, stesso modello e stesso stile della barra (BarStyle): carattere, dimensione, colore, selezione, segnaposto
        var box = new TextBox { Text = _sample, Template = BarStyle.BareTextBoxTemplate(), Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(0), VerticalContentAlignment = VerticalAlignment.Center, MaxLength = 80, ToolTip = "Testo d'esempio: scrivi per provare (non viene salvato)." };
        var hint = new TextBlock { IsHitTestVisible = false };
        BarStyle.StyleSearch(s, box, hint);
        hint.Visibility = _sample.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        box.TextChanged += (_, _) => { _sample = box.Text; hint.Visibility = box.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed; };
        // la X di cancellazione nella sua posizione reale rispetto al campo (lo scarto tra le due posizioni è in px del corpo); può sporgere dal campo
        double cx = (sd.Clear.X - sd.Field.X) * s.BodyK, cy = (sd.Clear.Y - sd.Field.Y) * s.BodyK; Size cs = s.SearchClearSize;
        bool hasX = s.SearchClearImage != null && cs.Width >= 1 && cs.Height >= 1;
        double ox = hasX ? Math.Max(0, -cx) : 0, oy = hasX ? Math.Max(0, -cy) : 0;
        double cw = hasX ? Math.Max(fs.Width, cx + cs.Width) + ox : fs.Width, ch = hasX ? Math.Max(fs.Height, cy + cs.Height) + oy : fs.Height;
        var c = new Canvas { Width = cw, Height = ch };
        void Put(UIElement e, double x, double y) { Canvas.SetLeft(e, x + ox); Canvas.SetTop(e, y + oy); c.Children.Add(e); }
        Put(bg, 0, 0); Put(box, pl, 0); Put(hint, pl, 0);
        BarStyle.BarTextRendering(c);
        if (hasX)
        {
            var xi = new Image { Source = s.SearchClearImage, Width = cs.Width, Height = cs.Height, Stretch = Stretch.Fill, IsHitTestVisible = false };
            RenderOptions.SetBitmapScalingMode(xi, BitmapScalingMode.HighQuality);
            Put(xi, cx, cy);
        }
        var caption = new TextBlock { FontSize = 11, Margin = new Thickness(0, 4, 0, 0), Text = "Prova: scrivi nel campo per vedere carattere, dimensione, colore e margini del testo; vuoto mostra il segnaposto.", TextWrapping = TextWrapping.Wrap };
        Ui.Dim(caption);
        Child = new StackPanel { Children = { c, caption } };
    }
}

/// <summary>Anteprima di un launcher di file: il corpo vero (parte iniziale, tratto ripetuto, coda) con sotto cinque rettangoli piatti colorati al posto delle icone,
/// con le misure reali (margini, spazio dalla testa, altezza icona, margine attorno, spaziatura). Non interattiva; il riquadro evidenziato è tratteggiato.
/// In verticale e a sinistra si vede comunque il riquadro logico (da sinistra a destra).</summary>
public sealed class FilesPreview : Border
{
    readonly Func<Skin?> _read;
    const int DefaultCount = 5, MinCount = 1, MaxCount = 20;
    int _count = DefaultCount;   // solo stato dell'anteprima: non finisce nello skin.json
    readonly Border _host = new();
    readonly TextBlock _countText = new() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 8, 0), MinWidth = 90, TextAlignment = TextAlignment.Center };
    readonly Button _minus = new() { Content = "−", Width = 28, Margin = new Thickness(0, 0, 4, 0) }, _plus = new() { Content = "+", Width = 28 };

    /// <summary>Rimette il numero di rettangoli a 5 (cambiando skin o verso).</summary>
    public void ResetCount() { if (_count == DefaultCount) return; _count = DefaultCount; Reload(); }
    static readonly Color[] Palette = { Color.FromRgb(0xE5, 0x73, 0x73), Color.FromRgb(0x64, 0xB5, 0xF6), Color.FromRgb(0x81, 0xC7, 0x84), Color.FromRgb(0xFF, 0xB7, 0x4D), Color.FromRgb(0xBA, 0x68, 0xC8) };

    public FilesPreview(Func<Skin?> read)
    {
        _read = read; Margin = new Thickness(0, 4, 0, 8); HorizontalAlignment = HorizontalAlignment.Left;
        // barra dell'anteprima (non è un parametro della skin): numero di rettangoli da 1 a 20
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
        bar.Children.Add(new TextBlock { Text = "Anteprima:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0), FontWeight = FontWeights.SemiBold });
        bar.Children.Add(_minus); bar.Children.Add(_plus); bar.Children.Add(_countText);
        _minus.ToolTip = "Meno rettangoli (minimo 1). Vale solo per l'anteprima, non è salvato nella skin.";
        _plus.ToolTip = "Più rettangoli (massimo 20). Vale solo per l'anteprima, non è salvato nella skin.";
        _minus.Click += (_, _) => { if (_count > MinCount) { _count--; Reload(); } };
        _plus.Click += (_, _) => { if (_count < MaxCount) { _count++; Reload(); } };
        Child = new StackPanel { Children = { bar, _host } };
        ToolTip = "Anteprima di prova: non interattiva. Le icone sono rettangoli colorati; il riquadro tratteggiato è l'area dell'elemento (icona + margine).";
        Reload();
    }

    public void Reload()
    {
        var s = _read();
        if (s == null || s.BodyH <= 0) { _host.Child = null; Visibility = Visibility.Collapsed; return; }
        Visibility = Visibility.Visible;
        _countText.Text = _count + (_count == 1 ? " rettangolo" : " rettangoli");
        _minus.IsEnabled = _count > MinCount; _plus.IsEnabled = _count < MaxCount;
        var f = s.Def.Files; double pad = f.Padding;
        var (icon, tileW) = BarStyle.FileIcon(s, s.BandHeight);   // le stesse misure della barra (senza la riduzione scelta dall'utente per il launcher)
        double spacing = 2, bodyH = s.BodyH;
        double inL = s.InsetLeft + f.PaddingLeft * s.BodyK, inR = s.InsetRight;
        double w = Math.Max(s.CapLeft + s.CapRight, inL + _count * tileW + (_count - 1) * spacing + inR);
        var c = Previews.BodyCanvas(s, w);
        for (int i = 0; i < _count; i++)
        {
            double x = inL + i * (tileW + spacing), y = s.InsetTop + (s.BandHeight - (icon + 2 * pad)) / 2;
            var box = new Rectangle { Width = tileW, Height = icon + 2 * pad, Stroke = Brushes.White, StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 3, 3 }, Opacity = 0.7 };
            Canvas.SetLeft(box, x); Canvas.SetTop(box, y); c.Children.Add(box);
            var r = new Rectangle { Width = icon, Height = icon, Fill = new SolidColorBrush(Palette[i % Palette.Length]), RadiusX = 3, RadiusY = 3 };
            Canvas.SetLeft(r, x + pad); Canvas.SetTop(r, y + pad); c.Children.Add(r);
        }
        _host.Child = new ScrollViewer { Content = c, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, MaxWidth = 900 };
    }
}
#endif
