using System.Globalization;
using System.Text;
using Aion2Builder.Combat;

namespace Aion2Builder.Analysis;

/// <summary>
/// Une ligne lue sur une capture de l'hôtel des ventes du jeu : nom de l'objet, nombre d'annonces, prix unitaire (Kinah).
/// Lowest : lu sur la liste des annonces d'un objet (une ligne par annonce) : Price est le prix unitaire le plus bas des
/// Listings annonces lues. Grade : rang du jeu lu à la couleur du nom (« Rare » pour un nom vert), null si la couleur manque.
/// </summary>
/// <param name="GradeChosen">Rang choisi à la main dans le Builder (la couleur lue se trompe parfois) : il l'emporte, pour tous.</param>
/// <param name="World">
/// true : la capture dit en toutes lettres qu'elle montre le marché mondial (inter-serveurs) : le prix y part, quel que soit le
/// marché choisi dans le Builder. null : rien ne le dit, le prix part vers le marché choisi.
/// </param>
public sealed record MarketShotLine(string Name, int? Listings, long Price, bool Lowest = false, string? Grade = null, bool GradeChosen = false,
    bool? World = null);

/// <summary>
/// Lit une capture de la fenêtre Marché du jeu, reconnue par l'OCR de Windows. Deux vues :
/// <list type="bullet">
/// <item>la liste des objets (onglet Principal) : « Objet », « Liste de vente » (nombre d'annonces), « Prix de vente du
/// serveur » ; une ligne par objet ;</item>
/// <item>les annonces d'un objet : « Objet », « Prix de vente par unité », « Prix de vente » (total), « Temps restant » ; une
/// ligne par annonce : on garde le prix unitaire le plus bas et le nombre d'annonces lues.</item>
/// </list>
/// Chaque nombre va à la colonne dont le titre est le plus proche ; les groupes de chiffres (« 1 490 000 ») sont recollés et
/// l'icône des Kinah lue comme un « 0 » devant le prix est écartée. Sans la ligne des titres (« Objet », « Prix… »), la capture
/// est refusée : deviner où s'arrête un nombre donne des prix faux. Proposition #65 : la capture reste sur le PC, seuls les
/// prix que tu valides partent vers Aion 2 Todo.
/// </summary>
public static class MarketShotReader
{
    static readonly string[] Titles = ["objet", "grade", "liste", "prix", "temps"];

    /// <summary>Mots d'un titre de colonne qui disent « marché mondial » (« Prix de vente mondial ») : seuls ces mots-là comptent.</summary>
    static readonly string[] WorldWords = ["mondial", "mondiale", "monde", "interserveur", "interserveurs"];

    /// <summary>Pourquoi une capture est refusée : la ligne des titres des colonnes n'y est pas (ou illisible).</summary>
    public const string NoTitles = "je ne vois pas les titres des colonnes (Objet, Prix de vente…). Refais la capture en gardant la ligne des titres au-dessus des objets.";

    /// <param name="problem">Non nul quand la capture est refusée (titres des colonnes absents) : aucune ligne n'est lue.</param>
    public static List<MarketShotLine> Read(IReadOnlyList<OcrWord> words, out string? problem) => Read(words, out problem, out _);

