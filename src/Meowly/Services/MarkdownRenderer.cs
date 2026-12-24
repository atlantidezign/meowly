using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace Meowly.Services;

/// <summary>
/// Piccolo convertitore Markdown → FlowDocument, senza dipendenze. Supporta: titoli (#…######), paragrafi, elenchi puntati e numerati
/// (anche annidati), grassetto, corsivo (*…*), `codice`, blocchi ``` ```, citazioni (&gt;), linea orizzontale, tabelle semplici (|a|b|),
/// link http(s) e link interni (#ancora). I colori vengono dalle risorse del tema (cambiano col tema, senza ricostruire).
/// </summary>
public static class MarkdownRenderer
{
    /// <summary>Un titolo del documento: serve all'indice e ai salti.</summary>
    public sealed record Heading(int Level, string Text, string Slug, Block Block);

    public sealed class Result
    {
        public FlowDocument Document { get; init; } = new();
        public List<Heading> Headings { get; } = new();
        public Dictionary<string, Heading> BySlug { get; } = new();
    }

    /// <param name="onLink">Chiamata col link cliccato: «#ancora» (interno) oppure un indirizzo http(s).</param>
    public static Result Render(string markdown, Action<string> onLink)
    {
        var r = new Result();
        var doc = r.Document;
        doc.FontFamily = new FontFamily("Segoe UI");
        doc.FontSize = 14;
        doc.PagePadding = new Thickness(26, 20, 26, 40);
        doc.TextAlignment = TextAlignment.Left;
        doc.SetResourceReference(TextElement.ForegroundProperty, "ThemeText");

        var lines = markdown.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var usedSlugs = new Dictionary<string, int>();
        int i = 0;
        while (i < lines.Length)
        {
            string line = lines[i];
            string t = line.Trim();
            if (t.Length == 0) { i++; continue; }

            // blocco di codice ```
            if (t.StartsWith("```"))
            {
                var code = new List<string>();
                i++;
                while (i < lines.Length && !lines[i].Trim().StartsWith("```")) code.Add(lines[i++]);
                i++; // chiusura
                doc.Blocks.Add(CodeBlock(code));
                continue;
            }

            // titolo
            var hm = Regex.Match(t, @"^(#{1,6})\s+(.*?)\s*#*\s*$");
            if (hm.Success)
            {
                int lv = hm.Groups[1].Length;
                string raw = hm.Groups[2].Value;
                var p = new Paragraph { FontWeight = FontWeights.SemiBold, KeepWithNext = true };
                p.FontSize = lv switch { 1 => 28, 2 => 21, 3 => 17, _ => 14.5 };
                p.Margin = lv switch { 1 => new Thickness(0, 0, 0, 12), 2 => new Thickness(0, 20, 0, 6), 3 => new Thickness(0, 14, 0, 4), _ => new Thickness(0, 10, 0, 3) };
                Inlines(p.Inlines, raw, onLink);
                if (lv <= 2) { p.BorderThickness = new Thickness(0, 0, 0, 1); p.Padding = new Thickness(0, 0, 0, 3); p.SetResourceReference(Block.BorderBrushProperty, "ThemeBorder"); }
                doc.Blocks.Add(p);
                string text = Plain(raw);
                string slug = Slug(text);
                if (usedSlugs.TryGetValue(slug, out int n)) { usedSlugs[slug] = n + 1; slug += "-" + n; } else usedSlugs[slug] = 1;
                var h = new Heading(lv, text, slug, p);
                r.Headings.Add(h); r.BySlug[slug] = h;
                i++; continue;
            }

            // linea orizzontale
            if (Regex.IsMatch(t, @"^([-*_])(\s*\1){2,}$"))
            {
                var hr = new Paragraph { Margin = new Thickness(0, 10, 0, 10), FontSize = 2, BorderThickness = new Thickness(0, 0, 0, 1) };
                hr.SetResourceReference(Block.BorderBrushProperty, "ThemeBorder");
                doc.Blocks.Add(hr); i++; continue;
            }

            // citazione
            if (t.StartsWith(">"))
            {
                var sb = new StringBuilder();
                while (i < lines.Length && lines[i].Trim().StartsWith(">")) { sb.Append(lines[i].Trim().TrimStart('>').Trim()).Append(' '); i++; }
                var q = new Paragraph { Margin = new Thickness(8, 6, 0, 8), Padding = new Thickness(12, 4, 4, 4), BorderThickness = new Thickness(3, 0, 0, 0) };
                q.SetResourceReference(Block.BorderBrushProperty, "ThemeAccent");
                q.SetResourceReference(TextElement.ForegroundProperty, "ThemeSub");
                Inlines(q.Inlines, sb.ToString().Trim(), onLink);
                doc.Blocks.Add(q); continue;
            }

            // tabella: riga con | seguita dalla riga |---|---|
            if (t.Contains('|') && i + 1 < lines.Length && Regex.IsMatch(lines[i + 1].Trim(), @"^\|?\s*:?-{2,}:?\s*(\|\s*:?-{2,}:?\s*)*\|?$"))
            {
                var rows = new List<string[]> { Cells(t) };
                i += 2;
                while (i < lines.Length && lines[i].Trim().Length > 0 && lines[i].Contains('|')) rows.Add(Cells(lines[i++].Trim()));
                doc.Blocks.Add(MakeTable(rows, onLink));
                continue;
            }

            // elenco
            if (ListMarker(line, out _, out _, out _))
            {
                var items = new List<ListEntry>();
                while (i < lines.Length)
                {
                    if (ListMarker(lines[i], out int ind, out bool ord, out string txt)) { items.Add(new ListEntry(ind, ord, txt)); i++; }
                    else if (lines[i].Trim().Length > 0 && items.Count > 0 && lines[i].StartsWith(" ") && !lines[i].Trim().StartsWith("```"))
                    { items[^1].Text += " " + lines[i].Trim(); i++; } // riga di continuazione
                    else break;
                }
                int k = 0;
                doc.Blocks.Add(BuildList(items, ref k, items[0].Indent, onLink));
                continue;
            }

            // paragrafo: righe consecutive unite con uno spazio
            var para = new StringBuilder();
            while (i < lines.Length)
            {
                string s = lines[i], st = s.Trim();
                if (st.Length == 0 || st.StartsWith("#") || st.StartsWith("```") || st.StartsWith(">") || ListMarker(s, out _, out _, out _)) break;
                if (para.Length > 0) para.Append(' ');
                para.Append(st); i++;
            }
            var pp = new Paragraph { Margin = new Thickness(0, 0, 0, 8), LineHeight = 21 };
            Inlines(pp.Inlines, para.ToString(), onLink);
            doc.Blocks.Add(pp);
        }
        return r;
    }

