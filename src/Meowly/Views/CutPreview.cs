#if EDITOR_BUILD
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Meowly.Views;

/// <summary>
/// Anteprima del corpo di una skin con le linee di taglio spostabili (scatti da 1 px dell'immagine), per l'editor dei parametri.
/// Il corpo si compone di: parte iniziale (capLeft), tratto ripetuto (tileFrom..tileTo) e coda (capRight, contata dal bordo destro).
/// "Collega": di solito la parte iniziale finisce dove comincia il tratto ripetuto, e la coda comincia dove questo finisce; allora bastano
/// DUE linee verdi (triangolino sopra). Scollegando compaiono quattro linee: verdi con triangolino sopra quelle del tratto ripetuto (tileFrom, tileTo),
/// oro (capLeft) e magenta (capRight) con triangolino sotto le altre due.
/// Zoom: "Adatta" (la larghezza disponibile), Ctrl+rotella, pulsanti − / + e 1:1; frecce per spostare la linea scelta (Maiusc = 10 px).
/// </summary>
public sealed class CutPreview : Border
{
    public readonly record struct Cuts(BitmapSource? Image, int CapLeft, int TileFrom, int TileTo, int CapRight);

    readonly Func<Cuts> _read;
    readonly Action<int, int, int, int> _changed;