    /// <param name="gaps">
    /// Cases du nom restées vides sur une ligne qui a un prix (un nom court comme « Od » échappe à l'OCR de toute l'image) : à
    /// relire agrandies, puis à relire avec les mots trouvés ajoutés (voir HdvRelay.ReadShot).
    /// </param>
    public static List<MarketShotLine> Read(IReadOnlyList<OcrWord> words, out string? problem, out List<(double X, double Y, double W, double H)> gaps)
    {
        gaps = [];
        problem = NoTitles;
        if (words.Count == 0) return [];
        var height = Median(words.Select(w => w.Height));
        var objet = words.FirstOrDefault(w => Fold(w.Text) == "objet");
        if (objet is null) return [];
        // Titres des colonnes : les mots de la ligne de « Objet », regroupés derrière chaque mot-clé (« Prix de vente p… »).
        var header = words.Where(w => Math.Abs(Center(w) - Center(objet)) < height * 0.6).OrderBy(w => w.X).ToList();
        var titles = new List<(string Key, double Left, double Right)>();
        foreach (var w in header)
        {
            var key = Fold(w.Text);
            if (Titles.Contains(key)) titles.Add((key, w.X, w.X + w.Width));
            else if (titles.Count > 0) titles[^1] = titles[^1] with { Right = w.X + w.Width };
        }
        var numeric = titles.Where(t => t.Key is "liste" or "prix" or "temps").ToList();
        var price = numeric.FirstOrDefault(t => t.Key == "prix");  // le premier « Prix » : par unité (annonces) ou du serveur
        if (price.Key is null) return [];
        problem = null;
        // Marché mondial : seulement si un titre de colonne le dit ; sinon, le marché choisi dans le Builder.
        bool? world = header.Any(w => WorldWords.Contains(Fold(w.Text))) ? true : null;
        var count = numeric.FirstOrDefault(t => t.Key == "liste");
        // Les nombres commencent un peu avant leur titre (icône des Kinah) ; le nom est bien plus à gauche.
        var nameEnd = numeric.Min(t => t.Left) - height * 3;
        // Colonne « Grade » (liste des objets) : à sa gauche, le menu des catégories ne fait pas partie des noms.
        var grade = titles.FirstOrDefault(t => t.Key == "grade");
        var left = grade.Key is null ? double.MinValue : grade.Left - height * 2;
        var top = objet.Y + objet.Height + height * 0.3;
        var read = new List<(string Name, int? Count, long Price, string? Grade)>();
        var rows = Lines(words.Where(w => w.Y > top && w.X >= left).ToList(), height).Select(row =>
        {
            var sorted = row.OrderBy(w => w.X).ToList();
            var nameWords = sorted.Where(w => w.X + w.Width / 2 < nameEnd).ToList();
            var name = Name(nameWords);
            var cells = sorted.Where(w => w.X + w.Width / 2 >= nameEnd)
                .GroupBy(w => numeric.MinBy(t => Math.Abs((t.Left + t.Right) / 2 - (w.X + w.Width / 2))))
                .ToDictionary(g => g.Key, g => g.ToList());
            var value = cells.TryGetValue(price, out var p) ? Number(p) : null;
            // « Niv. d'objet 36 » sous le nom d'une pièce d'équipement : pas un nom.
            var level = Fold(name).Contains("dobjet") && name.Any(char.IsDigit);
            return (Center: row.Average(Center), NameWords: nameWords, Name: name, Cells: cells, Value: value, Level: level);
        }).ToList();
        foreach (var row in rows)
        {
            if (row.Value is not > 0) continue;
            var named = row;
            // Pièce d'équipement : nom et « Niv. d'objet » sur deux lignes, les nombres centrés entre elles sur une ligne à part.
            // Ils vont au nom sans nombre le plus proche (moins de 1,8 hauteur de texte).
            if (row.Name.Length < 2)
            {
                var near = rows.Where(r => r.Name.Length >= 2 && !r.Level && r.Value is null && Math.Abs(r.Center - row.Center) < height * 1.8)
                    .OrderBy(r => Math.Abs(r.Center - row.Center)).ToList();
                if (near.Count == 0)
                {
                    // La case du nom à relire : de la colonne du rang (étoile, icône) un peu au-delà du nom le plus long des autres
                    // lignes ; une bande trop large, presque vide, ne rend rien à l'OCR.
                    var others = rows.Where(r => r.Name.Length >= 2).SelectMany(r => r.NameWords).ToList();
                    var zoneLeft = others.Count > 0 ? Math.Max(0, others.Min(w => w.X) - height * 0.5) : Math.Max(0, left == double.MinValue ? 0 : left);
                    var longest = others.Count > 0 ? others.Max(w => w.X + w.Width) : double.NaN;
                    var zoneRight = Math.Min(nameEnd, double.IsNaN(longest) ? zoneLeft + (nameEnd - zoneLeft) * 0.4 : longest + height * 4);
                    gaps.Add((zoneLeft, row.Center - height * 1.1, zoneRight - zoneLeft, height * 2.2));
                    continue;
                }
                named = near[0];
            }
            if (named.Name.Length < 2 || named.Level) continue;
            int? listings = count.Key is not null && row.Cells.TryGetValue(count, out var c) && Number(c) is { } n and < 100_000 ? (int)n : null;
            read.Add((named.Name, listings, row.Value.Value, NameGrade(named.NameWords)));
        }
        if (count.Key is not null || numeric.All(t => t.Key != "temps"))
            return read.Select(r => new MarketShotLine(r.Name, r.Count, r.Price, Grade: r.Grade, World: world)).ToList();
        // Annonces d'un objet : une ligne par annonce ; le prix unitaire le plus bas, et combien d'annonces sont lues.
        return read.GroupBy(r => Fold(r.Name)).Select(g => new MarketShotLine(g.First().Name, g.Count(), g.Min(r => r.Price), Lowest: true,
            Grade: g.Select(r => r.Grade).OfType<string>().GroupBy(x => x).MaxBy(x => x.Count())?.Key, World: world)).ToList();
    }

    /// <summary>Le rang le plus vu parmi les mots du nom (un mot coupé ou mal lu ne l'emporte pas).</summary>
    static string? NameGrade(IEnumerable<OcrWord> words) =>
        words.Where(w => Letters(w.Text) >= 2).Select(w => GradeOf(w.Rgb)).OfType<string>().GroupBy(g => g).MaxBy(g => g.Count())?.Key;