    // ------------------------------------------------------------ elenchi

    sealed class ListEntry { public int Indent; public bool Ordered; public string Text; public ListEntry(int i, bool o, string t) { Indent = i; Ordered = o; Text = t; } }

    static bool ListMarker(string line, out int indent, out bool ordered, out string text)
    {
        indent = 0; ordered = false; text = "";
        var m = Regex.Match(line, @"^(\s*)([-*+]|\d+[.)])\s+(.*)$");
        if (!m.Success) return false;
        indent = m.Groups[1].Value.Replace("\t", "    ").Length;
        ordered = char.IsDigit(m.Groups[2].Value[0]);
        text = m.Groups[3].Value;
        return true;
    }

    static List BuildList(List<ListEntry> items, ref int i, int indent, Action<string> onLink)
    {
        var list = new List
        {
            MarkerStyle = items[i].Ordered ? TextMarkerStyle.Decimal : TextMarkerStyle.Disc,
            Margin = new Thickness(0, 0, 0, 6), Padding = new Thickness(26, 0, 0, 0), MarkerOffset = 8,
        };
        ListItem? last = null;
        while (i < items.Count && items[i].Indent >= indent)
        {
            if (items[i].Indent > indent && last != null)
            {
                var sub = BuildList(items, ref i, items[i].Indent, onLink);
                sub.Margin = new Thickness(0, 2, 0, 2);
                last.Blocks.Add(sub);
                continue;
            }
            var p = new Paragraph { Margin = new Thickness(0, 0, 0, 3), LineHeight = 21 };
            Inlines(p.Inlines, items[i].Text, onLink);
            last = new ListItem(p);
            list.ListItems.Add(last);
            i++;
        }
        return list;
    }

    // ------------------------------------------------------------ codice e tabelle

    static Paragraph CodeBlock(List<string> code)
    {
        var p = new Paragraph { FontFamily = new FontFamily("Consolas"), FontSize = 13, Margin = new Thickness(0, 4, 0, 10), Padding = new Thickness(10, 8, 10, 8), LineHeight = 18 };
        p.SetResourceReference(TextElement.BackgroundProperty, "ThemePanel");
        for (int k = 0; k < code.Count; k++)
        {
            if (k > 0) p.Inlines.Add(new LineBreak());
            p.Inlines.Add(new Run(code[k]));
        }
        return p;
    }

    static string[] Cells(string row)
    {
        row = row.Trim();
        if (row.StartsWith("|")) row = row[1..];
        if (row.EndsWith("|")) row = row[..^1];
        var parts = row.Split('|');
        for (int k = 0; k < parts.Length; k++) parts[k] = parts[k].Trim();
        return parts;
    }

