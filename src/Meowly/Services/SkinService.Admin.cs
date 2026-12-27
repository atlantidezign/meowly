#if EDITOR_BUILD
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Meowly.Services;

/// <summary>I dati «anagrafici» di una skin che lo Skin browser mostra e cambia: cartella (id), nome, categorie, realistic.</summary>
public sealed class SkinMeta
{
    public string Id = "";
    public string Name = "";
    public List<string> Categories = new();
    public bool Realistic;
    /// <summary>Annotazione «completa/pubblicabile» (<c>"complete": true</c>).</summary>
    public bool Complete;
    /// <summary>Skin di prova (<c>"test": true</c>).</summary>
    public bool Test;
}

/// <summary>Esito di <see cref="SkinService.ApplyMeta"/>: l'id (nuovo se la cartella è stata rinominata), l'errore (null = ok), se serve ricompilare.</summary>
public sealed class SkinApplyResult
{
    public string Id = "";
    public string? Error;
    public bool Renamed;
    /// <summary>La cartella di una skin incorporata è stata rinominata sul disco: l'exe contiene ancora il nome vecchio finché non si ricompila.</summary>
    public bool NeedsRebuild;
    public bool Ok => Error == null;
}

/// <summary>Gestione delle skin per lo Skin browser: lettura/scrittura di nome, categorie, realistic e rinomina della cartella (anche delle incorporate, se si lavora dal repository).</summary>
public static partial class SkinService
{
    // Una skin incorporata ha, dentro l'exe, il nome di cartella di quando è stato compilato (id «binario»). Se la si rinomina sul disco
    // l'app continua a usare il nome nuovo come id e traduce in quello vecchio solo per leggere le risorse compilate (finché non si ricompila).
    static readonly Dictionary<string, string> ToCurrent = new(StringComparer.OrdinalIgnoreCase);   // id binario -> id attuale
    static readonly Dictionary<string, string> ToBinary = new(StringComparer.OrdinalIgnoreCase);    // id attuale -> id binario

    static string[] BuiltInIds() => (_available ??= Discover()).Select(b => ToCurrent.TryGetValue(b, out var c) ? c : b).ToArray();
    static string BinaryId(string id) => ToBinary.TryGetValue(id, out var b) ? b : id;

    public const int MaxFolderLength = 40;
    static readonly HashSet<string> ReservedNames = new(StringComparer.OrdinalIgnoreCase)
        { "con", "prn", "aux", "nul", "com1", "com2", "com3", "com4", "com5", "com6", "com7", "com8", "com9", "lpt1", "lpt2", "lpt3", "lpt4", "lpt5", "lpt6", "lpt7", "lpt8", "lpt9" };

    /// <summary>La cartella «assets/skin» del repository, se l'exe gira dentro il repository di sviluppo (accanto c'è Meowly.sln); altrimenti null.</summary>
    public static string? DevSkinsRoot()
    {
        try
        {
            var d = new DirectoryInfo(AppContext.BaseDirectory);
            for (int i = 0; i < 9 && d != null; i++, d = d.Parent)
            {
                var p = Path.Combine(d.FullName, "assets", "skin");
                if (Directory.Exists(p) && File.Exists(Path.Combine(d.FullName, "Meowly.sln"))) return p;
            }
        }
        catch { }
        return null;
    }

    /// <summary>Perché la skin non si può modificare adesso (testo già nella lingua dell'interfaccia), oppure null se si può.</summary>
    public static string? WhyReadOnly(string id)
    {
        if (Views.SkinEditorWindow.IsOpenOn(id)) return Loc.T("sb.ro.editor");
        if (Runtime.ContainsKey(id)) return IsUserTheme(id) ? null : Loc.T("sb.ro.zip");
        return FindDevSkinFile(id) == null ? Loc.T("sb.ro.builtin") : null;
    }

    /// <summary>La cartella della skin si può rinominare (tutte tranne la predefinita).</summary>
    public static bool CanRename(string id) => !IsDefault(id);

    /// <summary>Il json della skin com'è adesso su disco/in memoria (chiavi minuscole).</summary>
    static JsonObject RawForMeta(string id)
    {
        try { return Lower(Overrides.TryGetValue(id, out var ov) && Views.SkinEditorWindow.IsOpenOn(id) ? ov : ReadEmbedded(id)); }
        catch { return new JsonObject(); }
    }

