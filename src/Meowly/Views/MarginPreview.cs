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
/// Anteprima del corpo con i quattro margini del contenuto (<c>body.content</c>) come linee spostabili, per la scheda «Margini» dell'editor.
/// Due linee verticali (verso la testa = left, verso la coda = right, contato dal bordo destro) con il triangolino ai lati opposti (alto / basso)
/// e due orizzontali (sopra = top, sotto = bottom, contato dal bordo basso) con il triangolino a sinistra / a destra. Scatti da 1 px dell'immagine;
/// l'area libera per le icone è tratteggiata. Frecce per spostare la linea scelta (Maiusc = 10 px), Ctrl+rotella cambia lo zoom.
/// </summary>
public sealed class MarginPreview : Border
{
    public readonly record struct Margins(BitmapSource? Image, int Left, int Right, int Top, int Bottom);

    /// <summary>Immagine extra mostrata nella sua posizione reale rispetto all'immagine principale (per il campo di ricerca: la X di cancellazione). Posizione e misure in pixel dell'immagine principale.</summary>
    public readonly record struct Overlay(BitmapSource? Image, double Dx, double Dy, double W, double H);

    readonly Func<Margins> _read;
    readonly Func<Overlay>? _readOverlay;
    readonly Image _ovl = new() { Stretch = Stretch.Fill, IsHitTestVisible = false };
    Overlay _ov;
    double _offX, _offY;   // spazio in più a sinistra / sopra quando l'immagine extra sporge
    readonly Action<int, int, int, int> _changed;