    static Table MakeTable(List<string[]> rows, Action<string> onLink)
    {
        int cols = 0;
        foreach (var r in rows) cols = Math.Max(cols, r.Length);
        var table = new Table { CellSpacing = 0, Margin = new Thickness(0, 4, 0, 12) };
        for (int c = 0; c < cols; c++) table.Columns.Add(new TableColumn());
        var group = new TableRowGroup();
        for (int ri = 0; ri < rows.Count; ri++)
        {
            var tr = new TableRow();
            if (ri == 0) { tr.FontWeight = FontWeights.SemiBold; tr.SetResourceReference(TextElement.BackgroundProperty, "ThemePanel"); }
            for (int c = 0; c < cols; c++)
            {
                var p = new Paragraph();
                if (c < rows[ri].Length) Inlines(p.Inlines, rows[ri][c], onLink);
                var cell = new TableCell(p) { Padding = new Thickness(8, 4, 8, 4), BorderThickness = new Thickness(0, 0, 0, 1) };
                cell.SetResourceReference(TableCell.BorderBrushProperty, "ThemeBorder");
                tr.Cells.Add(cell);
            }
            group.Rows.Add(tr);
        }
        table.RowGroups.Add(group);
        return table;
    }

    // ------------------------------------------------------------ testo in linea

    /// <summary>Converte il testo in linea: `codice`, **grassetto**, *corsivo*, [testo](link), \\ per i caratteri speciali.</summary>
    static void Inlines(InlineCollection target, string s, Action<string> onLink)
    {
        var buf = new StringBuilder();
        void Flush() { if (buf.Length > 0) { target.Add(new Run(buf.ToString())); buf.Clear(); } }
        int i = 0;
        while (i < s.Length)
        {
            char ch = s[i];
            if (ch == '\\' && i + 1 < s.Length && "\\`*_{}[]()#+-.!|>~".IndexOf(s[i + 1]) >= 0) { buf.Append(s[i + 1]); i += 2; continue; }
            if (ch == '`')
            {
                int e = s.IndexOf('`', i + 1);
                if (e > i + 1)
                {
                    Flush();
                    var run = new Run(s.Substring(i + 1, e - i - 1)) { FontFamily = new FontFamily("Consolas"), FontSize = 13 };
                    run.SetResourceReference(TextElement.BackgroundProperty, "ThemePanel");
                    target.Add(run); i = e + 1; continue;
                }
            }
            if (ch == '*' && i + 1 < s.Length && s[i + 1] == '*')
            {
                int e = s.IndexOf("**", i + 2, StringComparison.Ordinal);
                if (e > i + 2)
                {
                    Flush();
                    var b = new Bold(); Inlines(b.Inlines, s.Substring(i + 2, e - i - 2), onLink); target.Add(b);
                    i = e + 2; continue;
                }
            }
            if (ch == '*' && i + 1 < s.Length && !char.IsWhiteSpace(s[i + 1]))
            {
                int e = s.IndexOf('*', i + 1);
                if (e > i + 1 && !char.IsWhiteSpace(s[e - 1]))
                {
                    Flush();
                    var it = new Italic(); Inlines(it.Inlines, s.Substring(i + 1, e - i - 1), onLink); target.Add(it);
                    i = e + 1; continue;
                }
            }
            if (ch == '[')
            {
                int close = s.IndexOf("](", i + 1, StringComparison.Ordinal);
                int end = close > 0 ? s.IndexOf(')', close + 2) : -1;
                if (close > 0 && end > close)
                {
                    Flush();
                    string label = s.Substring(i + 1, close - i - 1), url = s.Substring(close + 2, end - close - 2).Trim();
                    bool live = url.StartsWith("#") || url.StartsWith("http://") || url.StartsWith("https://");
                    if (live)
                    {
                        var link = new Hyperlink { Cursor = System.Windows.Input.Cursors.Hand };
                        link.SetResourceReference(TextElement.ForegroundProperty, "ThemeAccent");
                        Inlines(link.Inlines, label, onLink);
                        link.Click += (_, _) => onLink(url);
                        target.Add(link);
                    }
                    else Inlines(target, label, onLink); // rimando a un altro file: nel manuale incorporato non c'è, resta testo semplice
                    i = end + 1; continue;
                }
            }
            buf.Append(ch); i++;
        }
        Flush();
    }

    /// <summary>Il testo senza i segni del markdown (per l'indice e per i salti).</summary>
    public static string Plain(string s)
    {
        s = Regex.Replace(s, @"\[([^\]]*)\]\([^)]*\)", "$1");
        s = Regex.Replace(s, @"\\([\\`*_{}\[\]()#+\-.!|>~])", "$1");
        return s.Replace("`", "").Replace("**", "").Replace("*", "").Trim();
    }

    /// <summary>Ancora come su GitHub: minuscolo, spazi → «-», senza punteggiatura (le lettere accentate restano).</summary>
    public static string Slug(string text)
    {
        var sb = new StringBuilder();
        foreach (char c in text.ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(c) || c == '-' || c == '_') sb.Append(c);
            else if (c == ' ') sb.Append('-');
            else if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) sb.Append(c);
        }
        return sb.ToString();
    }
}
