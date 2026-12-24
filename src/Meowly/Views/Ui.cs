using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Meowly.Models;
using WF = System.Windows.Forms;

namespace Meowly.Views;

/// <summary>Piccoli costruttori di controlli per dialoghi e impostazioni.</summary>
public static class Ui
{
    /// <summary>Sfondo e testo dalle risorse del tema (si aggiornano al cambio di tema).</summary>
    public static void Themed(Window w)
    {
        w.SetResourceReference(Control.BackgroundProperty, "ThemeWindowBg");
        w.SetResourceReference(Control.ForegroundProperty, "ThemeText");
        w.Icon ??= AppIcon;   // stessa icona (Assets/icon.png) per tutte le finestre: barra delle applicazioni, Alt+Tab
    }

    static System.Windows.Media.ImageSource? _appIcon;
    public static System.Windows.Media.ImageSource AppIcon => _appIcon ??= System.Windows.Media.Imaging.BitmapFrame.Create(new Uri("pack://application:,,,/Assets/icon.png", UriKind.Absolute));

    /// <summary>Voce di una combo di scelta skin: nome + miniatura della testa (null se la skin non si carica).</summary>
    public sealed record SkinItem(string Name, ImageSource? Icon);

    /// <summary>Riempie una combo con le skin <paramref name="ids"/>: prima del nome una piccola miniatura della testa. L'ordine (e quindi SelectedIndex) resta quello di <paramref name="ids"/>.</summary>
    public static void FillSkinCombo(ComboBox box, string[] ids)
    {
        var items = ids.Select(id =>
        {
            ImageSource? icon = null;
            try { icon = Services.SkinService.Get(id).Head; } catch { }
            return new SkinItem(Services.SkinService.ListName(id), icon);
        }).ToList();
        var img = new FrameworkElementFactory(typeof(Image));
        img.SetBinding(Image.SourceProperty, new System.Windows.Data.Binding(nameof(SkinItem.Icon)));
        img.SetValue(FrameworkElement.WidthProperty, 22.0);
        img.SetValue(FrameworkElement.HeightProperty, 22.0);
        img.SetValue(Image.StretchProperty, Stretch.Uniform);
        img.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 8, 0));
        img.SetValue(RenderOptions.BitmapScalingModeProperty, BitmapScalingMode.HighQuality);
        var txt = new FrameworkElementFactory(typeof(TextBlock));
        txt.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding(nameof(SkinItem.Name)));
        txt.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        var row = new FrameworkElementFactory(typeof(StackPanel));
        row.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
        row.AppendChild(img); row.AppendChild(txt);
        box.ItemTemplate = new DataTemplate { VisualTree = row };
        box.ItemsSource = items;
    }

    /// <summary>Riempie una combo di filtro con «Tutte» (indice 0) e le categorie <paramref name="cats"/>; seleziona <paramref name="selected"/> (vuoto o sconosciuta = «Tutte»).
    /// Il valore scelto si legge con <see cref="CategoryOf"/>.</summary>
    public static void FillCategoryCombo(ComboBox box, string[] cats, string selected)
    {
        box.ItemsSource = new[] { Services.Loc.T("cat.all") }.Concat(cats).ToList();
        int i = Array.FindIndex(cats, c => c.Equals(selected, StringComparison.OrdinalIgnoreCase));
        box.SelectedIndex = i + 1;   // -1 + 1 = 0 = «Tutte»
    }

    /// <summary>La categoria scelta in una combo riempita con <see cref="FillCategoryCombo"/>; stringa vuota per «Tutte».</summary>
    public static string CategoryOf(ComboBox box) => box.SelectedIndex > 0 ? box.SelectedItem as string ?? "" : "";

    /// <summary>Editor di tag per le categorie di una skin: le etichette con la X per toglierle e un campo (con i suggerimenti delle categorie esistenti) per aggiungerne.</summary>
    public sealed class TagEditor : StackPanel
    {
        readonly WrapPanel _chips = new();
        readonly ComboBox _box = new() { IsEditable = true, Width = 150, Margin = new Thickness(0, 0, 6, 0) };
        readonly Button _add;
        readonly StackPanel _inputRow = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
        System.Collections.Generic.List<string> _tags = new();
        public event Action<System.Collections.Generic.List<string>>? Changed;

        public TagEditor()
        {
            _add = new Button { Content = "+", MinWidth = 28, Padding = new Thickness(6, 2, 6, 2), ToolTip = Services.Loc.T("cat.add") };
            _add.Click += (_, _) => Commit();
            _box.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter) { Commit(); e.Handled = true; } };
            _inputRow.Children.Add(_box); _inputRow.Children.Add(_add);
            Children.Add(_chips); Children.Add(_inputRow);
        }

        /// <summary>Mostra <paramref name="tags"/>; <paramref name="suggestions"/> riempie il menu del campo; con <paramref name="readOnly"/> non si può cambiare nulla.</summary>
        public void Set(System.Collections.Generic.IEnumerable<string> tags, System.Collections.Generic.IEnumerable<string> suggestions, bool readOnly)
        {
            _tags = Services.SkinService.NormCategories(tags);
            _box.ItemsSource = suggestions.ToList();
            _box.Text = "";
            _inputRow.Visibility = readOnly ? Visibility.Collapsed : Visibility.Visible;
            Rebuild(readOnly);
        }

        void Rebuild(bool readOnly)
        {
            _chips.Children.Clear();
            if (_tags.Count == 0) _chips.Children.Add(Dim(new TextBlock { Text = Services.Loc.T("cat.none"), FontSize = 11, VerticalAlignment = VerticalAlignment.Center }));
            foreach (var t in _tags)
            {
                var row = new StackPanel { Orientation = Orientation.Horizontal };
                row.Children.Add(new TextBlock { Text = t, VerticalAlignment = VerticalAlignment.Center });
                if (!readOnly)
                {
                    var x = new TextBlock { Text = "×", Margin = new Thickness(6, 0, 0, 0), Cursor = System.Windows.Input.Cursors.Hand, VerticalAlignment = VerticalAlignment.Center, ToolTip = Services.Loc.T("cat.remove") };
                    x.SetResourceReference(TextBlock.ForegroundProperty, "ThemeSub");
                    var tag = t;
                    x.MouseLeftButtonUp += (_, _) => { _tags.RemoveAll(c => c.Equals(tag, StringComparison.OrdinalIgnoreCase)); Rebuild(false); Changed?.Invoke(_tags.ToList()); };
                    row.Children.Add(x);
                }
                var chip = new Border { Child = row, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(8, 2, 8, 2), Margin = new Thickness(0, 0, 6, 4) };
                chip.SetResourceReference(Border.BorderBrushProperty, "ThemeSub");
                _chips.Children.Add(chip);
            }
        }

        void Commit()
        {
            var n = Services.SkinService.NormCategory(_box.Text);
            _box.Text = "";
            if (n.Length == 0) return;
            if (_tags.Any(c => c.Equals(n, StringComparison.OrdinalIgnoreCase))) return;
            if (_tags.Count >= Services.SkinService.MaxCategories) return;
            _tags.Add(n); Rebuild(false); Changed?.Invoke(_tags.ToList());
        }
    }

    /// <summary>Divisore tra due colonne, visibile con i colori del tema (sottile, semitrasparente).</summary>
    public static GridSplitter Splitter()
    {
        var g = new GridSplitter
        {
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Stretch,
            ResizeBehavior = GridResizeBehavior.PreviousAndNext, Cursor = System.Windows.Input.Cursors.SizeWE,
            Margin = new Thickness(1, 0, 1, 0), ToolTip = "Trascina per ridimensionare",
        };
        StyleSplitter(g, _cfg);
        Splitters.Add(new WeakReference<GridSplitter>(g));
        return g;
    }

    static GeneralConfig? _cfg;
    static readonly System.Collections.Generic.List<WeakReference<GridSplitter>> Splitters = new();

    static void StyleSplitter(GridSplitter g, GeneralConfig? c)
    {
        bool vis = c?.DividerVisible ?? true;
        g.Width = Math.Clamp(c?.DividerThickness ?? 5, 2, 12);
        if (!vis) { g.Opacity = 1; g.Background = Brushes.Transparent; return; }   // spento: invisibile ma ancora trascinabile
        g.Opacity = Math.Clamp(c?.DividerAlpha ?? 0.35, 0.05, 1);
        if (c != null && ColorHelper.TryParse(c.DividerColor, out _)) g.Background = ColorHelper.Solid(c.DividerColor, Colors.Gray);
        else g.SetResourceReference(Control.BackgroundProperty, "ThemeSub");
    }

    /// <summary>Riapplica l'aspetto dei divisori (visibilità, larghezza, opacità, colore) a tutti quelli aperti.</summary>
    public static void RestyleDividers(GeneralConfig c)
    {
        _cfg = c;
        Splitters.RemoveAll(w => !w.TryGetTarget(out _));
        foreach (var w in Splitters) if (w.TryGetTarget(out var g)) StyleSplitter(g, c);
    }

    /// <summary>La colonna ricorda la sua larghezza (config) tra un'apertura e l'altra: la rimette all'avvio e la salva quando cambia.</summary>
    public static void RememberWidth(ColumnDefinition col, AppController app, string key)
    {
        _cfg = app.Config.General;
        var d = app.Config.General.PanelWidths ??= new();
        if (d.TryGetValue(key, out var w) && w >= Math.Max(40, col.MinWidth) && w < 4000) col.Width = new GridLength(w);
        System.ComponentModel.DependencyPropertyDescriptor.FromProperty(ColumnDefinition.WidthProperty, typeof(ColumnDefinition))
            .AddValueChanged(col, (_, _) =>
            {
                if (!col.Width.IsAbsolute) return;
                d[key] = col.Width.Value; app.ConfigService.RequestSave();
            });
    }

    /// <summary>Testo secondario (grigio del tema).</summary>
    public static TextBlock Dim(TextBlock t) { t.SetResourceReference(TextBlock.ForegroundProperty, "ThemeSub"); return t; }

    /// <summary>Le nostre finestre sono topmost: i dialoghi senza owner visibile lo devono essere a loro volta.</summary>
    public static void Prepare(Window w, Window? owner)
    {
        Themed(w);
        w.ShowInTaskbar = false;
        w.ResizeMode = ResizeMode.NoResize;
        w.SizeToContent = SizeToContent.WidthAndHeight;
        if (owner is { IsVisible: true }) { w.Owner = owner; w.WindowStartupLocation = WindowStartupLocation.CenterOwner; }
        else { w.Topmost = true; w.WindowStartupLocation = WindowStartupLocation.CenterScreen; }
    }

    public static TextBlock Label(string text, double width = 0) =>
        new() { Text = text, VerticalAlignment = VerticalAlignment.Center, Width = width > 0 ? width : double.NaN, TextWrapping = TextWrapping.Wrap };

    public static Button Btn(string text, Action onClick, double minWidth = 80)
    {
        var b = new Button { Content = text, MinWidth = minWidth, Padding = new Thickness(12, 4, 12, 4), Margin = new Thickness(0, 0, 8, 4) };   // spazio sotto: i pulsanti impilati non si toccano
        b.Click += (_, _) => onClick();
        return b;
    }

    public static StackPanel Row(string label, UIElement ctl, double labelWidth = 190)
    {
        var p = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 3, 0, 3) };
        p.Children.Add(Label(label, labelWidth)); p.Children.Add(ctl);
        return p;
    }

    public static CheckBox Check(string text, bool value, Action<bool> set)
    {
        var c = new CheckBox { Content = text, IsChecked = value, Margin = new Thickness(0, 4, 0, 4) };
        c.Click += (_, _) => set(c.IsChecked == true);
        return c;
    }

    public static StackPanel SliderRow(string label, double min, double max, double value, Action<double> set, double step = 1, string fmt = "0.##")
    {
        var s = new Slider { Minimum = min, Maximum = max, Value = value, Width = 220, TickFrequency = step, IsSnapToTickEnabled = step >= 1, VerticalAlignment = VerticalAlignment.Center };
        var v = new TextBlock { Text = value.ToString(fmt), Width = 48, Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        s.ValueChanged += (_, e) => { v.Text = e.NewValue.ToString(fmt); set(e.NewValue); };
        var p = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 2) };
        p.Children.Add(Label(label, 190)); p.Children.Add(s); p.Children.Add(v);
        return p;
    }

    public static StackPanel ComboRow(string label, string[] items, string value, Action<string> set, bool editable = false, double width = 220)
    {
        var c = new ComboBox { ItemsSource = items, Width = width, IsEditable = editable };
        c.Text = value;
        if (editable) c.LostFocus += (_, _) => { if (!string.IsNullOrWhiteSpace(c.Text)) set(c.Text); };
        c.SelectionChanged += (_, _) => { if (c.SelectedItem is string s) set(s); };
        return Row(label, c);
    }

    /// <summary>Campo colore: anteprima cliccabile (selettore di sistema) + codice esadecimale.</summary>
    public static StackPanel ColorRow(string label, string value, Action<string> set)
    {
        var swatch = new Border { Width = 28, Height = 22, BorderBrush = Brushes.Gray, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(3), Cursor = System.Windows.Input.Cursors.Hand };
        var tb = new TextBox { Text = value, Width = 90, Margin = new Thickness(8, 0, 0, 0), VerticalContentAlignment = VerticalAlignment.Center };
        void Paint() => swatch.Background = ColorHelper.Solid(tb.Text, Colors.Transparent);
        Paint();
        tb.TextChanged += (_, _) => { if (ColorHelper.TryParse(tb.Text, out _)) { Paint(); set(tb.Text.Trim()); } };
        swatch.MouseLeftButtonUp += (_, _) =>
        {
            var cur = ColorHelper.Parse(tb.Text, Colors.Black);
            using var dlg = new WF.ColorDialog { Color = System.Drawing.Color.FromArgb(cur.R, cur.G, cur.B), FullOpen = true };
            if (dlg.ShowDialog() == WF.DialogResult.OK) tb.Text = $"#{dlg.Color.R:x2}{dlg.Color.G:x2}{dlg.Color.B:x2}";
        };
        var p = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 3, 0, 3) };
        p.Children.Add(Label(label, 190)); p.Children.Add(swatch); p.Children.Add(tb);
        return p;
    }

    public static TextBlock Header(string text) =>
        new() { Text = text, FontWeight = FontWeights.SemiBold, FontSize = 14, Margin = new Thickness(0, 12, 0, 4) };

    public static StackPanel ButtonBar(params Button[] buttons)
    {
        var p = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
        foreach (var b in buttons) p.Children.Add(b);
        return p;
    }
}
