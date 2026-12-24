using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Meowly.Services;

namespace Meowly.Views;

/// <summary>
/// Il manuale utente: a sinistra l'indice (titoli del documento), a destra il testo. Il markdown è incorporato nell'exe
/// (<see cref="ManualService"/>) e disegnato da <see cref="MarkdownRenderer"/>. Una sola finestra alla volta.
/// </summary>
public sealed class ManualWindow : Window
{
    static ManualWindow? _inst;

    readonly ListBox _toc = new() { BorderThickness = new Thickness(0) };
    readonly FlowDocumentScrollViewer _view = new() { IsToolBarVisible = false, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, BorderThickness = new Thickness(0) };
    readonly Border _notice = new() { Padding = new Thickness(14, 8, 14, 8), BorderThickness = new Thickness(0, 0, 0, 1), Visibility = Visibility.Collapsed };
    readonly TextBlock _noticeText = new() { TextWrapping = TextWrapping.Wrap };
    readonly TextBlock _tocTitle = new() { FontWeight = FontWeights.SemiBold, Margin = new Thickness(14, 12, 14, 6) };
    MarkdownRenderer.Result? _res;
    bool _quiet;

    public static void ShowFor(Window? owner, AppController app)
    {
        if (_inst == null)
        {
            _inst = new ManualWindow(owner, app);
            _inst.Closed += (_, _) => _inst = null;
            _inst.Show();
        }
        else
        {
            _inst.Reload();
            if (_inst.WindowState == WindowState.Minimized) _inst.WindowState = WindowState.Normal;
        }
        _inst.Activate();
    }

    /// <summary>Cambio lingua con il manuale aperto: lo rilegge nella nuova lingua.</summary>
    public static void RefreshIfOpen() => _inst?.Reload();

    ManualWindow(Window? owner, AppController app)
    {
        Ui.Themed(this);
        Width = 1020; Height = 720; MinWidth = 620; MinHeight = 400;
        ShowInTaskbar = false;
        if (owner is { IsVisible: true }) { Owner = owner; WindowStartupLocation = WindowStartupLocation.CenterOwner; }
        else { Topmost = true; WindowStartupLocation = WindowStartupLocation.CenterScreen; }

        _view.SetResourceReference(Control.BackgroundProperty, "ThemeWindowBg");
        _view.SetResourceReference(Control.ForegroundProperty, "ThemeText");
        _notice.SetResourceReference(Border.BackgroundProperty, "ThemePanel");
        _notice.SetResourceReference(Border.BorderBrushProperty, "ThemeBorder");
        _notice.Child = _noticeText;

        var left = new DockPanel { MinWidth = 160 };
        DockPanel.SetDock(_tocTitle, Dock.Top);
        left.Children.Add(_tocTitle);
        left.Children.Add(_toc);
        _toc.SelectionChanged += (_, _) =>
        {
            if (_quiet || _toc.SelectedItem is not ListBoxItem { Tag: TocEntry e }) return;
            JumpTo(e.Heading);
        };

        var right = new DockPanel();
        DockPanel.SetDock(_notice, Dock.Top);
        right.Children.Add(_notice);
        right.Children.Add(_view);

        var grid = new Grid();
        var c0 = new ColumnDefinition { Width = new GridLength(250), MinWidth = 160 };
        grid.ColumnDefinitions.Add(c0);
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Auto) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 300 });
        var split = Ui.Splitter();
        Grid.SetColumn(split, 1); Grid.SetColumn(right, 2);
        grid.Children.Add(left); grid.Children.Add(split); grid.Children.Add(right);
        Ui.RememberWidth(c0, app, "manualToc");
        Content = grid;

        Reload();
    }

    sealed record TocEntry(MarkdownRenderer.Heading Heading)
    {
        public override string ToString() => Heading.Text;
    }

    void Reload()
    {
        Title = Loc.T("man.title");
        _tocTitle.Text = Loc.T("man.contents");
        _toc.Items.Clear();
        _res = null;
        var m = ManualService.Load();
        if (m == null)
        {
            _view.Document = new FlowDocument(new Paragraph(new Run(Loc.T("man.missing")))) { PagePadding = new Thickness(26) };
            _notice.Visibility = Visibility.Collapsed;
            return;
        }
        _res = MarkdownRenderer.Render(m.Value.Text, OnLink);
        _view.Document = _res.Document;
        _notice.Visibility = m.Value.Translated ? Visibility.Collapsed : Visibility.Visible;
        _noticeText.Text = Loc.T("man.fallback");
        _noticeText.SetResourceReference(TextBlock.ForegroundProperty, "ThemeText");

        foreach (var h in _res.Headings)
        {
            if (h.Level > 3) continue;
            var tb = new TextBlock { Text = h.Text, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = h.Text,
                Margin = new Thickness(Math.Max(0, h.Level - 1) * 14, 1, 0, 1), FontWeight = h.Level <= 2 ? FontWeights.SemiBold : FontWeights.Normal };
            _toc.Items.Add(new ListBoxItem { Content = tb, Tag = new TocEntry(h) });
        }
    }

    void OnLink(string url)
    {
        if (url.StartsWith("#"))
        {
            if (_res != null && _res.BySlug.TryGetValue(url[1..].ToLowerInvariant(), out var h)) JumpTo(h);
            return;
        }
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
    }

    /// <summary>Porta il titolo in cima alla vista: prima in fondo, poi «porta in vista» (un titolo sopra la vista si allinea in alto).</summary>
    void JumpTo(MarkdownRenderer.Heading h)
    {
        _view.ApplyTemplate();
        var sv = FindScroll(_view);
        sv?.ScrollToEnd();
        _view.UpdateLayout();
        h.Block.BringIntoView();
    }

    static ScrollViewer? FindScroll(DependencyObject d)
    {
        for (int i = 0, n = VisualTreeHelper.GetChildrenCount(d); i < n; i++)
        {
            var c = VisualTreeHelper.GetChild(d, i);
            if (c is ScrollViewer sv) return sv;
            var r = FindScroll(c);
            if (r != null) return r;
        }
        return null;
    }
}
