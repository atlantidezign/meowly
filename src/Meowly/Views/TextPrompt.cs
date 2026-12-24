using System.Windows;
using System.Windows.Controls;
using Meowly.Services;

namespace Meowly.Views;

/// <summary>Piccolo dialogo "inserisci un nome" (gruppi, launcher).</summary>
public sealed class TextPrompt : Window
{
    readonly TextBox _box = new() { Width = 260 };

    TextPrompt(Window? owner, string title, string label, string initial, bool allowEmpty)
    {
        Title = title;
        Ui.Prepare(this, owner);
        _box.Text = initial;
        var root = new StackPanel { Margin = new Thickness(20) };
        root.Children.Add(Ui.Row(label, _box, 130));
        var ok = Ui.Btn(Loc.T("save"), () => { if (allowEmpty || !string.IsNullOrWhiteSpace(_box.Text)) DialogResult = true; });
        ok.IsDefault = true;
        var cancel = Ui.Btn(Loc.T("cancel"), () => DialogResult = false); cancel.IsCancel = true;
        root.Children.Add(Ui.ButtonBar(ok, cancel));
        Content = root;
        Loaded += (_, _) => { _box.Focus(); _box.SelectAll(); };
    }

    /// <summary>Ritorna il testo inserito, o null se annullato.</summary>
    public static string? Ask(Window? owner, string title, string label, string initial, bool allowEmpty = false)
    {
        var d = new TextPrompt(owner, title, label, initial, allowEmpty);
        return d.ShowDialog() == true ? d._box.Text.Trim() : null;
    }
}
