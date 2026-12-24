using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Meowly.Models;

namespace Meowly.Services;

/// <summary>
/// Estrae icone ad alta risoluzione (fino a 256px) da .exe, .lnk e cartelle tramite IShellItemImageFactory.
/// Le icone vengono salvate come PNG in %LOCALAPPDATA%\Meowly\iconcache e tenute anche in memoria.
/// </summary>
public static class IconExtractorService
{
    const int Size = 128;
    static readonly Dictionary<string, ImageSource> Mem = new();
    static ImageSource? _fallback;

    static string CacheDir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Meowly", "iconcache");

    /// <summary>Icone di ripiego: una per i file (Assets/fallback_file.png) e una per le cartelle (Assets/fallback_folder.png).</summary>
    public static ImageSource FallbackFile => _fallback ??= Imaging.FromResource("Assets/fallback_file.png");
    static ImageSource? _fallbackFolder;
    public static ImageSource FallbackFolder => _fallbackFolder ??= Imaging.FromResource("Assets/fallback_folder.png");

    public static void ClearMemory() => Mem.Clear();

    public static ImageSource GetIcon(LauncherItemModel it)
    {
        var path = Environment.ExpandEnvironmentVariables(it.TargetPath ?? "");
        string key = it.IconSource == "custom" && !string.IsNullOrWhiteSpace(it.CustomIconPath)
            ? "c|" + it.CustomIconPath : "a|" + path;
        if (Mem.TryGetValue(key, out var hit)) return hit;

        ImageSource? img = null;
        try
        {
            if (it.IconSource == "custom" && !string.IsNullOrWhiteSpace(it.CustomIconPath) && File.Exists(it.CustomIconPath))
            {
                var ext = Path.GetExtension(it.CustomIconPath).ToLowerInvariant();
                img = ext is ".exe" or ".dll" or ".lnk" ? ShellIcon(it.CustomIconPath) : Imaging.FromFile(it.CustomIconPath);
            }
            img ??= ShellIcon(ResolveForShell(path));
        }
        catch { }
        img ??= it.Kind is "folder" or "contents" || Directory.Exists(path) ? FallbackFolder : FallbackFile;
        Mem[key] = img;
        return img;
    }

    /// <summary>Un nome nudo (notepad.exe) viene cercato nel PATH per ottenere l'icona vera.</summary>
    static string ResolveForShell(string p)
    {
        if (string.IsNullOrWhiteSpace(p) || File.Exists(p) || Directory.Exists(p)) return p;
        if (p.IndexOfAny(new[] { '\\', '/', ':' }) < 0)
            foreach (var d in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
            {
                try { var c = Path.Combine(d.Trim(), p); if (File.Exists(c)) return c; } catch { }
            }
        return p;
    }

    static ImageSource? ShellIcon(string path)
    {
        if (!File.Exists(path) && !Directory.Exists(path) && !path.StartsWith("shell:", StringComparison.OrdinalIgnoreCase)) return null;
        string cacheFile = CachePath(path);
        if (File.Exists(cacheFile))
        {
            try { return Imaging.FromFile(cacheFile); } catch { }
        }
        var bmp = ExtractShell(path);
        if (bmp == null) return null;
        try
        {
            Directory.CreateDirectory(CacheDir);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(bmp));
            using var fs = File.Create(cacheFile);
            enc.Save(fs);
        }
        catch { }
        return bmp;
    }

    static string CachePath(string path)
    {
        long stamp = 0;
        if (!path.StartsWith("shell:", StringComparison.OrdinalIgnoreCase)) try { stamp = (Directory.Exists(path) ? Directory.GetLastWriteTimeUtc(path) : File.GetLastWriteTimeUtc(path)).Ticks; } catch { }
        var hash = SHA1.HashData(Encoding.UTF8.GetBytes(path.ToLowerInvariant() + "|" + stamp + "|" + Size));
        return Path.Combine(CacheDir, Convert.ToHexString(hash) + ".png");
    }

    static BitmapSource? ExtractShell(string path)
    {
        IntPtr hbm = IntPtr.Zero;
        try
        {
            var iid = typeof(IShellItemImageFactory).GUID;
            SHCreateItemFromParsingName(path, IntPtr.Zero, ref iid, out var factory);
            int hr = factory.GetImage(new SIZE { cx = Size, cy = Size }, 0x4 /*ICONONLY*/ | 0x1 /*BIGGERSIZEOK*/, out hbm);
            if (hr != 0 || hbm == IntPtr.Zero) return null;
            var src = Imaging.FromHBitmapAlpha(hbm);
            return src;
        }
        catch { return null; }
        finally { if (hbm != IntPtr.Zero) DeleteObject(hbm); }
    }

    [StructLayout(LayoutKind.Sequential)] struct SIZE { public int cx, cy; }

    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItemImageFactory
    {
        [PreserveSig] int GetImage(SIZE size, int flags, out IntPtr phbm);
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    static extern void SHCreateItemFromParsingName(string path, IntPtr pbc, ref Guid riid, out IShellItemImageFactory factory);

    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
}
