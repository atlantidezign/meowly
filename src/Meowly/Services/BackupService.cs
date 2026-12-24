using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Meowly.Services;

/// <summary>
/// Backup e ripristino in un solo file .zip: <c>manifest.json</c>, <c>config.json</c> (launcher, elementi, preferenze)
/// e <c>themes/&lt;id&gt;/</c> (skin.json + png dei temi importati). I temi ripristinati vanno in %AppData%\Meowly\themes e si ricaricano a ogni avvio.
/// </summary>
public static class BackupService
{
    const long MaxEntry = 40L * 1024 * 1024;
    static readonly Regex IdRx = new("^[A-Za-z0-9_-]{1,64}$", RegexOptions.Compiled);

    static void Put(ZipArchive zip, string name, byte[] data)
    {
        var e = zip.CreateEntry(name, CompressionLevel.Fastest);
        using var s = e.Open(); s.Write(data, 0, data.Length);
    }

    /// <summary>Crea il backup. Ritorna null se ok, altrimenti il messaggio d'errore.</summary>
    public static string? Create(ConfigService cfg, string path, out int themes)
    {
        themes = 0;
        try
        {
            cfg.Save();
            var tmp = path + ".tmp";
            int n = 0;
            using (var fs = new FileStream(tmp, FileMode.Create))
            using (var zip = new ZipArchive(fs, ZipArchiveMode.Create))
            {
                var manifest = JsonSerializer.Serialize(new { app = "Meowly", format = 1, created = DateTime.Now.ToString("s") });
                Put(zip, "manifest.json", Encoding.UTF8.GetBytes(manifest));
                Put(zip, "config.json", Encoding.UTF8.GetBytes(cfg.Serialize()));
                n = SkinService.WriteThemes(zip);
            }
            File.Move(tmp, path, true);
            themes = n;
            return null;
        }
        catch (Exception ex) { return ex.Message; }
    }

    /// <summary>Ripristina un backup (sostituisce configurazione e temi). Ritorna null se ok, altrimenti il messaggio d'errore.</summary>
    public static string? Restore(ConfigService cfg, string path, out int themes)
    {
        themes = 0;
        try
        {
            string? text = null;
            var found = new Dictionary<string, Dictionary<string, byte[]>>(StringComparer.OrdinalIgnoreCase);
            using (var zip = ZipFile.OpenRead(path))
            {
                foreach (var e in zip.Entries)
                {
                    if (e.Length > MaxEntry) continue;
                    var parts = e.FullName.Replace('\\', '/').Split('/');
                    if (parts.Length == 1 && e.Name.Equals("config.json", StringComparison.OrdinalIgnoreCase)) text = Read(e);
                    else if (parts.Length == 3 && parts[0].Equals("themes", StringComparison.OrdinalIgnoreCase) && IdRx.IsMatch(parts[1])
                             && (parts[2].Equals("skin.json", StringComparison.OrdinalIgnoreCase) || parts[2].EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                             && parts[2] == Path.GetFileName(parts[2]))
                    {
                        if (!found.TryGetValue(parts[1], out var d)) found[parts[1]] = d = new(StringComparer.OrdinalIgnoreCase);
                        using var s = e.Open(); using var ms = new MemoryStream(); s.CopyTo(ms); d[parts[2]] = ms.ToArray();
                    }
                }
            }
            if (text == null) return "Nel file non c'è config.json: non è un backup di Meowly / config.json is missing: not a Meowly backup.";
            var err = cfg.Check(text); if (err != null) return err;

            // temi: prima i file, poi la registrazione, poi la configurazione (che può nominarli)
            foreach (var (id, files) in found)
            {
                if (!files.ContainsKey("skin.json")) continue;
                var dir = Path.Combine(SkinService.UserThemesDir, id);
                Directory.CreateDirectory(SkinService.UserThemesDir);
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
                Directory.CreateDirectory(dir);
                foreach (var f in files) File.WriteAllBytes(Path.Combine(dir, f.Key), f.Value);
                if (SkinService.RegisterUserTheme(id)) themes++;
                else try { Directory.Delete(dir, true); } catch { }
            }
            return cfg.ApplyBackup(text);
        }
        catch (Exception ex) { return ex.Message; }
    }

    static string Read(ZipArchiveEntry e)
    {
        using var s = e.Open(); using var r = new StreamReader(s, Encoding.UTF8);
        return r.ReadToEnd();
    }
}
