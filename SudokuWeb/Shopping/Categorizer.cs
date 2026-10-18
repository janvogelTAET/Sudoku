using System.Text.RegularExpressions;

namespace SudokuWeb.Shopping;

/// <summary>
/// Ordnet einen Artikelnamen anhand einer eingebauten deutschen Stichwortliste einer Abteilung zu.
/// Deutsche Wörter sind oft zusammengesetzt ("Vollmilchschokolade"), deshalb gewinnt das Stichwort,
/// das am besten passt: das Grundwort am Ende zählt mehr als ein Wortanfang, und längere Stichwörter
/// mehr als kürzere. So wird aus "Vollmilchschokolade" Vorrat (Schokolade) und nicht Milchprodukte.
/// </summary>
public static partial class Categorizer
{
    // Stichwörter (klein geschrieben) pro Abteilung, getrennt mit '|'. Ein '!' am Ende gibt dem
    // Stichwort Vorrang. Mit Leerzeichen/Bindestrich wird es als Wortgruppe im ganzen Text gesucht.
    private static readonly (ShopCategory Category, string Words)[] Map =
    [
        (ShopCategory.ObstGemuese,
            "obst|gemüse|apfel|äpfel|birne|banane|orange|mandarine|clementine|zitrone|limette|grapefruit|pampelmuse|" +
            "traube|weintraube|erdbeere|himbeere|heidelbeere|blaubeere|brombeere|johannisbeere|preiselbeere|stachelbeere|beeren|" +
            "kirsche|pfirsich|nektarine|aprikose|pflaume|zwetschge|melone|ananas|mango|kiwi|avocado|granatapfel|feige|" +
            "papaya|maracuja|litschi|rhabarber|salat|gurke|salatgurke|tomate|cherrytomate|paprika|zucchini|aubergine|" +
            "karotte|möhre|mohrrübe|karotten|kartoffel|süßkartoffel|zwiebel|lauchzwiebel|frühlingszwiebel|schalotte|knoblauch|" +
            "lauch|porree|brokkoli|blumenkohl|kohl|rotkohl|weißkohl|spitzkohl|wirsing|rosenkohl|kohlrabi|spinat|mangold|" +
            "rucola|feldsalat|spargel|fenchel|sellerie|radieschen|rettich|rote bete|rote beete|rübe|kürbis|mais|erbsen|" +
            "grüne bohnen|pilze|pilz|champignon|kräuter|petersilie|basilikum|schnittlauch|dill|koriander|minze|thymian|" +
            "rosmarin|ingwer|chili|peperoni|sprossen|kresse|pastinake|artischocke|pak choi|ofengemüse|suppengrün|salatherzen"
        ),
        (ShopCategory.Brot,
            "brot|brötchen|semmel|toast|toastbrot|baguette|ciabatta|croissant|brezel|laugenbrezel|laugenstange|kuchen|" +
            "torte|gebäck|fladenbrot|pita|wrap|tortilla|bagel|muffin|donut|berliner|krapfen|zwieback|knäckebrot|teig|" +
            "plunder|hörnchen|zopf|stollen|waffeln|pfannkuchen|croutons|paniermehl"
        ),
        (ShopCategory.Fleisch,
            "fleisch|hack|hackfleisch|hähnchen|hühnchen|huhn|pute|putenbrust|schnitzel|steak|rind|schwein|lamm|kalb|" +
            "wurst|würstchen|bratwurst|salami|schinken|speck|bacon|aufschnitt|leberwurst|mett|gyros|filet|kotelett|rippchen|" +
            "braten|gulasch|leber|fisch|lachs|thunfisch|forelle|garnelen|shrimps|scampi|kabeljau|seelachs|matjes|hering|" +
            "sardine|makrele|wiener|frikadelle|fleischersatz|räucherlachs|brathähnchen|entenbrust|ente|gans"
        ),
        (ShopCategory.Milch,
            "milch|vollmilch|hafermilch|sojamilch|mandelmilch|haferdrink|sojadrink|mandeldrink|sahne|schlagsahne|joghurt|" +
            "jogurt|quark|skyr|butter|margarine|käse|gouda|edamer|emmentaler|mozzarella|parmesan|feta|hirtenkäse|" +
            "frischkäse|camembert|brie|gorgonzola|mascarpone|ricotta|halloumi|schmand|crème fraîche|creme fraiche|" +
            "saure sahne|kefir|buttermilch|ei|eier|tofu|tempeh|seitan|pudding|dessert|reibekäse|raclette|grana padano"
        ),
        (ShopCategory.Tiefkuehl,
            "tiefkühl!|pizza|eis|eiscreme|speiseeis|pommes|kroketten|rösti|fischstäbchen|nuggets|" +
            "eiswürfel|blätterteig|gefrorene|schlemmerfilet|beerenmix"
        ),
        (ShopCategory.Vorrat,
            "nudeln|nudel|spaghetti|pasta|penne|fusilli|makkaroni|tagliatelle|spätzle|reis|basmati|couscous|bulgur|" +
            "quinoa|hirse|haferflocken|hafer|müsli|cornflakes|cerealien|frühstücksflocken|mehl|zucker|salz|pfeffer|gewürz|" +
            "paprikapulver|curry|zimt|vanille|backpulver|hefe|speisestärke|stärke|öl|olivenöl|sonnenblumenöl|rapsöl|" +
            "essig|balsamico|senf|ketchup|mayonnaise|mayo|sauce|soße|tomatenmark|passierte|gehackte tomaten|dosentomaten|" +
            "stückige tomaten|linsen|kichererbsen|kidneybohnen|bohnen|dosenmais|suppe|brühe|bouillon|fond|konserve|honig|" +
            "marmelade|konfitüre|nutella|nussnougat|aufstrich|erdnussbutter|erdnüsse|nüsse|mandeln|walnüsse|cashew|" +
            "haselnüsse|rosinen|trockenfrüchte|schokolade|schoko|gummibärchen|bonbon|chips|salzstangen|cracker|kekse|keks|" +
            "riegel|popcorn|oliven|kapern|sauerkraut|gewürzgurke|essiggurke|cornichon|pesto|puderzucker|vanillezucker|" +
            "sirup|ahornsirup|puddingpulver|gelatine|kokosmilch|sojasauce|sojasoße|brühwürfel|apfelmus|mus|milchreis|" +
            "dressing|tomatensauce|kaugummi|snack|süßigkeiten|pralinen|lakritz|marzipan|trockenhefe|kakaopulver|nudelsauce"
        ),
        (ShopCategory.Getraenke,
            "wasser|mineralwasser|sprudel|saft|apfelsaft|orangensaft|limonade|cola|fanta|sprite|spezi|schorle|bier|wein|" +
            "rotwein|weißwein|sekt|prosecco|wodka|gin|rum|whisky|likör|spirituosen|kaffee|tee|kakao|espresso|" +
            "kaffeebohnen|kaffeepulver|eistee|energy|red bull|limo|getränk|smoothie|mate|tonic|ginger ale|radler|" +
            "malzbier|alkoholfrei|aperol|glühwein|rosé|apfelschorle|multivitamin"
        ),
        (ShopCategory.Drogerie,
            "shampoo|spülung|conditioner|duschgel|duschbad|seife|handseife|zahnpasta|zahnbürste|zahncreme|mundspülung|" +
            "zahnseide|deo|deodorant|parfum|creme|handcreme|gesichtscreme|sonnencreme|körperlotion|lotion|rasierer|" +
            "rasierschaum|rasierklingen|tampons|binden|slipeinlagen|damenbinden|wattepads|wattestäbchen|abschminken|" +
            "make-up|makeup|mascara|nagellack|pflaster|taschentücher|haargel|haarspray|haarfarbe|haargummi|kondome|windeln|" +
            "feuchttücher|tabletten|vitamin|ibuprofen|paracetamol|hustensaft|lippenpflege|labello|badezusatz|duschschaum|" +
            "gesichtsmaske|haarbürste|nagelfeile|wimperntusche|concealer|lippenstift|schwangerschaftstest|pille"
        ),
        (ShopCategory.Haushalt,
            "toilettenpapier|klopapier|küchenrolle|küchenpapier|servietten|müllbeutel|müllsäcke|mülltüten|gefrierbeutel|" +
            "frischhaltefolie|alufolie|backpapier|spülmittel|spülmaschinentabs|geschirrspültabs|tabs|reiniger|" +
            "allzweckreiniger|glasreiniger|waschmittel|weichspüler|waschpulver|schwamm|spülschwamm|lappen|putztuch|wischtuch|" +
            "kerzen|streichhölzer|feuerzeug|batterien|glühbirne|leuchtmittel|klebeband|filtertüten|kaffeefilter|teelichter|" +
            "blumen|katzenfutter|hundefutter|katzenstreu|vogelfutter|entkalker|spülmaschinensalz|geschirrtücher|" +
            "staubsaugerbeutel|müllsack|handtuch|zahnstocher|grillkohle|anzünder|wasserkocher"
        ),
    ];

