using System;

namespace Meowly.Services;

public sealed record ShortcutInfo(string Target, string Arguments, string WorkingDirectory);

/// <summary>Risolve i file .lnk tramite WScript.Shell (late binding, nessun riferimento COM).</summary>
public static class ShortcutService
{
    public static ShortcutInfo? Resolve(string lnkPath)
    {
        try
        {
            var t = Type.GetTypeFromProgID("WScript.Shell");
            if (t == null) return null;
            dynamic shell = Activator.CreateInstance(t)!;
            dynamic lnk = shell.CreateShortcut(lnkPath);
            return new ShortcutInfo((string)lnk.TargetPath ?? "", (string)lnk.Arguments ?? "", (string)lnk.WorkingDirectory ?? "");
        }
        catch { return null; }
    }
}
