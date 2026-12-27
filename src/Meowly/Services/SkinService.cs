using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Meowly.Services;

// ---- definizione (skin.json) -------------------------------------------------------------
public class SkinDef
{
    public string Name { get; set; } = "";
    /// <summary>Categorie (tag) della skin: <c>"categories": ["Animals", "Cats"]</c>. Servono solo a filtrare gli elenchi; vedi <see cref="SkinService.CategoriesOf"/>.</summary>
    public List<string> Categories { get; set; } = new();
    /// <summary>Chiave opzionale <c>"test": true</c>: skin di prova (anche se sta nella cartella assets/skin e quindi è incorporata nell'exe): nell'elenco compare come «(prova)» e non come «incorporata».</summary>
    public bool Test { get; set; }
    /// <summary>Chiave opzionale <c>"realistic": true</c>: la skin è «realistica» (personaggi/oggetti reali o da film, non disegni). Solo un'etichetta per filtrare nel Skin browser; falso se manca.</summary>
    public bool Realistic { get; set; }
    /// <summary>Chiave opzionale <c>"complete": true</c>: annotazione di chi prepara le skin (completa/pubblicabile). Solo per l'editor e lo Skin browser; falso se manca.</summary>
    public bool Complete { get; set; }
    /// <summary>Unità indipendenti dai pixel per ogni pixel dell'immagine (0.24 = un PNG da 1000 px diventa 240 unità).</summary>
    public double Scale { get; set; } = 0.24;
    public SkinHead Head { get; set; } = new();
    public SkinBody Body { get; set; } = new();
    public SkinItem Item { get; set; } = new();
    public SkinFiles Files { get; set; } = new();
    public SkinFolders Folders { get; set; } = new();
    public SkinSeparators Separators { get; set; } = new();
    /// <summary>Launcher «Pet»: immagine opzionale mostrata 1:1 (senza tagli né ripetizioni). Senza file o con file mancante si usa il corpo intero così com'è.</summary>
    public SkinPet Pet { get; set; } = new();
    public SkinScroll Scroll { get; set; } = new();
    /// <summary>Indicatore di paginazione a pallini (solo con lo scroll a pagine, <c>arrowItems = 0</c>).</summary>
    public SkinPages Pages { get; set; } = new();
    public SkinButton Add { get; set; } = new() { File = "button_add.png", X = 564, Y = 397 };
    /// <summary>Campo di ricerca rapida sopra la barra (sempre orizzontale e con il testo dritto, anche nelle barre verticali). Senza immagine del campo la skin non ha la ricerca.</summary>
    public SkinSearch Search { get; set; } = new();
    /// <summary>Non è nel json: vero se il blocco del verso (<c>left</c>) dà posizioni proprie alle frecce. Allora a sinistra ogni freccia si specchia da sola
    /// (X misurata dal bordo dalla parte della testa); altrimenti vale la regola storica: il blocco delle due frecce si specchia insieme.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public bool OwnArrowPositions { get; set; }
    /// <summary>Solo barra verso il basso / verso l'alto (blocchi <c>down</c> e <c>up</c>): distanza del corpo dal bordo della testa da cui esce (alto per il basso, basso per l'alto), px della testa. Se assente vale body.offsetX.</summary>
    public double? Along { get; set; }
    /// <summary>Solo barra verso il basso / verso l'alto: distanza del bordo sinistro del corpo dal bordo sinistro della testa. Se assente il corpo è centrato sulla testa.</summary>
    public double? Across { get; set; }
}
/// <summary>I quattro versi di apertura della barra. <c>Right</c> (da sinistra a destra) è il predefinito e usa le chiavi di primo livello di skin.json;
/// <c>Left</c>, <c>Down</c>, <c>Up</c> hanno ciascuno un blocco opzionale (<c>left</c>, <c>down</c>, <c>up</c>) che sovrascrive le chiavi e immagini proprie (<c>left_*.png</c>, <c>down_*.png</c>, <c>up_*.png</c>).</summary>
public enum SkinMode { Right, Left, Down, Up }
/// <summary>Immagine del Pet: <c>file</c> (vuoto = nessuna, si usa il corpo) e per quale verso è disegnata (<c>drawn</c>, come per il corpo). Ogni verso può avere il suo file nel blocco <c>left</c>, <c>down</c>, <c>up</c>.</summary>
public class SkinPet
{
    public string File { get; set; } = "";
    public string Drawn { get; set; } = "right";
}
public class SkinHead
{
    public string File { get; set; } = "head.png";
    /// <summary>Facoltativo: per quale verso è disegnata la testa (right | left | down | up). Se assente (o uguale al verso di apertura) la testa si usa com'è, sempre dritta.</summary>
    public string? Drawn { get; set; }
    /// <summary>Moltiplicatore della dimensione della testa rispetto alla scala generale della skin (1 = uguale; 0,5 = metà). Serve quando l'immagine della testa è più grande o più piccola del solito: corpo, frecce e il resto non cambiano.</summary>
    public double Scale { get; set; } = 1;
}
public class SkinBody
{
    public string File { get; set; } = "body.png";
    /// <summary>Moltiplicatore della scala generale per il corpo e per tutto ciò che si misura su di esso (tagli, margini del contenuto, distanze dalla testa, posizioni dei pulsanti); 1 = uguale. Le dimensioni dei pulsanti restano 1:1.</summary>
    public double Scale { get; set; } = 1;
    /// <summary>Per quale verso è disegnata l'immagine: right | left | down | up (testa a sinistra / a destra / in alto / in basso). Se è diverso dal verso di apertura viene specchiata o ruotata.</summary>
    public string Drawn { get; set; } = "right";
    /// <summary>Pixel dell'immagine che formano la parte iniziale e finale (coda), mai ripetute.</summary>
    public int CapLeft { get; set; } = 700;
    public int CapRight { get; set; } = 600;
    /// <summary>Intervallo orizzontale (px) ripetuto a specchio per allungare il corpo.</summary>
    public int TileFrom { get; set; } = 700;
    public int TileTo { get; set; } = 4000;
    /// <summary>Posizione dell'angolo in alto a sinistra del corpo rispetto alla testa (px della testa).</summary>
    public double OffsetX { get; set; }
    public double OffsetY { get; set; }
    /// <summary>Apertura verso sinistra: distanza (px della testa) del bordo destro del corpo dal bordo destro della testa, e scostamento verticale. Se assenti valgono OffsetX/OffsetY (testa simmetrica).</summary>
    public double? OffsetXLeft { get; set; }
    public double? OffsetYLeft { get; set; }
    public SkinContent Content { get; set; } = new();
}
public class SkinContent
{
    /// <summary>Margini (px del corpo) dentro cui stanno le icone.</summary>
    public int Left { get; set; } = 500;
    public int Right { get; set; } = 400;
    public int Top { get; set; } = 100;
    public int Bottom { get; set; } = 100;
}
public class SkinItem
{
    /// <summary>Testo (tooltip e nomi), colore del testo e colore di evidenziazione.</summary>
    public string FontFamily { get; set; } = "Segoe UI";
    public string TextColor { get; set; } = "#4a3a2e";
    public string Accent { get; set; } = "#8a6a4f";
}
/// <summary>Launcher di file: solo icone, il più grandi possibile.</summary>
public class SkinFiles
{
    /// <summary>Altezza dell'icona in % della fascia utile (100 = tutta). L'utente può ridurla ulteriormente per launcher.</summary>
    public double IconPercent { get; set; } = 100;
    /// <summary>Margine attorno all'icona dentro il riquadro evidenziato (unità).</summary>
    public double Padding { get; set; } = 3;
    /// <summary>Spazio in più (px dell'immagine) tra la zona della testa (`content.left`) e la prima icona, solo per questo tipo di launcher.</summary>
    public double PaddingLeft { get; set; } = 0;
    /// <summary>Larghezza (px dello schermo) occupata da un elemento separatore. La linea usa lo stile di `separators`.</summary>
    public double SeparatorWidth { get; set; } = 14;
    /// <summary>Alone luminoso attorno alle icone (launcher di file). Spento di default.</summary>
    public SkinGlow Glow { get; set; } = new();
}
public class SkinGlow
{
    public bool Enabled { get; set; } = false;
    public string Color { get; set; } = "#000000";
    /// <summary>Ampiezza dell'alone, in px dello schermo (0-60).</summary>
    public double Size { get; set; } = 10;
    /// <summary>Opacità dell'alone, 0..1.</summary>
    public double Alpha { get; set; } = 0.8;
}
/// <summary>Launcher di cartelle: colonne da <c>rows</c> righe, ognuna con icona piccola + nome.</summary>
public class SkinFolders
{
    public int Rows { get; set; } = 2;
    /// <summary>Icona in % dell'altezza di una riga.</summary>
    public double IconPercent { get; set; } = 80;
    public double FontSize { get; set; } = 13;
    public bool Bold { get; set; } = true;
    /// <summary>Larghezza massima del nome (unità): oltre viene troncato (il tooltip mostra il nome intero).</summary>
    public double MaxNameWidth { get; set; } = 150;
    public double IconNameGap { get; set; } = 6;
    /// <summary>Spazio tra una colonna e la successiva (la riga verticale sta al centro).</summary>
    public double ColumnGap { get; set; } = 14;
    /// <summary>Spazio tra le righe (la riga orizzontale sta al centro).</summary>
    public double RowGap { get; set; } = 4;
    /// <summary>Spazio in più (px dell'immagine) tra la zona della testa (`content.left`) e la prima colonna.</summary>
    public double PaddingLeft { get; set; } = 0;
    /// <summary>Moltiplicatore del TESTO delle cartelle: dimensione del carattere, larghezza massima del nome, spazio icona-nome (1 = invariato).</summary>
    public double TextScale { get; set; } = 1;
    /// <summary>Moltiplicatore degli SPAZI delle cartelle: tra colonne, tra righe, spessore e margine delle linee (1 = invariato).</summary>
    public double SpaceScale { get; set; } = 1;
    /// <summary>Sfondo dietro ogni voce (il «boxetto» con icona e nome), per i launcher di cartelle. Spento di default.</summary>
    public SkinFill Background { get; set; } = new();
}
public class SkinFill
{
    public bool Enabled { get; set; } = false;
    public string Color { get; set; } = "#000000";
    /// <summary>0..1</summary>
    public double Alpha { get; set; } = 0.18;
}
public class SkinLine
{
    public bool Enabled { get; set; } = true;
    public string Color { get; set; } = "#5f2a55";
    /// <summary>0..1</summary>
    public double Alpha { get; set; } = 0.35;
    public double Thickness { get; set; } = 1;
    /// <summary>Quanto la riga resta più corta ai due estremi.</summary>
    public double Inset { get; set; } = 0;
}
public class SkinSeparators
{
    public SkinLine Horizontal { get; set; } = new();
    public SkinLine Vertical { get; set; } = new();
}
/// <summary>Un pulsante grafico: immagine e posizione (px dell'immagine). X è misurata dal CENTRO della prima icona verso la coda (negativa = verso la testa), così i pulsanti seguono il contenuto; Y dal bordo alto del corpo (negativa = sopra).</summary>
public class SkinButton
{
    public string File { get; set; } = "";
    /// <summary>Come <see cref="SkinBody.Drawn"/>, per l'immagine del pulsante.</summary>
    public string Drawn { get; set; } = "right";
    public double X { get; set; }
    public double Y { get; set; }
}
/// <summary>Ricerca rapida: immagine del campo e della X che lo svuota (stesse regole di posizione dei pulsanti), più testo e margini del testo dentro il campo.</summary>
public class SkinSearch
{
    public SkinButton Field { get; set; } = new();
    public SkinButton Clear { get; set; } = new();
    /// <summary>Dimensione del testo digitato (unità schermo).</summary>
    public double FontSize { get; set; } = 13;
    /// <summary>Margini del testo dentro il campo, in px dell'immagine del campo (a destra va lasciato lo spazio della X).</summary>
    public double PaddingLeft { get; set; } = 40;
    public double PaddingRight { get; set; } = 150;
    /// <summary>Colore del testo; vuoto = <c>item.textColor</c>.</summary>
    public string TextColor { get; set; } = "";
}
/// <summary>Paginazione a pallini: <c>on</c> = pagina corrente, <c>off</c> = le altre (immagini facoltative: senza, pallini disegnati col colore <c>item.accent</c>).
/// X e Y sono l'angolo in alto a sinistra del PRIMO pallino (stesse regole dei pulsanti); gli altri seguono verso la coda.</summary>
public class SkinPages
{
    public bool Enabled { get; set; } = true;
    public SkinButton On { get; set; } = new();
    public SkinButton Off { get; set; } = new();
    public double X { get; set; } = 564;
    public double Y { get; set; } = -60;
    /// <summary>Spazio tra due pallini (px dell'immagine).</summary>
    public double Spacing { get; set; } = 30;
    /// <summary>Moltiplicatore della dimensione dei pallini (1 = invariato).</summary>
    public double Scale { get; set; } = 1;
    /// <summary>Diametro (px dell'immagine) dei pallini disegnati, usati quando mancano le immagini.</summary>
    public double Size { get; set; } = 40;
    /// <summary>Massimo di pallini visibili; con più pagine compare una finestra di pallini che segue la pagina corrente.</summary>
    public int MaxDots { get; set; } = 9;
}
public class SkinScroll
{
    public SkinButton Left { get; set; } = new() { File = "button_left.png", X = 504, Y = -108 };
    public SkinButton Right { get; set; } = new() { File = "button_right.png", X = 606, Y = -108 };
}