    private static readonly List<Keyword> Keywords = Build();

    private record Keyword(string Text, ShopCategory Category, int Bonus, bool Phrase);

    private static List<Keyword> Build()
    {
        var list = new List<Keyword>();
        foreach (var (category, words) in Map)
            foreach (string raw in words.Split('|', StringSplitOptions.RemoveEmptyEntries))
            {
                bool strong = raw.EndsWith('!');
                string text = strong ? raw[..^1] : raw;
                list.Add(new Keyword(text, category, strong ? 300 : 0, text.Contains(' ') || text.Contains('-')));
            }
        return list;
    }

    [GeneratedRegex(@"\btk\b-?")]
    private static partial Regex TkPrefix();

    /// <summary>Beste Abteilung für den Namen; <see cref="ShopCategory.Sonstiges"/>, wenn nichts passt.</summary>
    public static ShopCategory Guess(string? name)
    {
        string lower = (name ?? "").Trim().ToLowerInvariant();
        if (lower.Length == 0) return ShopCategory.Sonstiges;

        lower = TkPrefix().Replace(lower, "tiefkühl ");     // "TK-Spinat" -> "tiefkühl spinat"

        string[] words = lower.Split(
            [' ', '-', '/', ',', '.', '(', ')', '&', '+', ':', ';'],
            StringSplitOptions.RemoveEmptyEntries);

        int bestScore = 0;
        var best = ShopCategory.Sonstiges;
        foreach (var keyword in Keywords)
        {
            int score = Score(keyword, lower, words);
            if (score > bestScore)
            {
                bestScore = score;
                best = keyword.Category;
            }
        }
        return best;
    }