    /// <summary>Nome, categorie e realistic di una skin, letti dal suo skin.json.</summary>
    public static SkinMeta MetaOf(string id)
    {
        var j = RawForMeta(id);
        var m = new SkinMeta { Id = id };
        m.Name = (j["name"] as JsonValue)?.ToString().Trim() ?? "";
        if (j["categories"] is JsonArray a)
            m.Categories = NormCategories(a.Select(n => n is JsonValue v && v.TryGetValue<string>(out var s) ? s : null));
        m.Test = j["test"] is JsonValue tv && tv.TryGetValue<bool>(out var tb) && tb;
        m.Complete = j["complete"] is JsonValue cv && cv.TryGetValue<bool>(out var cb) && cb;
        m.Realistic = j["realistic"] is JsonValue rv && rv.TryGetValue<bool>(out var b) && b;
        return m;
    }

    /// <summary>La skin è «realistic» (<c>"realistic": true</c> nello skin.json).</summary>
    public static bool IsRealistic(string id) => MetaOf(id).Realistic;

    /// <summary>Scrive «realistic» nel json togliendo le varianti con altre maiuscole.</summary>
    public static void SetRealistic(JsonObject o, bool value)
    {
        SetInPlace(o, "realistic", JsonValue.Create(value));
    }

    /// <summary>Cambia il valore di una chiave (senza badare alle maiuscole) lasciandola dov'è; se manca la aggiunge in fondo.</summary>
    static void SetInPlace(JsonObject o, string key, JsonNode? value)
    {
        string? found = null;
        foreach (var kv in o.ToArray())
        {
            if (!kv.Key.Equals(key, StringComparison.OrdinalIgnoreCase)) continue;
            if (found == null) found = kv.Key; else o.Remove(kv.Key);   // doppioni con altre maiuscole: se ne tiene uno
        }
        o[found ?? key] = value;
    }

    /// <summary>Scrive «complete» nel json (sul posto se c'è già).</summary>
    public static void SetComplete(JsonObject o, bool value) => SetInPlace(o, "complete", JsonValue.Create(value));

    static void SetMetaIn(JsonObject o, string name, IEnumerable<string?> cats, bool realistic, bool complete)
    {
        SetInPlace(o, "name", JsonValue.Create(name));
        var l = NormCategories(cats);
        if (l.Count == 0) { foreach (var kv in o.ToArray()) if (kv.Key.Equals("categories", StringComparison.OrdinalIgnoreCase)) o.Remove(kv.Key); }
        else
        {
            var arr = new JsonArray();
            foreach (var c in l) arr.Add(JsonValue.Create(c));
            SetInPlace(o, "categories", arr);
        }
        SetInPlace(o, "realistic", JsonValue.Create(realistic));
        SetInPlace(o, "complete", JsonValue.Create(complete));
    }

    // ---- controlli (messaggi nella lingua dell'interfaccia) ----

    /// <summary>La cartella scritta in forma normale: minuscola, senza spazi ai lati.</summary>
    public static string NormFolder(string? f) => (f ?? "").Trim().ToLowerInvariant();