    const double M = 16;   // bordo attorno all'immagine: ci stanno le maniglie triangolari, fuori dal disegno
    readonly ScrollViewer _sv = new() { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = 330 };
    readonly Canvas _canvas = new();
    readonly Image _img = new() { Stretch = Stretch.Fill };
    readonly Rectangle _free = new() { Stroke = Brushes.White, StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 4, 3 }, Fill = Br(0x28, 0x40, 0xC0, 0x50), IsHitTestVisible = false };
    readonly Grid[] _lines = new Grid[4];   // 0 left, 1 right, 2 top, 3 bottom
    readonly Rectangle[] _bars = new Rectangle[4];
    readonly Polygon[] _tri = new Polygon[4];
    readonly string[] _names = { "content.left (verso la testa)", "content.right (verso la coda)", "content.top (sopra)", "content.bottom (sotto)" };
    readonly bool _vOnly;   // solo le due linee verticali (margini del testo di ricerca: in alto e in basso il testo è centrato nel campo)
    readonly Color[] _colors = { Colors.Gold, Colors.Magenta, Colors.LimeGreen, Colors.DeepSkyBlue };
    readonly TextBlock _selText = new() { FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 0) };
    readonly TextBlock _info = new() { Margin = new Thickness(0, 2, 0, 0), FontSize = 11, TextWrapping = TextWrapping.Wrap };
    readonly TextBlock _zoomText = new() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0), MinWidth = 52 };

    int _w, _h;
    readonly int[] _v = new int[4];   // left, right, top, bottom (come nel json)
    double _z = 1; bool _fit = true;
    int _drag = -1, _sel = 0;
    bool _loading;

    static Brush Br(byte a, byte r, byte g, byte b) { var x = new SolidColorBrush(Color.FromArgb(a, r, g, b)); x.Freeze(); return x; }

    public MarginPreview(Func<Margins> read, Action<int, int, int, int> changed, string[]? names = null, bool vOnly = false, Func<Overlay>? overlay = null)
    {
        _read = read; _changed = changed; _vOnly = vOnly; _readOverlay = overlay;
        if (names != null) _names = names;
        Padding = new Thickness(0, 8, 0, 0);
        Focusable = true;
        _canvas.Children.Add(_img);
        _canvas.Children.Add(_free);
        _canvas.Children.Add(_ovl);
        for (int i = 0; i < 4; i++)
        {
            int idx = i; bool vertical = i < 2;
            var g = new Grid { Cursor = vertical ? Cursors.SizeWE : Cursors.SizeNS, Background = Brushes.Transparent, ToolTip = _names[i] };
            if (vertical) g.Width = 15; else g.Height = 15;
            var shadow = new Rectangle { Fill = Br(0x70, 0, 0, 0) };
            var bar = new Rectangle { Fill = new SolidColorBrush(_colors[i]) };
            if (vertical) { shadow.Width = 4; bar.Width = 2; shadow.Margin = bar.Margin = new Thickness(0, M, 0, M); shadow.HorizontalAlignment = bar.HorizontalAlignment = HorizontalAlignment.Center; }
            else { shadow.Height = 4; bar.Height = 2; shadow.Margin = bar.Margin = new Thickness(M, 0, M, 0); shadow.VerticalAlignment = bar.VerticalAlignment = VerticalAlignment.Center; }
            g.Children.Add(shadow); g.Children.Add(bar); _bars[i] = bar;
            // triangolini ai lati opposti: left in alto, right in basso; top a sinistra, bottom a destra
            var tri = new Polygon { Fill = new SolidColorBrush(_colors[i]), Stroke = Br(0xC0, 0, 0, 0), StrokeThickness = 1 };
            switch (i)
            {
                case 0: tri.Points = new PointCollection { new(0, 0), new(15, 0), new(7.5, M) }; tri.Width = 15; tri.Height = M; tri.VerticalAlignment = VerticalAlignment.Top; tri.HorizontalAlignment = HorizontalAlignment.Center; break;
                case 1: tri.Points = new PointCollection { new(0, M), new(15, M), new(7.5, 0) }; tri.Width = 15; tri.Height = M; tri.VerticalAlignment = VerticalAlignment.Bottom; tri.HorizontalAlignment = HorizontalAlignment.Center; break;
                case 2: tri.Points = new PointCollection { new(0, 0), new(0, 15), new(M, 7.5) }; tri.Width = M; tri.Height = 15; tri.HorizontalAlignment = HorizontalAlignment.Left; tri.VerticalAlignment = VerticalAlignment.Center; break;
                default: tri.Points = new PointCollection { new(M, 0), new(M, 15), new(0, 7.5) }; tri.Width = M; tri.Height = 15; tri.HorizontalAlignment = HorizontalAlignment.Right; tri.VerticalAlignment = VerticalAlignment.Center; break;
            }
            g.Children.Add(tri); _tri[i] = tri;
            g.MouseLeftButtonDown += (_, e) => { _drag = idx; _sel = idx; g.CaptureMouse(); Focus(); e.Handled = true; UpdateVisuals(); };
            g.MouseMove += (_, e) => { if (_drag == idx) { var p = e.GetPosition(_canvas); SetLine(idx, (int)Math.Round(idx < 2 ? (p.X - M - _offX) / _z : (p.Y - M - _offY) / _z, MidpointRounding.AwayFromZero)); } };
            g.MouseLeftButtonUp += (_, _) => { if (_drag == idx) { _drag = -1; g.ReleaseMouseCapture(); Commit(); } };
            _lines[i] = g; _canvas.Children.Add(g);
        }
        _sv.Content = _canvas;
        _sv.SizeChanged += (_, _) => { if (_fit) FitNow(); };
        _sv.PreviewMouseWheel += (_, e) =>
        {
            if ((Keyboard.Modifiers & ModifierKeys.Control) == 0)
            {   // senza Ctrl la rotella scorre la pagina
                if (_sv.ScrollableHeight <= 0 && Parent is UIElement up)
                {
                    e.Handled = true;
                    up.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = UIElement.MouseWheelEvent, Source = this });
                }
                return;
            }
            _fit = false; _z = Math.Clamp(_z * (e.Delta > 0 ? 1.25 : 0.8), MinZoom, 24); Layout(); e.Handled = true;
        };
        PreviewKeyDown += (_, e) =>
        {
            int step = (Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? 10 : 1;
            int d = e.Key switch { Key.Left or Key.Up => -step, Key.Right or Key.Down => step, _ => 0 };
            if (_vOnly && e.Key is Key.Up or Key.Down) return;
            if (d == 0) return;
            // sinistra/su e destra/giù spostano la linea nel senso dello schermo; per right e bottom (contati dal bordo opposto) il valore va nel verso contrario
            int pos = _sel switch { 0 => _v[0], 1 => _w - _v[1], 2 => _v[2], _ => _h - _v[3] };
            SetLine(_sel, pos + d);
            Commit(); e.Handled = true;
        };

        var tools = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
        tools.Children.Add(Small("−", () => { _fit = false; _z = Math.Clamp(_z * 0.8, MinZoom, 24); Layout(); }));
        tools.Children.Add(Small("+", () => { _fit = false; _z = Math.Clamp(_z * 1.25, MinZoom, 24); Layout(); }));
        tools.Children.Add(Small("1:1", () => { _fit = false; _z = Math.Max(1, MinZoom); Layout(); }, 40));
        tools.Children.Add(Small("Adatta", () => { _fit = true; FitNow(); }, 60));
        tools.Children.Add(_zoomText);
        var root = new StackPanel();
        root.Children.Add(tools); root.Children.Add(new Border { BorderBrush = Brushes.Gray, BorderThickness = new Thickness(1), Child = _sv });
        root.Children.Add(_selText); root.Children.Add(_info);
        Child = root;
        Reload();
    }

    static Button Small(string t, Action a, double w = 28)
    {
        var b = new Button { Content = t, Width = w, Margin = new Thickness(0, 0, 4, 0) };
        b.Click += (_, _) => a();
        return b;
    }

    public void FocusAgain() => Dispatcher.BeginInvoke(new Action(() => Focus()), System.Windows.Threading.DispatcherPriority.Background);

    /// <summary>Rilegge immagine e margini correnti (dopo una modifica dai campi, un cambio di skin o di verso).</summary>
    public void Reload()
    {
        var c = _read();
        _loading = true;
        if (c.Image == null) { _img.Source = null; _w = _h = 0; Visibility = Visibility.Collapsed; _loading = false; return; }
        Visibility = Visibility.Visible;
        _img.Source = c.Image; _w = c.Image.PixelWidth; _h = c.Image.PixelHeight;
        _v[0] = Math.Clamp(c.Left, 0, _w - 1); _v[1] = Math.Clamp(c.Right, 0, _w - 1 - _v[0]);
        _v[2] = Math.Clamp(c.Top, 0, _h - 1); _v[3] = Math.Clamp(c.Bottom, 0, _h - 1 - _v[2]);
        _ov = _readOverlay?.Invoke() ?? default;
        _loading = false;
        if (_fit) FitNow(); else Layout();
    }

    void Commit() { if (!_loading && _w != 0) _changed(_v[0], _v[1], _v[2], _v[3]); }

    /// <summary>Sposta una linea: x è la posizione sullo schermo in px dell'immagine (per right e bottom il valore salvato è la distanza dal bordo opposto).</summary>
    void SetLine(int line, int x)
    {
        switch (line)
        {
            case 0: _v[0] = Math.Clamp(x, 0, _w - 1 - _v[1]); break;
            case 1: _v[1] = Math.Clamp(_w - x, 0, _w - 1 - _v[0]); break;
            case 2: _v[2] = Math.Clamp(x, 0, _h - 1 - _v[3]); break;
            default: _v[3] = Math.Clamp(_h - x, 0, _h - 1 - _v[2]); break;
        }
        UpdateVisuals();
    }

    double MinZoom => _w == 0 ? 0.01 : 0.05;

    void FitNow()
    {
        if (_w == 0) return;
        double avail = Math.Max(50, _sv.ViewportWidth > 0 ? _sv.ViewportWidth : _sv.ActualWidth - 20);
        _z = Math.Max((avail - 2 * M) / _w, 0.01); Layout();
    }

    void Layout()
    {
        if (_w == 0) return;
        _img.Width = _w * _z; _img.Height = _h * _z;
        RenderOptions.SetBitmapScalingMode(_img, _z >= 2 ? BitmapScalingMode.NearestNeighbor : BitmapScalingMode.HighQuality);
        bool hasOv = _ov.Image != null && _ov.W > 0 && _ov.H > 0;
        _offX = hasOv ? Math.Max(0, -_ov.Dx * _z) : 0; _offY = hasOv ? Math.Max(0, -_ov.Dy * _z) : 0;
        double extW = hasOv ? Math.Max(_w, _ov.Dx + _ov.W) * _z + _offX : _w * _z, extH = hasOv ? Math.Max(_h, _ov.Dy + _ov.H) * _z + _offY : _h * _z;
        _canvas.Width = extW + 2 * M; _canvas.Height = extH + 2 * M;
        Canvas.SetLeft(_img, M + _offX); Canvas.SetTop(_img, M + _offY);
        _ovl.Visibility = hasOv ? Visibility.Visible : Visibility.Collapsed;
        if (hasOv)
        {
            _ovl.Source = _ov.Image; _ovl.Width = _ov.W * _z; _ovl.Height = _ov.H * _z;
            Canvas.SetLeft(_ovl, M + _offX + _ov.Dx * _z); Canvas.SetTop(_ovl, M + _offY + _ov.Dy * _z);
        }
        UpdateVisuals();
    }

    void UpdateVisuals()
    {
        if (_w == 0) return;
        double w = _w * _z, h = _h * _z;
        if (_vOnly) { _v[2] = 0; _v[3] = 0; }
        double xl = _v[0] * _z, xr = (_w - _v[1]) * _z, yt = _v[2] * _z, yb = (_h - _v[3]) * _z;
        Canvas.SetLeft(_free, M + _offX + xl); Canvas.SetTop(_free, M + _offY + yt); _free.Width = Math.Max(0, xr - xl); _free.Height = Math.Max(0, yb - yt);
        // verticali: da cima a fondo con le maniglie fuori; orizzontali: da sinistra a destra
        for (int i = 0; i < 4; i++)
        {
            var g = _lines[i];
            g.Visibility = _vOnly && i >= 2 ? Visibility.Collapsed : Visibility.Visible;
            if (i < 2) { g.Height = h + 2 * M; Canvas.SetLeft(g, M + _offX + (i == 0 ? xl : xr) - 7.5); Canvas.SetTop(g, _offY); }
            else { g.Width = w + 2 * M; Canvas.SetTop(g, M + _offY + (i == 2 ? yt : yb) - 7.5); Canvas.SetLeft(g, _offX); }
            g.Opacity = i == _sel ? 1 : 0.85;
            _tri[i].Stroke = i == _sel ? Brushes.White : Br(0xC0, 0, 0, 0); _tri[i].StrokeThickness = i == _sel ? 2 : 1;
        }
        _selText.Text = _names[_sel] + " = " + _v[_sel] + " px" + (_sel is 1 or 3 ? " (dal bordo opposto)" : "");
        _selText.Foreground = new SolidColorBrush(_colors[_sel]);
        _zoomText.Text = _fit ? "adatta" : (_z * 100).ToString("0") + "%";
        _info.Text = $"Immagine {_w}×{_h} px · left {_v[0]} · right {_v[1]} · top {_v[2]} · bottom {_v[3]} · area libera per le icone {Math.Max(0, _w - _v[0] - _v[1])}×{Math.Max(0, _h - _v[2] - _v[3])} px (tratteggiata)";
        if (_vOnly) _info.Text = $"Campo {_w}×{_h} px · margine sinistro {_v[0]} · margine destro (per la X) {_v[1]} · spazio per il testo {Math.Max(0, _w - _v[0] - _v[1])} px (tratteggiato); in alto e in basso il testo è centrato.";
        _info.SetResourceReference(TextBlock.ForegroundProperty, "ThemeSub");
    }
}
#endif