    private static int Score(Keyword keyword, string text, string[] words)
    {
        string k = keyword.Text;
        if (keyword.Phrase)
            return text.Contains(k) ? k.Length + 150 + keyword.Bonus : 0;

        int best = 0;
        foreach (string word in words)
        {
            int position = Match(k, word);
            if (position >= 0) best = Math.Max(best, k.Length + position + keyword.Bonus);
        }
        return best;
    }

    /// <summary>
    /// Wie gut passt das Stichwort in das Wort? 200 = gleich, 100 = Grundwort am Ende (auch mit
    /// Plural-Endung), 20 = Wortanfang, 0 = irgendwo mittendrin, -1 = zählt nicht. Je kürzer das
    /// Stichwort, desto strenger: "ei" nur als ganzes Wort, "reis" nicht in "Preiselbeeren".
    /// </summary>
    private static int Match(string keyword, string word)
    {
        if (word == keyword) return 200;

        int length = keyword.Length;
        if (length <= 2) return -1;

        int first = word.IndexOf(keyword, StringComparison.Ordinal);
        if (first < 0) return -1;

        int last = word.LastIndexOf(keyword, StringComparison.Ordinal);
        string rest = word[(last + length)..];
        bool atEnd = rest.Length == 0 || (length > 3 && rest.Length <= 2 && rest.All(c => c is 'e' or 'n' or 'r' or 's'));
        if (atEnd) return 100;
        if (length == 3) return -1;

        if (first == 0) return 20;
        return length >= 6 ? 0 : -1;
    }
}