    /// <summary>Controlla un nome di cartella (id) nuovo per la skin <paramref name="exceptId"/>. Ritorna l'errore o null.</summary>
    public static string? CheckFolder(string? folder, string exceptId)
    {
        var f = NormFolder(folder);
        if (f.Length == 0) return Loc.T("sb.err.folderEmpty");
        if (f.Equals(exceptId, StringComparison.OrdinalIgnoreCase)) return null;   // invariata: non si ricontrolla
        if (f.Length > MaxFolderLength) return Loc.T("sb.err.folderLong", f.Length, MaxFolderLength);
        if (f.Any(c => !((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '-' || c == '_')) || f[0] == '-' || f[0] == '_')
            return Loc.T("sb.err.folderChars");
        if (ReservedNames.Contains(f)) return Loc.T("sb.err.folderReserved", f);
        if (IsDefault(exceptId)) return Loc.T("sb.err.folderDefault");
        if (Available.Any(a => a.Equals(f, StringComparison.OrdinalIgnoreCase))) return Loc.T("sb.err.folderUsed", f);
        try
        {
            var root = DevSkinsRoot();
            if (root != null && Directory.Exists(Path.Combine(root, f))) return Loc.T("sb.err.folderDisk", f);
            if (Directory.Exists(Path.Combine(UserThemesDir, f))) return Loc.T("sb.err.folderDisk", f);
        }
        catch { }
        return null;
    }

    /// <summary>Come <see cref="CheckName"/> ma con il messaggio nella lingua dell'interfaccia.</summary>
    public static string? CheckNameLoc(string? name, string exceptId)
    {
        var n = (name ?? "").Trim();
        if (n.Length == 0) return Loc.T("sb.err.nameEmpty");
        if (n.Length > MaxNameLength) return Loc.T("sb.err.nameLong", n.Length, MaxNameLength);
        if (NameInUse(n, exceptId)) return Loc.T("sb.err.nameUsed", n);
        return null;
    }

    // ---- scrittura ----

    static string FormatLike(string original, JsonObject o)
    {
        var s = o.ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
        bool crlf = original.Contains("\r\n");
        s = s.Replace("\r\n", "\n");
        if (original.EndsWith("\n")) s += "\n";
        return crlf ? s.Replace("\n", "\r\n") : s;
    }

    static void WriteMetaFile(string path, string name, IEnumerable<string?> cats, bool realistic, bool complete)
        => ModifyFile(path, o => SetMetaIn(o, name, cats, realistic, complete));

    /// <summary>Riscrive un skin.json su disco applicando <paramref name="change"/> al suo json (ordine delle chiavi, fine riga e BOM restano).</summary>
    static void ModifyFile(string path, Action<JsonObject> change)
    {
        var bytes = File.ReadAllBytes(path);
        bool bom = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF;
        var text = Encoding.UTF8.GetString(bytes, bom ? 3 : 0, bytes.Length - (bom ? 3 : 0));
        var o = JsonNode.Parse(text, null, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip }) as JsonObject ?? throw new InvalidDataException("skin.json");
        change(o);
        File.WriteAllText(path, FormatLike(text, o), new UTF8Encoding(bom));
    }

    /// <summary>
    /// Applica a una skin nome, categorie, realistic e (se diversa) la nuova cartella. Skin incorporata (si lavora dal repository): riscrive il suo skin.json su disco
    /// e rinomina la cartella in assets/skin; skin importata: riscrive il tema in %AppData%\Meowly\themes e ne rinomina la cartella. I launcher che la usano vanno aggiornati dal chiamante.
    /// </summary>
    public static SkinApplyResult ApplyMeta(string id, string newFolder, string name, IEnumerable<string?> cats, bool realistic, bool complete)
    {
        var r = new SkinApplyResult { Id = id };
        try
        {
            var ro = WhyReadOnly(id);
            if (ro != null) { r.Error = ro; return r; }
            var nm = (name ?? "").Trim();
            var e = CheckNameLoc(nm, id);
            if (e != null) { r.Error = e; return r; }
            var nf = NormFolder(newFolder);
            bool rename = !nf.Equals(id, StringComparison.OrdinalIgnoreCase);
            e = CheckFolder(nf, id);
            if (e != null) { r.Error = e; return r; }
            var catList = NormCategories(cats);
            bool builtIn = !Runtime.ContainsKey(id);

            if (builtIn)
            {
                var path = FindDevSkinFile(id)!;
                var dir = Path.GetDirectoryName(path)!;
                if (rename)
                {
                    var nd = Path.Combine(Path.GetDirectoryName(dir)!, nf);
                    Directory.Move(dir, nd);
                    dir = nd; path = Path.Combine(nd, "skin.json");
                    var bin = BinaryId(id);
                    ToBinary.Remove(id);
                    if (bin.Equals(nf, StringComparison.OrdinalIgnoreCase)) ToCurrent.Remove(bin);   // tornata al nome compilato
                    else { ToCurrent[bin] = nf; ToBinary[nf] = bin; }
                    Invalidate(id);
                    r.Id = nf; r.Renamed = true; r.NeedsRebuild = true;
                }
                WriteMetaFile(path, nm, catList, realistic, complete);
                Overrides.Remove(id); Overrides.Remove(r.Id);
                Invalidate(r.Id);
                return r;
            }

            var rt = Runtime[id];
            if (rename)
            {
                var nd = Path.Combine(UserThemesDir, nf);
                Directory.Move(rt.Source, nd);
                Runtime.Remove(id); rt.Source = nd; Runtime[nf] = rt;
                Overrides.Remove(id); DiskFirst.Remove(id); Invalidate(id);
                r.Id = nf; r.Renamed = true;
            }
            var json = (JsonObject)rt.Json.DeepClone();
            SetMetaIn(json, nm, catList, realistic, complete);
            var txt = json.ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
            if (SaveRuntime(r.Id, txt) == null) { r.Error = Loc.T("skin.failed", id); return r; }
            Overrides.Remove(r.Id);
            Invalidate(r.Id);
            return r;
        }
        catch (Exception ex)
        {
            r.Error = ex.Message;
            return r;
        }
    }

