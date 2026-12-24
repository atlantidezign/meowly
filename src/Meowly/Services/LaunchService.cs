using System;
using System.Diagnostics;
using System.IO;
using Meowly.Models;

namespace Meowly.Services;

public static class LaunchService
{
    /// <summary>Avvia l'elemento. Ritorna null se ok, altrimenti un messaggio d'errore.</summary>
    public static string? Launch(LauncherItemModel it)
    {
        try
        {
            var path = Environment.ExpandEnvironmentVariables(it.TargetPath ?? "");
            if (it.Kind == "separator") return null;
            if (string.IsNullOrWhiteSpace(path)) return "Percorso vuoto.";

            if (it.Kind == "folder" || Directory.Exists(path)) { OpenFolder(path); return null; }

            string file = path, args = it.Args ?? "", wd = it.WorkingDir ?? "";
            // un collegamento si lancia dalla shell (rispetta finestra ridotta a icona, amministratore del .lnk ecc.);
            // lo si risolve a mano solo se servono "come amministratore" o argomenti/cartella di lavoro propri
            bool resolveLnk = it.RunAsAdmin || !string.IsNullOrWhiteSpace(args) || !string.IsNullOrWhiteSpace(wd);
            if (path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) && resolveLnk)
            {
                var s = ShortcutService.Resolve(path);
                if (s != null && !string.IsNullOrEmpty(s.Target))
                {
                    if (Directory.Exists(s.Target)) { OpenFolder(s.Target); return null; }
                    file = s.Target;
                    if (string.IsNullOrWhiteSpace(args)) args = s.Arguments;
                    if (string.IsNullOrWhiteSpace(wd)) wd = s.WorkingDirectory;
                }
            }
            var psi = new ProcessStartInfo(file) { Arguments = args, UseShellExecute = true };
            if (it.RunAsAdmin) psi.Verb = "runas";
            wd = Environment.ExpandEnvironmentVariables(wd);
            if (file.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) { /* la shell usa la cartella di lavoro del collegamento */ }
            else if (!string.IsNullOrWhiteSpace(wd) && Directory.Exists(wd)) psi.WorkingDirectory = wd;
            else
            {
                var dir = Path.GetDirectoryName(file);
                if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir)) psi.WorkingDirectory = dir;
            }
            Process.Start(psi);
            return null;
        }
        catch (Exception ex) { return ex.Message; }
    }

    public static void OpenFolder(string path) =>
        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true });

    /// <summary>Apre Explorer con l'elemento selezionato.</summary>
    public static void RevealInExplorer(string path)
    {
        path = Environment.ExpandEnvironmentVariables(path);
        if (File.Exists(path) || Directory.Exists(path))
            Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{path}\"") { UseShellExecute = true });
    }

    /// <summary>true se il bersaglio esiste (o è un nome nudo risolvibile via PATH, es. "notepad.exe").
    /// Su dischi locali fissi il controllo è immediato; su percorsi di rete (UNC o unità mappate) e su dischi rimovibili/ottici
    /// non blocca mai: risponde con l'ultimo esito noto (all'inizio «esiste»), controlla in background e, a controllo finito,
    /// segnala <see cref="ExistenceChanged"/> se l'esito è cambiato.</summary>
    public static bool TargetExists(LauncherItemModel it)
    {
        var p = Environment.ExpandEnvironmentVariables(it.TargetPath ?? "");
        if (string.IsNullOrWhiteSpace(p)) return false;
        if (p.StartsWith("shell:", StringComparison.OrdinalIgnoreCase)) return true; // app UWP / cartelle shell
        if (IsSlowPath(p)) return SlowExists(p);
        return ExistsNow(p);
    }

    /// <summary>Segnalato (su un thread qualunque) quando un controllo in background cambia l'esito di un percorso lento.</summary>
    public static event Action? ExistenceChanged;

    /// <summary>Rende vecchi gli esiti dei percorsi lenti: il prossimo controllo li rifà in background (nel frattempo vale l'ultimo noto) (all'apertura della barra, alla chiusura delle Impostazioni).</summary>
    public static void InvalidateExistence() => System.Threading.Interlocked.Increment(ref _epoch);
    static int _epoch;

    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, (bool Exists, int Epoch)> SlowCache = new(StringComparer.OrdinalIgnoreCase);
    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, byte> Pending = new(StringComparer.OrdinalIgnoreCase);

    static bool ExistsNow(string p)
    {
        try
        {
            if (File.Exists(p) || Directory.Exists(p)) return true;
            if (p.IndexOfAny(new[] { '\\', '/', ':' }) < 0)
            {
                var pathVar = Environment.GetEnvironmentVariable("PATH") ?? "";
                foreach (var d in pathVar.Split(Path.PathSeparator))
                {
                    try { if (!string.IsNullOrWhiteSpace(d) && File.Exists(Path.Combine(d.Trim(), p))) return true; } catch { }
                }
            }
        }
        catch { }
        return false;
    }

    static bool IsSlowPath(string p)
    {
        try
        {
            if (p.StartsWith(@"\\", StringComparison.Ordinal)) return true; // UNC
            var root = Path.GetPathRoot(p);
            if (string.IsNullOrEmpty(root) || root.Length < 2 || root[1] != ':') return false;
            var t = new DriveInfo(root).DriveType;
            return t is DriveType.Network or DriveType.Removable or DriveType.CDRom or DriveType.Unknown or DriveType.NoRootDirectory;
        }
        catch { return false; }
    }

    static bool SlowExists(string p)
    {
        int epoch = _epoch;
        bool known = SlowCache.TryGetValue(p, out var e);
        if (known && e.Epoch == epoch) return e.Exists;
        bool last = known ? e.Exists : true; // senza esito noto si presume che esista
        if (Pending.TryAdd(p, 0))
            System.Threading.Tasks.Task.Run(() =>
            {
                bool now = ExistsNow(p);
                SlowCache[p] = (now, epoch);
                Pending.TryRemove(p, out _);
                if (now != last) ExistenceChanged?.Invoke();
            });
        return last;
    }

    /// <summary>Costruisce un elemento a partire da un percorso (file, .lnk o cartella).</summary>
    public static LauncherItemModel FromPath(string path)
    {
        bool isDir = Directory.Exists(path);
        var kind = isDir ? "folder" : path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) ? "shortcut" : "exe";
        var label = isDir ? (new DirectoryInfo(path).Name is { Length: > 0 } n ? n : path) : Path.GetFileNameWithoutExtension(path);
        return new LauncherItemModel { Kind = kind, Label = label, TargetPath = path };
    }
}
