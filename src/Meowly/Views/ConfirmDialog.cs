using System.Windows;
using System.Windows.Controls;
using Meowly.Services;

namespace Meowly.Views;

public sealed class ConfirmDialog : Window
{
    ConfirmDialog(string message, bool ask, Window? owner)
    {
        Title = "Meowly";
        Ui.Prepare(this, owner);
        MaxWidth = 460;
        var root = new StackPanel { Margin = new Thickness(20) };
        root.Children.Add(new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, MaxWidth = 420 });
        var ok = Ui.Btn(ask ? Loc.T("yes") : Loc.T("ok"), () => DialogResult = true); ok.IsDefault = true;
        if (ask) { var no = Ui.Btn(Loc.T("no"), () => DialogResult = false); no.IsCancel = true; root.Children.Add(Ui.ButtonBar(ok, no)); }
        else { ok.IsCancel = true; root.Children.Add(Ui.ButtonBar(ok)); }
        Content = root;
    }

    /// <summary>Dialogo a più scelte: ritorna l'indice del pulsante premuto, oppure -1 se annullato.</summary>
    public static int Choose(string message, string[] buttons, Window? owner = null)
    {
        var w = new Window { Title = "Meowly" };
        Ui.Prepare(w, owner);
        w.MaxWidth = 520;
        int result = -1;
        var root = new StackPanel { Margin = new Thickness(20) };
        root.Children.Add(new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, MaxWidth = 460 });
        var bar = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
        for (int i = 0; i < buttons.Length; i++)
        {
            int idx = i;
            var b = Ui.Btn(buttons[i], () => { result = idx; w.Close(); }, 90);
            if (i == 0) b.IsDefault = true;
            bar.Children.Add(b);
        }
        var cancel = Ui.Btn(Loc.T("cancel"), () => w.Close(), 90); cancel.IsCancel = true; cancel.Margin = new Thickness(0);
        bar.Children.Add(cancel);
        root.Children.Add(bar);
        w.Content = root;
        w.ShowDialog();
        return result;
    }

    /// <summary>"Sei sicuro?" - ritorna true se l'utente conferma.</summary>
    public static bool Ask(string message, Window? owner = null) => new ConfirmDialog(message, true, owner).ShowDialog() == true;

    public static void Info(string message, Window? owner = null) => new ConfirmDialog(message, false, owner).ShowDialog();
}
