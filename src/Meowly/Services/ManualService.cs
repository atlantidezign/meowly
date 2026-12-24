using System.IO;
using System.Reflection;
using System.Text;

namespace Meowly.Services;

/// <summary>
/// Il manuale utente incorporato nell'exe (EmbeddedResource «Manual.&lt;lingua&gt;.md», vedi Meowly.csproj):
/// italiano da docs/GUIDA_UTENTE.md, inglese da docs/en/GUIDA_UTENTE.md (quando esiste).
/// Se manca la lingua dell'app si ripiega sull'italiano e lo si segnala.
/// </summary>
public static class ManualService
{
    public const string Fallback = "it";

    /// <summary>Testo del manuale per la lingua corrente; <c>Translated</c> = false se è l'italiano mostrato al posto della lingua scelta. Null se non c'è nessun manuale.</summary>
    public static (string Text, bool Translated)? Load()
    {
        string lang = Loc.Language;
        var t = Read(lang);
        if (t != null) return (t, true);
        t = Read(Fallback);
        return t == null ? null : (t, lang == Fallback);
    }

    static string? Read(string lang)
    {
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Manual." + lang + ".md");
        if (s == null) return null;
        using var r = new StreamReader(s, Encoding.UTF8, true);
        return r.ReadToEnd().TrimStart('\uFEFF');
    }
}