// ---- skin caricata -------------------------------------------------------------------------
/// <summary>Una skin pronta all'uso: immagini ritagliate e misure già convertite in unità indipendenti dai pixel.</summary>
public sealed class Skin
{
    public string Id { get; }
    public SkinDef Def { get; }
    public double Scale => Def.Scale;
    public BitmapSource Head { get; }
    public ImageSource CapLeftImage { get; }
    public ImageSource CapRightImage { get; }
    public ImageSource TileImage { get; }
    /// <summary>Il corpo intero nel riquadro logico (testa a sinistra), come usato dalla barra: serve all'anteprima dei tagli nell'editor.</summary>
    public BitmapSource BodyImage { get; }

    public double HeadW { get; }
    public double HeadH { get; }
    public double BodyH { get; }
    public double CapLeft { get; }
    public double CapRight { get; }
    public double TileW { get; }
    public double InsetLeft { get; }
    public double InsetRight { get; }
    public double InsetTop { get; private set; }
    public double InsetBottom { get; private set; }
    public double OffsetX { get; }
    public double OffsetY { get; }
    public ImageSource? ScrollLeftImage { get; }
    public ImageSource? ScrollRightImage { get; }
    public ImageSource? AddImage { get; }
    /// <summary>Misure dei pulsanti in unità (immagine x scala).</summary>
    public Size ScrollLeftSize { get; }
    public Size ScrollRightSize { get; }
    public Size AddSize { get; }
    public double OffsetXLeft { get; }
    public double OffsetYLeft { get; }

    /// <summary>Solo verticale: distanza (unità) del corpo dal bordo della testa da cui esce; e distanza dal bordo sinistro della testa (null = centrato).</summary>
    public double Along { get; }
    public double? Across { get; }
    /// <summary>Posizione Y (unità) di un pulsante la cui Y nel json è <paramref name="yPx"/>.</summary>
    public double ButtonY(double yPx, double h) => yPx * BodyK;
    /// <summary>Unità per pixel dell'immagine del corpo: scala generale × <c>body.scale</c>. Vale per tutto ciò che si misura sul corpo.</summary>
    public double BodyK { get; }

    /// <summary>Immagine del Pet nel riquadro logico (null = la skin non ne ha: si usa <see cref="BodyImage"/>).</summary>
    public BitmapSource? PetImage { get; }
    public ImageSource? PageOnImage { get; }
    public ImageSource? PageOffImage { get; }
    /// <summary>Regola interna (non nel json né nella UI): se la skin ha solo il pallino «on», il «off» è lo stesso disegno con questa opacità.</summary>
    public const double PageOffAlpha = 0.6;
    /// <summary>Misure (unità) dei pallini già moltiplicate per <c>pages.scale</c>: dalle immagini, altrimenti il diametro dei pallini disegnati.</summary>
    public Size PageOnSize { get; }
    public Size PageOffSize { get; }
    public ImageSource? SearchFieldImage { get; }
    public ImageSource? SearchClearImage { get; }
    public Size SearchFieldSize { get; }
    public Size SearchClearSize { get; }

