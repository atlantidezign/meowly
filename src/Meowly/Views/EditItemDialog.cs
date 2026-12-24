using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Meowly.Models;
using Meowly.Services;

namespace Meowly.Views;

public sealed class EditItemDialog : Window
{
    readonly TextBox _label = new() { Width = 340 }, _target = new() { Width = 340 }, _args = new() { Width = 340 },
        _wd = new() { Width = 340 }, _icon = new() { Width = 340 };
    readonly CheckBox _admin = new() { Content = Loc.T("item.admin"), Margin = new Thickness(130, 4, 0, 4) };
    readonly TextBox _exExt = new() { Width = 340 }, _exNames = new() { Width = 340 };
    readonly CheckBox _showHidden = new() { Content = Loc.T("item.showHidden"), Margin = new Thickness(130, 4, 0, 4) };
    readonly ComboBox _sort = new() { Width = 200, ItemsSource = new[] { Loc.T("item.sortName"), Loc.T("item.sortDate"), Loc.T("item.sortType") } };
    readonly ComboBox _iconSrc = new() { Width = 200, ItemsSource = new[] { Loc.T("item.iconAuto"), Loc.T("item.iconCustom") } };

    EditItemDialog(LauncherItemModel it, Window? owner)
    {
        Title = Loc.T("item.title");
        Ui.Prepare(this, owner);
        _label.Text = it.Label; _target.Text = it.TargetPath; _args.Text = it.Args; _wd.Text = it.WorkingDir;
        _icon.Text = it.CustomIconPath ?? ""; _admin.IsChecked = it.RunAsAdmin; _iconSrc.SelectedIndex = it.IconSource == "custom" ? 1 : 0;

        _exExt.Text = it.ExcludeExt; _exNames.Text = it.ExcludeNames; _showHidden.IsChecked = it.ShowHidden;
        _sort.SelectedIndex = it.Sort == "date" ? 1 : it.Sort == "type" ? 2 : 0;
        var root = new StackPanel { Margin = new Thickness(20) };
        root.Children.Add(Ui.Row(Loc.T("item.name"), _label, 130));
        root.Children.Add(Ui.Row(Loc.T("item.target"), WithBrowse(_target, BrowseTarget), 130));
        root.Children.Add(Ui.Row(Loc.T("item.args"), _args, 130));
        root.Children.Add(Ui.Row(Loc.T("item.wd"), WithBrowse(_wd, BrowseFolder), 130));
        root.Children.Add(_admin);
        root.Children.Add(Ui.Row(Loc.T("item.icon"), _iconSrc, 130));
        root.Children.Add(Ui.Row(Loc.T("item.iconFile"), WithBrowse(_icon, BrowseIcon), 130));
        if (it.Kind == "contents")
        {   // filtri e ordinamento: solo per le cartelle di cui si mostra il contenuto
            root.Children.Add(Ui.Row(Loc.T("item.exclExt"), _exExt, 130));
            root.Children.Add(Ui.Row(Loc.T("item.exclNames"), _exNames, 130));
            root.Children.Add(_showHidden);
            root.Children.Add(Ui.Row(Loc.T("item.sort"), _sort, 130));
        }

        var ok = Ui.Btn(Loc.T("save"), () =>
        {
            if (string.IsNullOrWhiteSpace(_target.Text)) { ConfirmDialog.Info(Loc.T("item.needTarget"), this); return; }
            var p = _target.Text.Trim().Trim('"');
            it.TargetPath = p;
            it.Kind = Directory.Exists(Environment.ExpandEnvironmentVariables(p)) ? (it.Kind == "contents" ? "contents" : "folder")
                : p.EndsWith(".lnk", System.StringComparison.OrdinalIgnoreCase) ? "shortcut" : "exe";
            it.Label = string.IsNullOrWhiteSpace(_label.Text) ? Path.GetFileNameWithoutExtension(p) : _label.Text.Trim();
            it.RunAsAdmin = _admin.IsChecked == true; it.Args = _args.Text; it.WorkingDir = _wd.Text.Trim();
            it.IconSource = _iconSrc.SelectedIndex == 1 ? "custom" : "auto";
            it.ExcludeExt = _exExt.Text.Trim(); it.ExcludeNames = _exNames.Text.Trim(); it.ShowHidden = _showHidden.IsChecked == true;
            it.Sort = _sort.SelectedIndex == 1 ? "date" : _sort.SelectedIndex == 2 ? "type" : "name";
            it.CustomIconPath = string.IsNullOrWhiteSpace(_icon.Text) ? null : _icon.Text.Trim();
            DialogResult = true;
        });
        ok.IsDefault = true;
        var cancel = Ui.Btn(Loc.T("cancel"), () => DialogResult = false); cancel.IsCancel = true;
        root.Children.Add(Ui.ButtonBar(ok, cancel));
        Content = root;
    }

    static StackPanel WithBrowse(TextBox tb, System.Action<TextBox> browse)
    {
        var p = new StackPanel { Orientation = Orientation.Horizontal };
        p.Children.Add(tb);
        var b = new Button { Content = "…", Width = 28, Margin = new Thickness(4, 0, 0, 0) };
        b.Click += (_, _) => browse(tb);
        p.Children.Add(b);
        return p;
    }

    void BrowseTarget(TextBox tb)
    {
        var d = new Microsoft.Win32.OpenFileDialog { DereferenceLinks = false, Filter = Loc.T("item.allFilter") };
        if (d.ShowDialog(this) == true) tb.Text = d.FileName;
    }

    void BrowseFolder(TextBox tb)
    {
        var d = new Microsoft.Win32.OpenFolderDialog();
        if (d.ShowDialog(this) == true) tb.Text = d.FolderName;
    }

    void BrowseIcon(TextBox tb)
    {
        var d = new Microsoft.Win32.OpenFileDialog { Filter = Loc.T("item.iconFilter") };
        if (d.ShowDialog(this) == true) { tb.Text = d.FileName; _iconSrc.SelectedIndex = 1; }
    }

    /// <summary>Modifica l'elemento in place. Ritorna true se salvato.</summary>
    public static bool Edit(LauncherItemModel it, Window? owner)
    {
        var copy = it.Clone();
        if (new EditItemDialog(copy, owner).ShowDialog() != true) return false;
        it.CopyFrom(copy);
        return true;
    }

    /// <summary>Mostra il dialogo per un nuovo elemento.</summary>
    public static bool Create(LauncherItemModel it, Window? owner) => Edit(it, owner);
}