    /// <summary>
    /// Rang du jeu d'après la couleur d'un nom au Marché : blanc Common, vert Rare, bleu Legend, jaune Unique, orange Epic,
    /// rouge Mythic, turquoise Special. Null pour une couleur inconnue (ou -1, couleur non lue).
    /// </summary>
    public static string? GradeOf(int rgb)
    {
        if (rgb < 0) return null;
        double r = (rgb >> 16 & 255) / 255.0, g = (rgb >> 8 & 255) / 255.0, b = (rgb & 255) / 255.0;
        double max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), delta = max - min;
        if (max < 0.35) return null;
        if (delta / max < 0.3) return "Common";
        var hue = max == r ? 60 * ((g - b) / delta % 6) : max == g ? 60 * ((b - r) / delta + 2) : 60 * ((r - g) / delta + 4);
        if (hue < 0) hue += 360;
        return hue switch
        {
            < 15 or >= 330 => "Mythic",
            < 38 => "Epic",
            < 70 => "Unique",
            < 165 => "Rare",
            < 190 => "Special",
            < 270 => "Legend",
            _ => null,
        };
    }

    /// <summary>Le nom : les mots avec des lettres (le « 1 » de la pile sur l'icône et les signes seuls sont écartés).</summary>
    static string Name(IEnumerable<OcrWord> words)
    {
        // L'OCR coupe « d'Yggdrasil » en « d' » + « Yggdrasil » : l'espace après l'apostrophe est retiré.
        var name = CleanName(System.Text.RegularExpressions.Regex.Replace(
            string.Join(' ', words.Select(w => w.Text.Trim()).Where(t => t.Length > 0 && Letters(t) > 0 || t.Any(char.IsDigit) && t.Length > 1)).Replace('’', '\''),
            @"'\s+", "'"));
        // Un nom du jeu commence par une majuscule : « od » relu sur une case agrandie est « Od ».
        return name.Length > 0 && char.IsLower(name[0]) ? char.ToUpperInvariant(name[0]) + name[1..] : name;
    }

    /// <summary>
    /// Nom sans le bruit des icônes : chiffres et signes collés devant (« 01 Orbe d'illusion », « +4 Minerai… », « (9 Cuirasse… » :
    /// le nombre dessiné sur l'icône), signes seuls derrière. Même règle que le site (MarketCatalog.CleanName).
    /// </summary>
    public static string CleanName(string name)
    {
        var tokens = name.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
        // Débris de l'icône devant le nom : un caractère seul, sans lettre, ou fermé par « ) » sans « ( » (« VU) Fruit frais »).
        while (tokens.Count > 1 && (tokens[0].Length == 1 || !tokens[0].Any(char.IsLetter) || tokens[0].EndsWith(')') && !tokens[0].Contains('('))) tokens.RemoveAt(0);
        while (tokens.Count > 1 && !tokens[^1].Any(char.IsLetterOrDigit) && !tokens[^1].Any(c => c is '.' or '…')) tokens.RemoveAt(tokens.Count - 1);
        var text = string.Join(' ', tokens);
        var start = 0;
        while (start < text.Length && !char.IsLetter(text[start])) start++;
        return text[start..].TrimEnd('@', '%', '©', '®', '#', '*', '~', '^', ' ');
    }

    /// <summary>
    /// Un nombre écrit en groupes (« 1 490 000 ») : les chiffres des mots recollés. L'icône des Kinah devant est parfois lue
    /// « 0 », « O » ou « © », seule ou collée au nombre (« 01493 878 ») : un prix ne commence jamais par 0.
    /// </summary>
    static long? Number(List<OcrWord> cell)
    {
        var parts = cell.OrderBy(w => w.X).Select(w => w.Text.Trim()).Where(t => t.Length > 0 && Letters(t) <= 1).ToList();
        if (parts.Count == 0 || parts.Any(t => Letters(t) == 1 && Digits(t).Length > 0 && !IsIcon(t))) return null;  // « 2j12h » : une durée
        var digits = string.Concat(parts.Select(Digits)).TrimStart('0');
        return digits.Length is > 0 and <= 13 && long.TryParse(digits, out var n) ? n : null;
    }

    static bool IsIcon(string t) => t.Length > 1 && t[0] is 'O' or 'o' or 'Q' or '©' or '@' or '®' && t[1..].All(char.IsDigit);

    /// <summary>Mots regroupés en lignes : même hauteur à une demi-hauteur de texte près, de haut en bas.</summary>
    static List<List<OcrWord>> Lines(List<OcrWord> words, double height)
    {
        var lines = new List<List<OcrWord>>();
        foreach (var w in words.OrderBy(Center))
        {
            var line = lines.LastOrDefault(l => Math.Abs(l.Average(Center) - Center(w)) < height * 0.6);
            if (line is null) lines.Add([w]);
            else line.Add(w);
        }
        return lines;
    }

    static double Center(OcrWord w) => w.Y + w.Height / 2;

    static string Fold(string s)
    {
        var d = s.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        return new string(d.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && char.IsLetter(c)).ToArray());
    }

    static string Digits(string s) => new(s.Where(char.IsDigit).ToArray());
    static int Letters(string s) => s.Count(char.IsLetter);
    static double Median(IEnumerable<double> values) => values.OrderBy(v => v).ToList() is { Count: > 0 } v ? v[v.Count / 2] : 16;
}