    public Skin(string id, SkinDef def, BitmapSource head, BitmapSource body, BitmapSource? sl = null, BitmapSource? sr = null, BitmapSource? add = null,
                BitmapSource? searchField = null, BitmapSource? searchClear = null, BitmapSource? pet = null,
                BitmapSource? pageOn = null, BitmapSource? pageOff = null)
    {
        Id = id; Def = def; Head = head; BodyImage = body; PetImage = pet;
        double k = def.Scale;
        double hk = k * def.Head.Scale; // la testa ha un suo moltiplicatore
        double bk = k * def.Body.Scale; BodyK = bk; // e anche il corpo (con quanto si misura su di esso)
        HeadW = head.PixelWidth * hk; HeadH = head.PixelHeight * hk; BodyH = body.PixelHeight * bk;
        var b = def.Body; int h = body.PixelHeight, w = body.PixelWidth;
        int capR = Math.Clamp(b.CapRight, 1, Math.Max(1, w - 2)), capL = Math.Clamp(b.CapLeft, 1, Math.Max(1, w - capR - 1));
        int t0 = Math.Clamp(b.TileFrom, 0, Math.Max(0, w - 2)), t1 = Math.Clamp(b.TileTo, t0 + 1, Math.Max(t0 + 1, w));
        ScrollLeftImage = sl; ScrollRightImage = sr; AddImage = add;
        ScrollLeftSize = sl == null ? default : new Size(sl.PixelWidth * k, sl.PixelHeight * k);
        ScrollRightSize = sr == null ? default : new Size(sr.PixelWidth * k, sr.PixelHeight * k);
        AddSize = add == null ? default : new Size(add.PixelWidth * k, add.PixelHeight * k);
        SearchFieldImage = searchField; SearchClearImage = searchClear;
        {
            var pg = def.Pages; double ps = pg.Scale, dd = pg.Size * k * ps;
            PageOnImage = pageOn; PageOffImage = pageOff;
            PageOnSize = pageOn == null ? new Size(dd, dd) : new Size(pageOn.PixelWidth * k * ps, pageOn.PixelHeight * k * ps);
            PageOffSize = pageOff == null ? PageOnSize : new Size(pageOff.PixelWidth * k * ps, pageOff.PixelHeight * k * ps);
        }
        SearchFieldSize = searchField == null ? default : new Size(searchField.PixelWidth * k, searchField.PixelHeight * k);
        SearchClearSize = searchClear == null ? default : new Size(searchClear.PixelWidth * k, searchClear.PixelHeight * k);
        CapLeftImage = Crop(body, 0, capL, h); CapRightImage = Crop(body, w - capR, capR, h); TileImage = Crop(body, t0, t1 - t0, h);
        CapLeft = capL * bk; CapRight = capR * bk; TileW = (t1 - t0) * bk;
        InsetLeft = b.Content.Left * bk; InsetRight = b.Content.Right * bk; InsetTop = b.Content.Top * bk; InsetBottom = b.Content.Bottom * bk;
        Along = (def.Along ?? b.OffsetX) * bk; Across = def.Across * bk;
        OffsetX = b.OffsetX * bk; OffsetY = b.OffsetY * bk;
        OffsetXLeft = (b.OffsetXLeft ?? b.OffsetX) * bk; OffsetYLeft = (b.OffsetYLeft ?? b.OffsetY) * bk;
    }

    static ImageSource Crop(BitmapSource src, int x, int width, int height)
    {
        var c = new CroppedBitmap(src, new Int32Rect(x, 0, width, height)); c.Freeze(); return c;
    }

    /// <summary>Distanza (px dell'immagine) dal bordo del corpo dalla parte della testa al centro della prima icona di un launcher di file: l'origine delle X dei pulsanti.</summary>
    public double RefPxFiles
    {
        get
        {
            double pad = Def.Files.Padding, icon = Math.Max(12, (BandHeight - 2 * pad) * Math.Clamp(Def.Files.IconPercent, 10, 100) / 100);
            return Def.Body.Content.Left + Def.Files.PaddingLeft + (icon + 2 * pad) / 2 / BodyK;
        }
    }

    public SkinItem Item => Def.Item;
    /// <summary>Altezza della fascia utile per le icone.</summary>
    public double BandHeight => Math.Max(20, BodyH - InsetTop - InsetBottom);
}

public static partial class SkinService
{
    /// <summary>Per aggiungere una skin: nuova cartella in Assets/Skins/&lt;nome&gt; e il suo nome qui (vedi docs/SKINS.md).</summary>
    public static string[] Available => BuiltInIds().Concat(Runtime.Keys.OrderBy(k => k, StringComparer.OrdinalIgnoreCase)).ToArray();
    static string[]? _available;

    /// <summary>Categoria nascosta finché non si sblocca (solo la build privata le mostra).</summary>
    public const string HiddenCategory = "People";
    /// <summary>Le skin nascoste sono sbloccate.</summary>
#if PRIVATE_BUILD
    /// <summary>Build privata: le skin nascoste sono sempre sbloccate (il valore salvato in config è ignorato).</summary>
    public static bool PeopleUnlocked { get => true; set { } }
#else
    /// <summary>Build senza contenuti privati: le skin nascoste non sono sbloccabili (restano nascoste, e comunque non sono incluse).</summary>
    public static bool PeopleUnlocked { get => false; set { } }
#endif

    /// <summary>La skin è nascosta (categoria nascosta non sbloccata).</summary>
    public static bool IsHidden(string id)
        => !PeopleUnlocked && RawCategories(id).Contains(HiddenCategory, StringComparer.OrdinalIgnoreCase);

    /// <summary>Le skin che si possono vedere ed scegliere: tutte tranne quelle nascoste.</summary>
    public static string[] Visible => Available.Where(id => !IsHidden(id)).ToArray();

    /// <summary>La skin da usare davvero: quella data se esiste ed è visibile, altrimenti la predefinita (il nome salvato nel config resta com'è).</summary>
    public static string Effective(string? id) { var r = Resolve(id); return IsHidden(r) ? Fallback : r; }

    static string[] RawCategories(string id)
    {
        try { return MetaOf(Resolve(id)).Categories.ToArray(); } catch { return Array.Empty<string>(); }   // dal json, senza caricare le immagini della skin
    }