    /// <summary>Applica una modifica al json di una skin (incorporata: file su disco del repository; importata: tema in memoria e su disco).</summary>
    static void ModifyJson(string id, Action<JsonObject> change)
    {
        if (Runtime.TryGetValue(id, out var rt))
        {
            var json = (JsonObject)rt.Json.DeepClone();
            change(json);
            var txt = json.ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
            if (SaveRuntime(id, txt) == null) throw new IOException(id);
        }
        else ModifyFile(FindDevSkinFile(id) ?? throw new FileNotFoundException(id), change);
    }

    /// <summary>
    /// Procedura dello Skin browser: copia le impostazioni del verso base (radice dello skin.json) sugli altri tre versi (sinistra, basso, alto), come «Copia questo verso in… > Tutti gli altri versi»
    /// dell'editor (le chiavi degli scostamenti si convertono). Scrive subito su disco. Non vale per la skin predefinita. Ritorna null se è andata bene, altrimenti l'errore.
    /// </summary>
    public static string? CopyBaseToVerses(string id)
    {
        try
        {
            if (IsDefault(id)) return Loc.T("sb.err.copyDefault");
            var ro = WhyReadOnly(id);
            if (ro != null) return ro;
            ModifyJson(id, o =>
            {
                var data = new JsonObject();
                foreach (var kv in o) if (!Views.SkinEditorWindow.NotVerse.Contains(kv.Key)) data[kv.Key] = kv.Value?.DeepClone();
                var keys = new[] { "left", "down", "up" };
                for (int i = 1; i <= 3; i++)
                {
                    var key = keys[i - 1];
                    foreach (var k in o.Select(kv => kv.Key).Where(k => k.Equals(key, StringComparison.OrdinalIgnoreCase)).ToList()) o.Remove(k);
                    var copy = Views.SkinEditorWindow.ConvertOffsets(data, 0, i);
                    if (copy.Count > 0) o[key] = copy;
                }
            });
            Overrides.Remove(id);
            Invalidate(id);
            return null;
        }
        catch (Exception ex) { return ex.Message; }
    }

    // ---- miniature per lo Skin browser (decodifica a bassa risoluzione: non si caricano le skin intere) ----

    /// <summary>I byte del PNG della testa (<c>"head"</c>) o del corpo (<c>"body"</c>) del verso di base, oppure null.</summary>
    public static byte[]? ThumbBytes(string id, string part)
    {
        try
        {
            var j = RawForMeta(id);
            var file = ((j[part] as JsonObject)?["file"] as JsonValue)?.ToString();
            if (string.IsNullOrWhiteSpace(file)) file = part + ".png";
            return ReadImageBytes(id, file);
        }
        catch { return null; }
    }
}
#else
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace Meowly.Services;

/// <summary>Build normale: solo il minimo che serve al resto del servizio (categorie delle skin); gli strumenti di gestione sono solo nella build ale.</summary>
public sealed class SkinMeta
{
    public List<string> Categories = new();
}

public static partial class SkinService
{
    static string[] BuiltInIds() => (_available ??= Discover()).ToArray();
    static string BinaryId(string id) => id;

    static SkinMeta MetaOf(string id)
    {
        var m = new SkinMeta();
        try
        {
            if (Lower(ReadEmbedded(id))["categories"] is JsonArray a)
                m.Categories = NormCategories(a.Select(n => n is JsonValue v && v.TryGetValue<string>(out var s) ? s : null));
        }
        catch { }
        return m;
    }
}
#endif