    const double M = 14;   // margine sopra e sotto l'immagine: ci stanno le maniglie triangolari, fuori dal disegno
    readonly ScrollViewer _sv = new() { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Height = 270 + 2 * M };
    readonly Canvas _canvas = new();
    readonly Image _img = new() { Stretch = Stretch.Fill };
    readonly Rectangle _shCapL = new() { Fill = Br(0x40, 0xE0, 0x60, 0x30) }, _shTile = new() { Fill = Br(0x30, 0x30, 0xC0, 0x50) }, _shCapR = new() { Fill = Br(0x40, 0xE0, 0x60, 0x30) };
    readonly Polygon[] _tri = new Polygon[4];                    // maniglie: sopra per le linee verdi (tratto ripetuto), sotto per le altre due
    readonly Rectangle[] _bar = new Rectangle[4];                // la linea colorata di ciascun taglio
    readonly TextBlock _selText = new() { FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 0) };
    readonly Grid[] _lines = new Grid[4];                        // 0 capLeft, 1 tileFrom, 2 tileTo, 3 inizio coda (W - capRight)
    readonly Color[] _colors = { Colors.Gold, Colors.LimeGreen, Colors.LimeGreen, Colors.Magenta };   // collegati: le linee 0 e 2 sono verdi (vedi Green)
    // linea verde = taglio del tratto ripetuto (con i tagli collegati: le due linee visibili, 0 e 2); le altre due oro / magenta, triangolino sotto
    bool Green(int i) => _link.IsChecked == true ? i is 0 or 2 : i is 1 or 2;
    Color ColorOf(int i) => Green(i) ? Colors.LimeGreen : _colors[i];
    readonly string[] _names = { "capLeft", "tileFrom", "tileTo", "capRight" };
    readonly CheckBox _link = new() { Content = "Collega i tagli (2 linee)", IsChecked = true, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
    readonly TextBlock _info = new() { Margin = new Thickness(0, 4, 0, 0), FontSize = 11, TextWrapping = TextWrapping.Wrap };
    readonly TextBlock _zoomText = new() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0), MinWidth = 52 };

    int _w, _h;
    readonly int[] _v = new int[4]; // capLeft, tileFrom, tileTo, capRight (come nel json); la 4ª linea sta a _w - capRight
    double _z = 1; bool _fit = true;
    int _drag = -1, _sel = 0;
    bool _loading;

    static Brush Br(byte a, byte r, byte g, byte b) { var x = new SolidColorBrush(Color.FromArgb(a, r, g, b)); x.Freeze(); return x; }

    public CutPreview(Func<Cuts> read, Action<int, int, int, int> changed)
    {
        _read = read; _changed = changed;
        Padding = new Thickness(0, 8, 0, 0);
        Focusable = true;

        _canvas.Children.Add(_img);
        foreach (var r in new[] { _shCapL, _shTile, _shCapR }) { r.IsHitTestVisible = false; _canvas.Children.Add(r); }
        for (int i = 0; i < 4; i++)
        {
            int idx = i;
            var g = new Grid { Width = 15, Cursor = Cursors.SizeWE, Background = Brushes.Transparent, ToolTip = _names[i] };
            g.Children.Add(new Rectangle { Width = 4, Fill = Br(0x70, 0, 0, 0), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, M, 0, M) });
            var line = new Rectangle { Width = 2, Fill = new SolidColorBrush(_colors[i]), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, M, 0, M) };
            g.Children.Add(line); _bar[i] = line;
            // maniglia triangolare fuori dall'immagine (forma e posizione aggiornate in UpdateVisuals): in alto per le linee verdi, in basso per le altre
            bool top = Green(i);
            var tri = new Polygon
            {
                Points = top ? new PointCollection { new Point(0, 0), new Point(15, 0), new Point(7.5, M) } : new PointCollection { new Point(0, M), new Point(15, M), new Point(7.5, 0) },
                Fill = new SolidColorBrush(_colors[i]), Stroke = Br(0xC0, 0, 0, 0), StrokeThickness = 1, Height = M, Width = 15,
                VerticalAlignment = top ? VerticalAlignment.Top : VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center,
            };
            g.Children.Add(tri); _tri[i] = tri;
            g.MouseLeftButtonDown += (_, e) => { _drag = idx; _sel = idx; g.CaptureMouse(); Focus(); e.Handled = true; UpdateVisuals(); };
            g.MouseMove += (_, e) => { if (_drag == idx) Drag(e.GetPosition(_canvas).X); };
            g.MouseLeftButtonUp += (_, _) => { if (_drag == idx) { _drag = -1; g.ReleaseMouseCapture(); Commit(); } };
            _lines[i] = g; _canvas.Children.Add(g);
        }
        _sv.Content = _canvas;
        _sv.SizeChanged += (_, _) => { if (_fit) FitNow(); };
        _sv.PreviewMouseWheel += (_, e) =>
        {
            if ((Keyboard.Modifiers & ModifierKeys.Control) == 0)
            {   // senza Ctrl la rotella scorre la pagina: se qui non c'è niente da scorrere in verticale, la passa al pannello che contiene l'anteprima
                if (_sv.ScrollableHeight <= 0 && Parent is UIElement up)
                {
                    e.Handled = true;
                    up.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = UIElement.MouseWheelEvent, Source = this });
                }
                return;
            }
            ZoomBy(e.Delta > 0 ? 1.25 : 0.8, e.GetPosition(_sv).X, e.GetPosition(_canvas).X / _z);
            e.Handled = true;
        };
        PreviewKeyDown += (_, e) =>
        {
            int step = (Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) == (ModifierKeys.Control | ModifierKeys.Shift) ? 50 : (Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? 10 : 1, d = e.Key == Key.Left ? -step : e.Key == Key.Right ? step : 0;
            if (d == 0) return;
            Nudge(_sel, d); e.Handled = true;
        };
        _link.Click += (_, _) => { if (_link.IsChecked == true) MakeLinked(); UpdateVisuals(); Commit(); };

        var bar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
        bar.Children.Add(_link);
        bar.Children.Add(Small("−", () => ZoomBy(0.8, _sv.ViewportWidth / 2, (_sv.HorizontalOffset + _sv.ViewportWidth / 2) / _z)));
        bar.Children.Add(Small("+", () => ZoomBy(1.25, _sv.ViewportWidth / 2, (_sv.HorizontalOffset + _sv.ViewportWidth / 2) / _z)));
        bar.Children.Add(Small("1:1", () => { _fit = false; SetZoom(1, _sv.ViewportWidth / 2, (_sv.HorizontalOffset + _sv.ViewportWidth / 2) / _z); }, 40));
        bar.Children.Add(Small("Adatta", () => { _fit = true; FitNow(); }, 60));
        bar.Children.Add(_zoomText);
        var root = new StackPanel();
        root.Children.Add(bar); root.Children.Add(new Border { BorderBrush = Brushes.Gray, BorderThickness = new Thickness(1), Child = _sv });
        root.Children.Add(_selText);
        root.Children.Add(_info);
        Child = root;
        Reload();
    }

    static Button Small(string t, Action a, double w = 28)
    {
        var b = new Button { Content = t, Width = w, Margin = new Thickness(0, 0, 4, 0) };
        b.Click += (_, _) => a();
        return b;
    }

    // ------------------------------------------------------------ dati

    /// <summary>Rilegge immagine e valori correnti (dopo una modifica dai campi numerici, un cambio di skin o di verso).</summary>
    /// <summary>Rimette il fuoco della tastiera sull'anteprima (dopo che l'editor ha ricostruito la pagina).</summary>
    public void FocusAgain() => Dispatcher.BeginInvoke(new Action(() => Focus()), System.Windows.Threading.DispatcherPriority.Background);

    public void Reload()
    {
        var c = _read();
        _loading = true;
        if (c.Image == null) { _img.Source = null; _w = _h = 0; Visibility = Visibility.Collapsed; _loading = false; return; }
        Visibility = Visibility.Visible;
        _img.Source = c.Image; _w = c.Image.PixelWidth; _h = c.Image.PixelHeight;
        _v[0] = Math.Clamp(c.CapLeft, 1, _w - 2); _v[1] = Math.Clamp(c.TileFrom, 0, _w - 2);
        _v[2] = Math.Clamp(c.TileTo, _v[1] + 1, _w); _v[3] = Math.Clamp(c.CapRight, 1, _w - 2);
        // di solito i tagli sono collegati: parte iniziale = inizio del tratto, coda = dove finisce
        _link.IsChecked = _v[0] == _v[1] && _w - _v[3] == _v[2];
        _loading = false;
        if (_fit) FitNow(); else Layout();
    }

    void MakeLinked() { _v[1] = _v[0]; _v[3] = Math.Max(1, _w - _v[2]); }

    void Commit()
    {
        if (_loading || _w == 0) return;
        _changed(_v[0], _v[1], _v[2], _v[3]);
    }

    // ------------------------------------------------------------ spostamento delle linee

    double X(int line) => (line == 3 ? _w - _v[3] : _v[line]) * _z;

    void Drag(double canvasX)
    {
        if (_drag < 0 || _z <= 0) return;
        SetLine(_drag, (int)Math.Round(canvasX / _z));
    }

    void Nudge(int line, int d)
    {
        int cur = line == 3 ? _w - _v[3] : _v[line];
        SetLine(line, cur + d);
        Commit();
    }

    /// <summary>Sposta una linea (posizione in px dell'immagine, scatti da 1) rispettando l'ordine capLeft ≤ tileFrom &lt; tileTo ≤ inizio coda.</summary>
    void SetLine(int line, int x)
    {
        bool linked = _link.IsChecked == true;
        int endStart = _w - _v[3];
        switch (line)
        {
            case 0:
                x = Math.Clamp(x, 1, (linked ? _v[2] : _w) - 1);
                _v[0] = x; if (linked) _v[1] = x;
                break;
            case 1: _v[1] = Math.Clamp(x, 0, _v[2] - 1); break;
            case 2:
                x = Math.Clamp(x, (linked ? _v[0] : _v[1]) + 1, _w - 1);
                _v[2] = x; if (linked) _v[3] = _w - x;
                break;
            default: _v[3] = Math.Clamp(_w - x, 1, _w - 2); break;
        }
        _ = endStart;
        UpdateVisuals();
    }

    // ------------------------------------------------------------ zoom

    void FitNow()
    {
        if (_w == 0) return;
        double avail = Math.Max(50, _sv.ViewportWidth > 0 ? _sv.ViewportWidth : _sv.ActualWidth - 20);
        _z = avail / _w; Layout();
    }

    double MinZoom => _w == 0 ? 0.01 : Math.Max(50, _sv.ViewportWidth) / _w;

    void ZoomBy(double f, double viewportX, double imgX)
    {
        _fit = false;
        SetZoom(Math.Clamp(_z * f, MinZoom, 24), viewportX, imgX);
    }

    /// <summary>Imposta lo zoom tenendo fermo il punto dell'immagine <paramref name="imgX"/> sotto la posizione <paramref name="viewportX"/>.</summary>
    void SetZoom(double z, double viewportX, double imgX)
    {
        _z = Math.Max(z, MinZoom);
        Layout();
        _sv.UpdateLayout();
        _sv.ScrollToHorizontalOffset(Math.Max(0, imgX * _z - viewportX));
    }

    void Layout()
    {
        if (_w == 0) return;
        _img.Width = _w * _z; _img.Height = _h * _z;
        RenderOptions.SetBitmapScalingMode(_img, _z >= 2 ? BitmapScalingMode.NearestNeighbor : BitmapScalingMode.HighQuality);
        _canvas.Width = _w * _z; _canvas.Height = _h * _z + 2 * M;
        Canvas.SetLeft(_img, 0); Canvas.SetTop(_img, M);
        UpdateVisuals();
    }

    void UpdateVisuals()
    {
        if (_w == 0) return;
        bool linked = _link.IsChecked == true;
        double h = _h * _z;
        // zone: parte iniziale, tratto ripetuto, coda
        void Zone(Rectangle r, double x0, double x1) { Canvas.SetLeft(r, x0); Canvas.SetTop(r, M); r.Width = Math.Max(0, x1 - x0); r.Height = h; }
        Zone(_shCapL, 0, _v[0] * _z); Zone(_shTile, _v[1] * _z, _v[2] * _z); Zone(_shCapR, (_w - _v[3]) * _z, _w * _z);
        for (int i = 0; i < 4; i++)
        {
            bool visible = !linked || i == 0 || i == 2;
            _lines[i].Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            _lines[i].Height = h + 2 * M;
            Canvas.SetLeft(_lines[i], X(i) - 7.5); Canvas.SetTop(_lines[i], 0);
            _lines[i].Opacity = i == _sel ? 1 : 0.85;
            bool gr = Green(i);
            _bar[i].Fill = new SolidColorBrush(ColorOf(i)); _tri[i].Fill = new SolidColorBrush(ColorOf(i));
            _tri[i].Points = gr ? new PointCollection { new Point(0, 0), new Point(15, 0), new Point(7.5, M) } : new PointCollection { new Point(0, M), new Point(15, M), new Point(7.5, 0) };
            _tri[i].VerticalAlignment = gr ? VerticalAlignment.Top : VerticalAlignment.Bottom;
            _tri[i].Stroke = i == _sel ? Brushes.White : Br(0xC0, 0, 0, 0); _tri[i].StrokeThickness = i == _sel ? 2 : 1;
        }
        int selVal = _sel == 3 ? _v[3] : _v[_sel];
        _selText.Text = (Green(_sel) ? "▼ " : "▲ ") + _names[_sel] + " = " + selVal + " px" + (_sel == 3 ? " (dal bordo destro)" : "");
        _selText.Foreground = new SolidColorBrush(ColorOf(_sel));
        _zoomText.Text = _fit ? "adatta" : (_z * 100).ToString("0") + "%";
        _info.Text = $"Immagine {_w}×{_h} px · capLeft {_v[0]} · tile {_v[1]}–{_v[2]} · capRight {_v[3]} (la coda parte a {_w - _v[3]})"
                   + (linked ? "   —   verde = i due tagli" : "   —   verde = inizio e fine del tratto ripetuto (▼), oro = capLeft (▲), magenta = inizio coda (▲)");
        _info.SetResourceReference(TextBlock.ForegroundProperty, "ThemeSub");
    }
}
#endif