    /// <summary>Trova da sole le skin incorporate (cartelle di assets/skin con un skin.json): per aggiungerne una basta creare la cartella e ricompilare.</summary>
    static string[] Discover()
    {
        var found = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var asm = System.Reflection.Assembly.GetExecutingAssembly();
            using var st = asm.GetManifestResourceStream(asm.GetName().Name + ".g.resources");
            if (st != null)
            {
                using var rr = new System.Resources.ResourceReader(st);
                foreach (System.Collections.DictionaryEntry e in rr)
                {
                    var k = ((string)e.Key).Replace('\\', '/');
                    const string pre = "assets/skins/";
                    if (!k.StartsWith(pre, StringComparison.OrdinalIgnoreCase) || !k.EndsWith("/skin.json", StringComparison.OrdinalIgnoreCase)) continue;
                    var id = k.Substring(pre.Length, k.Length - pre.Length - "/skin.json".Length);
                    if (id.Length > 0 && !id.Contains('/')) found.Add(id);
                }
            }
        }
        catch { }
        found.Remove(Fallback);
        var list = new List<string> { Fallback }; list.AddRange(found);
        return list.ToArray();
    }
    const string Fallback = "default";
    static readonly Dictionary<string, Skin> Cache = new();
    static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    public static string Resolve(string? id) =>
        id != null && Array.FindIndex(Available, a => a.Equals(id, StringComparison.OrdinalIgnoreCase)) is int i and >= 0 ? Available[i] : Fallback;

    /// <summary>
    /// La skin di un launcher per un dato verso di apertura. Tutto è DICHIARATO nello skin.json: ogni verso (le chiavi di primo livello per
    /// "da sinistra a destra", i blocchi <c>left</c>, <c>down</c>, <c>up</c> per gli altri) elenca i file delle sue immagini e per quale verso sono
    /// disegnate (<c>drawn</c>); se non coincide col verso di apertura, l'immagine viene specchiata o ruotata di conseguenza. Niente ricerca di file per nome.
    /// Il calcolo avviene in un "riquadro logico" orizzontale (testa a sinistra, coda a destra) che la barra ruota di ±90° (Down/Up) o specchia (Left).
    /// </summary>
    public static Skin Get(string? id, SkinMode mode = SkinMode.Right)
    {
        id = Effective(id);
        try { return GetCore(id, mode); }
        catch when (!id.Equals(Fallback, StringComparison.OrdinalIgnoreCase) && !Overrides.ContainsKey(id))
        {   // skin rovinata (file mancante, valori assurdi): l'app non si ferma, usa la skin predefinita. L'editor (Overrides) invece vede l'errore.
            return GetCore(Fallback, mode);
        }
    }

    static Skin GetCore(string id, SkinMode mode)
    {
        var key = mode == SkinMode.Right ? id : id + "|" + mode;
        if (Cache.TryGetValue(key, out var s)) return s;
        JsonObject raw;
        if (Overrides.TryGetValue(id, out var ov)) raw = Lower(ov); // modifica in corso nell'editor dei parametri (vedi SkinEditorWindow)
        else raw = Lower(ReadEmbedded(id));

        string dir = mode.ToString().ToLowerInvariant();            // right | left | down | up
        JsonObject? own = mode == SkinMode.Right ? null : raw[dir] as JsonObject;
        bool vert = mode is SkinMode.Down or SkinMode.Up;
        if (vert && raw["vertical"] is JsonObject vb) Merge(raw, vb);
        if (own != null)
        {   // un file indicato nel blocco del verso, senza "drawn", è disegnato per quel verso
            foreach (var path in new[] { new[] { "head" }, new[] { "body" }, new[] { "scroll", "left" }, new[] { "scroll", "right" }, new[] { "add" }, new[] { "pages", "on" }, new[] { "pages", "off" }, new[] { "search", "field" }, new[] { "search", "clear" }, new[] { "pet" } })
            {
                JsonObject? o = own;
                foreach (var p in path) o = o?[p] as JsonObject;
                if (o != null && o["file"] != null && o["drawn"] == null) o["drawn"] = dir;
            }
            Merge(raw, own);
            if (mode == SkinMode.Left && own["body"] is JsonObject lb && raw["body"] is JsonObject rb)
            {   // a sinistra gli scostamenti propri valgono per offsetXLeft/offsetYLeft
                if (lb["offsetx"] != null && lb["offsetxleft"] == null) rb["offsetxleft"] = lb["offsetx"]!.DeepClone();
                if (lb["offsety"] != null && lb["offsetyleft"] == null) rb["offsetyleft"] = lb["offsety"]!.DeepClone();
            }
        }
        Clean(raw);
        SkinDef def;
        try { def = raw.Deserialize<SkinDef>(Json) ?? new SkinDef(); } catch (JsonException) { def = new SkinDef(); }
        Sanitize(def);
        if (own?["scroll"] is JsonObject ownScroll)
            foreach (var n in new[] { "left", "right" })
                if (ownScroll[n] is JsonObject ob && (ob["x"] != null || ob["y"] != null)) def.OwnArrowPositions = true;

        BitmapSource? Load(string f)
        {
            if (string.IsNullOrEmpty(f)) return null;
            if (Runtime.TryGetValue(id, out var rt)) return rt.Files.TryGetValue(f, out var bytes) ? Decode(bytes) : null; // tema importato: i file sono in memoria
            if (DiskFirst.Contains(id) && DiskDir(id) is string dd)
            {   // editor aperto: si leggono i file dalla cartella su disco (così si vedono anche le immagini appena aggiunte o tolte)
                try { var p = Path.Combine(dd, Path.GetFileName(f)); return File.Exists(p) ? Decode(File.ReadAllBytes(p)) : null; } catch { return null; }
            }
            try { return (BitmapSource)Imaging.FromResource($"Assets/Skins/{BinaryId(id)}/{f}"); } catch { return null; }
        }
        // immagine dichiarata -> riquadro logico; se il file dichiarato non esiste si ripiega su quello base (da sinistra a destra)
        BitmapSource? Img(string file, string drawn, string baseFile, bool inMirrorFrame)
        {
            var b = Load(file); string d = drawn;
            if (b == null && baseFile != file) { b = Load(baseFile); d = "right"; }
            return b == null ? null : ToLogical(b, ParseMode(d), mode, inMirrorFrame);
        }
        // le chiavi di base servono per il ripiego: rileggiamo il json senza blocchi
        var rawBase = Lower(Overrides.TryGetValue(id, out var ov2) ? ov2 : ReadEmbedded(id));
        Clean(rawBase);
        SkinDef bd;
        try { bd = rawBase.Deserialize<SkinDef>(Json) ?? new SkinDef(); } catch (JsonException) { bd = new SkinDef(); }
        Sanitize(bd);

        var head = Load(def.Head.File) ?? Load(bd.Head.File) ?? throw new FileNotFoundException("head " + def.Head.File);
        // la testa resta com'è, salvo che dichiari "drawn" diverso dal verso: allora si specchia/ruota come le altre immagini (senza il riquadro della barra)
        if (!string.IsNullOrWhiteSpace(def.Head.Drawn)) head = ToLogical(head, ParseMode(def.Head.Drawn), mode, mirrorFrame: false, frame: false);
        var body = Img(def.Body.File, def.Body.Drawn, bd.Body.File, true) ?? throw new FileNotFoundException("body " + def.Body.File);
        s = new Skin(id, def, head, body,
            Img(def.Scroll.Left.File, def.Scroll.Left.Drawn, bd.Scroll.Left.File, false),
            Img(def.Scroll.Right.File, def.Scroll.Right.Drawn, bd.Scroll.Right.File, false),
            Img(def.Add.File, def.Add.Drawn, bd.Add.File, false),
            vert ? Load(def.Search.Field.File) ?? Load(bd.Search.Field.File) : Img(def.Search.Field.File, def.Search.Field.Drawn, bd.Search.Field.File, false),   // in verticale campo e X
            vert ? Load(def.Search.Clear.File) ?? Load(bd.Search.Clear.File) : Img(def.Search.Clear.File, def.Search.Clear.Drawn, bd.Search.Clear.File, false), // restano dritti: si scrive sempre in orizzontale
            string.IsNullOrWhiteSpace(def.Pet.File) ? null : Img(def.Pet.File.Trim(), def.Pet.Drawn, (bd.Pet.File ?? "").Trim(), true), // Pet: se manca, la barra usa il corpo
            Img(def.Pages.On.File, def.Pages.On.Drawn, bd.Pages.On.File, false),
            Img(def.Pages.Off.File, def.Pages.Off.Drawn, bd.Pages.Off.File, false));
        Cache[key] = s;
        return s;
    }

    static readonly HashSet<string> TextKeys = new(StringComparer.OrdinalIgnoreCase) { "file", "drawn", "name", "fontfamily", "textcolor", "accent", "color" };

    /// <summary>Toglie dal json i valori che non possono andare nel modello (null, testo al posto di un numero): quelle chiavi tornano al loro valore predefinito.</summary>
    static void Clean(JsonObject o)
    {
        foreach (var kv in o.ToArray())
        {
            if (kv.Value == null) { o.Remove(kv.Key); continue; }
            if (kv.Value is JsonObject c) { Clean(c); continue; }
            if (kv.Value is JsonArray) continue;
            if (kv.Value is JsonValue v && v.TryGetValue<string>(out var s) && !TextKeys.Contains(kv.Key))
            {   // numero scritto come testo: lo si converte, altrimenti si scarta (anche il testo vuoto)
                if (double.TryParse(s.Trim().Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d) && double.IsFinite(d)) o[kv.Key] = JsonValue.Create(d);
                else o.Remove(kv.Key);
            }
        }
    }

    static JsonNode? _defaults;
    /// <summary>Valore predefinito di un campo numerico dello skin.json (percorso tipo «folders.rowGap»), o null se la skin non lo prevede.</summary>
    public static double? DefaultOf(string path)
    {
        try
        {
            JsonNode? n = _defaults ??= JsonSerializer.SerializeToNode(new SkinDef(), Json);
            foreach (var part in path.Split('.'))
            {
                if (n is not JsonObject o) return null;
                JsonNode? next = null;
                foreach (var kv in o) if (kv.Key.Equals(part, StringComparison.OrdinalIgnoreCase)) { next = kv.Value; break; }
                if ((n = next) == null) return null;
            }
            return n is JsonValue v && v.TryGetValue<double>(out var d) ? d : null;
        }
        catch { return null; }
    }

    static double Cl(double v, double min, double max, double dflt) => double.IsFinite(v) ? Math.Clamp(v, min, max) : dflt;

    /// <summary>Riporta ogni valore numerico in un intervallo sicuro (0, negativi, enormi non fanno mai eccezione); testi vuoti tornano ai predefiniti.</summary>
    static void Sanitize(SkinDef d)
    {
        d.Scale = Cl(d.Scale, 0.02, 2, 0.24);
        d.Head.Scale = Cl(d.Head.Scale, 0.05, 5, 1);
        d.Body.Scale = Cl(d.Body.Scale, 0.05, 5, 1);
        d.Pet ??= new(); d.Pet.File ??= ""; d.Pet.Drawn = string.IsNullOrWhiteSpace(d.Pet.Drawn) ? "right" : d.Pet.Drawn;
        var b = d.Body;
        b.CapLeft = Math.Clamp(b.CapLeft, 1, 100000); b.CapRight = Math.Clamp(b.CapRight, 1, 100000);
        b.TileFrom = Math.Clamp(b.TileFrom, 0, 100000); b.TileTo = Math.Clamp(b.TileTo, 1, 100000);
        b.OffsetX = Cl(b.OffsetX, -20000, 20000, 0); b.OffsetY = Cl(b.OffsetY, -20000, 20000, 0);
        if (b.OffsetXLeft is double ox) b.OffsetXLeft = Cl(ox, -20000, 20000, 0);
        if (b.OffsetYLeft is double oy) b.OffsetYLeft = Cl(oy, -20000, 20000, 0);
        b.Content.Left = Math.Clamp(b.Content.Left, 0, 20000); b.Content.Right = Math.Clamp(b.Content.Right, 0, 20000);
        b.Content.Top = Math.Clamp(b.Content.Top, 0, 20000); b.Content.Bottom = Math.Clamp(b.Content.Bottom, 0, 20000);
        if (string.IsNullOrWhiteSpace(d.Item.FontFamily)) d.Item.FontFamily = "Segoe UI";
        if (string.IsNullOrWhiteSpace(d.Item.TextColor)) d.Item.TextColor = "#4a3a2e";
        if (string.IsNullOrWhiteSpace(d.Item.Accent)) d.Item.Accent = "#8a6a4f";
        var f = d.Files;
        f.IconPercent = Cl(f.IconPercent, 10, 100, 100); f.Padding = Cl(f.Padding, 0, 100, 3);
        f.PaddingLeft = Cl(f.PaddingLeft, -2000, 20000, 0); f.SeparatorWidth = Cl(f.SeparatorWidth, 1, 500, 14);
        f.Glow ??= new SkinGlow(); f.Glow.Size = Cl(f.Glow.Size, 0, 60, 10); f.Glow.Alpha = Cl(f.Glow.Alpha, 0, 1, 0.8);
        var o = d.Folders;
        o.Rows = Math.Clamp(o.Rows, 1, 8); o.IconPercent = Cl(o.IconPercent, 10, 100, 80); o.FontSize = Cl(o.FontSize, 6, 60, 13);
        o.MaxNameWidth = Cl(o.MaxNameWidth, 20, 1000, 150); o.IconNameGap = Cl(o.IconNameGap, 0, 100, 6);
        o.ColumnGap = Cl(o.ColumnGap, 0, 200, 14); o.RowGap = Cl(o.RowGap, 0, 100, 4);
        o.PaddingLeft = Cl(o.PaddingLeft, -2000, 20000, 0); o.TextScale = Cl(o.TextScale, 0.05, 5, 1); o.SpaceScale = Cl(o.SpaceScale, 0.05, 5, 1);
        o.Background ??= new SkinFill(); o.Background.Alpha = Cl(o.Background.Alpha, 0, 1, 0.18);
        foreach (var l in new[] { d.Separators.Horizontal, d.Separators.Vertical })
        {
            l.Alpha = Cl(l.Alpha, 0, 1, 0.35); l.Thickness = Cl(l.Thickness, 0.1, 50, 1); l.Inset = Cl(l.Inset, 0, 1000, 0);
            if (string.IsNullOrWhiteSpace(l.Color)) l.Color = "#5f2a55";
        }
        d.Pages ??= new(); d.Pages.On ??= new(); d.Pages.Off ??= new();
        d.Pages.X = Cl(d.Pages.X, -20000, 20000, 564); d.Pages.Y = Cl(d.Pages.Y, -20000, 20000, -60);
        d.Pages.Spacing = Cl(d.Pages.Spacing, -500, 2000, 30); d.Pages.Scale = Cl(d.Pages.Scale, 0.05, 10, 1); d.Pages.Size = Cl(d.Pages.Size, 4, 500, 40);
        d.Pages.MaxDots = Math.Clamp(d.Pages.MaxDots, 2, 50);
        foreach (var bt in new[] { d.Scroll.Left, d.Scroll.Right, d.Add, d.Pages.On, d.Pages.Off, d.Search.Field, d.Search.Clear })
        { bt.X = Cl(bt.X, -20000, 20000, 0); bt.Y = Cl(bt.Y, -20000, 20000, 0); bt.File ??= ""; bt.Drawn = string.IsNullOrWhiteSpace(bt.Drawn) ? "right" : bt.Drawn; }
        d.Search.FontSize = Cl(d.Search.FontSize, 6, 80, 13);
        d.Search.PaddingLeft = Cl(d.Search.PaddingLeft, 0, 5000, 40); d.Search.PaddingRight = Cl(d.Search.PaddingRight, 0, 5000, 150);
        d.Search.TextColor ??= "";
        if (d.Along is double al) d.Along = Cl(al, -20000, 20000, 0);
        if (d.Across is double ac) d.Across = Cl(ac, -20000, 20000, 0);
    }

    static SkinMode ParseMode(string? d) => (d ?? "right").Trim().ToLowerInvariant() switch
    {
        "left" => SkinMode.Left, "down" => SkinMode.Down, "up" => SkinMode.Up, _ => SkinMode.Right,
    };

    // trasformazioni come matrici intere 2x2 su (x, y) con y verso il basso: M = { a, b, c, d } => (x', y') = (a x + b y, c x + d y)
    static int[] Mul(int[] p, int[] q) => new[] { p[0] * q[0] + p[1] * q[2], p[0] * q[1] + p[1] * q[3], p[2] * q[0] + p[3] * q[2], p[2] * q[1] + p[3] * q[3] };
    static readonly int[] Ident = { 1, 0, 0, 1 }, FlipX = { -1, 0, 0, 1 }, FlipY = { 1, 0, 0, -1 }, Cw = { 0, -1, 1, 0 }, Ccw = { 0, 1, -1, 0 };

    /// <summary>Vettore "dalla testa verso la coda" di un verso.</summary>
    static (int x, int y) Tail(SkinMode m) => m switch { SkinMode.Left => (-1, 0), SkinMode.Down => (0, 1), SkinMode.Up => (0, -1), _ => (1, 0) };

    /// <summary>Come cambia un'immagine disegnata per <paramref name="drawn"/> per essere mostrata per <paramref name="target"/>: stesso asse = specchio, assi diversi = rotazione di 90°.</summary>
    static int[] Display(SkinMode drawn, SkinMode target)
    {
        if (drawn == target) return Ident;
        var a = Tail(drawn); var b = Tail(target);
        if (a.x == -b.x && a.y == -b.y) return a.x != 0 ? FlipX : FlipY;
        return Cw[0] * a.x + Cw[1] * a.y == b.x && Cw[2] * a.x + Cw[3] * a.y == b.y ? Cw : Ccw;
    }

    /// <summary>Il riquadro che la barra applica da sé: nulla a destra, specchio a sinistra (solo per il corpo), ±90° in verticale.</summary>
    static int[] Frame(SkinMode target, bool mirrorFrame) => target switch
    {
        SkinMode.Left => mirrorFrame ? FlipX : Ident, SkinMode.Down => Cw, SkinMode.Up => Ccw, _ => Ident,
    };

    static int[] Inverse(int[] m) { int det = m[0] * m[3] - m[1] * m[2]; return new[] { m[3] * det, -m[1] * det, -m[2] * det, m[0] * det }; }

    /// <summary>L'immagine nel riquadro logico: quella che, passando per il riquadro della barra, appare come voluto.</summary>
    static BitmapSource ToLogical(BitmapSource b, SkinMode drawn, SkinMode target, bool mirrorFrame, bool frame = true)
    {
        var m = Mul(Inverse(frame ? Frame(target, mirrorFrame) : Ident), Display(drawn, target));
        if (m.SequenceEqual(Ident)) return b;
        BitmapSource cur = b;
        int det = m[0] * m[3] - m[1] * m[2];
        if (det < 0)
        {   // specchio prima, poi la rotazione che resta
            var f = new TransformedBitmap(cur, new ScaleTransform(-1, 1)); f.Freeze(); cur = f;
            m = Mul(m, FlipX);
        }
        int angle = m[0] == 1 ? 0 : m[2] == 1 ? 90 : m[0] == -1 ? 180 : 270;
        if (angle != 0) { var r = new TransformedBitmap(cur, new RotateTransform(angle)); r.Freeze(); cur = r; }
        return cur;
    }

    /// <summary>Skin in modifica nell'editor: il suo json (completo) sostituisce quello incorporato finché l'app resta aperta.</summary>
    public static readonly Dictionary<string, JsonObject> Overrides = new(StringComparer.OrdinalIgnoreCase);

    // ---- temi importati a runtime (da cartella o zip): vivono solo in memoria, spariscono alla chiusura dell'app ----
    sealed class RuntimeSkin
    {
        public JsonObject Json = new();
        public Dictionary<string, byte[]> Files = new(StringComparer.OrdinalIgnoreCase);
        public string Source = "";   // cartella o zip da cui è stato importato
        public bool FromZip;
    }
    static readonly Dictionary<string, RuntimeSkin> Runtime = new(StringComparer.OrdinalIgnoreCase);

    public static bool IsRuntime(string id) => Runtime.ContainsKey(id);

    /// <summary>
    /// Salva un tema importato: da CARTELLA riscrive lo skin.json nella cartella d'origine; da ZIP crea accanto allo zip la cartella
    /// <c>meowly_skin_&lt;nome zip&gt;</c> con lo skin.json modificato e tutte le immagini. Ritorna la cartella scritta (o null se non è un tema importato).
    /// </summary>
    public static string? SaveRuntime(string id, string skinJson)
    {
        if (!Runtime.TryGetValue(id, out var rt)) return null;
        string dir;
        if (rt.FromZip)
        {
            var parent = Path.GetDirectoryName(rt.Source) ?? ".";
            dir = Path.Combine(parent, "meowly_skin_" + Path.GetFileNameWithoutExtension(rt.Source));
            Directory.CreateDirectory(dir);
            foreach (var kv in rt.Files) File.WriteAllBytes(Path.Combine(dir, kv.Key), kv.Value);
        }
        else dir = rt.Source;
        File.WriteAllText(Path.Combine(dir, "skin.json"), skinJson);
        try { if (JsonNode.Parse(skinJson) is JsonObject saved) rt.Json = saved; } catch { }   // in memoria resta ciò che è su disco (nome compreso)
        return dir;
    }

    static BitmapSource? Decode(byte[] bytes)
    {
        try
        {
            var bi = new BitmapImage();
            bi.BeginInit(); bi.CacheOption = BitmapCacheOption.OnLoad; bi.StreamSource = new MemoryStream(bytes); bi.EndInit(); bi.Freeze();
            return bi;
        }
        catch { return null; }
    }

    /// <summary>Legge i file di un tema (skin.json + png al primo livello: le sottocartelle, _wip comprese, si ignorano) da una cartella o da uno zip.</summary>
    static Dictionary<string, byte[]> ReadSource(string path, out string name)
    {
        var files = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        const long Max = 40L * 1024 * 1024;
        if (Directory.Exists(path))
        {
            // la cartella scelta contiene skin.json; se non c'è ma ce n'è esattamente una sottocartella che lo contiene (tipico dopo «Estrai tutto»), si usa quella
            var dirInfo = new DirectoryInfo(path);
            static bool HasJson(DirectoryInfo d) => d.GetFiles().Any(f => f.Name.Equals("skin.json", StringComparison.OrdinalIgnoreCase));
            if (!HasJson(dirInfo))
            {
                var subs = dirInfo.GetDirectories().Where(d => !d.Name.StartsWith("_") && !d.Name.StartsWith(".") && HasJson(d)).ToList();
                if (subs.Count == 1) dirInfo = subs[0];
                else if (subs.Count > 1) throw new InvalidDataException(Loc.T("skin.err.manySkins", dirInfo.Name));
                else throw new InvalidDataException(Loc.T("skin.err.noJsonFolder", dirInfo.Name));
            }
            name = dirInfo.Name;
            foreach (var fi in dirInfo.GetFiles())
            {
                var ext = fi.Extension.ToLowerInvariant();
                if ((ext == ".png" || fi.Name.Equals("skin.json", StringComparison.OrdinalIgnoreCase)) && fi.Length <= Max) files[fi.Name] = File.ReadAllBytes(fi.FullName);
            }
        }
        else
        {
            name = Path.GetFileNameWithoutExtension(path);
            System.IO.Compression.ZipArchive zip;
            try { zip = System.IO.Compression.ZipFile.OpenRead(path); }
            catch (InvalidDataException) { throw new InvalidDataException(Loc.T("skin.err.badZip", Path.GetFileName(path))); }
            using var zipHold = zip;
            // lo skin.json meno profondo decide la cartella base; ci si limita ai file al suo stesso livello
            var sj = zip.Entries.Where(e => e.Name.Equals("skin.json", StringComparison.OrdinalIgnoreCase) && !e.FullName.Split('/', '\\').Contains("_wip"))
                                .OrderBy(e => e.FullName.Count(c => c == '/' || c == '\\')).FirstOrDefault()
                     ?? throw new InvalidDataException(Loc.T("skin.err.noJsonZip", Path.GetFileName(path)));
            var baseDir = sj.FullName.Substring(0, sj.FullName.Length - sj.Name.Length);
            foreach (var e in zip.Entries)
            {
                if (e.Name.Length == 0 || !e.FullName.StartsWith(baseDir, StringComparison.OrdinalIgnoreCase)) continue;
                if (e.FullName.Substring(baseDir.Length).IndexOfAny(new[] { '/', '\\' }) >= 0) continue; // niente sottocartelle
                var ext = Path.GetExtension(e.Name).ToLowerInvariant();
                if ((ext != ".png" && !e.Name.Equals("skin.json", StringComparison.OrdinalIgnoreCase)) || e.Length > Max) continue;
                using var st = e.Open(); using var ms = new MemoryStream(); st.CopyTo(ms); files[e.Name] = ms.ToArray();
            }
        }
        return files;
    }

    /// <summary>Importa un tema da una cartella o da uno zip (vedi <see cref="ReadSource"/>). Ritorna l'id assegnato.</summary>
    public static string ImportFrom(string path, Func<string, bool>? overwrite = null) => ImportFrom(path, overwrite, out _);

    /// <summary>
    /// Come sopra; <paramref name="note"/> dice se l'id è stato cambiato (nome già di una skin incorporata o di un'altra skin importata).
    /// Il nome della cartella/zip non può più far fallire l'import: se coincide con una skin incorporata (default, capy, …) si aggiunge «-2», «-3»…
    /// </summary>
    public static string ImportFrom(string path, Func<string, bool>? overwrite, out string? note)
    {
        note = null;
        var files = ReadSource(path, out var name);
        var json = ParseTheme(files, name);
        var baseId = new string(name.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '-').ToArray()).Trim('-');
        if (baseId.Length == 0) baseId = "tema";
        string id = baseId; int n = 2;
        bool builtIn = IsBuiltIn(baseId);   // una skin incorporata non si sovrascrive mai: il tema nuovo prende un altro id
        bool replace = !builtIn && Runtime.ContainsKey(baseId) && overwrite != null && overwrite(baseId); // tema con lo stesso nome già importato: sovrascrivere solo se confermato
        if (!replace) while (Array.Exists(Available, a => a.Equals(id, StringComparison.OrdinalIgnoreCase))) id = baseId + "-" + n++;
        if (!id.Equals(baseId, StringComparison.OrdinalIgnoreCase))
            note = Loc.T(builtIn ? "skin.renamedBuiltIn" : "skin.renamedUsed", baseId, id);
        {   // il NOME mostrato deve essere unico (e lungo al massimo 64 caratteri) come la cartella: se non va, si adatta e lo si dice
            var wanted = (Lower(json)["name"]?.ToString() ?? "").Trim();
            var unique = MakeUniqueName(wanted.Length == 0 ? name : wanted, replace ? id : null);
            if (!unique.Equals(wanted, StringComparison.Ordinal))
            {
                SetName(json, unique);
                if (wanted.Length > 0) note = (note == null ? "" : note + " ") + Loc.T("skin.renamedName", wanted, unique);
            }
        }
        // il tema viene copiato in %AppData%\Meowly\themes\<id>: resta dopo il riavvio e finisce nei backup
        string source = path; bool fromZip = !Directory.Exists(path);
        try
        {
            var dir = Path.Combine(UserThemesDir, id);
            if (!(Directory.Exists(path) && Path.GetFullPath(path).TrimEnd('\\', '/').Equals(Path.GetFullPath(dir).TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase)))
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
                Directory.CreateDirectory(dir);
                foreach (var kv in files) File.WriteAllBytes(Path.Combine(dir, kv.Key), kv.Value);
                File.WriteAllText(Path.Combine(dir, "skin.json"), json.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
            }
            source = dir; fromZip = false;
        }
        catch { /* se la copia non riesce il tema resta solo in memoria, come prima */ }
        Runtime[id] = new RuntimeSkin { Json = json, Files = files, Source = source, FromZip = fromZip };
        Invalidate(id);
        return id;
    }

    /// <summary>True se la skin è una di quelle incorporate nell'app (non si possono rimuovere).</summary>
    public static bool IsBuiltIn(string id) => BuiltInIds().Contains(id, StringComparer.OrdinalIgnoreCase);

    static byte[]? ReadImageBytes(string id, string f)
    {
        try
        {
            if (Runtime.TryGetValue(id, out var rt)) return rt.Files.TryGetValue(f, out var b) ? b : null;
            var dd = DiskDir(id);
            if (dd != null) { var path = Path.Combine(dd, Path.GetFileName(f)); if (File.Exists(path)) return File.ReadAllBytes(path); }
            var info = Application.GetResourceStream(new Uri($"pack://application:,,,/Assets/Skins/{BinaryId(id)}/{f}", UriKind.Absolute));
            if (info == null) return null;
            using var st = info.Stream; using var ms = new MemoryStream(); st.CopyTo(ms); return ms.ToArray();
        }
        catch { return null; }
    }

    /// <summary>Scrive uno zip con lo skin.json e le immagini della skin (tutto allo stesso livello), pronto da condividere o da reimportare. Ritorna null se è andato bene, altrimenti il messaggio d'errore.</summary>
    public static string? Export(string id, string zipPath)
    {
        try
        {
            var json = LoadForEdit(id, out _);
            if (File.Exists(zipPath)) File.Delete(zipPath);
            using var zip = System.IO.Compression.ZipFile.Open(zipPath, System.IO.Compression.ZipArchiveMode.Create);
            var je = zip.CreateEntry("skin.json");
            using (var w = new StreamWriter(je.Open(), new System.Text.UTF8Encoding(false))) w.Write(json.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
            foreach (var name in ImagesOf(id))
            {
                var bytes = ReadImageBytes(id, name);
                if (bytes == null) continue;
                var e = zip.CreateEntry(name, System.IO.Compression.CompressionLevel.Optimal);
                using var es = e.Open(); es.Write(bytes, 0, bytes.Length);
            }
            return null;
        }
        catch (Exception ex) { return ex.Message; }
    }

    /// <summary>True se il tema è importato e salvato in %AppData%\Meowly\themes (quindi si può rimuovere).</summary>
    public static bool IsUserTheme(string id)
        => Runtime.TryGetValue(id, out var rt) && !rt.FromZip && rt.Source.StartsWith(Path.GetFullPath(UserThemesDir), StringComparison.OrdinalIgnoreCase);

    /// <summary>Toglie un tema importato (cartella in themes compresa). Le skin incorporate non si rimuovono.</summary>
    public static bool RemoveUserTheme(string id)
    {
        if (!IsUserTheme(id)) return false;
        try { var dir = Runtime[id].Source; Runtime.Remove(id); Overrides.Remove(id); DiskFirst.Remove(id); Invalidate(id); if (Directory.Exists(dir)) Directory.Delete(dir, true); return true; }
        catch { return false; }
    }

    /// <summary>Controlla i file di un tema (skin.json, testa e corpo leggibili) e ne ritorna il json; toglie skin.json da <paramref name="files"/>.</summary>
    static JsonObject ParseTheme(Dictionary<string, byte[]> files, string name)
    {
        if (!files.TryGetValue("skin.json", out var jb)) throw new InvalidDataException(Loc.T("skin.err.noJson"));
        JsonObject json;
        try
        {
            json = JsonNode.Parse(jb, null, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip }) as JsonObject
                   ?? throw new InvalidDataException(Loc.T("skin.err.badJson", "non è un oggetto { … }"));
        }
        catch (JsonException ex) { throw new InvalidDataException(Loc.T("skin.err.badJson", ex.Message)); }
        files.Remove("skin.json");
        var low = Lower(json);
        var def = low.Deserialize<SkinDef>(Json) ?? new SkinDef();
        var missing = new[] { def.Head.File, def.Body.File }.Where(f => string.IsNullOrEmpty(f) || !files.ContainsKey(f)).Distinct().Select(f => "«" + f + "»").ToList();
        if (missing.Count > 0) throw new InvalidDataException(Loc.T("skin.err.missing", string.Join(", ", missing)));
        if (Decode(files[def.Head.File]) == null || Decode(files[def.Body.File]) == null) throw new InvalidDataException(Loc.T("skin.err.unreadable"));

        if (string.IsNullOrWhiteSpace(def.Name)) SetName(json, name);
        return json;
    }

    // ---- temi nel backup: vivono in %AppData%\Meowly\themes\<id> e si ricaricano a ogni avvio ----
    public static string UserThemesDir => Path.Combine(ConfigService.DataDir, "themes");

    /// <summary>Registra i temi salvati in %AppData%\Meowly\themes (da chiamare prima di leggere la configurazione, che li può nominare).</summary>
    public static void LoadUserThemes()
    {
        try
        {
            if (!Directory.Exists(UserThemesDir)) return;
            foreach (var d in Directory.GetDirectories(UserThemesDir)) RegisterUserTheme(new DirectoryInfo(d).Name);
        }
        catch { }
    }

    /// <summary>Registra (o ricarica) il tema della cartella themes\<paramref name="id"/>. Ritorna false se non è valido o se l'id è di una skin incorporata.</summary>
    public static bool RegisterUserTheme(string id)
    {
        try
        {
            if (BuiltInIds().Contains(id, StringComparer.OrdinalIgnoreCase)) return false;
            var dir = Path.Combine(UserThemesDir, id);
            var files = ReadSource(dir, out var name);
            var json = ParseTheme(files, name);
            var cur = (Lower(json)["name"]?.ToString() ?? "").Trim();
            var uniq = MakeUniqueName(cur, id);   // un tema ripristinato (backup, cartella copiata a mano) non può rubare il nome a un'altra skin
            if (!uniq.Equals(cur, StringComparison.Ordinal)) SetName(json, uniq);
            Runtime[id] = new RuntimeSkin { Json = json, Files = files, Source = dir, FromZip = false };
            Invalidate(id);
            return true;
        }
        catch { return false; }
    }

    /// <summary>Scrive nello zip del backup i temi importati (themes/&lt;id&gt;/skin.json + png).</summary>
    public static int WriteThemes(System.IO.Compression.ZipArchive zip)
    {
        int n = 0;
        foreach (var kv in Runtime)
        {
            void Put(string file, byte[] data)
            {
                var e = zip.CreateEntry("themes/" + kv.Key + "/" + file, System.IO.Compression.CompressionLevel.Fastest);
                using var s = e.Open(); s.Write(data, 0, data.Length);
            }
            Put("skin.json", System.Text.Encoding.UTF8.GetBytes(kv.Value.Json.ToJsonString(new JsonSerializerOptions { WriteIndented = true })));
            foreach (var f in kv.Value.Files) Put(f.Key, f.Value);
            n++;
        }
        return n;
    }

    /// <summary>Rilegge dall'origine (cartella o zip) un tema importato: file e skin.json. Ritorna false se l'origine non c'è più.</summary>
    public static bool RefreshRuntime(string id)
    {
        if (!Runtime.TryGetValue(id, out var rt)) return false;
        try
        {
            var files = ReadSource(rt.Source, out _);
            if (!files.TryGetValue("skin.json", out var jb)) return false;
            if (JsonNode.Parse(jb, null, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip }) is JsonObject j) rt.Json = j;
            files.Remove("skin.json");
            rt.Files = new Dictionary<string, byte[]>(files, StringComparer.OrdinalIgnoreCase);
            Invalidate(id);
            return true;
        }
        catch { return false; }
    }

    /// <summary>Skin che l'editor sta modificando: le immagini si leggono dalla cartella su disco (se c'è) invece che dalle risorse compilate.</summary>
    public static readonly HashSet<string> DiskFirst = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Cartella su disco di una skin incorporata (assets/skin/&lt;id&gt;), se si sta lavorando dal repository.</summary>
    public static string? DiskDir(string id)
    {
        var p = FindSkinFile(id);
        return p == null ? null : Path.GetDirectoryName(p);
    }

    /// <summary>I nomi dei file immagine (.png, primo livello) di una skin: del tema importato, della cartella su disco (se c'è) o delle risorse compilate.</summary>
    public static string[] ImagesOf(string id)
    {
        var res = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        if (Runtime.TryGetValue(id, out var rt))
        {
            foreach (var k in rt.Files.Keys) if (k.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) res.Add(k);
            return res.ToArray();
        }
        var dd = DiskDir(id);
        if (dd != null)
        {
            try { foreach (var f in Directory.GetFiles(dd, "*.png")) res.Add(Path.GetFileName(f)); } catch { }
            return res.ToArray();
        }
        try
        {
            var asm = System.Reflection.Assembly.GetExecutingAssembly();
            using var st = asm.GetManifestResourceStream(asm.GetName().Name + ".g.resources");
            if (st != null)
            {
                using var rr = new System.Resources.ResourceReader(st);
                string pre = "assets/skins/" + BinaryId(id).ToLowerInvariant() + "/";
                foreach (System.Collections.DictionaryEntry e in rr)
                {
                    var k = ((string)e.Key).Replace('\\', '/');
                    if (k.StartsWith(pre, StringComparison.OrdinalIgnoreCase) && k.EndsWith(".png", StringComparison.OrdinalIgnoreCase) && k.IndexOf('/', pre.Length) < 0)
                        res.Add(k.Substring(pre.Length));
                }
            }
        }
        catch { }
        return res.ToArray();
    }

    static JsonObject ReadEmbedded(string id)
    {
        if (Runtime.TryGetValue(id, out var rt)) return (JsonObject)rt.Json.DeepClone();
        // sviluppo dal repository: lo skin.json su disco (assets/skin/<id>) vince su quello incorporato, che può essere vecchio se la build incrementale non l'ha rigenerato
        var dev = FindDevSkinFile(id);
        if (dev != null)
        {
            try { if (JsonNode.Parse(File.ReadAllText(dev), null, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip }) is JsonObject dj) return dj; } catch { /* json rovinato: si ripiega sull'incorporato */ }
        }
        var info = Application.GetResourceStream(new Uri($"pack://application:,,,/Assets/Skins/{BinaryId(id)}/skin.json", UriKind.Absolute))
                   ?? throw new FileNotFoundException("skin.json non trovato per la skin " + id);
        using var st = info.Stream;
        return JsonNode.Parse(st, null, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip }) as JsonObject ?? new JsonObject();
    }

    /// <summary>Dimentica le versioni già caricate di una skin (dopo una modifica).</summary>
    public static void Invalidate(string id)
    {
        foreach (var k in new List<string>(Cache.Keys))
            if (k.Equals(id, StringComparison.OrdinalIgnoreCase) || k.StartsWith(id + "|", StringComparison.OrdinalIgnoreCase)) Cache.Remove(k);
    }

    /// <summary>Cerca il skin.json sul disco (assets/skin/&lt;id&gt;), risalendo dalla cartella dell'eseguibile: serve solo a chi sviluppa dal repository.</summary>
    public static string? FindSkinFile(string id)
    {
        try
        {
            var d = new DirectoryInfo(AppContext.BaseDirectory);
            for (int i = 0; i < 9 && d != null; i++, d = d.Parent)
            {
                var p = Path.Combine(d.FullName, "assets", "skin", id, "skin.json");
                if (File.Exists(p)) return p;
            }
        }
        catch { }
        return null;
    }

    /// <summary>Come <see cref="FindSkinFile"/>, ma solo se l'eseguibile gira dentro il repository di sviluppo (accanto ad assets/ c'è Meowly.sln): un'installazione normale usa sempre le skin incorporate.</summary>
    static string? FindDevSkinFile(string id)
    {
        try
        {
            var d = new DirectoryInfo(AppContext.BaseDirectory);
            for (int i = 0; i < 9 && d != null; i++, d = d.Parent)
            {
                var p = Path.Combine(d.FullName, "assets", "skin", id, "skin.json");
                if (File.Exists(p)) return File.Exists(Path.Combine(d.FullName, "Meowly.sln")) ? p : null;
            }
        }
        catch { }
        return null;
    }

    /// <summary>Il json di partenza per l'editor: quello su disco (se c'è: può essere più recente di quello incorporato) oppure l'incorporato.</summary>
    public static JsonObject LoadForEdit(string id, out string? path)
    {
        path = FindSkinFile(id);
        try
        {
            if (path != null)
                return JsonNode.Parse(File.ReadAllText(path), null, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip }) as JsonObject ?? new JsonObject();
        }
        catch { path = null; }
        return ReadEmbedded(id);
    }

    /// <summary>Chiavi in minuscolo, per leggere il json senza badare alle maiuscole.</summary>
    static JsonObject Lower(JsonObject o)
    {
        var r = new JsonObject();
        foreach (var kv in o.ToArray())
        {
            var n = kv.Value;
            r[kv.Key.ToLowerInvariant()] = n is JsonObject jo ? Lower(jo) : n?.DeepClone();
        }
        return r;
    }

    static void Merge(JsonObject dst, JsonObject src)
    {
        foreach (var kv in src.ToArray())
        {
            if (kv.Value is JsonObject so && dst[kv.Key] is JsonObject dobj) Merge(dobj, so);
            else dst[kv.Key] = kv.Value?.DeepClone();
        }
    }

    // ---- nome mostrato della skin (campo «name» del skin.json): non vuoto, max 64 caratteri, UNICO tra tutte le skin (maiuscole/minuscole ignorate) ----
    public const int MaxNameLength = 64;

    /// <summary>Il nome della skin letto dal suo json (anche quello in modifica nell'editor); senza nome vale l'id.</summary>
    static string NameOf(string id)
    {
        try
        {
            var j = Overrides.TryGetValue(id, out var ov) ? ov : ReadEmbedded(id);
            var n = Lower(j)["name"]?.ToString();
            return string.IsNullOrWhiteSpace(n) ? id : n.Trim();
        }
        catch { return id; }
    }

    /// <summary>True se un'altra skin (diversa da <paramref name="exceptId"/>) ha già questo nome.</summary>
    public static bool NameInUse(string name, string? exceptId = null)
    {
        var n = name.Trim();
        return Available.Any(id => !id.Equals(exceptId, StringComparison.OrdinalIgnoreCase) && NameOf(id).Equals(n, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Controlla un nome: ritorna il messaggio d'errore (in italiano, per l'editor) oppure null se va bene.</summary>
    public static string? CheckName(string? name, string? exceptId)
    {
        var n = (name ?? "").Trim();
        if (n.Length == 0) return "Il nome della skin non può essere vuoto: scrivilo nel campo Nome.";
        if (n.Length > MaxNameLength) return "Il nome è lungo " + n.Length + " caratteri: il massimo è " + MaxNameLength + ".";
        if (NameInUse(n, exceptId)) return "Il nome «" + n + "» è già usato da un'altra skin: i nomi devono essere diversi tra loro.";
        return null;
    }

    static string Truncate(string s, int max)
    {
        if (s.Length <= max) return s;
        if (max > 0 && char.IsHighSurrogate(s[max - 1])) max--;   // non spezzare una coppia surrogata
        return s.Substring(0, max).TrimEnd();
    }

    /// <summary>Un nome valido e libero ricavato da <paramref name="name"/>: tagliato a 64 caratteri e, se già usato, con « 2», « 3»… in fondo.</summary>
    public static string MakeUniqueName(string? name, string? exceptId)
    {
        var n = Truncate((name ?? "").Trim(), MaxNameLength);
        if (n.Length == 0) n = "Skin";
        if (!NameInUse(n, exceptId)) return n;
        for (int i = 2; ; i++)
        {
            var suf = " " + i;
            var c = Truncate(n, MaxNameLength - suf.Length) + suf;
            if (!NameInUse(c, exceptId)) return c;
        }
    }

    /// <summary>Scrive «name» nel json togliendo le varianti con altre maiuscole (Name, NAME…), per non lasciare due chiavi.</summary>
    public static void SetName(JsonObject o, string name)
    {
        foreach (var kv in o.ToArray()) if (kv.Key.Equals("name", StringComparison.OrdinalIgnoreCase)) o.Remove(kv.Key);
        o["name"] = name;
    }

    // ---- categorie (tag) della skin: campo «categories» dello skin.json, lista di stringhe ----
    public const int MaxCategoryLength = 24, MaxCategories = 8;

    /// <summary>Una categoria pulita: senza caratteri di controllo né spazi doppi, al massimo 24 caratteri. Vuota se non resta nulla.</summary>
    public static string NormCategory(string? c)
    {
        var s = string.Join(" ", new string((c ?? "").Where(ch => !char.IsControl(ch)).ToArray()).Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return Truncate(s, MaxCategoryLength);
    }

    /// <summary>Elenco di categorie pulito: senza vuote né doppioni (maiuscole/minuscole uguali), al massimo 8.</summary>
    public static List<string> NormCategories(IEnumerable<string?>? cats)
    {
        var res = new List<string>();
        foreach (var c in cats ?? Array.Empty<string?>())
        {
            var n = NormCategory(c);
            if (n.Length > 0 && !res.Any(x => x.Equals(n, StringComparison.OrdinalIgnoreCase)) && res.Count < MaxCategories) res.Add(n);
        }
        return res;
    }

    /// <summary>Le categorie della skin (anche quelle in modifica nell'editor).</summary>
    public static string[] CategoriesOf(string id)
    {
        try { return MetaOf(Resolve(id)).Categories.ToArray(); } catch { return Array.Empty<string>(); }
    }

    /// <summary>Tutte le categorie usate da almeno una skin, in ordine alfabetico.</summary>
    public static string[] AllCategories()
        => Visible.SelectMany(CategoriesOf).GroupBy(c => c, StringComparer.OrdinalIgnoreCase).Select(g => g.First())
                    .OrderBy(c => c, StringComparer.CurrentCultureIgnoreCase).ToArray();

    /// <summary>Le skin di una categoria (vuota = tutte), nell'ordine di <see cref="Available"/>.</summary>
    public static string[] InCategory(string? category)
        => string.IsNullOrEmpty(category) ? Visible : Visible.Where(id => CategoriesOf(id).Contains(category, StringComparer.OrdinalIgnoreCase)).ToArray();

    /// <summary>Scrive «categories» nel json togliendo le varianti con altre maiuscole; senza categorie toglie la chiave.</summary>
    public static void SetCategories(JsonObject o, IEnumerable<string?> cats)
    {
        foreach (var kv in o.ToArray()) if (kv.Key.Equals("categories", StringComparison.OrdinalIgnoreCase)) o.Remove(kv.Key);
        var l = NormCategories(cats);
        if (l.Count == 0) return;
        var arr = new JsonArray();
        foreach (var c in l) arr.Add(JsonValue.Create(c));
        o["categories"] = arr;
    }

    /// <summary>Cambia le categorie di una skin IMPORTATA (cartella o zip) e le salva nel suo skin.json. Le skin incorporate si cambiano dall'editor
    /// (Ctrl+Maiusc+E) e si salvano nel loro skin.json. Ritorna false se la skin non è importata o il salvataggio fallisce.</summary>
    public static bool SetCategories(string id, IEnumerable<string?> cats)
    {
        if (!Runtime.TryGetValue(id, out var rt)) return false;
        try
        {
            var json = (JsonObject)rt.Json.DeepClone();
            SetCategories(json, cats);
            var text = json.ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
            if (SaveRuntime(id, text) == null) return false;
            Overrides.Remove(id);
            Invalidate(id);
            return true;
        }
        catch { return false; }
    }

    /// <summary>True se lo skin.json dichiara <c>"test": true</c> (skin di prova, non una skin «base»).</summary>
    public static bool IsTest(string id)
    {
        try { return Get(id).Def.Test; } catch { return false; }
    }

    /// <summary>True se è la skin predefinita (quella usata dai nuovi launcher e come ripiego).</summary>
    public static bool IsDefault(string id) => id.Equals(Fallback, StringComparison.OrdinalIgnoreCase);

    /// <summary>Nome per elenchi e combo: il nome dello skin.json seguito da «(default)» per la predefinita e «(prova)» per una skin di prova.</summary>
    public static string ListName(string id)
    {
        var n = DisplayName(id);
        if (IsDefault(id)) n += " " + Loc.T("skin.default");
        if (IsTest(id)) n += " " + Loc.T("skin.test");
        return n;
    }

    /// <summary>Origine mostrata nell'elenco: incorporata, di prova (incorporata ma marcata test) o importata.</summary>
    public static string KindLabel(string id) => Loc.T(IsTest(id) ? "skin.testKind" : IsBuiltIn(id) ? "skin.builtin" : "skin.imported");

    public static string DisplayName(string id)
    {
        try { var n = Get(id).Def.Name; return string.IsNullOrWhiteSpace(n) ? id : n; } catch { return id; }
    }
}
