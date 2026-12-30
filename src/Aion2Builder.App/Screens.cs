using System.Text.RegularExpressions;
using Aion2Builder.Analysis;
using Aion2Builder.Combat;
using Aion2Builder.GameData;
using Aion2Builder.Model;
using Aion2Builder.Storage;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using static Aion2Builder.App.Ui;

namespace Aion2Builder.App;

/// <summary>Pages de l'écran Craft (barre de gauche).</summary>
enum CraftPage { Overview, Recipe, New, Npc, Shopping, Uses, Chain }

/// <summary>Pages de l'écran HdV (barre de gauche).</summary>
enum MarketPage { Prices, Chart, Add, Stock, Removed }

enum Screen { Import, Home, Stats, Gear, Skills, Build, Combat, Daeva, Pets, Simulate, Progress, Details, Gather, Market, Inventory, Craft }

/// <summary>Sous-pages de l'écran Équipement (sous-menu du rail).</summary>
enum GearPage { Overview, Roadmap, Pieces, Enchant, Stones, Arcana, Optimize }

/// <summary>Sous-pages de l'écran Compétences.</summary>
enum SkillPage { Overview, Specs, Moves, Stigmas, Macro, Auras }

/// <summary>Sous-pages de l'écran Build.</summary>
enum BuildPage { Compare, Rotations, Differences }

/// <summary>Barre secondaire d'un écran (à côté du rail) : titre, boutons de l'en-tête, puis ses lignes.</summary>
sealed record SidePanel(string Title, Control? Actions, Control Body);

/// <summary>Récolte du compte lue sur Aion 2 Todo : les jours (tous les PC), si une clé est reliée, et l'état de la lecture.</summary>
sealed record AccountGather(IReadOnlyList<GatherDay> Days, bool Linked, string? Status);

/// <summary>État de l'interface : écran, sélections et blocs repliés (hors rapport).</summary>
sealed class UiState
{
    public Screen Screen { get; set; } = Screen.Home;
    public GearPage GearPage { get; set; } = GearPage.Overview;
    public SkillPage SkillPage { get; set; } = SkillPage.Overview;
    public BuildPage BuildPage { get; set; } = BuildPage.Compare;
    /// <summary>Combat : le tableau de tous les combats au lieu du détail d'un combat.</summary>
    public bool CombatList { get; set; }
    public string? Slot { get; set; }
    public string? Stat { get; set; }
    public string? Skill { get; set; }
    public int? Board { get; set; }
    public string? Genus { get; set; }
    /// <summary>Familiers → « Où farmer » : toutes les espèces (sinon celle à farmer en premier) ; jusqu'au niveau 3 (sinon le niveau suivant).</summary>
    public bool PetFarmAll { get; set; }
    public bool PetFarmMax { get; set; }
    /// <summary>Récolte : le jour montré (« AAAA-MM-JJ », « 7 » ou « 30 » derniers jours ; null : le plus récent) et le serveur.</summary>
    public string? GatherDay { get; set; }
    public string? GatherServer { get; set; }
    /// <summary>Récolte : le perso dont le stock (sac et coffre, Pet Meter) est montré ; null : le perso ouvert.</summary>
    public string? GatherStockChar { get; set; }
    /// <summary>Récolte → Prix HdV : l'objet dont la courbe est montrée, le relevé à confirmer avant retrait, la saisie en cours.</summary>
    public string? MarketItem { get; set; }
    /// <summary>Récolte → Prix HdV : le marché montré (« Bakarma », « *eu » inter-serveurs) ; null : le serveur du perso ouvert.</summary>
    public string? MarketMarket { get; set; }
    public int? MarketConfirm { get; set; }
    public string? MarketPick { get; set; }
    public string? MarketPriceText { get; set; }
    public string? MarketError { get; set; }
    /// <summary>Récolte → Prix HdV : filtres des derniers prix (texte cherché, rang du jeu « Rare »…, type « Récolte »…).</summary>
    public string? MarketQuery { get; set; }
    public string? MarketGrade { get; set; }
    public string? MarketKind { get; set; }
    /// <summary>HdV, derniers prix : groupes dépliés (Récolte, Équipement, Fabrication, Noté par les joueurs) ; la récolte d'abord.</summary>
    public HashSet<string> MarketOpen { get; } = ["Récolte"];
    /// <summary>Prix HdV en graphique au lieu de la liste : les objets tracés (une case par couleur, gardée tant que l'objet reste
    /// tracé), la période en jours (0 : tout) et l'évolution en % au lieu du prix.</summary>
    /// <summary>Page ouverte de l'écran HdV (barre de gauche).</summary>
    public MarketPage MarketPage { get; set; }
    public string?[] MarketSeries { get; } = new string?[8];
    public int MarketDays { get; set; } = 30;
    public bool MarketPercent { get; set; }
    /// <summary>Écran Inventaire : le perso montré, le texte cherché, le rangement (« sac », « coffre », « autres » ; null : tout).</summary>
    public string? InventoryChar { get; set; }
    public string? InventoryQuery { get; set; }
    public string? InventoryPlace { get; set; }
    /// <summary>Famille ouverte de l'écran Inventaire (null : tout), et l'objet choisi (son numéro du jeu).</summary>
    public string? InventoryFamily { get; set; }
    public long? InventoryItem { get; set; }
    /// <summary>Écran Inventaire : noms tapés pour les objets sans nom (gardés d'un affichage à l'autre), et le dernier message.</summary>
    public Dictionary<long, string> InventoryNames { get; } = [];
    public string? InventoryNameStatus { get; set; }
    /// <summary>Écran Craft : texte cherché, filtre (null toutes, « make » faisables, « gain » rentables), formulaire de recette,
    /// dernière erreur, et la recette qu'on vient de retirer (rétablissable).</summary>
    public string? CraftQuery { get; set; }
    /// <summary>Craft · « Que fabriquer avec… » : le nom de ressource tapé.</summary>
    public string? CraftUse { get; set; }
    /// <summary>Craft · « Chaîne d'un équipement » : la pièce choisie (son premier palier, nom plié) et le but (nom plié ; null : le dernier palier).</summary>
    public string? CraftChainLine { get; set; }
    public string? CraftChainGoal { get; set; }
    /// <summary>Craft · « Chaîne d'un équipement » : comment compter (null : en moyenne ; « best » : au mieux ; « wide » : en comptant large).</summary>
    public string? CraftChainCount { get; set; }
    /// <summary>Craft · « Chaîne d'un équipement » : la pièce qu'un transfert demande en plus, par ligne (nom plié du premier palier) :
    /// true achetée à l'hôtel, false fabriquée ; absente : le moins cher des deux.</summary>
    public Dictionary<string, bool> CraftChainBuy { get; } = [];
    public string? CraftFilter { get; set; }
    /// <summary>Craft : métier montré (Forge, Armure…, « Notées par les joueurs ») ; null : tous.</summary>
    public string? CraftProfession { get; set; }
    /// <summary>Craft : groupes de la liste dépliés (ceux de plus de 8 recettes sont repliés au départ).</summary>
    public HashSet<string> CraftOpen { get; } = [];
    /// <summary>Page ouverte de l'écran Craft, et la recette ouverte (son numéro).</summary>
    public CraftPage CraftPage { get; set; }
    public int? CraftRecipe { get; set; }
    public CraftDraft CraftDraft { get; set; } = new();
    public string? CraftError { get; set; }
    public (int Id, string Name)? CraftUndo { get; set; }
    /// <summary>Compte rendu de la dernière capture de recette lue (ce qui a été lu, complété, ce qui reste à compléter).</summary>
    public string? CraftShotStatus { get; set; }
    /// <summary>Page d'une recette → « Simuler une série » : la recette, le nombre de fabrications et le prix de vente saisis.</summary>
    public (int Recipe, string Qty, string Price) CraftSim { get; set; } = (0, "10", "");
    /// <summary>Écran Craft : ingrédients sortis du coût (« id de recette:clé »), comme l'arme précédente qu'on a déjà ; gardés dans ui.json.</summary>
    public HashSet<string> CraftSkip { get; } = [];
    /// <summary>Écran Craft : ingrédients fabriqués par leur recette plutôt qu'achetés (« recette:clé »), gardés dans tes réglages.</summary>
    public HashSet<string> CraftMake { get; } = [];
    /// <summary>Écran Craft : recettes épinglées (une carte chacune en haut de la vue d'ensemble), gardées dans tes réglages.</summary>
    public HashSet<int> CraftPins { get; } = [];
    /// <summary>Courbes des cartes épinglées dont l'affichage est inversé (« recette:sell », « recette:cost », « recette:clé », « recette:% »).</summary>
    public HashSet<string> CraftPinLines { get; } = [];
    /// <summary>Craft → Courses : les séries gardées (recette → nombre de fabrications), gardées dans tes réglages.</summary>
    public Dictionary<int, int> CraftRuns { get; } = [];
    /// <summary>Craft : alertes des crafts épinglés (recette → seuil de gain, vente sous le prix plancher), gardées dans tes réglages.</summary>
    public Dictionary<int, CraftAlert> CraftAlerts { get; } = [];
    /// <summary>Craft : ta maîtrise par personnage puis par métier, tapée à la main (rien ne la donne), gardée dans tes réglages.</summary>
    public Dictionary<string, Dictionary<string, int>> CraftMastery { get; } = [];
    /// <summary>Écran Craft → « Objets du PNJ » : saisie d'un objet (nom, prix, onglet), erreur, liste dépliée.</summary>
    public string NpcName { get; set; } = "";
    public string NpcPrice { get; set; } = "";
    public string NpcTab { get; set; } = "";
    public string? NpcError { get; set; }
    public bool HomeHow { get; set; }
    public bool StatsHow { get; set; }
    /// <summary>Listes longues (prochains points, prochaines cases) affichées en entier.</summary>
    public bool AllNext { get; set; }
    /// <summary>Daevanion : route conçue depuis le centre au lieu du plan à partir du plateau actuel.</summary>
    public bool DaevaRoute { get; set; }
    /// <summary>Détails : afficher aussi les simples informations.</summary>
    public bool ShowInfo { get; set; }
    /// <summary>Détails rangés par ressource (ce que chaque conseil demande) plutôt que par écran.</summary>
    public bool ByNeed { get; set; }
    /// <summary>Stats : afficher aussi les stats qui ne comptent pas pour la classe.</summary>
    public bool AllStats { get; set; }
    public bool SkillsMore { get; set; }
    public bool SkillBonus { get; set; }
    public bool SkillNext { get; set; }
    /// <summary>Simulation « et si » : changements appliqués à une copie du personnage.</summary>
    public SimulationOptions Sim { get; set; } = new();
    /// <summary>Rotations simulées de l'écran Build : 1 cible ou 4.</summary>
    public int RotationTargets { get; set; } = 1;
    /// <summary>Combat : combat ouvert (null = historique), séance dont le global est ouvert, sort sélectionné.</summary>
    public int? CombatIndex { get; set; }
    public int? CombatGroup { get; set; }
    public string? CombatSkill { get; set; }
    /// <summary>Combat : joueur du groupe comparé sur la frise de rotation (null : le meilleur DPS de ta classe, sinon le meilleur DPS).</summary>
    public string? CombatRival { get; set; }
    /// <summary>Combat : onglet ouvert — null : toi, « * » : le groupe, sinon un joueur du combat (son nom, sinon sa classe et son numéro).</summary>
    public string? CombatPlayer { get; set; }
    /// <summary>Détails : conseil choisi (son titre), montré en entier dans l'inspecteur.</summary>
    public string? DetailsItem { get; set; }
    /// <summary>Combat : boss de la courbe d'apprentissage (null : celui que tu as le plus essayé).</summary>
    public string? CombatBoss { get; set; }
    /// <summary>Progression : la comparaison côte à côte avec un autre perso (fichier enregistré) au lieu des courbes.</summary>
    public bool ProgressCompare { get; set; }
    public string? CompareWith { get; set; }
    public HashSet<Area> Collapsed { get; } = [];
    /// <summary>Sections repliables ouvertes (refonte visuelle), par identifiant.</summary>
    public HashSet<string> Open { get; } = [];
}

/// <summary>
/// Écrans de la refonte « IDE » : pour chacun, le contenu central et l'inspecteur de droite.
/// Le rapport (<see cref="AdviceReport"/>) ne change pas ; seuls la présentation et la navigation changent.
/// </summary>
sealed partial class ScreenViews(GameDatabase db, AdviceReport r, PlayerInputs inputs, UiState s,
    Action<Action<UiState>> update, Action<PlayerInputs> onInputs, string? petKeyHint, Action<string?> onPets,
    IReadOnlyList<ProgressPoint> progress, Func<SimulationOptions, AdviceReport> simulate,
    IReadOnlyList<(string Path, CombatLog Log)> combats, Action importCombat, Action<string> deleteCombat, Action reloadCombats, Action refresh,
    IReadOnlyList<SavedPeer> savedPeers, Action<string, string> addPeer, Action<string> removePeer, Action importInGame,
    AccountGather accountGather, Action<string, string?, Control> openPlayer, MarketState market)
{
    public static readonly (Screen Screen, string Title, string Short)[] Nav =
    [
        (Screen.Home, "Accueil", "Accueil"), (Screen.Stats, "Stats", "Stats"), (Screen.Gear, "Équipement", "Équip."),
        (Screen.Skills, "Compétences", "Compét."), (Screen.Build, "Build et rotation", "Build"), (Screen.Combat, "Combat (Pet Meter, NotMeter)", "Combat"), (Screen.Gather, "Récolte (Pet Meter)", "Récolte"), (Screen.Inventory, "Inventaire : ton sac et ton coffre (Pet Meter)", "Invent."), (Screen.Craft, "Craft : fabriquer ou vendre les ingrédients", "Craft"), (Screen.Market, "Hôtel des ventes : prix de la communauté", "HdV"), (Screen.Daeva, "Daevanion", "Daeva."), (Screen.Pets, "Familiers", "Famil."),
        (Screen.Simulate, "Simulation « et si »", "Et si"), (Screen.Progress, "Progression", "Prog."),
        (Screen.Details, "Détails", "Détails"),
    ];

    public static readonly (GearPage Page, string Title, string Short)[] GearPages =
    [
        (GearPage.Overview, "Vue d'ensemble", "Vue"), (GearPage.Roadmap, "Feuille de route", "Route"), (GearPage.Pieces, "Pièces et sources", "Pièces"),
        (GearPage.Enchant, "Enchantement", "Enchant."), (GearPage.Stones, "Pierres et gravures", "Pierres"), (GearPage.Arcana, "Arcanes", "Arcanes"),
        (GearPage.Optimize, "Optimisation des stats", "Optim."),
    ];

    public static readonly (SkillPage Page, string Title)[] SkillPages =
    [
        (SkillPage.Overview, "Vue d'ensemble"), (SkillPage.Specs, "Spécialisations"), (SkillPage.Moves, "Déplacements"),
        (SkillPage.Stigmas, "Stigmas"), (SkillPage.Macro, "Macro"), (SkillPage.Auras, "Auras de recharge"),
    ];

    public static readonly (BuildPage Page, string Title)[] BuildPages =
    [
        (BuildPage.Compare, "Les deux builds"), (BuildPage.Rotations, "Rotations simulées"), (BuildPage.Differences, "Différences"),
    ];

    /// <summary>Icônes des lignes de la barre secondaire (tracés 14 × 14, trait seul).</summary>
    static class Icons
    {
        public const string Grid = "M2 2h4v4H2zM8 2h4v4H8zM2 8h4v4H2zM8 8h4v4H8z";
        public const string Route = "M2 12c3 0 3-4 5-4s2-4 5-4M2 12h.01M12 4h.01";
        public const string Box = "M2 5l5-3 5 3v5l-5 3-5-3zM2 5l5 3 5-3M7 8v5";
        public const string Up = "M7 12V3M3.5 6.5L7 3l3.5 3.5";
        public const string Gem = "M4 2h6l2 3-5 7-5-7zM2 5h10";
        public const string List = "M2 3h10M2 7h10M2 11h10";
        public const string Swap = "M2 4h9M8 1.5L11 4 8 6.5M12 10H3M6 7.5L3 10l3 2.5";
        public const string Shield = "M7 1.5l5 2v3.5c0 3-2.2 4.8-5 5.5-2.8-.7-5-2.5-5-5.5V3.5z";
        public const string Board = "M2 2h10v10H2zM2 7h10M7 2v10";
        public const string Play = "M3 2l9 5-9 5z";
        public const string Diff = "M4 2v10M10 2v10M1.5 5h5M7.5 9h5";
        public const string Card = "M3 1.5h8v11H3zM5 5h4M5 8h4M5 10.5h2";
        public const string Star = "M7 1.5l1.7 3.5 3.8.5-2.8 2.6.7 3.8L7 10.1l-3.4 1.8.7-3.8L1.5 5.5l3.8-.5z";
        public const string Search = "M6 2.5a3.5 3.5 0 1 0 0 7 3.5 3.5 0 0 0 0-7zM8.6 8.6L12 12";
        public const string Steps = "M1.5 12h3V9h3V6h3V3h2.5";
    }

    /// <summary>Barre secondaire de l'écran ouvert (sous-pages, combats, plateaux…), null pour les écrans d'une seule page.</summary>
    public SidePanel? Side() => s.Screen switch
    {
        Screen.Gear => GearSide(),
        Screen.Combat => CombatSide(),
        Screen.Daeva => DaevaSide(),
        Screen.Skills => SkillsSide(),
        Screen.Build => BuildSide(),
        Screen.Craft => CraftSide(),
        Screen.Market => MarketSide(),
        Screen.Inventory => InventorySide(),
        _ => null,
    };

    /// <summary>Ce qui suit l'écran dans le fil d'Ariane : la sous-page, le combat ou le plateau ouvert.</summary>
    public string? Crumb() => s.Screen switch
    {
        Screen.Gear => GearPages.First(p => p.Page == s.GearPage).Title,
        Screen.Skills => SkillPages.First(p => p.Page == s.SkillPage).Title,
        Screen.Build => BuildPages.First(p => p.Page == s.BuildPage).Title,
        Screen.Daeva => SelectedBoard?.Board.Name,
        Screen.Combat => s.CombatList ? "Tous les combats"
            : CombatLogShown is { } log ? s.CombatGroup is not null ? $"Séance · {log.Target}" : $"{log.Target} · {log.ImportedAtUtc.ToLocalTime():HH:mm}" : null,
        Screen.Craft => market.Linked && market.Data is not null ? CraftCrumb() : null,
        Screen.Market => market.Linked && market.Data is not null ? MarketPageTitle(s.MarketPage) : null,
        _ => null,
    };

    /// <summary>
    /// Ligne de la barre secondaire : icône, titre, badge à droite, aperçu dessous (et un contrôle en plus) ; la ligne ouverte
    /// a le trait de couleur secondaire à gauche et le fond « dim », comme un nœud ouvert dans l'explorateur d'un éditeur.
    /// </summary>
    Control SideItem(string? icon, string title, string? badge, IBrush? badgeColor, string? preview, bool selected, Action open, Control? extra = null, string? tip = null)
    {
        // Titre sur deux lignes au plus : des noms proches (« Épée du Roi dragon blanc / sage ») restent distincts.
        var head = T(title, 13, selected ? Tok.Text : Tok.Text2, selected ? FontWeight.SemiBold : FontWeight.Normal, wrap: true);
        head.MaxLines = 2;
        head.TextTrimming = TextTrimming.CharacterEllipsis;
        var text = new StackPanel { Spacing = 2, Children = { head } };
        // Aperçu sur deux lignes au plus (coupé avec « … » au-delà) plutôt que tronqué à la largeur de la barre.
        if (preview is not null) text.Children.Add(new TextBlock { Text = preview, FontSize = 11, Foreground = Tok.Muted, TextWrapping = TextWrapping.Wrap, MaxLines = 2, TextTrimming = TextTrimming.CharacterEllipsis });
        if (extra is not null) text.Children.Add(extra);
        var dock = new DockPanel();
        if (badge is not null)
        {
            var b = new Border
            {
                Background = Tok.HoverStrong, CornerRadius = new CornerRadius(3), Padding = new Thickness(6, 1), Margin = new Thickness(6, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Top, Child = T(badge, 11, badgeColor ?? Tok.Text2, FontWeight.SemiBold, mono: true),
            };
            DockPanel.SetDock(b, Dock.Right);
            dock.Children.Add(b);
        }
        if (icon is not null)
        {
            var glyph = new Avalonia.Controls.Shapes.Path
            {
                Data = Geometry.Parse(icon), Stroke = selected ? Accent.Main : Tok.Muted, StrokeThickness = 1.4, StrokeLineCap = PenLineCap.Round,
                StrokeJoin = PenLineJoin.Round, Width = 14, Height = 14, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 2, 8, 0),
            };
            DockPanel.SetDock(glyph, Dock.Left);
            dock.Children.Add(glyph);
        }
        dock.Children.Add(text);
        var row = Clickable(dock, open, selected ? Accent.Dim : null, selected ? null : Tok.Hover, new Thickness(12, 7, 10, 7));
        row.BorderBrush = selected ? Accent.Main : Brushes.Transparent;
        row.BorderThickness = new Thickness(2, 0, 0, 0);
        return tip is null ? row : Tip(row, tip);
    }

    static TextBlock SideGroup(string title) => Label(title).WithMargin(14, 12, 14, 4);

    public const string HowText = "Score global = moyenne pondérée des quatre notes. Stats : part de tes stats ajustables placée dans des stats " +
        "utiles à ta classe. Équipement : pièces au grade et au niveau attendus à ton étape. Compétences : niveaux visés atteints, pondérés par leur importance. " +
        "Daevanion : part des plateaux utiles déjà ouverte. Les actions sont classées par gain attendu / ressources dépensées.";

    public static string Title(Screen screen) => Nav.FirstOrDefault(n => n.Screen == screen).Title ?? "Import";

    public static int? ScoreOf(AdviceReport r, Screen screen) => screen switch
    {
        Screen.Home => r.Scores.Overall,
        Screen.Stats => r.Scores.Stats,
        Screen.Gear => r.Scores.Gear,
        Screen.Skills => r.Scores.Skills,
        Screen.Daeva => r.Scores.Daevanion,
        Screen.Pets => r.Pets.Progress,
        _ => null,
    };

    public static string ModeLabel(GameMode mode) => mode == GameMode.PvE ? "vue JcE" : "vue JcJ";

    /// <summary>Pièces qui demandent une action (barre d'état).</summary>
    public static int Todo(AdviceReport r) => r.Gear.Slots.Count(x => x.Status != SlotStatus.Ok && !(x.Status == SlotStatus.Empty && x.Priority <= 1));

    /// <summary>L'écran ouvert et son inspecteur ; en présentation Confort, la première page d'un écran s'ouvre sur l'essentiel.</summary>
    public (Control Content, Control? Inspector) Build()
    {
        var (content, inspector) = BuildScreenOf();
        return (Compose(content), inspector);
    }

    (Control Content, Control? Inspector) BuildScreenOf() => s.Screen switch
    {
        Screen.Home => (HomeScreen(), HomeInspector()),
        Screen.Gear => (GearScreen(), GearInspector()),
        Screen.Stats => (Stats(), StatInspector()),
        Screen.Skills => (Skills(), SkillInspector()),
        Screen.Build => (BuildScreen(), BuildInspector()),
        Screen.Combat => (CombatScreen(), CombatInspector()),
        Screen.Daeva => (Daeva(), DaevaInspector()),
        Screen.Pets => (Pets(), PetInspector()),
        Screen.Simulate => (Simulate(), SimulateInspector()),
        Screen.Progress => (ProgressScreen(), null),
        Screen.Gather => (GatherScreen(), null),
        Screen.Market => (MarketScreen(PetMeterGathering.Merge(accountGather.Days, PetMeterGathering.Load())), MarketInspector()),
        Screen.Inventory => (InventoryScreen(), InventoryInspector()),
        Screen.Craft => (CraftScreen(), null),
        _ => (Details(), DetailsInspector()),
    };

    string Mode => ModeLabel(r.Mode);

    // ----- Navigation depuis un conseil -----

    static (string Icon, IBrush Color) Sev(Severity severity) => severity switch
    {
        Severity.Critical => ("✕", Tok.Bad),
        Severity.Important => ("!", Tok.Warn),
        Severity.Advice => ("i", Tok.Info),
        _ => ("·", Tok.Muted),
    };

    /// <summary>
    /// Nom cité dans un texte : d'abord la dernière citation « … » (« remplace « DÉF » par « PV » » → PV),
    /// sinon la première mention (la plus longue à égalité : « Boost de DGT CRIT » avant « CRIT »).
    /// </summary>
    static string? Named(string text, IEnumerable<(string Key, string Name)> candidates)
    {
        var list = candidates.Where(c => c.Name.Length > 0).ToList();
        var quoted = list.Select(c => (c.Key, Index: text.LastIndexOf($"« {c.Name} »", StringComparison.Ordinal)))
            .Where(x => x.Index >= 0).OrderByDescending(x => x.Index).FirstOrDefault();
        if (quoted.Key is not null) return quoted.Key;
        return list.Select(c => (c.Key, c.Name, Match: Regex.Match(text, $@"(?<!\w){Regex.Escape(c.Name)}(?!\w)")))
            .Where(x => x.Match.Success).OrderBy(x => x.Match.Index).ThenByDescending(x => x.Name.Length)
            .Select(x => x.Key).FirstOrDefault();
    }

    public void Go(Finding f) => update(st =>
    {
        st.Screen = f.Area switch
        {
            Area.Gear or Area.Enchant => Screen.Gear,
            Area.Stats => Screen.Stats,
            Area.Skills => Screen.Skills,
            Area.Daevanion => Screen.Daeva,
            Area.Pets => Screen.Pets,
            _ => Screen.Details,
        };
        var text = $"{f.Title} {f.Action} {f.Detail}";
        switch (st.Screen)
        {
            case Screen.Gear:
                st.GearPage = f.Area == Area.Enchant ? GearPage.Enchant : GearPage.Overview;
                st.Slot =r.Gear.Slots.FirstOrDefault(x => f.Title.StartsWith(x.SlotName, StringComparison.Ordinal))?.Slot
                          ?? (f.Area == Area.Enchant ? r.Gear.Slots.Where(x => x.Status == SlotStatus.Enchant).OrderByDescending(x => x.Priority).FirstOrDefault()?.Slot : null)
                          ?? st.Slot;
                break;
            case Screen.Stats:
                st.Stat = Named(text, r.Stats.Stats.Select(x => (x.Def.Key, x.Def.Name))) ?? st.Stat;
                break;
            case Screen.Skills:
                st.Skill = Named(text, r.Skills.Skills.Select(x => (x.Skill.Name, x.Skill.Name))
                    .Concat(r.Skills.Stigmas.Select(x => (x.Skill.Name, x.Skill.Name)))) ?? st.Skill;
                break;
            case Screen.Daeva:
                st.Board = Named(text, r.Daevanion.Boards.Select(x => (x.Board.Id.ToString(), x.Board.Name))) is { } id ? int.Parse(id) : st.Board;
                break;
            case Screen.Pets:
                st.Genus = Named(text, r.Pets.Genera.Select(x => (x.Key, x.Name))) ?? st.Genus;
                break;
        }
    });

    void GoTo(Screen screen) => update(st => st.Screen = screen);

    // ----- Mise en page commune (refonte) : barre de section, puis des panneaux -----

    /// <summary>Page : barre de section (titre ; badges ou boutons à droite), puis les blocs espacés (les null sont sautés).</summary>
    static StackPanel Page(string title, Control? right, params Control?[] blocks)
    {
        var body = new StackPanel { Spacing = 14, Margin = new Thickness(20, 14, 20, 24) };
        foreach (var b in blocks)
            if (b is not null) body.Children.Add(b);
        return new StackPanel { Children = { SectionHeader(title, right, 20), body } };
    }

    /// <summary>Badges côte à côte (les null sont sautés).</summary>
    static StackPanel Badges(params Control?[] badges)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        foreach (var b in badges)
            if (b is not null) row.Children.Add(b);
        return row;
    }

    /// <summary>Tableau dans un panneau : en-tête de colonnes puis lignes, sans marge intérieure.</summary>
    static Border TableCard(string title, Control? right, Control header, IEnumerable<Control> rows)
    {
        var table = new StackPanel { Children = { header } };
        foreach (var row in rows) table.Children.Add(row);
        return Card(table, title, right, new Thickness(0));
    }

    /// <summary>
    /// « À faire en priorité » d'un écran : les trois actions les plus rentables de ses domaines, en cartes (liseré de
    /// gravité, titre, action) ; clic = l'endroit où agir ; le reste est dans Détails. Null s'il n'y a rien à faire.
    /// </summary>
    Control? TodoCards(params Area[] areas)
    {
        if (EssentialHere) return null;  // présentation Confort : ces actions sont déjà en tête de la page
        var todo = r.ActionPlan.Where(f => areas.Contains(f.Area) && !IsDone(f)).ToList();
        if (todo.Count == 0) return null;
        var head = new DockPanel();
        if (todo.Count > 3)
        {
            var more = Clickable(T($"{todo.Count - 3} autre{(todo.Count > 4 ? "s" : "")} dans Détails ›", 12, Accent.Main), () => GoTo(Screen.Details), hover: Tok.Hover, padding: new Thickness(4, 0));
            DockPanel.SetDock(more, Dock.Right);
            head.Children.Add(more);
        }
        head.Children.Add(Label("À faire en priorité"));
        var cards = new Avalonia.Controls.Primitives.UniformGrid { Columns = 3 };
        foreach (var f in todo.Take(3)) cards.Children.Add(ActionCard(f).WithMargin(0, 0, 10, 0));
        return new StackPanel { Spacing = 8, Children = { head, cards } };
    }

    /// <summary>Une action en carte : case « fait », domaine, titre, ce qu'il faut faire ; le détail chiffré en infobulle.</summary>
    Control ActionCard(Finding f)
    {
        var head = new DockPanel();
        var area = T(Fmt.Area(f.Area), 11, Tok.Muted, mono: true);
        DockPanel.SetDock(area, Dock.Right);
        head.Children.Add(area);
        head.Children.Add(Check(f));
        var body = new StackPanel
        {
            Spacing = 6,
            Children = { head, T(f.Title, 13, Tok.Text, FontWeight.SemiBold, wrap: true).WithLineHeight(1.3) },
        };
        if (f.Action is not null) body.Children.Add(T(f.Action, 12, Tok.Text2, wrap: true).WithLineHeight(1.4));
        var stripe = new Border { Width = 3, Background = LevelColor(f.Severity) };
        DockPanel.SetDock(stripe, Dock.Left);
        var card = Clickable(new DockPanel { Children = { stripe, new Border { Padding = new Thickness(12, 10), Child = body } } }, () => Go(f), Tok.Panel, Tok.TileHover, new Thickness(0));
        card.CornerRadius = new CornerRadius(Skin.Radius);
        card.BorderBrush = Tok.Border;
        card.BorderThickness = new Thickness(1);
        card.ClipToBounds = true;
        return Tip(card, f.Detail);
    }

    // ----- Accueil et Équipement : la fiche en silhouette -----

    static readonly (string Slot, int Row, int Col)[] DollLayout =
    [
        ("Helmet", 0, 0), ("Shoulder", 1, 0), ("Torso", 2, 0), ("Pants", 3, 0), ("Gloves", 4, 0), ("Boots", 5, 0), ("Cape", 6, 0),
        ("Necklace", 0, 3), ("Earring1", 1, 3), ("Earring2", 2, 3), ("Ring1", 3, 3), ("Ring2", 4, 3), ("Bracelet1", 5, 3), ("Bracelet2", 6, 3), ("Belt", 7, 3),
        ("MainHand", 6, 1), ("SubHand", 6, 2), ("Rune1", 7, 1), ("Amulet", 7, 2), ("Rune2", 7, 0),
    ];

    SlotPlan? SelectedSlot => r.Gear.Slots.FirstOrDefault(x => x.Slot == s.Slot)
                              ?? r.Gear.Slots.Where(x => x.Status != SlotStatus.Ok).OrderByDescending(x => x.Priority).FirstOrDefault()
                              ?? r.Gear.Slots.FirstOrDefault();

    Control Doll()
    {
        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("200,*,*,200"), ColumnSpacing = 12, RowSpacing = 5, VerticalAlignment = VerticalAlignment.Top,
        };
        for (var i = 0; i < 8; i++) grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        // Place étroite (Équipement avec sa barre et l'inspecteur ouverts) : quatre colonnes égales, sinon les cases du centre
        // (arme, main secondaire, rune, amulette) tombent à 80 px et leur texte se chevauche.
        grid.SizeChanged += (_, e) =>
        {
            var side = e.NewSize.Width < 760 ? new GridLength(1, GridUnitType.Star) : new GridLength(200);
            if (grid.ColumnDefinitions[0].Width == side) return;
            grid.ColumnDefinitions[0].Width = side;
            grid.ColumnDefinitions[3].Width = side;
        };

        // Au centre de la silhouette : le tableau de bord sur l'accueil, l'état de l'équipement sur l'écran Équipement.
        var center = s.Screen == Screen.Home ? HomeCenter() : GearCenter();
        Grid.SetRow(center, 0);
        Grid.SetRowSpan(center, 6);
        Grid.SetColumn(center, 1);
        Grid.SetColumnSpan(center, 2);
        grid.Children.Add(center);

        var selected = s.Screen == Screen.Gear ? SelectedSlot?.Slot : null;
        foreach (var (slot, row, col) in DollLayout)
        {
            var plan = r.Gear.Slots.FirstOrDefault(x => x.Slot == slot);
            if (plan is null || slot == "Rune2" && plan.Item is null) continue;
            var tile = SlotTile(plan, plan.Slot == selected);
            Grid.SetRow(tile, row);
            Grid.SetColumn(tile, col);
            grid.Children.Add(tile);
        }
        if (s.Screen != Screen.Home) return grid;
        // Sur l'accueil, la signification des lettres des pièces (l'écran Équipement la donne dans son cadre central).
        return new StackPanel { Spacing = 10, Children = { grid, LetterLegend() } };
    }

    /// <summary>Une ligne : chaque lettre de pièce dans sa couleur, suivie de ce qu'elle veut dire.</summary>
    static Control LetterLegend()
    {
        var line = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center };
        foreach (var (code, color, text) in new[]
        {
            ("E", Tok.Bad, "vide"), ("W", Tok.Warn, "à remplacer ou en retard"), ("I", Tok.Info, "à enchanter"),
            ("G", Tok.Warn, "gravures ou pierres à revoir"), ("✓", Tok.Good, "rien à faire"),
        })
            line.Children.Add(new StackPanel
            {
                Orientation = Orientation.Horizontal, Spacing = 5, Margin = new Thickness(8, 0),
                Children = { T(code, 11, color, FontWeight.SemiBold, mono: true), T(text, 11, Tok.Muted) },
            });
        return line;
    }

    (string Label, int Value, Screen Screen)[] AreaScores =>
    [
        ("Stats", r.Scores.Stats, Screen.Stats), ("Équipement", r.Scores.Gear, Screen.Gear),
        ("Compétences", r.Scores.Skills, Screen.Skills), ("Daevanion", r.Scores.Daevanion, Screen.Daeva),
    ];

    /// <summary>Accueil : la silhouette, la note globale et le nombre d'actions en badges.</summary>
    Control HomeScreen()
    {
        var (advice, important, _) = Fmt.Counts(r.Findings);
        // Résumé à coller dans Discord (pour conseiller un ami ouvert depuis « Joueurs du combat », ou te montrer) : un clic le copie.
        var copyLabel = T("copier le résumé", 12, Accent.Main, FontWeight.SemiBold, mono: true);
        Control? copy = null;
        copy = Tip(Clickable(copyLabel, async () =>
        {
            if (TopLevel.GetTopLevel(copy)?.Clipboard is not { } clip) return;
            await Avalonia.Input.Platform.ClipboardExtensions.SetTextAsync(clip, ReportMarkdown.Summary(r));
            copyLabel.Text = "✓ résumé copié";
        }, hover: Tok.HoverStrong, padding: new Thickness(6, 2)),
            "Copie un résumé court à coller dans Discord : note, 5 choses à faire d'abord, stats en retard. Pratique pour conseiller un ami.");
        return Page($"Accueil · {r.Character.Name} · {Mode}", Badges(
            copy,
            Tip(Badge($"score global {r.Scores.Overall}", Tok.Score(r.Scores.Overall)), HowText),
            Badge(advice == 0 ? "✓ aucun conseil" : Fmt.CountsText(r.Findings), important > 0 ? Tok.Warn : advice > 0 ? Tok.Text2 : Tok.Good)), Doll(), HomeWeek(), HomeToday());
    }

    /// <summary>« 15 min », « 1 h », « 1 h 30 » : un temps estimé, arrondi au quart d'heure.</summary>
    static string Hours(double h)
    {
        var minutes = (int)Math.Round(h * 4) * 15;
        return minutes < 60 ? $"{Math.Max(15, minutes)} min" : minutes % 60 == 0 ? $"{minutes / 60} h" : $"{minutes / 60} h {minutes % 60:00}";
    }

    /// <summary>
    /// Accueil : l'objectif de la semaine. Selon ton temps de jeu (3, 7 ou 15 h, gardé pour ce perso), les trois actions du plan
    /// d'action qui rapportent le plus et tiennent dans ce temps, une par ligne avec son gain (note globale par les « Et si »,
    /// niveau d'objet par la feuille de route) et son temps estimé ; en bas, le total et le palier de la feuille de route.
    /// </summary>
    Control HomeWeek()
    {
        var hours = inputs.WeekHours;
        var plan = WeekGoal.Plan(db, r, Route, hours, IsDone);
        var choices = db.Settings.Week.Choices.Count > 0 ? db.Settings.Week.Choices : [3, 7, 15];
        var choice = Tip(Choice(choices.Select(h => ($"{h} h", h == hours, (Action)(() => onInputs(inputs with { WeekHours = h }))))),
            "Ton temps de jeu par semaine sur ce perso : les actions choisies tiennent dedans (gardé pour ce perso).");
        var list = new StackPanel();
        var n = 0;
        foreach (var a in plan.Actions)
        {
            var gain = new StackPanel { Spacing = 1, VerticalAlignment = VerticalAlignment.Center };
            if (a.Note != 0) gain.Children.Add(T($"{(a.Note > 0 ? "+" : "")}{a.Note} note", 13, a.Note > 0 ? Tok.Good : Tok.Bad, FontWeight.SemiBold, mono: true));
            if (a.ItemLevel > 0) gain.Children.Add(T($"+{a.ItemLevel} niv. d'objet", 12, Tok.Good, FontWeight.SemiBold, mono: true));
            if (a.Other is { } other) gain.Children.Add(T(other, 12, other.StartsWith('≈') ? Tok.Good : Tok.Muted, mono: true));
            var text = new StackPanel { Spacing = 2, Children = { T(a.Title, 13, Tok.Text, FontWeight.Medium, wrap: true) } };
            if (a.Action is { } act) text.Children.Add(new TextBlock { Text = act, FontSize = 12, Foreground = Tok.Muted, TextWrapping = TextWrapping.Wrap, MaxLines = 2, TextTrimming = TextTrimming.CharacterEllipsis });
            var row = Clickable(ColumnsSpaced("20,130,*,64", 8, T($"{++n}", 13, Accent.Main, FontWeight.Bold, mono: true), gain, text,
                    T(Hours(a.Hours), 12, Tok.Text2, mono: true).AlignRight()),
                () => Go(a.Finding), hover: Tok.TileHover, padding: new Thickness(8, 7));
            row.BorderBrush = Tok.RowLine2;
            row.BorderThickness = new Thickness(0, 0, 0, 1);
            var why = a.Note != 0 || a.ItemLevel > 0
                ? (a.Note != 0 ? $"Note globale {plan.NoteNow} → {plan.NoteNow + a.Note} (même calcul que les « Et si »). " : "") +
                  (a.ItemLevel > 0 ? $"Niveau d'objet +{a.ItemLevel} (feuille de route : 1 niveau d'objet ou d'enchantement = 1 point). " : "")
                : "Gain non chiffré en note : le conseil, en détail :";
            list.Children.Add(Tip(row, $"{why}\n{string.Join("\n", a.Findings.Select(f => f.Detail.Replace('\n', ' ')))}\n" +
                                       $"Temps estimé : {Hours(a.Hours)} (repère grossier, settings.json → week).\nClic : l'endroit où agir."));
        }
        if (n == 0)
            list.Children.Add(T(r.ActionPlan.Any(f => !IsDone(f))
                ? $"Aucune action du plan ne tient en {hours} h : choisis plus de temps."
                : "✓ Rien d'important à faire cette semaine : tout est en ordre pour cette vue.", 13, Tok.Good, wrap: true).WithMargin(8, 8));
        else
        {
            var il = plan.ItemLevelNow;
            var total = $"≈ {Hours(plan.Hours)} sur {hours} h" +
                        (plan.Note > 0 ? $" · note {plan.NoteNow} → ≈ {plan.NoteNow + plan.Note}" : "") +
                        (plan.ItemLevel > 0 ? $" · niveau d'objet {Fmt.Big(il)} → {Fmt.Big(il + plan.ItemLevel)}" : "") +
                        (plan.Reaches is { } g ? $" : palier {Fmt.Big(g.Score)} atteint ({g.Unlocks})"
                            : plan.Next is { } next ? $" · palier suivant {Fmt.Big(next.Score)} (encore +{next.Score - il - plan.ItemLevel})" : "");
            list.Children.Add(Tip(T(total, 12, plan.Reaches is not null ? Tok.Good : Tok.Text2, mono: true, wrap: true).WithMargin(8, 8, 8, 2),
                "Parmi les conseils du plan d'action (les plus rentables d'abord), la combinaison de trois au plus qui tient dans ton temps de jeu " +
                "et vaut le plus. Temps : estimés selon ce que demande chaque action (gratuit, séance au mannequin, sortie en donjon…). " +
                "Gains : note globale par le calcul des « Et si » (additionnés : ≈), niveau d'objet et palier par la feuille de route (écran Équipement)."));
        }
        return Card(list, $"Objectif de la semaine · {hours} h de jeu", choice, new Thickness(6, 2, 6, 6));
    }

    /// <summary>
    /// Accueil, sous la silhouette : ta récolte du jour et ton dernier combat (Pet Meter), rien sans eux ; un clic ouvre l'écran.
    /// </summary>
    Control? HomeToday()
    {
        var cards = new List<Control>();
        Control Card2(string label, string value, IBrush? color, string sub, Action open, string tip) => Tip(Clickable(new Border
        {
            Background = Tok.Panel, BorderBrush = Tok.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Skin.Radius),
            Padding = new Thickness(14, 10),
            Child = new StackPanel { Spacing = 4, Children = { Label(label), T(value, 20, color ?? Tok.Text, FontWeight.SemiBold, mono: true), T(sub, 11, Tok.Muted, wrap: true) } },
        }, open, hover: Tok.HoverStrong), tip);

        var gameToday = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-7));  // jour de jeu : reset à 07:00 UTC
        if (PetMeterGathering.Merge(accountGather.Days, PetMeterGathering.Load()).FirstOrDefault(d => d.Date == gameToday) is { Servers: { Count: > 0 } servers } day)
        {
            var mine = servers.Values.Where(g => g.Chars?.Contains(r.Character.Name) == true).ToList();
            var g = PetMeterGathering.Sum(mine.Count > 0 ? mine : servers.Values);
            var radiant = (g.Items ?? []).Where(i => i.Rank == 4).Sum(i => i.Qty);
            cards.Add(Card2("Récolte du jour", $"{Fmt.Big(g.Count)} / {Fmt.Big(day.Cap)}", g.Count >= day.Cap ? Tok.Good : null,
                $"{Fmt.Plural(radiant, "éclatante")} · {Fmt.Big(g.Better)} au rang supérieur · {Fmt.Plural(g.Failed, "ratée")}",
                () => update(st => { st.Screen = Screen.Gather; st.GatherDay = day.Day; }), "Clic : la page Récolte, sur aujourd'hui."));
        }

        var own = Enumerable.Range(0, combats.Count)
            .Where(i => string.IsNullOrEmpty(combats[i].Log.Character) || string.Equals(combats[i].Log.Character, r.Character.Name, StringComparison.OrdinalIgnoreCase)).ToList();
        if (own.Count > 0)
        {
            var index = own.MaxBy(i => combats[i].Log.ImportedAtUtc);
            var log = combats[index].Log;
            var best = own.Where(i => combats[i].Log.Target == log.Target).Max(i => combats[i].Log.Dps);
            var share = log.Players is { Count: > 1 } players ? players.FirstOrDefault(p => p.Me)?.Share : null;
            cards.Add(Card2("Dernier combat", $"{Fmt.Big(log.Dps)} DPS", Accent.Main,
                $"{log.Target} · {Duration(log.Duration)} · {log.ImportedAtUtc.ToLocalTime():dd/MM HH:mm}" + (share is { } sh ? $" · ta part {Fmt.Pct(sh)}" : "") +
                (best > log.Dps ? $" · ton record ici : {Fmt.Big(best)}" : " · ton record ici"),
                () => update(st => { st.Screen = Screen.Combat; st.CombatIndex = index; st.CombatGroup = null; st.CombatSkill = null; st.CombatList = false; }),
                "Clic : le détail de ce combat dans l'écran Combat."));
        }
        if (cards.Count == 0) return null;
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 12 };
        for (var i = 0; i < cards.Count; i++)
        {
            Grid.SetColumn(cards[i], i);
            grid.Children.Add(cards[i]);
        }
        return grid;
    }

    /// <summary>Ce que mesure chaque note (survol des tuiles de l'Accueil).</summary>
    static string ScoreTip(Screen screen) => screen switch
    {
        Screen.Stats => "Note Stats : part de tes stats ajustables placée dans des stats utiles à ta classe. Clic : l'écran Stats.",
        Screen.Gear => "Note Équipement : tes pièces face au grade et au niveau attendus à ton étape. Clic : l'écran Équipement.",
        Screen.Skills => "Note Compétences : niveaux visés atteints, pondérés par l'importance de chaque compétence. Clic : l'écran Compétences.",
        _ => "Note Daevanion : part des plateaux utiles déjà ouverte. Clic : l'écran Daevanion.",
    };

    /// <summary>Accueil : les quatre notes (clic = écran), puis les actions les plus rentables (clic = l'endroit où agir).</summary>
    Control HomeCenter()
    {
        var tiles = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,*,*"), ColumnSpacing = 8 };
        var i = 0;
        foreach (var (label, v, screen) in AreaScores)
        {
            var tile = Clickable(new StackPanel
                {
                    Spacing = 4,
                    Children = { Label(Nav.First(n => n.Screen == screen).Short), T(v.ToString(), 22, Tok.Score(v), FontWeight.SemiBold, mono: true), RoundBar(v / 100.0, Tok.Score(v), 4) },
                },
                () => GoTo(screen), Tok.Panel, Tok.TileHover, new Thickness(12, 8, 12, 10));
            tile.CornerRadius = new CornerRadius(Skin.Radius);
            tile.BorderBrush = Tok.Border;
            tile.BorderThickness = new Thickness(1);
            Tip(tile, ScoreTip(screen));
            Grid.SetColumn(tile, i++);
            tiles.Children.Add(tile);
        }
        var actions = new StackPanel();
        var done = r.ActionPlan.Count(IsDone);
        foreach (var f in r.ActionPlan.Where(f => !IsDone(f)).Take(5)) actions.Children.Add(CompactAction(f));
        if (actions.Children.Count == 0) actions.Children.Add(T("✓ Rien d'important à faire : tout est en ordre pour cette vue.", 13, Tok.Good).WithMargin(4, 8));
        if (done > 0) actions.Children.Add(T($"{Fmt.Plural(done, "conseil coché", "conseils cochés")} « fait » depuis l'import : dans Détails.", 11, Tok.Muted, mono: true).WithMargin(8, 6, 0, 0));
        if (Achieved.Titles is { Count: > 0 } reached)
            actions.Children.Add(Tip(Clickable(T($"✓ {Fmt.Plural(reached.Count, "conseil réalisé", "conseils réalisés")} depuis l'import du {Achieved.Since.ToLocalTime():dd/MM}", 12, Tok.Good),
                    () => GoTo(Screen.Details), hover: Tok.HoverStrong, padding: new Thickness(8, 2)),
                "Ils ne ressortent plus de l'analyse de cet import :\n" + string.Join("\n", reached.Select(t => $"· {t}")) + "\nClic : la liste dans Détails."));
        var all = Tip(Clickable(T("tout voir ›", 12, Accent.Main), () => GoTo(Screen.Details), hover: Tok.HoverStrong, padding: new Thickness(4, 0)),
            $"Tous les conseils, par écran : {Fmt.CountsText(r.Findings)}, plus {Fmt.Plural(Fmt.Counts(r.Findings).Info, "info")}.");
        return new StackPanel { Spacing = 12, Children = { tiles, Card(actions, "À faire maintenant", all, new Thickness(6, 2, 6, 6)) } };
    }

    bool IsDone(Finding f) => inputs.IsDone(f.Title, r.Character.FetchedAtUtc);

    /// <summary>
    /// Conseils réalisés depuis l'import précédent (ils ne ressortent plus de l'analyse), et la date de cet import ; vide
    /// tant qu'il n'y a pas deux imports analysés dans ce mode.
    /// </summary>
    (List<string> Titles, DateTime Since) Achieved => achieved ??=
        progress.LastOrDefault(p => p.FetchedAtUtc == r.Character.FetchedAtUtc) is { } now
        && progress.LastOrDefault(p => p.FetchedAtUtc < now.FetchedAtUtc && p.Todo?.ContainsKey(r.Mode.ToString()) == true) is { } before
            ? (now.DoneSince(before, r.Mode.ToString()), before.FetchedAtUtc)
            : ([], default);
    (List<string> Titles, DateTime Since)? achieved;

    /// <summary>Coche / décoche « fait » (gardé jusqu'au prochain import du personnage).</summary>
    void ToggleDone(Finding f)
    {
        var done = inputs.DoneFor == r.Character.FetchedAtUtc ? inputs.Done.ToList() : [];
        if (!done.Remove(f.Title)) done.Add(f.Title);
        onInputs(inputs with { Done = done, DoneFor = r.Character.FetchedAtUtc });
    }

    /// <summary>Case à cocher dessinée (pas un caractère : « ☑ » sort en émoji violet selon la police).</summary>
    static Border Tick(bool on, double size = 16) => new()
    {
        Width = size, Height = size, CornerRadius = new CornerRadius(3), BorderThickness = new Thickness(1.5),
        BorderBrush = on ? Accent.Main : Tok.Muted, Background = on ? Accent.Main : Brushes.Transparent, VerticalAlignment = VerticalAlignment.Center,
        Child = on ? T("✓", size - 5, Tok.OnAccent, FontWeight.Bold).Centered() : null,
    };

    Border Check(Finding f)
    {
        var done = IsDone(f);
        var box = Clickable(T(done ? "☑" : "☐", 14, done ? Tok.Good : Tok.Muted), () => ToggleDone(f), hover: Tok.HoverStrong, padding: new Thickness(3, 0));
        box.CornerRadius = new CornerRadius(3);
        box.VerticalAlignment = VerticalAlignment.Top;
        return Tip(box, done ? "Fait : décoche si ce n'est pas le cas"
            : "Coche quand c'est fait. Le prochain import le vérifie tout seul : un conseil réalisé ne ressort plus et passe dans « réalisés ».");
    }

    /// <summary>Une action sur une ligne : case « fait », gravité, titre, zone ; le détail passe en infobulle.</summary>
    Border CompactAction(Finding f)
    {
        var (icon, color) = Sev(f.Severity);
        var row = Clickable(ColumnsSpaced("22,16,*,Auto", 6, Check(f), T(icon, 12, color, FontWeight.SemiBold, mono: true), T(f.Title, 13, weight: FontWeight.Medium),
                T(Fmt.Area(f.Area), 11, Tok.Muted, mono: true)),
            () => Go(f), hover: Tok.TileHover, padding: new Thickness(6, 6));
        row.BorderBrush = Tok.RowLine2;
        row.BorderThickness = new Thickness(0, 0, 0, 1);
        return Tip(row, $"{f.Detail}\n→ {f.Action}");
    }

    /// <summary>Équipement : palier, pièces à traiter par statut et gravures à revoir.</summary>
    Control GearCenter()
    {
        var g = r.Gear;
        var lines = new StackPanel { Spacing = 6 };
        if (g.NextStage is { } next)
            lines.Children.Add(new StackPanel
            {
                Spacing = 4, Margin = new Thickness(0, 0, 0, 6),
                Children =
                {
                    ColumnsSpaced("*,Auto", 8, T($"vers « {next.Name} »", 12, Tok.Text2), T($"niv. d'objet {r.Character.ItemLevel} / {next.MinItemLevel}", 12, Tok.Muted, mono: true)),
                    RoundBar(g.ProgressToNext(r.Character.ItemLevel), Accent.Main, 6),
                },
            });
        foreach (var (status, label) in new[] { (SlotStatus.Empty, "vide"), (SlotStatus.Replace, "à remplacer"), (SlotStatus.Weak, "en retard"), (SlotStatus.Enchant, "à enchanter") })
        {
            var slots = g.Slots.Where(x => x.Status == status).ToList();
            if (slots.Count == 0) continue;
            var (code, color) = StatusCode(status);
            lines.Children.Add(ColumnsSpaced("18,*", 8, T(code, 12, color, FontWeight.SemiBold, mono: true),
                T($"{(status == SlotStatus.Empty ? Fmt.Plural(slots.Count, "vide") : $"{slots.Count} {label}")} : {string.Join(", ", slots.OrderByDescending(x => x.Priority).Select(x => x.SlotName))}", 13, Tok.Text2, wrap: true)));
        }
        var engr = r.Engravings.Items.Count(e => e.NeedsWork);
        if (engr > 0)
            lines.Children.Add(ColumnsSpaced("18,*", 8, T("G", 12, Tok.Warn, FontWeight.SemiBold, mono: true), T($"{Fmt.Plural(engr, "pièce")} aux gravures à revoir (sous-page Pierres)", 13, Tok.Text2, wrap: true)));
        if (g.Slots.All(x => x.Status == SlotStatus.Ok) && engr == 0)
            lines.Children.Add(T("✓ Toutes les pièces sont au niveau de ton étape.", 13, Tok.Good));
        lines.Children.Add(T("Clique une pièce pour son détail dans l'inspecteur.", 12, Tok.Muted).WithMargin(0, 6, 0, 0));
        return Card(lines, $"Étape « {g.Stage.Name} »");
    }

    static (string Code, IBrush Color) StatusCode(SlotStatus status) => status switch
    {
        SlotStatus.Empty => ("E", Tok.Bad),
        SlotStatus.Replace or SlotStatus.Weak => ("W", Tok.Warn),
        SlotStatus.Enchant => ("I", Tok.Info),
        _ => ("✓", Tok.Good),
    };

    static IBrush StatusBrush(SlotStatus status) => StatusCode(status).Color;

    IBrush GradeBrush(EquippedItem? item) => item is null ? Tok.B("#6A6A72") : Tok.B(db.Grade(item.Grade).Color);

    // ----- Icônes officielles (CDN du jeu, voir IconCache) -----

    /// <summary>Icône d'une pièce, cadre et fond à la couleur de son grade comme sur le site officiel ; case grise pour un emplacement vide.</summary>
    Border ItemIcon(EquippedItem? item, double size = 20)
    {
        var color = GradeBrush(item);
        return IconCache.Box(item?.Icon, size, color, Tok.Alpha(color, 0.18));
    }

    /// <summary>Icône d'une compétence (cadre neutre : les compétences n'ont pas de grade), pâlie tant qu'elle n'est pas apprise.</summary>
    static Border SkillIcon(SkillInfo skill, double size = 20)
    {
        var box = IconCache.Box(skill.Icon, size, Tok.Border, Tok.Frame);
        if (!skill.Acquired) box.Opacity = 0.45;
        return box;
    }

    /// <summary>
    /// Icône de la compétence du perso qui porte ce nom ; si elle n'est pas dans l'import, une place vide de même taille (les
    /// noms restent alignés dans un tableau), ou rien quand <paramref name="keepPlace"/> est faux.
    /// </summary>
    Control? SkillIcon(string name, double size = 20, bool keepPlace = true) =>
        OwnSkill(name) is { } k ? SkillIcon(k, size) : keepPlace ? new Border { Width = size, Height = size } : null;

    /// <summary>Compétence de l'import par son nom (casse et apostrophes ignorées), sinon par le code du sort de ce nom (noms des combats du Pet Meter).</summary>
    SkillInfo? OwnSkill(string name)
    {
        if (ownSkills is null)
        {
            ownSkills = [];
            foreach (var k in r.Character.Skills) ownSkills.TryAdd(GameDatabase.NormalizeLabel(k.Name), k);
            var byId = r.Character.Skills.GroupBy(k => k.Id).ToDictionary(g => g.Key, g => g.First());
            foreach (var (code, spell) in db.Spells)
                if (byId.GetValueOrDefault(code / 10000 * 10000) is { } k)
                    ownSkills.TryAdd(GameDatabase.NormalizeLabel(spell.Name), k);
        }
        return ownSkills.GetValueOrDefault(GameDatabase.NormalizeLabel(name));
    }
    Dictionary<string, SkillInfo>? ownSkills;

    /// <summary>Icône puis texte ; le texte garde ses points de suspension (DockPanel, pas StackPanel).</summary>
    static Control WithIcon(Control? icon, Control text, double gap = 7)
    {
        if (icon is null) return text;
        icon.Margin = new Thickness(0, 0, gap, 0);
        DockPanel.SetDock(icon, Dock.Left);
        return new DockPanel { Children = { icon, text } };
    }

    Border SlotTile(SlotPlan p, bool selected)
    {
        var (code, color) = StatusCode(p.Status);
        var engraving = r.Engravings.For(p.Slot);
        // Icône de la pièce, cadre à la couleur de son grade (remplace le liseré de grade).
        var bar = ItemIcon(p.Item, 24);
        bar.Margin = new Thickness(0, 0, 9, 0);
        // « G » : gravures d'âme ou pierres à revoir, en plus du statut de la pièce.
        var codeText = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Margin = new Thickness(9, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        if (engraving is { NeedsWork: true }) codeText.Children.Add(T("G", 11, Tok.Warn, FontWeight.SemiBold, mono: true));
        if (engraving is not { NeedsWork: true } || p.Status != SlotStatus.Ok) codeText.Children.Add(T(code, 11, color, FontWeight.SemiBold, mono: true));
        DockPanel.SetDock(bar, Dock.Left);
        DockPanel.SetDock(codeText, Dock.Right);
        var power = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5 };
        power.Children.Add(T(p.Item is null ? "—" : p.Power.ToString(), 13, mono: true));
        if (p.Item is not null) power.Children.Add(T($"+{p.Item.EnchantLevel}", 13, Tok.Muted, mono: true));
        // Coupé à sa place : une case étroite ne laisse pas le niveau déborder sur la lettre d'état.
        var dock = new DockPanel { Children = { bar, codeText, new StackPanel { ClipToBounds = true, Children = { T(p.SlotName, 11, Tok.Muted), power } } } };

        var tile = Clickable(dock, () => update(st => { if (st.Screen != Screen.Gear) st.GearPage = GearPage.Overview; st.Screen = Screen.Gear; st.Slot = p.Slot; }),
            selected ? Accent.Dim : Tok.Panel, selected ? null : Tok.TileHover, new Thickness(9, 6));
        tile.CornerRadius = new CornerRadius(3);
        tile.BorderBrush = selected ? Accent.Main : Tok.Border;
        tile.BorderThickness = new Thickness(1);
        var tip = p.Item is null
            ? $"{p.SlotName} : emplacement vide (E)"
            : $"{p.Item.Name} — {db.Grade(p.Item.Grade).Name}, niveau d'objet {p.Power}, +{p.Item.EnchantLevel}\n" +
              "État : " + string.Join(" · ", new[]
              {
                  p.Status != SlotStatus.Ok ? $"{code} = {Fmt.Status(p.Status).ToLowerInvariant()}" : null,
                  engraving is { NeedsWork: true } ? "G = gravures ou pierres à revoir" : null,
              }.OfType<string>().DefaultIfEmpty("✓ = rien à faire")) + "\n" +
              string.Join("\n", p.Item.MainStats.Select(e => e.Raw)) +
              (engraving is null ? "" : EngravingTip(engraving));
        return Tip(tile, tip);
    }

    static string EngravingTip(ItemEngraving e)
    {
        var text = "";
        if (e.HasSoulBinding)
            text += $"\nGravures d'âme · lien d'âme {Fmt.Num(e.SoulBindRate ?? 0)} %\n" + string.Join("\n", e.SoulLines.Select(EngravingAdvisor.Describe));
        else if (e.SoulLines.Count > 0)
            text += "\nOptions fixes\n" + string.Join("\n", e.SoulLines.Select(EngravingAdvisor.Describe));
        if (e.Stones.Count > 0 || e.StoneSlots > 0)
            text += $"\nPierres {e.Stones.Count}/{e.StoneSlots}\n" + string.Join("\n", e.Stones.Select(EngravingAdvisor.Describe));
        return e.NeedsWork ? text + "\nG = gravures à revoir (détail dans l'inspecteur)" : text;
    }

    static IBrush VerdictBrush(LineVerdict v) => v switch { LineVerdict.Good => Tok.Good, LineVerdict.Poor => Tok.Bad, _ => Tok.Warn };

    static string VerdictIcon(LineVerdict v) => v switch { LineVerdict.Good => "✓", LineVerdict.Poor => "✕", _ => "~" };

    static IBrush ActionBrush(ItemEngraving e) => e.Action switch
    {
        SoulAction.Reset => Tok.Bad,
        SoulAction.Sync => Tok.Warn,
        SoulAction.RaiseRate => Tok.Info,
        SoulAction.Skip => Tok.Muted,
        SoulAction.Locked when e.PoorLines.Any() => Tok.Warn,
        _ => Tok.Good,
    };

    static IBrush TodoBrush(ItemEngraving e) => e.Action switch
    {
        SoulAction.Reset => Tok.Bad,
        SoulAction.Sync => Tok.Warn,
        SoulAction.Skip => Tok.Muted,
        _ => e.StoneAdvice is not null ? Tok.Warn : e.Action == SoulAction.RaiseRate ? Tok.Info : Tok.Muted,
    };

    /// <summary>Action courte pour le tableau des gravures.</summary>
    static string ActionShort(ItemEngraving e)
    {
        var soul = e.Action switch
        {
            SoulAction.Reset => "Réinitialiser",
            SoulAction.Sync => $"Synchroniser « {e.PoorLines.OrderBy(l => l.Weight).First().StatName} »",
            SoulAction.RaiseRate => "Monter le lien d'âme",
            SoulAction.Locked => "Verrouillée",
            SoulAction.Skip => "Rien : pièce à remplacer",
            _ => null,
        };
        var empty = e.StoneSlots - e.Stones.Count;
        var stones = e.StoneAdvice is null ? null
            : empty > 0 ? $"graver {Fmt.Plural(empty, "pierre")}"
            : e.Stones.Any(x => x.Verdict == LineVerdict.Poor) ? "changer des pierres" : "monter le grade des pierres";
        return string.Join(" · ", new[] { soul, stones }.Where(x => x is not null)) is { Length: > 0 } t ? t : "—";
    }

    /// <summary>Encadré de conseil : fond « frame » et bordure gauche de la couleur du verdict.</summary>
    static Border Callout(string text, IBrush color) => new()
    {
        Padding = new Thickness(12, 10), Background = Tok.Frame, BorderBrush = color, BorderThickness = new Thickness(2, 0, 0, 0),
        Child = T(text, 13, wrap: true).WithLineHeight(1.5),
    };

    Control EngravingRow(EngravingLine l)
    {
        var tip = l.Effect.StatKey is null ? $"{l.Effect.Raw} : effet non reconnu, non jugé."
            : l.Verdict switch
            {
                LineVerdict.Good => $"{l.StatName} : utile à ta classe (importance {l.Weight:0.00}).",
                LineVerdict.Poor => $"{l.StatName} : sert peu à ta classe (importance {l.Weight:0.00}) : à remplacer.",
                _ => $"{l.StatName} : utilité moyenne pour ta classe (importance {l.Weight:0.00}).",
            };
        var grade = l.Grade is null ? new TextBlock() : T(db.Grade(l.Grade).Name, 11, Tok.B(db.Grade(l.Grade).Color), mono: true);
        return Tip(ColumnsSpaced("14,*,Auto", 6, T(VerdictIcon(l.Verdict), 12, VerdictBrush(l.Verdict), FontWeight.SemiBold, mono: true),
            T(l.Effect.Raw, 12, Tok.Text2, mono: true, wrap: true), grade), tip);
    }

    /// <summary>Gravures d'âme, pierres et panoplie de la pièce sélectionnée.</summary>
    Control EngravingSection(ItemEngraving e)
    {
        var panel = new StackPanel { Spacing = 14 };
        if (e.HasSoulBinding)
        {
            var rate = e.SoulBindRate ?? 0;
            var header = new DockPanel();
            var rateText = T($"lien d'âme {Fmt.Num(rate)} %", 11, rate >= 100 ? Tok.Good : Tok.Text2, mono: true);
            DockPanel.SetDock(rateText, Dock.Right);
            header.Children.Add(rateText);
            header.Children.Add(Label("Gravures d'âme"));
            var soul = new StackPanel { Spacing = 4 };
            soul.Children.Add(Tip(header, "Lien d'âme : progression des gravures d'âme vers leur valeur maximale. À 100 %, toutes les lignes sont " +
                "au maximum et ne se changent plus. Synchroniser remplace une ligne ; réinitialiser relance tout et remet le lien à 0 %."));
            soul.Children.Add(Bar(rate / 100, rate >= 100 ? Tok.Good : Accent.Main, 3, track: Tok.Border).WithMargin(0, 2, 0, 4));
            foreach (var l in e.SoulLines) soul.Children.Add(EngravingRow(l));
            panel.Children.Add(soul);
        }
        else if (e.SoulLines.Count > 0)
        {
            var fixedLines = new StackPanel { Spacing = 4, Children = { Tip(Label("Options fixes"), "Options sans lien d'âme : déjà à leur valeur, elles ne se gravent pas. Pour en changer, il faut changer de pièce.") } };
            foreach (var l in e.SoulLines) fixedLines.Children.Add(EngravingRow(l));
            panel.Children.Add(fixedLines);
        }
        if (e.HasSoulBinding || e.Action == SoulAction.Skip) panel.Children.Add(Callout(e.SoulAdvice, ActionBrush(e)));
        if (e.StoneSlots > 0 || e.Stones.Count > 0)
        {
            var stones = new StackPanel { Spacing = 4, Children = { Label($"{e.StoneKind} · {e.Stones.Count}/{e.StoneSlots}") } };
            foreach (var l in e.Stones) stones.Children.Add(EngravingRow(l));
            for (var i = e.Stones.Count; i < e.StoneSlots; i++)
                stones.Children.Add(ColumnsSpaced("14,*", 6, T("○", 12, Tok.Bad, mono: true), T("emplacement libre", 12, Tok.Faint, mono: true)));
            panel.Children.Add(stones);
            if (e.StoneAdvice is not null) panel.Children.Add(Callout(e.StoneAdvice, e.Stones.Count < e.StoneSlots ? Tok.Bad : Tok.Warn));
            if (e.StoneUpgrade is not null) panel.Children.Add(T(e.StoneUpgrade, 12, Tok.Muted, wrap: true).WithLineHeight(1.45));
        }
        if (e.Item.SetName is { } set)
        {
            var bonuses = new StackPanel { Spacing = 3, Children = { Label($"Panoplie · {set}") } };
            foreach (var b in e.Item.ActiveSetBonuses) bonuses.Children.Add(T(b, 12, Tok.Text2, wrap: true).WithLineHeight(1.4));
            if (e.Item.ActiveSetBonuses.Count == 0) bonuses.Children.Add(T("Aucun bonus actif.", 12, Tok.Muted));
            bonuses.Children.Add(T("Bonus souvent conditionnels : non comptés dans les stats.", 11, Tok.Faint, wrap: true));
            panel.Children.Add(bonuses);
        }
        return panel;
    }

    // ----- Équipement : vue d'ensemble et sous-pages (sous-menu du rail) -----

    /// <summary>Feuille de route d'équipement (paliers de score, pièces, enchantement), calculée une fois par rendu.</summary>
    // Calculs tirés de l'analyse affichée : gardés tant qu'elle reste la même (l'écran est reconstruit à chaque clic, l'analyse
    // seulement quand quelque chose change).
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<AdviceReport, GearRoadmapPlan> RouteMemo = new();
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<AdviceReport, OptimizationPlan> OptimizationMemo = new();
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<AdviceReport, List<SkillSpecPlan>> SpecsMemo = new();

    GearRoadmapPlan Route => route ??= RouteMemo.GetValue(r, rep => GearRoadmap.Build(db, rep));
    GearRoadmapPlan? route;

    Control GearScreen() => s.GearPage switch
    {
        GearPage.Roadmap => GearRoadmapPage(),
        GearPage.Pieces => GearPiecesPage(),
        GearPage.Enchant => GearEnchantPage(),
        GearPage.Stones => GearStonesPage(),
        GearPage.Arcana => GearArcanaPage(),
        GearPage.Optimize => GearOptimizePage(),
        _ => GearOverview(),
    };

    // ----- Barres secondaires : une ligne par sous-page (ou par combat, par plateau), avec un chiffre et un aperçu -----

    SidePanel GearSide()
    {
        var plan = Route;
        var body = new StackPanel();
        void Page(string icon, GearPage page, string? badge, IBrush color, string preview) =>
            body.Children.Add(SideItem(icon, GearPages.First(p => p.Page == page).Title, badge, color, preview, s.GearPage == page, () => update(st => st.GearPage = page)));
        var todo = Todo(r);
        Page(Icons.Grid, GearPage.Overview, todo > 0 ? $"{todo}" : "✓", todo > 0 ? Tok.Warn : Tok.Good, "silhouette · actions les plus rentables");
        Page(Icons.Route, GearPage.Roadmap, plan.Next is { } next ? Fmt.Num(next.Score) : "✓", plan.Next is null ? Tok.Good : Tok.Warn,
            plan.Next is { } n ? $"prochain palier · +{n.Score - plan.Score}" : "tous les paliers atteints");
        var replace = plan.Slots.Where(x => x.Gain > 0).ToList();
        Page(Icons.Box, GearPage.Pieces, replace.Count > 0 ? $"+{replace.Sum(x => x.Gain)}" : "✓", replace.Count > 0 ? Tok.Warn : Tok.Good,
            replace.Count > 0 ? $"{replace.Count} à passer en {plan.Available?.ItemLevel}" : "au niveau accessible");
        var raise = plan.Enchants.Where(e => e.Verdict == EnchantVerdict.Raise).ToList();
        Page(Icons.Up, GearPage.Enchant, raise.Count > 0 ? $"{raise.Count}" : "✓", raise.Count > 0 ? Tok.Warn : Tok.Good,
            raise.Count > 0 ? $"{raise[0].SlotName.ToLowerInvariant()} +{raise[0].Item.EnchantLevel} → +{raise[0].Target}" : "rien à monter sans risque");
        var engr = r.Engravings.Items.Count(e => e.NeedsWork);
        Page(Icons.Gem, GearPage.Stones, engr > 0 ? $"{engr}" : "✓", engr > 0 ? Tok.Warn : Tok.Good,
            plan.SacredSlots.Count > 0 ? $"pierre sacrée : {Fmt.Plural(plan.SacredSlots.Sum(x => x.Count), "emplacement")}" : "gravures et pierres");
        var cards = Arcana;
        var lost = r.Skills.GearBonuses.Count(b => b.Arcana && !b.Useful);
        Page(Icons.Card, GearPage.Arcana, lost > 0 ? $"{lost}" : $"{cards.Count(a => a.Item is not null)}/{cards.Count}", lost > 0 ? Tok.Warn : Tok.Text2,
            WeakestArcana is { } low ? $"d'abord : {low.Kind.ToLowerInvariant()}{(low.Item is { } i ? $" ({db.Grade(i.Grade).Name.Split(' ')[0].ToLowerInvariant()})" : " (vide)")}" : "cartes de Transcendance");
        var optim = Optimization.Items.Sum(i => i.Changes);
        Page(Icons.Star, GearPage.Optimize, optim > 0 ? $"{optim}" : "✓", optim > 0 ? Tok.Warn : Tok.Good, "les bonnes stats, pièce par pièce");
        return new SidePanel("Équipement", null, body);
    }

    /// <summary>
    /// Points à corriger d'un combat (liste de gauche de l'écran Combat) : gardés par combat, qui ne change plus une fois
    /// enregistré (l'analyse de 20 combats à chaque affichage coûtait ~70 ms par clic).
    /// </summary>
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<CombatLog, Dictionary<string, int>> TodoCounts = new();

    static int TodoCount(CombatAnalyzer analyzer, CombatLog log, ResolvedProfile profile)
    {
        var key = $"{profile.Class.Code}|{profile.UsesDesigned}|{profile.Mode}";
        var map = TodoCounts.GetOrCreateValue(log);
        lock (map)
            if (map.TryGetValue(key, out var known)) return known;
        var count = analyzer.Analyze(log, profile).Findings.Count(f => f.Severity <= Severity.Advice);
        lock (map) map[key] = count;
        return count;
    }

    SidePanel CombatSide()
    {
        var body = new StackPanel();
        body.Children.Add(SideItem(Icons.List, "Tous les combats", $"{combats.Count}", Tok.Text2, "le tableau de l'historique", s.CombatList,
            () => update(st => { st.CombatList = true; st.CombatIndex = null; st.CombatGroup = null; st.CombatSkill = null; })));
        var profile = db.Resolve(r.Character.ClassCode, GameMode.PvE, inputs.UsesDesigned);
        var analyzer = new CombatAnalyzer(db);
        var best = combats.Count > 0 ? combats.Max(x => x.Log.Dps) : 0;
        var shown = ShownCombat;
        for (var g = 0; g < CombatSessions.Count; g++)
        {
            var session = CombatSessions[g];
            var logs = session.Select(i => combats[i].Log).ToList();
            var first = logs.Min(l => l.ImportedAtUtc).ToLocalTime();
            var last = logs.Max(l => l.ImportedAtUtc.AddSeconds(l.Duration)).ToLocalTime();
            body.Children.Add(SideGroup($"{first:dd/MM} · {first:HH:mm}–{last:HH:mm}"));
            var group = g;
            if (session.Count > 1)
            {
                var total = logs.Sum(l => l.TotalDamage) / Math.Max(1, logs.Sum(l => l.Duration));
                body.Children.Add(SideItem(null, "Global de la séance", Fmt.Big(total), Accent.Main, $"{session.Count} combats · {Duration(logs.Sum(l => l.Duration))}",
                    s.CombatGroup == g, () => update(st => { st.CombatGroup = group; st.CombatIndex = null; st.CombatSkill = null; st.CombatList = false; })));
            }
            foreach (var i in session)
            {
                var log = combats[i].Log;
                var index = i;
                var todo = TodoCount(analyzer, log, profile);
                var dps = ColumnsSpaced("56,*", 8, T(Fmt.Big(log.Dps), 12, Accent.Main, FontWeight.SemiBold, mono: true), RoundBar(log.Dps / Math.Max(1, best), Accent.Main, 4));
                body.Children.Add(SideItem(null, log.Target, todo == 0 ? "✓" : $"{todo}", todo == 0 ? Tok.Good : Tok.Warn,
                    $"{log.ImportedAtUtc.ToLocalTime():HH:mm:ss} · {Duration(log.Duration)} · {PetMeterFights.KindName(log) ?? (log.Source == "Pet Meter" ? "Pet Meter" : "captures")}",
                    shown == i, () => update(st => { st.CombatIndex = index; st.CombatGroup = null; st.CombatSkill = null; st.CombatList = false; }), dps,
                    todo == 0 ? "Rien à corriger" : $"{Fmt.Plural(todo, "point")} à corriger"));
            }
        }
        if (combats.Count == 0)
            body.Children.Add(T("Aucun combat : lance le Pet Meter pendant tes combats, ou importe des captures NotMeter avec « + ».", 12, Tok.Muted, wrap: true)
                .WithLineHeight(1.4).WithMargin(14, 10));
        else
            body.Children.Add(T($"Seuls les boss, le mannequin et le JcJ sont gardés (les {CombatStore.Keep} derniers), groupés par séance (même carte, moins de 10 min d'écart).", 11, Tok.Muted, wrap: true)
                .WithLineHeight(1.4).WithMargin(14, 10));
        var import = Clickable(T("+", 13, Accent.Main, FontWeight.SemiBold, mono: true).Centered(), importCombat, hover: Tok.HoverStrong, padding: new Thickness(8, 1));
        import.BorderBrush = Tok.Border;
        import.BorderThickness = new Thickness(1);
        import.CornerRadius = new CornerRadius(3);
        var reload = Clickable(T("↻", 13, Accent.Main, FontWeight.SemiBold, mono: true).Centered(), reloadCombats, hover: Tok.HoverStrong, padding: new Thickness(7, 1));
        reload.BorderBrush = Tok.Border;
        reload.BorderThickness = new Thickness(1);
        reload.CornerRadius = new CornerRadius(3);
        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 6,
            Children = { Tip(reload, "Reprendre les derniers combats du Pet Meter"), Tip(import, "Importer des captures NotMeter « Détails du combat »") },
        };
        return new SidePanel($"Combats · {combats.Count}", actions, body);
    }

    SidePanel DaevaSide()
    {
        var body = new StackPanel();
        var selected = SelectedBoard;
        body.Children.Add(SideGroup("Plateaux"));
        foreach (var b in RelevantBoards)
        {
            var steps = r.Daevanion.Steps.Count(x => x.Board.Id == b.Board.Id);
            var id = b.Board.Id;
            body.Children.Add(SideItem(Icons.Board, b.Board.Name, $"{b.Board.OpenNodes}/{b.Board.TotalNodes}", Tok.Text2,
                $"réserve {PoolShort(b.Pool)}" + (steps > 0 ? $" · {Fmt.Plural(steps, "case")} à prendre" : ""), b.Board.Id == selected?.Board.Id, () => update(st => st.Board = id)));
        }
        body.Children.Add(SideGroup("Plan"));
        var respec = r.Daevanion.Respecs.Count(x => x.Remove.Count > 0 && x.Gain >= db.Settings.Daevanion.RespecMinGain);
        body.Children.Add(SideItem(Icons.Route, "Ton plateau", respec > 0 ? "réorg." : null, Tok.Warn, "la suite depuis tes cases ouvertes", !s.DaevaRoute,
            () => update(st => { st.DaevaRoute = false; st.AllNext = false; })));
        body.Children.Add(SideItem(Icons.Swap, "Route conçue", null, null, "le meilleur chemin depuis le centre", s.DaevaRoute,
            () => update(st => { st.DaevaRoute = true; st.AllNext = false; })));
        return new SidePanel("Daevanion", null, body);
    }

    SidePanel SkillsSide()
    {
        var sk = r.Skills;
        var body = new StackPanel();
        void Page(string icon, SkillPage page, string? badge, IBrush color, string preview) =>
            body.Children.Add(SideItem(icon, SkillPages.First(p => p.Page == page).Title, badge, color, preview, s.SkillPage == page, () => update(st => st.SkillPage = page)));
        var moved = sk.Moves.Sum(m => m.Points);
        Page(Icons.Grid, SkillPage.Overview, moved > 0 ? $"{moved}" : "✓", moved > 0 ? Tok.Warn : Tok.Good, moved > 0 ? "toutes tes compétences · points à déplacer" : "toutes tes compétences");
        var specs = Specs;
        Page(Icons.Star, SkillPage.Specs, specs.Count > 0 ? $"{specs.Sum(p => p.Slots)}" : "—", Accent.Main,
            specs.Count > 0 ? "lesquelles équiper, sort par sort" : "pas de données pour cette classe");
        Page(Icons.Swap, SkillPage.Moves, sk.Moves.Count > 0 ? $"{sk.Moves.Count}" : "—", sk.Moves.Count > 0 ? Tok.Warn : Tok.Muted, "la raison de chaque point déplacé");
        var equipped = sk.Stigmas.Count(x => x.Slotted);
        Page(Icons.Shield, SkillPage.Stigmas, $"{equipped}/{db.Settings.Stigmas.Slots}", Tok.Text2,
            sk.NextShards.Count > 0 ? $"{Fmt.Plural(sk.NextShards.Count, "palier")} de fragments" : "stigmas au niveau visé");
        var macro = MacroAdvisor.Plan(db, r);
        Page(Icons.Play, SkillPage.Macro, macro.Lines.Count > 0 ? $"{macro.Lines.Count}" : "—", Accent.Main,
            macro.Lines.Count > 0 ? "les lignes et la macro à préparer en jeu" : "pas de rotation connue");
        var auras = AuraStore.For(r.Character.Name);
        Page(Icons.Star, SkillPage.Auras, auras.On && auras.List.Count > 0 ? $"{auras.List.Count}" : "—", auras.On && auras.List.Count > 0 ? Accent.Main : Tok.Muted,
            "tes sorts prêts, au-dessus du jeu (Pet Meter)");
        return new SidePanel("Compétences", null, body);
    }

    SidePanel BuildSide()
    {
        var cls = r.Profile.Class;
        var body = new StackPanel();
        void Page(string icon, BuildPage page, string? badge, IBrush color, string preview) =>
            body.Children.Add(SideItem(icon, BuildPages.First(p => p.Page == page).Title, badge, color, preview, s.BuildPage == page, () => update(st => st.BuildPage = page)));
        Page(Icons.Grid, BuildPage.Compare, r.Profile.UsesDesigned ? "conçu" : "joueurs", Accent.Main, "priorités, rotation, façon de jouer");
        Page(Icons.Play, BuildPage.Rotations, s.RotationTargets == 1 ? "1 cible" : $"{s.RotationTargets} cibles", Tok.Text2, "joueurs contre conçue, 2 minutes");
        if (cls.Designed is { Differences.Count: > 0 } d)
            Page(Icons.Diff, BuildPage.Differences, $"{d.Differences.Count}", Tok.Text2, "pourquoi le build conçu diffère");
        return new SidePanel($"Build · {cls.Name}", null, body);
    }

    /// <summary>Badges d'état des pièces : vides, à remplacer, en retard, à enchanter.</summary>
    StackPanel GearBadges()
    {
        var g = r.Gear;
        var badges = Badges(new[] { (SlotStatus.Empty, "vide"), (SlotStatus.Replace, "à remplacer"), (SlotStatus.Weak, "en retard"), (SlotStatus.Enchant, "à enchanter") }
            .Select(x => (x.Item2, Count: g.Slots.Count(p => p.Status == x.Item1), Color: StatusBrush(x.Item1)))
            .Where(x => x.Count > 0)
            .Select(x => (Control)Badge($"{x.Count} {x.Item1}{(x.Item1 == "vide" && x.Count > 1 ? "s" : "")}", x.Color)).ToArray());
        if (badges.Children.Count == 0) badges.Children.Add(Badge("✓ tout au niveau de l'étape", Tok.Good));
        return badges;
    }

    /// <summary>Vue d'ensemble : la silhouette, puis les trois actions les plus rentables (les sous-pages sont dans la barre secondaire).</summary>
    Control GearOverview() => Page($"Équipement · {Mode}", GearBadges(), OptimizeButton(), Doll(), TodoCards(Area.Gear, Area.Enchant));

    OptimizationPlan? optimization;
    /// <summary>Optimisation des stats de l'équipement (calculée une fois par affichage).</summary>
    OptimizationPlan Optimization => optimization ??= OptimizationMemo.GetValue(r, rep => new StatOptimizer(db).Plan(rep));

    /// <summary>« Optimiser mes stats » : relit le perso sur le site officiel, puis ouvre la page d'optimisation.</summary>
    Control OptimizeButton()
    {
        var button = Clickable(T("⚡ Optimiser mes stats", 13, Tok.OnAccent, FontWeight.SemiBold), () =>
        {
            update(st => st.GearPage = GearPage.Optimize);
            refresh();
        }, Accent.Main, padding: new Thickness(14, 6));
        button.CornerRadius = new CornerRadius(Skin.Radius);
        button.HorizontalAlignment = HorizontalAlignment.Left;
        return Tip(button, "Relit ton perso sur le site officiel, puis cherche les bonnes stats pour chaque pièce : options d'âme et pierres à garder ou à changer, " +
                           "pour combler ce qui manque sans dépasser les plafonds.");
    }

    /// <summary>
    /// Optimisation des stats (<see cref="StatOptimizer"/>) : tes stats face à leur cible (guides, joueurs) et leur plafond, avant
    /// et après les échanges conseillés ; puis pièce par pièce chaque option d'âme et chaque pierre, à garder ou à changer
    /// (stat visée, valeur attendue, autres choix possibles, pourquoi) ; le tuto du lien d'âme ; la méthode.
    /// </summary>
    Control GearOptimizePage()
    {
        var plan = Optimization;
        var changes = plan.Items.Sum(i => i.Changes);
        var reload = Clickable(T("↻ relire mon perso", 11, Accent.Main, FontWeight.SemiBold, mono: true), refresh, hover: Tok.HoverStrong, padding: new Thickness(6, 0));
        var badges = Badges(
            Badge(changes > 0 ? Fmt.Plural(changes, "ligne à changer", "lignes à changer") : "✓ rien à changer", changes > 0 ? Tok.Warn : Tok.Good),
            Tip(Badge($"données du {r.Character.FetchedAtUtc.ToLocalTime():dd/MM HH:mm}", Tok.Text2), "Lues sur le site officiel à cette heure-là : « ↻ relire mon perso » les relit."),
            reload);
        var blocks = new List<Control?>
        {
            T("Toutes tes pièces ensemble : ce qui manque est cherché là où ça rapporte le plus, une stat qui atteint sa cible n'est plus visée ailleurs, " +
              "ce qui dépasse un plafond est rendu. Les valeurs sont celles de tes lignes d'aujourd'hui (le lien d'âme les fera monter).", 12, Tok.Muted, wrap: true).WithLineHeight(1.4),
        };

        // Les stats : toi, la cible, après les échanges, et ce qu'il en dit.
        const string statCols = "*,110,170,110,*";
        string Show(StatDef d, double v) => d.Kind == StatKind.Percent ? $"{Fmt.Num(Math.Round(v, 1))} %" : Fmt.Num(Math.Round(v));
        // Seulement les stats qui manquent, qui débordent ou que les échanges font bouger.
        bool Shown(OptStat x) => x.Cap is { } c && x.Now > c * 1.02 || x.Target is { } t && x.Now < t - 1e-9 && x.Weight >= 0.5 || Math.Abs(x.After - x.Now) > 1e-6;
        var atTarget = plan.Stats.Count(x => !Shown(x));
        var statRows = plan.Stats.Where(Shown).Select(x =>
        {
            var over = x.Cap is { } cap && x.Now > cap * 1.02;
            var missing = x.Target is { } t && x.Now < t - 1e-9;
            var (verdict, color) = over ? ($"en trop : plafond {Show(x.Def, x.Cap!.Value)}", Tok.Warn)
                : missing && x.Weight < 0.5 ? ("sous la cible, peu utile pour toi", Tok.Muted)
                : missing ? ($"il manque {Show(x.Def, x.Target!.Value - x.Now)}", x.Weight >= 0.85 ? Tok.Bad : Tok.Warn)
                : x.Target is not null ? ("✓ à la cible", Tok.Good) : ("pas de cible connue", Tok.Muted);
            return (Control)new Border
            {
                Padding = new Thickness(20, 5),
                Child = Columns(statCols, T(x.Def.Name, 13), T(Show(x.Def, x.Now), 13, Tok.Text2, mono: true),
                    T(x.Target is { } tv ? $"{Show(x.Def, tv)} · {x.TargetLabel}" : "—", 12, Tok.Muted, wrap: true),
                    T(Math.Abs(x.After - x.Now) > 1e-6 ? Show(x.Def, x.After) : "=", 13, x.After > x.Now + 1e-6 ? Tok.Good : x.After < x.Now - 1e-6 ? Tok.Warn : Tok.Muted, mono: true),
                    T(verdict, 12, color, wrap: true)),
            };
        });
        blocks.Add(TableCard("Tes stats : ce qui manque, ce qui déborde", T(GameDatabase.ModeName(r.Mode), 11, Tok.Muted, mono: true),
            TableHeader(statCols, "Stat", "Toi", "Cible", "Après", "Verdict"),
            atTarget > 0 ? statRows.Append(T($"+ {Fmt.Plural(atTarget, "autre stat utile déjà à sa cible", "autres stats utiles déjà à leur cible")}, que les échanges ne touchent pas.", 11, Tok.Muted).WithMargin(20, 6, 20, 6)) : statRows));
        if (plan.SkillNotes.Count > 0)
            blocks.Add(Card(new StackPanel { Spacing = 6, Children = { new ItemsControl { ItemsSource = plan.SkillNotes.Select(n => T(n, 12, Tok.Text2, wrap: true)).ToList() } } },
                "Compétences à un niveau d'une spécialisation"));

        // Pièce par pièce : d'abord celles où les échanges rapportent le plus.
        const string cols = "70,230,*";
        foreach (var item in plan.Items.Where(i => i.Changes > 0))
        {
            Control Row(OptLine l)
            {
                var label = l.Kind == "pierre" ? "pierre" : "âme";
                Control advice = l.Advice switch
                {
                    OptAdvice.Change or OptAdvice.Fill => new StackPanel
                    {
                        Spacing = 1,
                        Children =
                        {
                            T($"{(l.Advice == OptAdvice.Fill ? "grave" : "→ vise")} {db.StatName(l.Target!)} ≈ {Show(db.Stat(l.Target!)!, l.TargetValue)}" +
                              (l.TargetMax is { } mx && mx > l.TargetValue * 1.05 ? $" (jusqu'à {Show(db.Stat(l.Target!)!, mx)} à 100 %)" : "") +
                              (l.Alternatives.Count > 0 ? $"  (ou {string.Join(", ", l.Alternatives.Select(db.StatName))})" : ""), 12, Tok.Warn, FontWeight.SemiBold, wrap: true),
                            T(l.Why, 11, Tok.Muted, wrap: true),
                        },
                    },
                    _ => T(l.Why, 12, Tok.Muted, wrap: true),
                };
                return new Border
                {
                    Padding = new Thickness(20, 5),
                    Child = Columns(cols, T(label, 11, Tok.Muted, mono: true),
                        T(l.Current.Length > 0 ? l.Current : "emplacement libre", 13, l.Advice is OptAdvice.Change ? Tok.Text : Tok.Text2, wrap: true), advice),
                };
            }
            var head = $"{item.SlotName} · {item.Item.Name}" + (item.Rate is { } rate ? $" · lien d'âme {Fmt.Num(rate)} %" : "");
            var rows = item.Soul.Concat(item.Stones).Select(Row).ToList();
            if (item.Note is { } note) rows.Insert(0, T(note, 12, Tok.Muted, wrap: true).WithMargin(20, 6, 20, 0));
            blocks.Add(TableCard(head, T(Fmt.Plural(item.Changes, "ligne à changer", "lignes à changer"), 11, Tok.Warn, mono: true),
                TableHeader(cols, "Ligne", "Aujourd'hui", "Conseil"), rows));
        }
        var fine = plan.Items.Where(i => i.Changes == 0).ToList();
        if (fine.Count > 0)
            blocks.Add(T($"Rien à changer sur : {string.Join(", ", fine.Select(i => i.SlotName + (i.Note is not null ? $" ({(i.Rate >= 100 ? "verrouillée" : i.Note.StartsWith("Pièce à remplacer") ? "à remplacer" : "provisoire")})" : "")))}.",
                12, Tok.Muted, wrap: true).WithLineHeight(1.4));

        blocks.Add(Expander("Tuto : changer une option d'âme, monter le lien d'âme, graver une pierre", IsOpen("optim:tuto"), () => Toggle("optim:tuto"), () => Card(SoulTutorial(), null)));
        blocks.Add(Expander("Comment c'est calculé", IsOpen("optim:how"), () => Toggle("optim:how"), () =>
            T("Chaque stat vaut son poids pour ta classe, entièrement jusqu'à sa cible (la prochaine valeur des guides de ta classe, au moins la moyenne des joueurs " +
              "de ton niveau d'objet), à 35 % au-delà, et plus du tout au-delà de son plafond. Chaque échange possible est essayé : une option d'âme vers une stat " +
              "possible sur ce type de pièce (pièce gardée, lien d'âme sous 100 %), une pierre vers une autre stat du même grade, un emplacement libre. Le plus " +
              "rentable est retenu, les totaux refaits, et on recommence tant qu'un échange rapporte au moins un quart d'une ligne : une stat qui atteint sa " +
              "cible n'est plus visée sur les pièces suivantes. Valeur visée : celle de tes autres lignes de la pièce (ou de tes pierres du même grade). Les " +
              "options possibles par type de pièce sont relevées sur des pièces réelles (liste incomplète).", 12, Tok.Text2, wrap: true).WithLineHeight(1.45).WithMargin(22, 0, 0, 0)));
        return Page($"Équipement · optimisation des stats · {Mode}", badges, blocks.ToArray());
    }

    /// <summary>Tuto du lien d'âme et des pierres, d'après les guides (noms anglais et coréens : le jeu en français peut les nommer autrement).</summary>
    static Control SoulTutorial()
    {
        var steps = new StackPanel { Spacing = 8 };
        void Step(string n, string title, string text) => steps.Children.Add(ColumnsSpaced("24,*", 8, T(n, 13, Accent.Main, FontWeight.Bold, mono: true),
            new StackPanel { Spacing = 2, Children = { T(title, 13, weight: FontWeight.SemiBold), T(text, 12, Tok.Text2, wrap: true).WithLineHeight(1.45) } }));
        Step("1", "Où", "Menu d'amélioration de l'équipement → gravure d'âme (lien d'âme). Choisis la pièce, puis l'action à côté de son portrait.");
        Step("2", "Changer une option : synchronisation",
             "Choisis la ligne à changer : elle est relancée au hasard parmi les options possibles de la pièce. Coût : une autre pièce unique (ou une pierre de synchronisation). " +
             "Une option précise ne sort qu'environ 2 fois sur 100 : vise plusieurs options acceptables (celles proposées ici) et arrête-toi à la première qui convient.");
        Step("3", "Tout relancer : réinitialisation",
             "Relance toutes les lignes d'un coup (3 livres de réinitialisation et 300 000 Kinah). Matériau rare : à garder pour une pièce de fin de jeu qui a plusieurs mauvaises lignes.");
        Step("4", "Monter les valeurs : lien d'âme",
             "Les livres de gravure font monter toutes les lignes jusqu'à leur maximum, sans échec, avec un coût qui grimpe (de 30 000 Kinah et 10 livres à 632 000 Kinah et 102 livres, " +
             "2,13 millions et 408 livres en tout). À 100 %, les lignes sont verrouillées : règle-les avant de monter le lien.");
        Step("5", "Une ligne de plus : fusion d'âme",
             "À 100 %, ajoute une ligne (2 pierres philosophales : révélation et 1 million de Kinah). Elle ne suit pas un transfert : seulement sur une pièce que tu gardes.");
        Step("6", "L'astuce des joueurs",
             "Relance les lignes sur une pièce unique bon marché (bas niveau d'objet), monte-la, puis transfère-la sur ta vraie pièce (pierre de transfert du bon type) : " +
             "le transfert garde les lignes d'âme et l'enchantement.");
        Step("7", "Les pierres",
             "Pierres de mana sur l'arme et l'armure, pierres d'âme sur les accessoires : grave la stat visée, au plus haut grade que tu as. Elles sont perdues au transfert : " +
             "pas sur une pièce provisoire.");
        steps.Children.Add(T("D'après les guides de joueurs (aion2vault.com, Purple Lounge de NCSOFT, game8) : coûts et noms peuvent changer avec les mises à jour.", 11, Tok.Muted, wrap: true));
        return steps;
    }

    /// <summary>
    /// Feuille de route : le score d'équipement sur la piste des paliers, puis les actions chiffrées (enchantement garanti,
    /// pièces du palier accessible) jusqu'aux paliers suivants, et ce qui compte aussi hors des pièces.
    /// </summary>
    Control GearRoadmapPage()
    {
        var plan = Route;
        var rules = db.Progression.Roadmap;
        var badges = Badges(Badge($"score {Fmt.Num(plan.Score)}", Accent.Main),
            plan.Next is { } n ? Badge($"prochain palier {Fmt.Num(n.Score)} · +{n.Score - plan.Score}", Tok.Warn) : Badge("✓ tous les paliers", Tok.Good));

        // 1. Où tu en es : la piste des paliers, ce qui est atteint et le suivant.
        var track = new MilestoneTrack(plan.Score, 500, rules.Gates.Count > 0 ? rules.Gates.Max(g => g.Score) + 100 : 3000, Accent.Main);
        foreach (var g in rules.Gates)
            track.Mark(g.Score, Fmt.Num(g.Score), g.Score <= plan.Score ? Tok.Good : g == plan.Next ? Tok.Warn : Tok.Muted);
        var where = new StackPanel { Spacing = 10, Children = { track } };
        if (plan.Reached is { } reached)
            where.Children.Add(ColumnsSpaced("90,*", 8, T("✓ atteint", 12, Tok.Good, mono: true), T($"{Fmt.Num(reached.Score)} · {reached.Unlocks}", 13, Tok.Text2, wrap: true)));
        if (plan.Next is { } next)
            where.Children.Add(ColumnsSpaced("90,*", 8, T("▶ prochain", 12, Tok.Warn, mono: true), T($"{Fmt.Num(next.Score)} · {next.Unlocks}", 13, Tok.Text, FontWeight.SemiBold, wrap: true)));
        where.Children.Add(Expander($"Les {rules.Gates.Count} paliers", IsOpen("route:gates"), () => Toggle("route:gates"), () =>
        {
            var all = new StackPanel { Spacing = 4, Margin = new Thickness(22, 0, 0, 0) };
            foreach (var g in rules.Gates)
            {
                var (mark, color) = g.Score <= plan.Score ? ("✓", Tok.Good) : g == plan.Next ? ("▶", Tok.Warn) : ("○", Tok.Muted);
                all.Children.Add(ColumnsSpaced("16,56,*", 8, T(mark, 12, color, mono: true), T(Fmt.Num(g.Score), 12, color, mono: true),
                    T(g.Unlocks, 12, Tok.Text2, wrap: true)));
            }
            return all;
        }));

        Control? levelUp = plan.Level < plan.MaxLevel
            ? Card(T(rules.LevelUp, 13, Tok.Text, wrap: true), $"D'abord : niveau {plan.MaxLevel} (tu es niveau {plan.Level})")
            : null;

        // 2. Les actions chiffrées, par tranche : ce qui mène au prochain palier est affiché, chaque tranche suivante
        //    (« puis pour 2 500 ») est repliée ; un palier franchi ferme sa tranche.
        var segments = new List<(GearScoreGate? Gate, StackPanel Rows, int Count, int Gain)>();
        var rows = new StackPanel();
        int count = 0, gain = 0, total = plan.Score;
        var ahead = rules.Gates.Where(g => g.Score > plan.Score).ToList();
        foreach (var step in plan.Steps)
        {
            total += step.Gain;
            rows.Children.Add(RouteRow(step, total));
            count++;
            gain += step.Gain;
            while (ahead.Count > 0 && ahead[0].Score <= total)
            {
                if (count == 0 && segments.Count > 0) segments[^1].Rows.Children.Add(GateRow(ahead[0]));
                else
                {
                    rows.Children.Add(GateRow(ahead[0]));
                    segments.Add((ahead[0], rows, count, gain));
                    (rows, count, gain) = (new StackPanel(), 0, 0);
                }
                ahead.RemoveAt(0);
            }
        }
        if (count > 0) segments.Add((null, rows, count, gain));

        var shown = new StackPanel();
        for (var i = 0; i < segments.Count; i++)
        {
            var (gate, list, actions, points) = segments[i];
            if (i == 0) { shown.Children.Add(list); continue; }
            var id = $"route:seg:{i}";
            shown.Children.Add(Expander(gate is null ? $"Ensuite : {Fmt.Plural(actions, "action")}, +{points}" : $"Puis pour {Fmt.Num(gate.Score)} : {Fmt.Plural(actions, "action")}, +{points}",
                IsOpen(id), () => Toggle(id), () => list, new Thickness(10, 6)));
        }
        if (plan.Steps.Count == 0)
            shown.Children.Add(T($"Tes pièces sont au niveau accessible ({plan.Available?.ItemLevel}) et à +10 : le score monte maintenant par les cartes d'arcanes, le Daevanion et les pierres.",
                13, Tok.Good, wrap: true).WithMargin(14, 10));
        else if ((ahead.FirstOrDefault(g => !g.Optional) ?? ahead.FirstOrDefault()) is { } further)
            shown.Children.Add(T($"Avec tout ça : {Fmt.Num(total)}. Pour {Fmt.Num(further.Score)} (+{further.Score - total}) : cartes d'arcanes, Daevanion et pierres" +
                                 (plan.NextTier is { } nt ? $", puis les pièces {nt.ItemLevel} (score {Fmt.Num(nt.Gate ?? 0)})." : "."),
                12, Tok.Muted, wrap: true).WithMargin(14, 10));
        var title = plan.Next is { } goal ? $"Pour passer {Fmt.Num(goal.Score)} : +{goal.Score - plan.Score}" : "Pour progresser encore";

        // 2 bis. Où aller : les pièces à remplacer regroupées par lieu, le plus rentable d'abord (quel donjon faire cette semaine).
        var places = plan.Slots.Where(x => x.Target is not null && x.Target == plan.Available && x.Gain > 0 && x.Where.Length > 0)
            .GroupBy(x => x.Where).Select(g => (Where: g.Key, Slots: g.ToList(), Gain: g.Sum(x => x.Gain)))
            .OrderByDescending(x => x.Gain).ThenByDescending(x => x.Slots.Count).ToList();
        Control? goTo = null;
        if (places.Count > 0)
        {
            const string cols = "*,90";
            var placeRows = places.Select(x => (Control)new Border
            {
                Padding = new Thickness(20, 6),
                Child = Columns(cols,
                    new StackPanel { Spacing = 2, Children = {
                        T(x.Where, 13, Tok.Text, FontWeight.SemiBold, wrap: true),
                        T($"{Fmt.Plural(x.Slots.Count, "pièce")} : {string.Join(", ", x.Slots.Select(s => s.SlotName))}", 12, Tok.Text2, wrap: true) } },
                    T($"+{Fmt.Num(x.Gain)}", 13, Tok.Good, FontWeight.SemiBold, mono: true).AlignRight()),
            });
            goTo = TableCard($"Où aller pour tes pièces {plan.Available?.ItemLevel}", T("score gagné en remplaçant", 11, Tok.Muted, mono: true),
                TableHeader(cols, "Lieu et pièces", "Score"), placeRows);
        }

        // 3. Ce qui compte aussi pour le palier suivant, hors des pièces.
        Control? how = null;
        if (plan.Next is { How.Count: > 0 } nextGate)
        {
            var list = new StackPanel { Spacing = 5 };
            foreach (var x in nextGate.How) list.Children.Add(ColumnsSpaced("14,*", 6, T("•", 13, Accent.Main), T(x, 13, Tok.Text2, wrap: true).WithLineHeight(1.4)));
            how = Card(list, $"Ce que conseillent les guides pour {Fmt.Num(nextGate.Score)}");
        }

        return Page($"Équipement · feuille de route · {Mode}", badges,
            Card(where, "Paliers de score d'équipement", T("score = niveau d'objet du personnage", 11, Tok.Muted, mono: true)),
            levelUp,
            Card(shown, title, T("1 niveau de pièce ou d'enchantement = 1 point", 11, Tok.Muted, mono: true), new Thickness(0)),
            goTo,
            how,
            Expander("D'où viennent ces seuils et ces sources", IsOpen("route:source"), () => Toggle("route:source"), () =>
                T("Seuils et sources des serveurs Global relevés dans les guides (raidrelay.com, odealo.com, metabot.gg, expcarry.com, ateliergaming.fr, octobre 2026) ; " +
                  "noms de lieux traduits de l'anglais : à valider en jeu. Le score d'équipement compte aussi le Daevanion, les arcanes, les quêtes et les pierres : " +
                  "les gains ci-dessus ne comptent que le niveau des pièces et leur enchantement. " + rules.CraftNote, 12, Tok.Text2, wrap: true).WithLineHeight(1.45).WithMargin(22, 0, 0, 0)));
    }

    /// <summary>Une action de la feuille de route : gain, titre et détail, score cumulé ; clic = la pièce dans l'inspecteur.</summary>
    Border RouteRow(RouteStep step, int total)
    {
        var text = new StackPanel { Spacing = 2, Children = { T(step.Title, 13, Tok.Text, FontWeight.Medium, wrap: true), T(step.Detail, 12, Tok.Muted, wrap: true).WithLineHeight(1.35) } };
        var row = Clickable(ColumnsSpaced("52,*,70", 10,
                T(step.Gain > 0 ? $"+{step.Gain}" : "—", 13, step.Gain > 0 ? Tok.Good : Tok.Muted, FontWeight.SemiBold, mono: true).AlignRight(),
                text, T($"= {Fmt.Num(total)}", 12, Tok.Muted, mono: true).AlignRight()),
            () => { if (step.Slot is { } slot) update(st => st.Slot = slot); }, hover: Tok.Hover, padding: new Thickness(10, 8, 14, 8));
        row.BorderBrush = Tok.RowLine;
        row.BorderThickness = new Thickness(0, 0, 0, 1);
        return row;
    }

    /// <summary>Palier franchi entre deux actions : liseré vert et ce qu'il ouvre.</summary>
    static Border GateRow(GearScoreGate gate) => new()
    {
        Background = Tok.Alpha(Tok.Good, 0.08), BorderBrush = Tok.Good, BorderThickness = new Thickness(3, 0, 0, 0), Padding = new Thickness(14, 6),
        Child = T($"▶ {Fmt.Num(gate.Score)} atteint · {gate.Unlocks}", 12, Tok.Good, FontWeight.SemiBold, wrap: true),
    };

    /// <summary>Pièces à remplacer : où trouver mieux palier par palier (donjons puis artisanat), puis chaque pièce et son gain.</summary>
    Control GearPiecesPage()
    {
        var plan = Route;
        var rules = db.Progression.Roadmap;
        var replace = plan.Slots.Where(x => x.Gain > 0).ToList();
        var badges = Badges(
            replace.Count > 0 ? Badge($"{replace.Count} à passer en {plan.Available?.ItemLevel} · +{replace.Sum(x => x.Gain)}", Tok.Warn) : Badge("✓ au niveau accessible", Tok.Good),
            plan.Available is { } av ? Badge($"pièces {av.ItemLevel} accessibles", Tok.Info) : null);

        // Où trouver mieux : à partir du palier accessible, les donjons puis l'artisanat jusqu'au dernier palier.
        const string tcols = "50,96,*,*,*,*";
        var tierRows = new List<Control>();
        foreach (var t in rules.Tiers.Where(t => t.ItemLevel >= (plan.Available?.ItemLevel ?? 0)))
        {
            var open = t.Gate is { } gate && gate <= plan.Score;
            var access = t.Gate is { } g2 ? (open ? "accessible" : $"score {Fmt.Num(g2)}") : "artisanat";
            tierRows.Add(new Border
            {
                Padding = new Thickness(20, 7), BorderBrush = Tok.RowLine, BorderThickness = new Thickness(0, 0, 0, 1),
                Background = t == plan.Available ? Tok.Alpha(Tok.Good, 0.06) : null,
                Child = Columns(tcols, T($"{t.ItemLevel}", 13, open ? Tok.Good : Tok.Text, FontWeight.SemiBold, mono: true),
                    T(access, 12, open ? Tok.Good : t.Gate is null ? Tok.Info : Tok.Muted, mono: true),
                    T(t.WhereFor("Weapon"), 12, Tok.Text2, wrap: true), T(t.WhereFor("Guard"), 12, Tok.Text2, wrap: true),
                    T(t.WhereFor("Armor"), 12, Tok.Text2, wrap: true), T(t.WhereFor("Accessory"), 12, Tok.Text2, wrap: true)),
            });
        }

        // Tes pièces, du plus gros gain au plus petit.
        // La colonne de la pièce (icône + nom sur une ligne) prend plus que « Où », qui passe à la ligne.
        const string cols = "120,1.4*,70,46,*,46";
        var selected = SelectedSlot?.Slot;
        var rows = plan.Slots.Where(x => !x.Special).OrderByDescending(x => x.Gain).ThenBy(x => x.Power).Select(x => (Control)Tip(TableRow(Columns(cols,
                T(x.SlotName, 13), WithIcon(ItemIcon(x.Item), T(x.Item?.Name ?? "vide", 13, x.Item is null ? Tok.Bad : GradeBrush(x.Item))),
                T(x.Item is null ? "—" : $"{x.Item.ItemLevel} +{x.Item.EnchantLevel}", 12, Tok.Text2, mono: true),
                T(x.Target is { } t ? $"{t.ItemLevel}" : "—", 13, x.Gain > 0 ? Tok.Warn : Tok.Muted, mono: true),
                T(x.Where, 12, x.Gain > 0 ? Tok.Text : Tok.Muted, wrap: true),
                T(x.Gain > 0 ? $"+{x.Gain}" : "—", 13, x.Gain > 0 ? Tok.Good : Tok.Faint, FontWeight.SemiBold, mono: true)),
            x.Slot == selected, () => update(st => st.Slot = x.Slot)),
            x.Item is null ? "Emplacement vide."
                : x.Gain > 0 ? $"{x.Item.Name} : {x.Power} → {x.NewPower}" + (x.Item.Grade == "Unique" && x.Item.EnchantLevel > 0 ? $" (transfert du +{x.Item.EnchantLevel})" : " (pièce non unique : l'enchantement ne se transfère pas)")
                : x.Target is null ? "Rien de mieux connu pour cet emplacement." : $"Au niveau accessible ; ensuite : pièce {x.Target.ItemLevel}.")).ToList();

        var special = new StackPanel { Spacing = 6 };
        foreach (var x in plan.Slots.Where(x => x.Special))
            special.Children.Add(ColumnsSpaced("140,90,*", 10, WithIcon(ItemIcon(x.Item), T(x.SlotName, 13)),
                T(x.Item is null ? "vide" : $"{x.Item.ItemLevel} +{x.Item.EnchantLevel}", 12, x.Item is null ? Tok.Bad : Tok.Text2, mono: true),
                T(x.Where, 12, Tok.Text2, wrap: true)));

        return Page($"Équipement · pièces et sources · {Mode}", badges,
            TableCard("Où trouver mieux : donjons, puis artisanat", T("noms traduits des guides : à valider", 11, Tok.Muted, mono: true),
                TableHeader(tcols, "Niveau", "Accès", "Arme", "Garde", "Armures", "Accessoires"), tierRows),
            TableCard("Tes pièces, du plus gros gain au plus petit", T("gain = points de score", 11, Tok.Muted, mono: true),
                TableHeader(cols, "Emplacement", "Pièce", "Actuelle", "Visée", "Où", "Gain"), rows),
            Card(special, "Ceinture, amulette et runes"),
            Expander("Remplacer sans perdre l'enchantement", IsOpen("pieces:transfer"), () => Toggle("pieces:transfer"), () =>
                T($"{rules.Enchant.Transfer} {rules.CraftNote}", 12, Tok.Text2, wrap: true).WithLineHeight(1.45).WithMargin(22, 0, 0, 0)));
    }

    static IBrush EnchantBrush(EnchantVerdict v) => v switch
    {
        EnchantVerdict.Raise => Tok.Warn,
        EnchantVerdict.Transmute => Tok.Info,
        EnchantVerdict.Replace => Tok.Bad,
        EnchantVerdict.Done => Tok.Good,
        EnchantVerdict.Optional => Tok.Muted,
        _ => Tok.Text2,
    };

    /// <summary>Enchantement : les trois règles en chiffres, puis chaque pièce (cases faites / à faire) et quoi en faire.</summary>
    Control GearEnchantPage()
    {
        var plan = Route;
        var rules = db.Progression.Roadmap.Enchant;
        var raise = plan.Enchants.Where(e => e.Verdict == EnchantVerdict.Raise).ToList();
        var stop = plan.Enchants.Count(e => e.Verdict == EnchantVerdict.Stop);
        var badges = Badges(
            raise.Count > 0 ? Badge($"{raise.Count} à monter · +{raise.Sum(e => e.Gain)}", Tok.Warn) : Badge("✓ rien à monter sans risque", Tok.Good),
            stop > 0 ? Badge($"{stop} à laisser à +10", Tok.Info) : null);

        var kpis = new Avalonia.Controls.Primitives.UniformGrid { Columns = 3 };
        kpis.Children.Add(Kpi("+1 à +10", "garanti", Tok.Good, 18).WithMargin(0, 0, 10, 0));
        kpis.Children.Add(Kpi("+11 à +15", rules.Rates.Count > 0 ? $"{rules.Rates[0]} → {rules.Rates[^1]} %" : "chance", Tok.Warn, 18).WithMargin(0, 0, 10, 0));
        kpis.Children.Add(Kpi("Transfert", "garde le +", Tok.Info, 18));

        var order = new[] { EnchantVerdict.Raise, EnchantVerdict.Transmute, EnchantVerdict.Replace, EnchantVerdict.Stop, EnchantVerdict.Push, EnchantVerdict.Optional, EnchantVerdict.Done };
        const string cols = "120,190,64,*";
        var selected = SelectedSlot?.Slot;
        // Les pièces au même niveau et au même conseil (souvent tout un set) tiennent sur une ligne.
        var rows = plan.Enchants.GroupBy(e => (e.Verdict, e.Text, e.Item.EnchantLevel, e.Max, e.Target))
            .OrderBy(g => Array.IndexOf(order, g.Key.Verdict)).Select(g =>
        {
            var e = g.First();
            var level = e.Item.EnchantLevel;
            // Cases : vert = fait, orange = à monter (jusqu'au niveau visé), vert pâle = au-delà de +10.
            var pips = Pips(Math.Min(level, rules.Guaranteed), e.Verdict == EnchantVerdict.Raise ? e.Target : Math.Min(level, rules.Guaranteed), 10, 8);
            var exceed = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2, Children = { pips } };
            for (var i = rules.Guaranteed; i < Math.Min(level, e.Max); i++)
                exceed.Children.Add(new Border { Width = 10, Height = 8, CornerRadius = new CornerRadius(2), Background = Tok.Alpha(Tok.Good, 0.45), Margin = new Thickness(0, 2, 3, 2) });
            Control name = g.Count() == 1 ? T(e.SlotName, 13)
                : new StackPanel { Spacing = 2, Children = { T($"{g.Count()} pièces", 13), T(string.Join(", ", g.Select(x => x.SlotName)), 11, Tok.Muted, wrap: true) } };
            return (Control)TableRow(Columns(cols, name, exceed, T($"+{level} / {e.Max}", 12, Tok.Text2, mono: true),
                T(e.Text, 12, EnchantBrush(e.Verdict), wrap: true)), g.Any(x => x.Slot == selected), () => update(st => st.Slot = e.Slot));
        }).ToList();

        return Page($"Équipement · enchantement · {Mode}", badges, kpis,
            TableCard("Pièce par pièce", T("vert = fait · orange = à monter", 11, Tok.Muted, mono: true), TableHeader(cols, "Emplacement", "Niveau", "", "Conseil"), rows),
            EnchantSimulator(),
            Expander("Les règles, en détail", IsOpen("enchant:rules"), () => Toggle("enchant:rules"), () => new StackPanel
            {
                Spacing = 6, Margin = new Thickness(22, 0, 0, 0),
                Children =
                {
                    T(rules.KeepTen, 12, Tok.Text2, wrap: true).WithLineHeight(1.45),
                    T(rules.Transfer, 12, Tok.Text2, wrap: true).WithLineHeight(1.45),
                    T(rules.Transmute, 12, Tok.Text2, wrap: true).WithLineHeight(1.45),
                },
            }));
    }

    /// <summary>Simulation d'enchantement d'une pièce : en cours, échouée, ou les niveaux calculés (pièce à ce niveau et analyse refaite).</summary>
    sealed class EnchantRun
    {
        public volatile bool Busy = true;
        public string? Error;
        public List<(int Level, EquippedItem Item, AdviceReport After)>? Levels;
    }

    /// <summary>Simulations d'enchantement déjà lancées, par analyse affichée puis par emplacement.</summary>
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<AdviceReport, Dictionary<string, EnchantRun>> EnchantRuns = new();

    /// <summary>
    /// La simulation d'enchantement d'une pièce, lancée en arrière-plan la première fois : stats de la pièce à chaque niveau lues
    /// sur le site officiel (gardées sur ce PC), puis l'analyse refaite sur une copie du perso pour chaque niveau. L'écran se
    /// redessine quand c'est prêt.
    /// </summary>
    EnchantRun EnchantRunFor(EquippedItem item, int max)
    {
        var runs = EnchantRuns.GetOrCreateValue(r);
        EnchantRun run;
        lock (runs)
        {
            if (runs.TryGetValue(item.Slot, out var known)) return known;
            runs[item.Slot] = run = new EnchantRun();
        }
        var (report, sim, refresh, data) = (r, simulate, update, db);
        _ = Task.Run(async () =>
        {
            try
            {
                var table = await Aion2Builder.Import.EnchantTables.Load(data, report.Character, item, item.EnchantLevel + 1, max);
                run.Levels = table.OrderBy(kv => kv.Key).Select(kv =>
                {
                    var piece = item with { EnchantLevel = kv.Key, MainStats = kv.Value };
                    return (kv.Key, piece, sim(new SimulationOptions { Item = piece }));
                }).ToList();
            }
            catch (Exception ex)
            {
                run.Error = ex is Aion2Builder.Import.ArmoryException ? ex.Message : $"Simulation impossible : {ex.Message}";
            }
            finally
            {
                run.Busy = false;
                Avalonia.Threading.Dispatcher.UIThread.Post(() => refresh(_ => { }));
            }
        });
        return run;
    }

    /// <summary>
    /// Simulateur d'enchantement de la pièce choisie : de son niveau actuel jusqu'à son maximum (+15 au plus), ce que donne chaque
    /// niveau — ses stats principales (lues sur le site officiel, qui calcule la fiche de la pièce à chaque niveau), le niveau
    /// d'objet et la note globale recalculée (même calcul que « Et si »), et la chance de réussite connue. Pas de coût : il n'est
    /// pas connu.
    /// </summary>
    Control? EnchantSimulator()
    {
        var pieces = r.Gear.Slots.Where(p => p.Item is { HasDetail: true, MaxEnchantLevel: > 0 }).ToList();
        if (pieces.Count == 0) return null;
        var p = pieces.FirstOrDefault(x => x.Slot == SelectedSlot?.Slot) ?? pieces.OrderByDescending(x => x.Item!.MaxEnchantLevel - x.Item.EnchantLevel).First();
        var item = p.Item!;
        var rules = db.Progression.Roadmap.Enchant;
        var max = Math.Min(15, item.MaxEnchantLevel);

        var picker = new ComboBox
        {
            ItemsSource = pieces.Select(x => $"{x.SlotName} · +{x.Item!.EnchantLevel} / {x.Item.MaxEnchantLevel}").ToList(),
            SelectedIndex = pieces.IndexOf(p), FontSize = 12, MinHeight = 0, Padding = new Thickness(8, 2), VerticalAlignment = VerticalAlignment.Center,
        };
        picker.SelectionChanged += (_, _) =>
        {
            if (picker.SelectedIndex >= 0 && pieces[picker.SelectedIndex].Slot != p.Slot) update(st => st.Slot = pieces[picker.SelectedIndex].Slot);
        };
        var title = $"Simulateur · {p.SlotName} · +{item.EnchantLevel} → +{max}";
        var body = new StackPanel { Spacing = 10 };
        body.Children.Add(T($"{item.Name} — {db.Grade(item.Grade).Name}, niveau {item.ItemLevel} +{item.EnchantLevel}. " +
                            $"Jusqu'à +{rules.Guaranteed} : réussite garantie" +
                            (rules.Rates.Count > 0 && max > rules.Guaranteed ? $" ; de +{rules.Guaranteed + 1} à +{rules.Guaranteed + rules.Rates.Count} : une chance par essai ({string.Join(", ", rules.Rates.Select(v => $"{v} %"))})." : ".") +
                            " Coûts : non connus, le site officiel ne les donne pas.", 12, Tok.Muted, wrap: true).WithLineHeight(1.4));
        if (item.EnchantLevel >= max)
        {
            body.Children.Add(T(max < 15
                ? $"Au maximum de ce grade (+{max}) : pour aller plus haut, il faut passer au grade supérieur."
                : $"Déjà au maximum (+{max}).", 13, Tok.Good, wrap: true));
            return Card(body, title, picker);
        }

        var run = EnchantRunFor(item, max);
        if (run.Busy)
        {
            body.Children.Add(new StackPanel
            {
                Orientation = Orientation.Horizontal, Spacing = 8,
                Children = { Spinner(14, Accent.Main), T($"Lecture des stats de +{item.EnchantLevel + 1} à +{max} sur le site officiel, puis calcul de la note…", 12, Tok.Text2) },
            });
            return Card(body, title, picker);
        }
        if (run.Error is { } error || run.Levels is not { Count: > 0 } levels)
        {
            var slot = p.Slot;
            body.Children.Add(new StackPanel
            {
                Orientation = Orientation.Horizontal, Spacing = 10,
                Children =
                {
                    T(run.Error ?? "Le site officiel n'a renvoyé aucun niveau pour cette pièce.", 12, Tok.Warn, wrap: true),
                    Clickable(T("réessayer", 12, Accent.Main), () =>
                    {
                        lock (EnchantRuns.GetOrCreateValue(r)) EnchantRuns.GetOrCreateValue(r).Remove(slot);
                        update(_ => { });
                    }, hover: Tok.HoverStrong, padding: new Thickness(4, 0)),
                },
            });
            return Card(body, title, picker);
        }

        // Une ligne par niveau : stats de la pièce gagnées depuis ton niveau actuel, niveau d'objet, note, chance de réussite.
        string Name(Aion2Builder.Model.Effect e) => e.StatKey is { } key ? db.StatName(key) : Regex.Replace(e.Raw, @"\s*[\d.,]+.*$", "");
        string Gain(Aion2Builder.Model.Effect now, Aion2Builder.Model.Effect? before)
        {
            var d = now.Value - (before?.Value ?? 0);
            return $"{Name(now)} {(d >= 0 ? "+" : "−")}{Fmt.Num(Math.Abs(Math.Round(d, 1)))}{(now.IsPercent ? " %" : "")}";
        }
        const string cols = "54,*,96,110,74";
        var rows = new List<Control>();
        foreach (var (level, piece, after) in levels)
        {
            var gains = piece.MainStats.Select(e => (e, before: item.MainStats.FirstOrDefault(b => b.StatKey == e.StatKey && b.Raw.Split(' ')[0] == e.Raw.Split(' ')[0])))
                .Where(x => Math.Abs(x.e.Value - (x.before?.Value ?? 0)) > 1e-6).Select(x => Gain(x.e, x.before)).ToList();
            var delta = after.Scores.Overall - r.Scores.Overall;
            var chance = level <= rules.Guaranteed ? "garanti" : level - rules.Guaranteed - 1 < rules.Rates.Count ? $"{rules.Rates[level - rules.Guaranteed - 1]} %" : "—";
            var changes = Simulator.StatChanges(r, after);
            var row = new Border
            {
                Padding = new Thickness(20, 5), BorderBrush = Tok.RowLine, BorderThickness = new Thickness(0, 0, 0, 1),
                Child = Columns(cols,
                    T($"+{level}", 13, Accent.Main, FontWeight.SemiBold, mono: true),
                    T(gains.Count > 0 ? string.Join(" · ", gains) : "rien de plus", 12, gains.Count > 0 ? Tok.Text2 : Tok.Muted, mono: true, wrap: true),
                    T($"+{level - item.EnchantLevel} · {Fmt.Big(after.Character.ItemLevel)}", 12, Tok.Good, mono: true),
                    T(delta == 0 ? $"{after.Scores.Overall} (=)" : $"{r.Scores.Overall} → {after.Scores.Overall}", 12, delta > 0 ? Tok.Good : delta < 0 ? Tok.Bad : Tok.Muted, delta != 0 ? FontWeight.SemiBold : FontWeight.Normal, mono: true),
                    T(chance, 12, level <= rules.Guaranteed ? Tok.Good : Tok.Warn, mono: true)),
            };
            rows.Add(Tip(row, $"{p.SlotName} à +{level} : {string.Join(", ", piece.MainStats.Select(e => e.Raw))} (fiche du site officiel).\n" +
                              $"Score d'équipement {Fmt.Big(r.Character.ItemLevel)} → {Fmt.Big(after.Character.ItemLevel)}.\n" +
                              $"Notes : stats {r.Scores.Stats} → {after.Scores.Stats}, équipement {r.Scores.Gear} → {after.Scores.Gear} ; globale {r.Scores.Overall} → {after.Scores.Overall}.\n" +
                              (changes.Count > 0 ? "Tes totaux : " + string.Join(", ", changes.Take(4).Select(x => $"{x.After.Def.Name} {x.Before.Display} → {x.After.Display}")) + "." : "Tes totaux ne changent pas.")));
        }
        if (levels[^1].Level < max)
            rows.Add(T($"Le site officiel ne donne pas la pièce au-delà de +{levels[^1].Level}.", 12, Tok.Muted).WithMargin(20, 6));
        body.Children.Add(new Border
        {
            BorderBrush = Tok.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Skin.Radius), ClipToBounds = true,
            Child = Table(),
        });
        StackPanel Table()
        {
            var table = new StackPanel { Children = { TableHeader(cols, "Niveau", "Gain de la pièce", "Niv. d'objet", "Note globale", "Réussite") } };
            foreach (var row in rows) table.Children.Add(row);
            return table;
        }
        body.Children.Add(T("Stats : la fiche de la pièce à chaque niveau, lue sur le site officiel (seul le bonus d'enchantement change). Niveau d'objet : " +
                            "1 point par niveau. Note : toute l'analyse refaite sur une copie de ton perso, comme dans « Et si » ; elle ne bouge que si " +
                            "le niveau change le statut de la pièce ou l'équilibre de tes stats.", 12, Tok.Muted, wrap: true).WithLineHeight(1.4));
        return Card(body, title, picker);
    }

    /// <summary>Les 5 emplacements d'arcanes, dans l'ordre du jeu.</summary>
    static readonly (string Slot, string Kind)[] ArcanaSlots =
        [("Arcana1", "Calice"), ("Arcana2", "Manuscrit"), ("Arcana3", "Boussole"), ("Arcana4", "Cloche"), ("Arcana5", "Miroir")];

    List<(string Slot, string Kind, EquippedItem? Item)> Arcana =>
        ArcanaSlots.Select(a => (a.Slot, a.Kind, r.Character.Equipment.FirstOrDefault(i => i.Slot == a.Slot))).ToList();

    /// <summary>La carte à améliorer d'abord : un emplacement vide, sinon la plus basse (grade, puis niveau).</summary>
    (string Slot, string Kind, EquippedItem? Item)? WeakestArcana => Arcana.Count == 0 ? null
        : Arcana.OrderBy(a => a.Item is null ? -1 : db.Grade(a.Item.Grade).Rank).ThenBy(a => a.Item?.ItemLevel ?? 0).First();

    /// <summary>
    /// « Et si » des arcanes : ta carte la plus basse au grade suivant, puis toutes tes cartes au plus haut grade relevé
    /// (<c>progression.json</c> → <c>arcana</c>). Un emplacement vide n'est pas simulé (sa divinité serait tirée au hasard).
    /// </summary>
    List<(string Label, SimulationOptions Options)> ArcanaWhatIfs()
    {
        var grades = db.Progression.Arcana.Grades.Keys.Select(db.Grade).OrderBy(g => g.Rank).ToList();
        var result = new List<(string Label, SimulationOptions Options)>();
        if (grades.Count == 0) return result;
        var filled = Arcana.Where(a => a.Item is not null).ToList();
        var top = grades[^1];
        var low = filled.OrderBy(a => db.Grade(a.Item!.Grade).Rank).ThenBy(a => a.Item!.ItemLevel).FirstOrDefault();
        if (low.Item is { } item && grades.FirstOrDefault(g => g.Rank > db.Grade(item.Grade).Rank) is { } next)
            result.Add(($"{low.Kind.ToLowerInvariant()} en {GradeWord(next)}", new SimulationOptions(ArcanaGrade: next.Code, ArcanaSlot: low.Slot)));
        var below = filled.Count(a => db.Grade(a.Item!.Grade).Rank < top.Rank);
        if (below > 0 && !(below == 1 && result.Count == 1 && result[0].Options.ArcanaGrade == top.Code))
            result.Add(($"toutes en {GradeWord(top)}", new SimulationOptions(ArcanaGrade: top.Code)));
        return result;
    }

    /// <summary>« Épique (bleu) » → « Épique ».</summary>
    static string GradeWord(GradeDef g) => g.Name.Split(' ')[0];

    /// <summary>
    /// Une stat divine d'une carte (« Temps [Siel] 20 ») : des points qui s'ajoutent à ceux du Panthéon et des autres cartes. Le
    /// site officiel donne le total par divinité et ses effets (stats principales), comptés dans l'analyse des stats.
    /// </summary>
    string DivineTip(string raw)
    {
        var lines = raw.Split(", ").Select(part =>
        {
            var name = System.Text.RegularExpressions.Regex.Replace(part, @"\s*\+?\d+([.,]\d+)?\s*%?$", "");
            return r.Character.PrimaryStats.FirstOrDefault(p => p.Name == name) is { } total
                ? $"{part} : {total.Value} au total (cartes, Panthéon…) → {string.Join(", ", total.Effects.Select(e => e.Raw))}"
                : $"{part} : points de stat divine, total non lu sur le site officiel";
        });
        return string.Join("\n", lines) + "\nCes totaux et leurs effets sont comptés dans l'analyse des stats (écran Stats).";
    }

    /// <summary>
    /// Arcanes (cartes de Transcendance) : chaque carte, son grade et son niveau, sa stat divine, ses compétences bonus jugées
    /// comme dans l'onglet Compétences ; la carte à améliorer d'abord et les cartes que le score d'équipement ouvre.
    /// </summary>
    Control GearArcanaPage()
    {
        var cards = Arcana;
        var bonuses = r.Skills.GearBonuses.Where(b => b.Arcana).ToList();
        var lost = bonuses.Count(b => !b.Useful);
        var filled = cards.Count(a => a.Item is not null);
        var badges = Badges(
            Badge($"{filled}/{cards.Count} cartes", filled < cards.Count ? Tok.Warn : Tok.Text2),
            lost > 0 ? Badge(Fmt.Plural(lost, "bonus perdu", "bonus perdus"), Tok.Warn) : bonuses.Count > 0 ? Badge("✓ bonus utiles", Tok.Good) : null);

        const string cols = "150,96,50,130,*";
        var rows = new List<Control>();
        foreach (var (slot, kind, item) in cards)
        {
            if (item is null)
            {
                rows.Add(TableRow(Columns(cols, WithIcon(ItemIcon(null, 24), T(kind, 13)), T("vide", 12, Tok.Bad), T("—", 12, Tok.Muted, mono: true), T("—", 12, Tok.Muted),
                    T("emplacement à remplir", 12, Tok.Bad)), false, () => { }));
                continue;
            }
            var grade = db.Grade(item.Grade);
            var divine = string.Join(", ", item.MainStats.Concat(item.SubStats).Select(e => e.Raw));
            var skills = new WrapPanel();
            foreach (var b in bonuses.Where(b => b.Slot == slot))
                skills.Children.Add(Tip(T($"{b.SkillName} +{b.Levels}", 12, !b.Useful ? Tok.Bad : b.Strong ? Tok.Good : Tok.Text2), b.Verdict).WithMargin(0, 0, 12, 2));
            if (skills.Children.Count == 0) skills.Children.Add(T("aucune compétence bonus", 12, Tok.Muted));
            rows.Add(TableRow(Columns(cols,
                    WithIcon(ItemIcon(item, 24), new StackPanel { Spacing = 1, Children = { T(kind, 13), T(item.Name, 11, Tok.Muted) } }),
                    T(grade.Name, 12, Tok.B(grade.Color)),
                    T($"{item.ItemLevel} +{item.EnchantLevel}", 12, Tok.Text2, mono: true),
                    divine.Length > 0 ? Tip(T(divine, 12, Tok.Text2), DivineTip(divine)) : T("—", 12, Tok.Muted),
                    skills), false, () => { }));
        }

        // Quoi faire : la carte la plus basse, les bonus perdus, ce qu'il faut chercher, et les cartes que ton score ouvre.
        var todo = new StackPanel { Spacing = 8 };
        if (WeakestArcana is { } low)
            todo.Children.Add(T(low.Item is { } w
                ? $"Améliore d'abord le {low.Kind.ToLowerInvariant()} (« {w.Name} », {db.Grade(w.Grade).Name}, niveau {w.ItemLevel}) : c'est ta carte la plus basse."
                : $"Remplis d'abord l'emplacement du {low.Kind.ToLowerInvariant()} : une carte vide ne donne rien.", 13, wrap: true).WithLineHeight(1.45));
        // Et si : ce qu'une carte plus haute apporte (score d'équipement, stats de sa divinité, compétences bonus), calculé sur une
        // copie de ton perso. La note d'équipement ne compte pas les arcanes : elle ne bouge pas, on ne la met pas en avant.
        foreach (var (label, preset) in ArcanaWhatIfs())
        {
            var after = simulate(preset);
            var gearScore = after.Character.ItemLevel - r.Character.ItemLevel;
            var stats = Simulator.StatChanges(r, after);
            // Une stat divine ajoute un % (« PV +0,4 % ») même à une stat en valeur plate : on montre ce qui a bougé.
            static string Gain(StatTotal b, StatTotal a) => Math.Abs(a.Percent - b.Percent) > 1e-6
                ? $"{a.Def.Name} {(a.Percent >= b.Percent ? "+" : "")}{Fmt.Num(a.Percent - b.Percent)} %"
                : $"{a.Def.Name} {(a.Flat >= b.Flat ? "+" : "")}{Fmt.Num(a.Flat - b.Flat)}";
            var skills = Simulator.ArcanaChanges(db, r.Character, preset).Sum(x => x.ExtraSkills);
            var summary = string.Join(", ", stats.Take(3).Select(x => Gain(x.Before, x.After))) + (stats.Count > 3 ? "…" : "") +
                          (skills > 0 ? $"{(stats.Count > 0 ? ", " : "")}+{Fmt.Plural(skills, "compétence bonus", "compétences bonus")} au hasard" : "");
            var delta = after.Scores.Overall - r.Scores.Overall;
            todo.Children.Add(Tip(Clickable(ColumnsSpaced("44,*,Auto", 8,
                    T($"+{gearScore}", 13, Tok.Good, FontWeight.SemiBold, mono: true),
                    T($"Et si : {label} · {summary}", 12, Tok.Text2, wrap: true),
                    T(delta == 0 ? "note =" : $"note {r.Scores.Overall} → {after.Scores.Overall}", 12, delta > 0 ? Tok.Good : Tok.Muted, mono: true)),
                () => update(st => { st.Screen = Screen.Simulate; st.Sim = preset; }), hover: Tok.Hover, padding: new Thickness(4, 3)),
                $"Score d'équipement {Fmt.Big(r.Character.ItemLevel)} → {Fmt.Big(after.Character.ItemLevel)} (+{gearScore}).\n" +
                (stats.Count > 0 ? $"Stats : {string.Join(", ", stats.Select(x => Gain(x.Before, x.After)))}.\n" : "") +
                (skills > 0 ? $"Compétences bonus : +{skills}, tirées au hasard (non comptées).\n" : "") +
                $"Note globale {r.Scores.Overall} → {after.Scores.Overall} : la note d'équipement ne compte pas les arcanes.\n" +
                "Niveau d'objet et points de stat divine du grade, relevés sur des joueurs.\nClic : ouvrir la simulation."));
        }
        if (lost > 0)
            todo.Children.Add(T($"Bonus perdus : {string.Join(", ", bonuses.Where(b => !b.Useful).Select(b => $"{b.SkillName} ({cards.First(a => a.Slot == b.Slot).Kind.ToLowerInvariant()})"))}. " +
                                "À remplacer en priorité quand tu changes ou relances la carte (survole un bonus pour sa raison).", 12, Tok.Warn, wrap: true).WithLineHeight(1.45));
        if (r.Skills.BonusWanted.Count > 0)
            todo.Children.Add(T($"À chercher sur tes prochaines cartes : {string.Join(", ", r.Skills.BonusWanted.Select(a => a.DamageShare > 0 ? $"{a.Skill.Name} ({Fmt.Pct(a.DamageShare)})" : a.Skill.Name))}. " +
                                $"Un niveau bonus s'ajoute au-dessus des {db.Settings.Skills.BaseMax} achetés : il rapporte le plus sur les sorts qui font le plus de dégâts.",
                12, Tok.Text2, wrap: true).WithLineHeight(1.45));
        var gates = db.Progression.Roadmap.Gates.Where(g => g.Unlocks.Contains("cartes", StringComparison.OrdinalIgnoreCase)).ToList();
        var score = r.Character.ItemLevel;
        if (gates.LastOrDefault(g => g.Score <= score) is { } reached)
            todo.Children.Add(T($"Ton score d'équipement ({Fmt.Big(score)}) ouvre la {reached.Unlocks}." +
                                (gates.FirstOrDefault(g => g.Score > score) is { } next ? $" Ensuite, la {next.Unlocks}, à {Fmt.Big(next.Score)} (+{next.Score - score})." : ""),
                12, Tok.Text2, wrap: true).WithLineHeight(1.45));
        else if (gates.FirstOrDefault() is { } first)
            todo.Children.Add(T($"Les arcanes s'ouvrent à {Fmt.Big(first.Score)} de score d'équipement : {first.Unlocks}.", 12, Tok.Text2, wrap: true));

        return Page($"Équipement · arcanes · {Mode}", badges,
            T("Cinq cartes de Transcendance : chacune donne des points de stat divine et +1 à des compétences de ta classe, tirées au hasard. " +
              "Leur niveau compte dans ton score d'équipement.", 12, Tok.Muted, wrap: true).WithLineHeight(1.4),
            TableCard("Tes cartes", T("vert = bon bonus · rouge = perdu", 11, Tok.Muted, mono: true), TableHeader(cols, "Carte", "Grade", "Niveau", "Stat divine", "Compétences bonus"), rows),
            Card(todo, "Quoi faire"),
            T("Stats divines : les points de tes cartes s'ajoutent à ceux du Panthéon ; le total par divinité et ses effets (1 point = 0,1 %) " +
              "viennent du site officiel et comptent dans l'écran Stats. Survole la colonne pour ton total.", 12, Tok.Muted, wrap: true).WithLineHeight(1.4));
    }

    /// <summary>Pierres : pierre sacrée des armes (conseil selon la classe et le mode), puis gravures et pierres de mana ou d'âme.</summary>
    Control GearStonesPage()
    {
        var plan = Route;
        var stones = db.Progression.Roadmap.Stones;
        var todo = r.Engravings.Items.Count(e => e.NeedsWork);
        var sacredCount = plan.SacredSlots.Sum(x => x.Count);
        var badges = Badges(
            todo > 0 ? Badge($"{Fmt.Plural(todo, "pièce")} à revoir", Tok.Warn) : Badge("✓ gravures en ordre", Tok.Good),
            sacredCount > 0 ? Badge($"{Fmt.Plural(sacredCount, "emplacement")} de pierre sacrée", Tok.Info) : null);

        var sacred = new StackPanel { Spacing = 8 };
        foreach (var (slotName, count) in plan.SacredSlots)
            sacred.Children.Add(ColumnsSpaced("120,*", 10, T(slotName, 13),
                T($"{count} emplacement · le site officiel ne dit pas quelle pierre y est posée", 12, Tok.Muted, wrap: true)));
        if (plan.SacredSlots.Count == 0) sacred.Children.Add(T("Aucune de tes armes n'a d'emplacement de pierre sacrée.", 13, Tok.Muted));
        else sacred.Children.Add(Callout(stones.SacredFor(r.Profile.Class.Code, r.Mode), Accent.Main));
        sacred.Children.Add(Expander("Comment marchent les pierres sacrées", IsOpen("stones:sacred"), () => Toggle("stones:sacred"), () =>
            T(stones.Sacred + " " + (r.Mode == GameMode.PvP ? "" : stones.SacredPvP), 12, Tok.Text2, wrap: true).WithLineHeight(1.45).WithMargin(22, 0, 0, 0)));

        return Page($"Équipement · pierres et gravures · {Mode}", badges,
            Card(sacred, "Pierre sacrée (armes)"),
            Card(T(stones.Mana, 12, Tok.Text2, wrap: true).WithLineHeight(1.45), "Pierres de mana et d'âme"),
            EngravingsBlock());
    }

    /// <summary>Tableau des gravures (pièces à revoir en tête) et l'ordre conseillé, replié ; null sans gravures lues.</summary>
    Control? EngravingsBlock()
    {
        var items = r.Engravings.Items;
        if (items.Count == 0) return null;
        var todo = items.Count(e => e.NeedsWork);
        const string cols = "120,90,110,60,*";
        var rows = new List<Control>();
        var selected = SelectedSlot?.Slot;
        foreach (var e in items.OrderByDescending(e => e.NeedsWork).ThenByDescending(e => e.Priority))
        {
            var options = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5 };
            foreach (var l in e.SoulLines) options.Children.Add(T(VerdictIcon(l.Verdict), 12, VerdictBrush(l.Verdict), FontWeight.SemiBold, mono: true));
            var rate = e.HasSoulBinding ? $"{Fmt.Num(e.SoulBindRate ?? 0)} %" : e.SoulLines.Count > 0 ? "fixes" : "—";
            var stoneCount = e.StoneSlots > 0 ? $"{e.Stones.Count}/{e.StoneSlots}" : "—";
            var stoneColor = e.Stones.Count < e.StoneSlots ? Tok.Bad : e.Stones.Any(x => x.Verdict == LineVerdict.Poor) ? Tok.Warn : Tok.Text2;
            rows.Add(Tip(TableRow(Columns(cols,
                    T(e.SlotName, 13), T(rate, 13, !e.HasSoulBinding ? Tok.Muted : (e.SoulBindRate ?? 0) >= 100 ? Tok.Good : Tok.Text, mono: true), options,
                    T(stoneCount, 13, stoneColor, mono: true), T(ActionShort(e), 12, TodoBrush(e))),
                e.Slot == selected, () => update(st => st.Slot = e.Slot)), $"{e.Item.Name}{EngravingTip(e)}"));
        }
        return new StackPanel
        {
            Spacing = 6,
            Children =
            {
                TableCard($"Gravures · {Fmt.Plural(todo, "pièce")} à revoir", T("✓ utile   ~ moyen   ✕ à remplacer", 11, Tok.Muted, mono: true),
                    TableHeader(cols, "Pièce", "Lien d'âme", "Options", "Pierres", "À faire"), rows),
                Expander("Dans quel ordre corriger", IsOpen("gear:order"), () => Toggle("gear:order"), () =>
                    T("Ordre économe : corrige d'abord les ✕ des pièces que tu gardes (arme en tête), monte ensuite le lien d'âme des pièces " +
                      "aux bonnes options, puis les pierres. Rien sur les pièces à remplacer.", 12, Tok.Text2, wrap: true).WithLineHeight(1.45).WithMargin(22, 0, 0, 0)),
            },
        };
    }

    Control HomeInspector()
    {
        var c = r.Character;
        var panel = new StackPanel();
        panel.Children.Add(SectionHeader("Personnage"));
        panel.Children.Add(new StackPanel
        {
            Spacing = 8, Margin = new Thickness(14, 12),
            Children =
            {
                T(c.Name, 17, weight: FontWeight.SemiBold),
                T($"{r.Profile.Class.Name} · {r.Profile.Role.Name} · niveau {c.Level}", 13, Tok.Text2),
                KeyValue([
                    ("serveur", $"{c.ServerName} ({c.Region})", null), ("niv. d'objet", Fmt.Big(c.ItemLevel), null), ("puissance", Fmt.Big(c.CombatPower), null),
                    ("vue", Mode, Accent.Main), ("build", inputs.UsesDesigned ? "conçu" : "joueurs", null),
                    ("importé", c.FetchedAtUtc.ToLocalTime().ToString("dd/MM/yyyy HH:mm"), null),
                ]),
                Tip(Clickable(T("comparer à un autre perso ›", 12, Accent.Main), () => update(st => { st.Screen = Screen.Progress; st.ProgressCompare = true; }),
                    hover: Tok.HoverStrong, padding: new Thickness(0, 2)), "Toi et un autre perso enregistré (un onglet ouvert d'abord), côte à côte : notes, stats, pièces, compétences, Daevanion."),
            },
        });
        panel.Children.Add(SectionHeader("Score"));

        var global = new DockPanel { Margin = new Thickness(0, 0, 0, 2) };
        var value = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Bottom };
        value.Children.Add(T(r.Scores.Overall.ToString(), 26, Tok.Score(r.Scores.Overall), FontWeight.SemiBold, mono: true));
        var outOf = T("/100", 13, Tok.Muted, mono: true);
        outOf.VerticalAlignment = VerticalAlignment.Bottom;
        outOf.Margin = new Thickness(0, 0, 0, 5);
        value.Children.Add(outOf);
        DockPanel.SetDock(value, Dock.Right);
        global.Children.Add(value);
        global.Children.Add(T("Global", 13));
        var scores = new StackPanel { Spacing = 8, Children = { global } };
        foreach (var (label, v, screen) in new[]
                 {
                     ("Stats", r.Scores.Stats, Screen.Stats), ("Équipement", r.Scores.Gear, Screen.Gear),
                     ("Compétences", r.Scores.Skills, Screen.Skills), ("Daevanion", r.Scores.Daevanion, Screen.Daeva),
                 })
        {
            var number = T(v.ToString(), 12, Tok.Score(v), mono: true);
            number.HorizontalAlignment = HorizontalAlignment.Right;
            scores.Children.Add(Clickable(ColumnsSpaced("96,*,28", 10, T(label, 12, Tok.Muted), Bar(v / 100.0, Tok.Score(v), 4, track: Tok.Border), number),
                () => GoTo(screen)));
        }
        panel.Children.Add(new Border { Padding = new Thickness(14), BorderBrush = Tok.Border, BorderThickness = new Thickness(0, 0, 0, 1), Child = scores });

        // « Et si… » : le score global si l'on suivait chaque conseil (même calcul que les notes).
        var gains = WhatIf.Gains(r).Where(g => g.Delta > 0).ToList();
        if (gains.Count > 0)
        {
            panel.Children.Add(SectionHeader("Et si…", Tip(T("score global", 11, Tok.Muted, mono: true), "Même calcul que les notes ; les stats d'une pièce remplacée ne sont pas simulées.")));
            var rows = new StackPanel { Spacing = 6, Margin = new Thickness(14, 10) };
            foreach (var g in gains)
            {
                // Un clic ouvre le simulateur avec ce changement déjà choisi (stats recalculées en entier).
                var preset = g.Area switch
                {
                    Area.Gear => new SimulationOptions(GearAtStage: true),
                    Area.Skills => new SimulationOptions(Skills: true),
                    _ => new SimulationOptions(DaevanionChoice.Next),
                };
                rows.Children.Add(Tip(Clickable(ColumnsSpaced("40,*,Auto", 8, T($"+{g.Delta}", 13, Tok.Good, FontWeight.SemiBold, mono: true),
                        T(g.Label, 12, Tok.Text2, wrap: true), T($"→ {g.Overall}", 12, Tok.Score(g.Overall), mono: true)),
                    () => update(st => { st.Screen = Screen.Simulate; st.Sim = preset; }), hover: Tok.Hover, padding: new Thickness(4, 3)), $"Si tu suivais ce conseil ({g.Detail}), ton score global passerait de {g.Overall - g.Delta} à {g.Overall}.\nClic : ouvrir la simulation."));
            }
            panel.Children.Add(rows);
        }

        // Comparaison aux joueurs de la classe (niveau 45) : position dans l'échantillon, de 0 à 100 %.
        if (r.Profile.Class.Benchmark is { ItemLevel.Count: > 0 } bench && c.Level >= 45)
        {
            var peers = StatAnalyzer.Peers(r.Profile, c)?.Count;
            panel.Children.Add(SectionHeader("Comparé aux joueurs", Tip(T($"{bench.ItemLevel.Count} {r.Profile.Class.Name}s", 11, Tok.Muted, mono: true),
                $"{bench.Source}\nIci, tous les {r.Profile.Class.Name}s relevés ({bench.ItemLevel.Count}) : ta place dans la classe." +
                (peers is { } n ? $"\nL'écran Stats n'en garde que {n}, ceux au niveau d'objet le plus proche du tien, pour comparer des stats à équipement égal." : ""))));
            var rows = new StackPanel { Spacing = 8, Margin = new Thickness(14, 12) };
            var nodes = r.Daevanion.Boards.Where(b => b.Pool == DaevanionPlanner.NormalPool).Sum(b => b.Board.OpenNodes);
            foreach (var (label, mine, sample) in new[] { ("Niveau d'objet", c.ItemLevel, bench.ItemLevel), ("Puissance", c.CombatPower, bench.CombatPower), ("Cases Daevanion", nodes, bench.DaevanionNodes) })
            {
                if (sample.Count == 0) continue;
                var pct = ClassBenchmark.Percentile(sample, mine);
                var color = pct >= 0.6 ? Tok.Good : pct >= 0.3 ? Tok.Warn : Tok.Bad;
                rows.Children.Add(Tip(new StackPanel
                {
                    Spacing = 3,
                    Children =
                    {
                        ColumnsSpaced("*,Auto", 8, T(label, 12, Tok.Muted), T($"{mine} · médiane {ClassBenchmark.Median(sample)}", 12, mono: true)),
                        ColumnsSpaced("*,Auto", 8, Bar(pct, color, 4, track: Tok.Border), T($"devant {Fmt.Pct(pct)}", 11, color, mono: true)),
                    },
                }, $"{label} : {mine}, devant {Fmt.Pct(pct)} des {r.Profile.Class.Name}s relevés (médiane {ClassBenchmark.Median(sample)}).\nÉchantillon : {string.Join(", ", sample)}."));
            }
            panel.Children.Add(rows);
        }

        // Progression : niveau d'objet, puissance et note globale en petites courbes dans le temps (un point par import qui a
        // changé quelque chose) ; le détail et les axes sont dans l'écran Progression.
        if (progress.Count >= 2)
        {
            panel.Children.Add(SectionHeader("Progression", Clickable(T($"tout voir ({progress.Count} imports)", 11, Accent.Main), () => GoTo(Screen.Progress))));
            var rows = new StackPanel { Spacing = 10, Margin = new Thickness(14, 10) };
            var colors = new[] { Accent.Main, Tok.Info, Tok.Good };
            var series = ProgressSeries();
            for (var i = 0; i < series.Count; i++)
            {
                var (title, points, format) = series[i];
                if (points.Count < 2) continue;
                rows.Children.Add(new StackPanel
                {
                    Spacing = 3,
                    Children =
                    {
                        ColumnsSpaced("*,Auto", 8, T($"{title.Split(" · ")[0]} · {format(points[^1].Value)}", 12, Tok.Muted), SinceText(points, format)),
                        Tip(new TimeChart(points, format, colors[i], 34, compact: true), "Survole la courbe pour chaque import ; clic sur « tout voir » pour les axes et le détail."),
                    },
                });
            }
            panel.Children.Add(rows);
        }

        panel.Children.Add(Collapsible("Comment c'est calculé ?", HowText, s.HomeHow, () => update(st => st.HomeHow = !st.HomeHow), new Thickness(14, 12, 14, 14)));
        return panel;
    }

    Border ActionRow(Finding f)
    {
        var (icon, color) = Sev(f.Severity);
        var text = new StackPanel
        {
            Spacing = 3,
            Children =
            {
                T(f.Title, 13, weight: FontWeight.Medium, wrap: true).WithLineHeight(1.35),
                T($"{Fmt.Area(f.Area)} — {f.Action ?? f.Detail}", 12, Tok.Muted, wrap: true).WithLineHeight(1.4),
            },
        };
        var iconText = T(icon, 12, color, FontWeight.SemiBold, mono: true);
        iconText.VerticalAlignment = VerticalAlignment.Top;
        var row = Clickable(ColumnsSpaced("18,*", 8, iconText, text), () => Go(f), hover: Tok.TileHover, padding: new Thickness(14, 10));
        row.BorderBrush = Tok.RowLine2;
        row.BorderThickness = new Thickness(0, 0, 0, 1);
        return row;
    }

    Control GearInspector()
    {
        var panel = new StackPanel { Children = { SectionHeader("Inspecteur · pièce") } };
        if (SelectedSlot is not { } p) return panel;
        var item = p.Item;
        var grade = item is null ? null : db.Grade(item.Grade);
        var body = new StackPanel { Spacing = 14, Margin = new Thickness(14) };
        body.Children.Add(WithIcon(ItemIcon(item, 36), new StackPanel
        {
            Spacing = 4,
            Children = { T(p.SlotName, 12, Tok.Muted), T(item?.Name ?? "Emplacement vide", 17, item is null ? Tok.Muted : GradeBrush(item), FontWeight.SemiBold, wrap: true) },
        }, 10));
        body.Children.Add(KeyValue(
        [
            ("rareté", grade?.Name ?? "—", null),
            ("niv. d'objet", item is null ? "—" : p.Power.ToString(), null),
            ("enchantement", item is null ? "—" : $"+{item.EnchantLevel} / {item.MaxEnchantLevel}", null),
            ("statut", Fmt.Status(p.Status), StatusBrush(p.Status)),
        ]));
        body.Children.Add(Field("Conseil", p.Advice));
        if (p.Status is SlotStatus.Empty or SlotStatus.Replace or SlotStatus.Weak)
        {
            var after = WhatIf.SlotFixed(r, p.Slot);
            body.Children.Add(Field("Et si", $"Cette pièce remise à niveau : score global {r.Scores.Overall} → {after} ({(after > r.Scores.Overall ? "+" : "")}{after - r.Scores.Overall}).", Tok.Good));
        }
        body.Children.Add(Field("Où chercher", p.NextSource ?? r.Gear.Stage.Gear.FirstOrDefault(g => g.Group == p.Group)?.For(r.Mode) ?? "—", Tok.Text2));
        if (item is { HasDetail: true })
        {
            var stats = new StackPanel { Spacing = 3, Children = { Label("Stats de base") } };
            foreach (var e in item.MainStats)
                stats.Children.Add(T(e.Raw, 12, Tok.Text2, mono: true, wrap: true));
            body.Children.Add(stats);
            if (r.Engravings.For(p.Slot) is { } engraving) body.Children.Add(EngravingSection(engraving));
            else if (item.SubStats.Count > 0)
            {
                var subs = new StackPanel { Spacing = 3, Children = { Label("Gravures d'âme") } };
                foreach (var e in item.SubStats) subs.Children.Add(T(e.Raw, 12, Tok.Text2, mono: true, wrap: true));
                body.Children.Add(subs);
            }
        }
        panel.Children.Add(body);
        return panel;
    }

    // ----- Stats -----

    StatTotal? SelectedStat => VisibleStats.FirstOrDefault(x => x.Def.Key == s.Stat) ?? VisibleStats.FirstOrDefault();

    IReadOnlyList<StatTotal> AllVisibleStats => r.Stats.Stats.Where(x => x.Budget > 0 || x.ExpectedShare >= 0.03).ToList();

    /// <summary>Par défaut, les stats qui comptent : utiles à la classe, ou qui prennent de la place, ou visées ; les autres se déplient.</summary>
    IReadOnlyList<StatTotal> VisibleStats => s.AllStats ? AllVisibleStats
        : AllVisibleStats.Where(x => x.Weight >= 0.5 || x.Share >= 0.03 || x.ExpectedShare >= 0.03 || x.Def.Key == s.Stat).ToList();

    static int Pts(double ratio) => (int)Math.Round(ratio * 100);

    /// <summary>Total court pour le tableau (le détail plat + % est dans l'infobulle et l'inspecteur).</summary>
    static string CompactTotal(StatTotal x) => x.Flat > 0 ? Fmt.Num(x.Flat) : $"{Fmt.Num(x.Percent)} %";

    /// <summary>Couleur de la part : rouge s'il en manque, orange si une stat secondaire prend trop de place.</summary>
    static IBrush ShareColor(StatTotal x) =>
        x.ExpectedShare - x.Share > 0.02 ? Tok.Bad : x.Share - x.ExpectedShare > 0.08 && x.Weight < 0.6 ? Tok.Warn : Tok.Text;

    /// <summary>
    /// Verdict d'une stat, en une phrase. Avec des joueurs comparés, eux seuls décident (comme les cartes des familles et les
    /// conseils) ; sans joueurs (JcJ, pas d'échantillon), la part face à la part visée.
    /// </summary>
    (string Text, IBrush Color) Verdict(StatTotal x)
    {
        var importance = StatImportance(x).Text;
        switch (r.Stats.Comparison.PlayerVerdict(x.Def.Key))
        {
            case < 0:
                return x.Weight >= 0.6
                    ? ("En dessous de la moyenne des joueurs comparés : à monter.", Tok.Bad)
                    : ($"En dessous de la moyenne des joueurs, mais {importance} pour ta classe : pas prioritaire.", Tok.Text2);
            case 0:
                return ("Dans la moyenne des joueurs comparés : rien à faire.", Tok.Good);
            case > 0:
                return x.Weight < 0.5
                    ? ($"Au-dessus de la moyenne des joueurs et {importance} pour ta classe : de la place à reprendre.", Tok.Warn)
                    : ("Au-dessus de la moyenne des joueurs comparés : rien à faire.", Tok.Good);
        }
        if (x.ExpectedShare - x.Share > 0.02)
            return ($"Il te manque environ {Pts(x.ExpectedShare - x.Share)} points de part : à augmenter.", Tok.Bad);
        if (x.Share - x.ExpectedShare > 0.08)
            return x.Weight < 0.6
                ? ($"Tu y mets {Pts(x.Share - x.ExpectedShare)} points de part de trop : à réduire au profit des stats manquantes.", Tok.Warn)
                : ($"Au-dessus de la part visée, mais c'est une stat {importance} pour ta classe : rien à réduire.", Tok.Good);
        if (x.Share - x.ExpectedShare > 0.02)
            return ($"Un peu au-dessus de la part visée (+{Pts(x.Share - x.ExpectedShare)} points) : rien d'urgent.", Tok.Good);
        return ("Proche de la part visée pour ta classe.", Tok.Good);
    }

    /// <summary>Ce que vaut la stat pour la classe, en mots (le poids chiffré reste dans l'inspecteur).</summary>
    static (string Text, IBrush Color) StatImportance(StatTotal x) => Importance(x.Weight);

    /// <summary>Ce que vaut une stat pour la classe, d'après son poids : prioritaire (0,8 et plus), utile (0,5 et plus), peu utile.</summary>
    static (string Text, IBrush Color) Importance(double weight) =>
        weight >= 0.8 ? ("prioritaire", Tok.Text) : weight >= 0.5 ? ("utile", Tok.Text2) : ("peu utile", Tok.Muted);

    /// <summary>
    /// Stats divines (Temps [Siel], Justice [Nezekan]…) : le total par divinité que donne le site officiel, toutes sources
    /// comprises (cartes d'arcanes, Panthéon…), ses effets (1 point = +0,1 % de chacun, déjà comptés dans les familles
    /// ci-dessus) jugés pour la classe, et lesquelles monter d'abord. null si le site n'en donne aucune.
    /// </summary>
    Control? DivineCard()
    {
        var divine = r.Character.PrimaryStats.Where(p => p.Name.Contains('[')).ToList();
        if (divine.Count == 0) return null;
        double Best(PrimaryStat p) => p.Effects.Where(e => e.IsStat).Select(e => r.Profile.Weight(e.StatKey!)).DefaultIfEmpty(0).Max();
        double Worth(PrimaryStat p) => p.Effects.Where(e => e.IsStat).Sum(e => r.Profile.Weight(e.StatKey!));
        var cards = r.Character.Equipment.Where(i => i.Slot.StartsWith("Arcana", StringComparison.OrdinalIgnoreCase)).ToList();
        int FromCards(PrimaryStat p) => cards.SelectMany(i => i.MainStats.Concat(i.SubStats)).Where(e => e.Raw.StartsWith(p.Name, StringComparison.Ordinal))
            .Sum(e => int.TryParse(System.Text.RegularExpressions.Regex.Match(e.Raw, @"(\d+)\s*$").Groups[1].Value, out var n) ? n : 0);
        var ordered = divine.OrderByDescending(Best).ThenByDescending(Worth).ThenByDescending(p => p.Value).ToList();

        const string cols = "170,52,*,140";
        var rows = new List<Control>();
        foreach (var p in ordered)
        {
            var effects = new WrapPanel();
            foreach (var e in p.Effects)
            {
                var def = e.IsStat ? db.Stat(e.StatKey!) : null;
                var (label, color) = def is null ? ("non reconnu", Tok.Muted) : Importance(r.Profile.Weight(e.StatKey!));
                effects.Children.Add(Tip(T(e.Raw, 12, color), def is null ? e.Raw : $"{def.Name} : {label} pour un {r.Profile.Class.Name} en {GameDatabase.ModeName(r.Mode)}.").WithMargin(0, 0, 12, 2));
            }
            var arcana = FromCards(p);
            rows.Add(TableRow(Columns(cols, T(p.Name, 13), T(p.Value.ToString(), 13, mono: true), effects,
                Tip(T(arcana > 0 ? $"cartes {arcana} · autres {p.Value - arcana}" : "Panthéon, autres", 12, Tok.Muted),
                    arcana > 0 ? $"{arcana} points viennent de tes cartes d'arcanes ; les {p.Value - arcana} autres du Panthéon ou d'ailleurs (le site officiel ne détaille pas)."
                               : "Aucune de tes cartes d'arcanes n'en donne : ces points viennent du Panthéon ou d'ailleurs (le site officiel ne détaille pas).")),
                false, () => { }));
        }

        var first = ordered.Where(p => Best(p) >= 0.8).Take(3).ToList();
        var useless = ordered.Where(p => Best(p) < 0.5).ToList();
        string Main(PrimaryStat p) => p.Effects.Where(e => e.IsStat).OrderByDescending(e => r.Profile.Weight(e.StatKey!)).Select(e => db.StatName(e.StatKey!)).FirstOrDefault() ?? "";
        var advice = new StackPanel { Spacing = 4, Margin = new Thickness(16, 10, 16, 12) };
        if (first.Count > 0)
            advice.Children.Add(T($"À monter d'abord pour un {r.Profile.Class.Name} en {GameDatabase.ModeName(r.Mode)} : {string.Join(", ", first.Select(p => $"{p.Name} ({Main(p)})"))}.", 13, wrap: true).WithLineHeight(1.4));
        if (useless.Count > 0)
            advice.Children.Add(T($"Peu utiles pour toi : {string.Join(", ", useless.Select(p => p.Name))}. Au Panthéon et sur tes cartes, préfère les décorations et les cartes des divinités à monter.", 12, Tok.Muted, wrap: true).WithLineHeight(1.4));
        advice.Children.Add(T("1 point = +0,1 % de chaque effet, déjà compté dans les familles ci-dessus. Sources : cartes d'arcanes (écran Équipement → Arcanes) et décorations du Panthéon.", 12, Tok.Muted, wrap: true).WithLineHeight(1.4));
        return new StackPanel
        {
            Spacing = 0,
            Children =
            {
                TableCard($"Stats divines · {divine.Sum(p => p.Value)} points", T("tri : les plus utiles à ta classe d'abord", 11, Tok.Muted, mono: true),
                    TableHeader(cols, "Divinité", "Points", "Effets", "Sources"), rows),
                advice,
            },
        };
    }

    /// <summary>Ta valeur face à la moyenne des joueurs comparés, en un mot (au-dessus, dans la moyenne, en dessous) ; rouge seulement pour une stat qui compte.</summary>
    static (string Text, IBrush Color) VsWords(StatVsPlayers v) => v.Verdict switch
    {
        > 0 => ("au-dessus", Tok.Good),
        < 0 => ("en dessous", v.Stat.Weight >= 0.6 ? Tok.Bad : Tok.Warn),
        _ => ("dans la moyenne", Tok.Text2),
    };

    /// <summary>
    /// Valeur conseillée d'une stat, en mots : la prochaine à atteindre (« ↑ 900 · Conquête »), ✓ si toutes le sont, un
    /// plafond dépassé, ou, sans chiffre dans les guides, « le plus possible » pour une stat prioritaire (pas de plafond).
    /// </summary>
    (string Text, IBrush Color, string Tip) Advised(StatTotal x, StatComparison cmp)
    {
        var targets = cmp.TargetsFor(x);
        if (targets.Count == 0)
            return x.Weight >= 0.8
                ? ("le plus possible", Tok.Text2, $"Stat prioritaire pour un {r.Profile.Class.Name} en {GameDatabase.ModeName(r.Mode)}, sans plafond connu : chaque point compte.")
                : ("—", Tok.Faint, "Pas de valeur conseillée par les guides pour cette stat.");
        var tip = "Conseillé par les guides (pas d'après les joueurs) :\n" + string.Join("\n", targets.Select(t =>
            $"{StatValue(x, t.Value)} · {t.Label}{(t.Cap ? " (au-delà, ne sert plus)" : "")} — {t.Source}"));
        if (cmp.CapExceeded(x) is { } cap) return ($"plafond {StatValue(x, cap.Value)} dépassé", Tok.Warn, tip);
        if (cmp.NextTarget(x) is { } next)
            return ($"↑ {StatValue(x, next.Value)} · {next.Label}", x.Weight >= 0.6 ? Tok.Bad : Tok.Warn,
                $"Il te manque {StatValue(x, next.Value - x.GameValue)}" + (x.Hidden is null ? "" : $" (en jeu : {StatValue(x, x.GameValue)})") + $".\n{tip}");
        var goals = targets.Where(t => !StatComparison.LimitOnly(x, t)).ToList();
        if (goals.Count == 0)
            return ($"plafond {StatValue(x, targets[^1].Value)}", Tok.Faint,
                $"Pas un objectif pour un {r.Profile.Class.Name} : stat {StatImportance(x).Text} pour ta classe, inutile de la monter.\n"
                + "Seulement une limite commune à toutes les classes :\n" + string.Join("\n", targets.Select(t => $"{StatValue(x, t.Value)} · {t.Label} — {t.Source}")));
        return ($"✓ {StatValue(x, goals[^1].Value)} atteint", Tok.Good, tip);
    }

    /// <summary>
    /// Une stat sur une ligne, à toute la largeur disponible : un trait gris par joueur comparé, un trait clair à leur
    /// moyenne, un triangle vert par valeur conseillée, un losange pour toi.
    /// </summary>
    sealed class StatStrip(double mine, IReadOnlyList<double> players, double? average, IReadOnlyList<double> targets) : Control
    {
        protected override Size MeasureOverride(Size availableSize) => new(0, 22);

        static Geometry Shape(params Point[] points)
        {
            var geometry = new StreamGeometry();
            using (var c = geometry.Open())
            {
                c.BeginFigure(points[0], true);
                foreach (var p in points.Skip(1)) c.LineTo(p);
                c.EndFigure(true);
            }
            return geometry;
        }

        public override void Render(DrawingContext ctx)
        {
            var width = Bounds.Width;
            var all = players.Concat(targets).Append(mine).ToList();
            var lo = all.Min();
            var hi = all.Max();
            double X(double v) => hi - lo < 1e-9 ? width / 2 : 7 + (v - lo) / (hi - lo) * (width - 14);
            ctx.FillRectangle(Tok.Border, new Rect(0, 12, width, 2));
            foreach (var v in players) ctx.FillRectangle(Tok.Faint, new Rect(X(v) - 1, 7, 2, 12));
            if (average is { } avg) ctx.FillRectangle(Tok.Text, new Rect(X(avg) - 1, 4, 2, 18));
            foreach (var t in targets)
            {
                ctx.FillRectangle(Tok.Good, new Rect(X(t) - 0.5, 4, 1, 18));
                ctx.DrawGeometry(Tok.Good, null, Shape(new Point(X(t) - 5, 0), new Point(X(t) + 5, 0), new Point(X(t), 7)));
            }
            ctx.DrawGeometry(Accent.Main, null, Shape(new Point(X(mine), 7), new Point(X(mine) + 6, 13), new Point(X(mine), 19), new Point(X(mine) - 6, 13)));
        }
    }

    /// <summary>
    /// Verdict d'une famille, en une phrase. Avec des joueurs comparés, ses stats utiles face à eux décident : la part ne
    /// compte que les stats ajustables, alors que des PV, par exemple, viennent surtout des stats fixes des pièces ; une part
    /// sous la part visée n'est donc pas un manque si les stats sont au niveau des joueurs. Sans joueurs (JcJ), la part face
    /// à la part visée. Off : famille à revoir (compte dans le badge de la page).
    /// </summary>
    (string Text, IBrush Color, bool Off) FamilyVerdict(FamilyReview f, IReadOnlyList<FamilyReview> all)
    {
        var c = f.Share;
        var tolerance = db.Settings.Stats.CategoryTolerance;
        var name = GameDatabase.CategoryName(c.Category).ToLowerInvariant();
        var part = $"{Fmt.Pct(c.Share)} de tes stats ajustables (part visée {Fmt.Pct(c.Target)})";
        var lacking = all.Where(o => o != f && o.Share.Gap < -tolerance && o.AtPlayers != true)
            .Select(o => GameDatabase.CategoryName(o.Share.Category).ToLowerInvariant()).ToList();
        var elsewhere = lacking.Count > 0 ? $"pour {string.Join(" et ", lacking)}" : "ailleurs";
        static string Names(IEnumerable<StatVsPlayers> v) => string.Join(", ", v.Select(x => x.Stat.Def.Name));

        if (f.AtPlayers is not { } atPlayers)
            return Math.Abs(c.Gap) <= tolerance ? ($"Tu as mis en {name} {part} : c'est équilibré.", Tok.Good, false)
                : c.Gap < 0 ? ($"Tu as mis en {name} {part} : {Pts(-c.Gap)} points de moins que visé, à monter.", Tok.Bad, true)
                : ($"Tu as mis en {name} {part} : {Pts(c.Gap)} points de plus que visé, de la place à reprendre {elsewhere}.", Tok.Warn, true);

        if (atPlayers)
        {
            var above = f.Useful.Where(v => v.Verdict > 0).ToList();
            var level = above.Count > 0 ? $"{Names(above)} au-dessus de la moyenne des joueurs comparés" : "Au niveau de la moyenne des joueurs comparés";
            return c.Gap < -tolerance
                ? ($"{level} : rien d'urgent. Tu n'y as mis que {part} : ce niveau vient surtout des stats fixes de tes pièces et de ta base, que la part ne compte pas.", Tok.Good, false)
                : c.Gap > tolerance
                    ? ($"{level}, avec {part} : tu pourrais reprendre de la place {elsewhere}.", Tok.Warn, lacking.Count > 0)
                    : ($"{level}, avec {part} : c'est équilibré.", Tok.Good, false);
        }
        var low = $"{Names(f.Useful.Where(v => v.Verdict < 0))} en dessous de la moyenne des joueurs comparés";
        return c.Gap < -tolerance
            ? ($"{low}, et tu n'y as mis que {part} : à monter (ci-dessous).", Tok.Bad, true)
            : ($"{low}, alors que tu y as mis {part} : vois ci-dessous quelle stat monter.", Tok.Warn, true);
    }

    /// <summary>
    /// Une famille : son verdict en une phrase, ses stats face à la moyenne des joueurs (ou sans joueurs en JcJ), puis quoi
    /// monter et où reprendre de la place.
    /// </summary>
    Control FamilyCard(FamilyReview f, StatComparison cmp, IReadOnlyList<FamilyReview> all)
    {
        var c = f.Share;
        var name = GameDatabase.CategoryName(c.Category);
        var (sentence, color, off) = FamilyVerdict(f, all);
        var body = new StackPanel { Spacing = 10 };
        body.Children.Add(T(sentence, 13, color, wrap: true));
        body.Children.Add(Tip(Bar(c.Share, color, 6, c.Target), "Barre = ta part des stats ajustables · trait clair = part visée"));

        // Une ligne par stat (choix « A » du 8 novembre) : la stat, ta valeur, toi parmi les joueurs sur une barre, le verdict en
        // mots. La moyenne et la valeur conseillée sont dans la bulle et dans l'inspecteur.
        var players = cmp.Peers is not null;
        const string cols = "1.3*,0.8*,3*,1.5*";
        var rows = new StackPanel();
        rows.Children.Add(new Border
        {
            Padding = new Thickness(20, 6), BorderBrush = Tok.Border, BorderThickness = new Thickness(0, 0, 0, 1),
            Child = Columns(cols, Label("Stat"), Label("Toi"), Label(players ? "Parmi les joueurs · ◆ toi · ▏ moyenne · ▾ conseillé" : "◆ toi · ▾ conseillé"), Label("Verdict")),
        });
        var selected = SelectedStat?.Def.Key;
        foreach (var x in f.Stats)
        {
            var (importance, _) = StatImportance(x);
            var (advised, advisedColor, advisedTip) = Advised(x, cmp);
            // Valeurs des guides (en jeu) placées sur l'échelle des joueurs (sans la part cachée), avec tes stats en jeu.
            var targets = cmp.TargetsFor(x).Where(t => !StatComparison.LimitOnly(x, t)).Select(t => t.Value - x.Shift).ToList();
            var v = players ? f.Vs(x) : null;
            var detail = v is null ? advisedTip
                : $"Toi {StatValue(x, v.Mine)}, moyenne des {v.Values.Count} joueurs {StatValue(x, v.Average)} (de {StatValue(x, v.Values.Min())} à {StatValue(x, v.Values.Max())}). " +
                  $"Tu en as plus que {v.Below} d'entre eux sur {v.Values.Count}." + (targets.Count > 0 || cmp.TargetsFor(x).Count > 0 ? $"\n{advisedTip}" : "");
            // Le verdict : un plafond dépassé ou une valeur conseillée pas atteinte d'abord, puis « peu utile », puis face aux joueurs.
            var (verdict, verdictColor) =
                cmp.CapExceeded(x) is not null ? (advised, advisedColor)
                : cmp.NextTarget(x) is { } next ? ($"à monter · vise {StatValue(x, next.Value)}", x.Weight >= 0.6 ? Tok.Bad : Tok.Warn)
                : x.Weight < 0.5 ? ("peu utile pour toi", Tok.Muted)
                : v is not null ? VsWords(v)
                : (advised, advisedColor);
            Control strip = v is not null ? new StatStrip(v.Mine, v.Values, v.Average, targets)
                : targets.Count > 0 ? new StatStrip(x.BenchValue, [], null, targets) : new Border();
            var cells = new Control[]
            {
                Tip(T(x.Def.Name, 13, x.Weight < 0.5 ? Tok.Muted : null), $"{x.Def.Name} : {importance} pour un {r.Profile.Class.Name} en {GameDatabase.ModeName(r.Mode)}."),
                Tip(T(CompactTotal(x), 13, x.Weight < 0.5 ? Tok.Muted : null, mono: true), x.Display + (x.Hidden is null ? "" : $"\nEn jeu : {StatValue(x, x.GameValue)}")),
                Tip(strip, detail),
                Tip(T(verdict, 12, verdictColor, wrap: true), detail),
            };
            rows.Children.Add(TableRow(Columns(cols, cells), x.Def.Key == selected, () => update(st => st.Stat = x.Def.Key)));
        }
        body.Children.Add(new Border { Margin = new Thickness(-14, 0), Child = rows });

        // Quoi faire : monter les stats sous une valeur conseillée ou sous la moyenne (où les trouver), puis où reprendre de la place.
        if (f.Raise.Count > 0)
            body.Children.Add(T("↑ À monter : " + string.Join(" · ", f.Raise.Select(x => $"{x.Stat.Def.Name} ({x.Why}) : {x.Where}")) + ".",
                12, Tok.Text, wrap: true).WithLineHeight(1.5));
        // Les stats utiles en dessous qu'on ne peut plus aller chercher : le dire, plutôt que de les taire.
        var stuck = f.Players.Where(v => v.Verdict < 0 && v.Stat.Weight >= 0.6 && f.Raise.All(x => x.Stat != v.Stat)).Select(v => v.Stat.Def.Name).ToList();
        if (stuck.Count > 0)
            body.Children.Add(T($"{string.Join(", ", stuck)} : en dessous aussi, mais plus rien à prendre sur tes pièces actuelles ni tes cases Daevanion ; " +
                "elles monteront avec tes prochaines pièces (écran Équipement).", 12, Tok.Muted, wrap: true).WithLineHeight(1.5));
        if (f.Free.Count > 0)
            body.Children.Add(T("↓ Où reprendre de la place, aux relances de stats secondaires et aux choix Daevanion : " +
                string.Join(", ", f.Free.Select(x => $"{x.Stat.Def.Name} ({x.Why})")) + ".", 12, Tok.Text2, wrap: true).WithLineHeight(1.5));
        if (f.Raise.Count == 0 && f.Free.Count == 0 && !off)
            body.Children.Add(T("Rien à faire dans cette famille.", 12, Tok.Muted));

        return Card(body, name, T($"part {Fmt.Pct(c.Share)} · visée {Fmt.Pct(c.Target)}", 12, color, mono: true));
    }

    Control Stats()
    {
        var sp = r.Stats;
        var cmp = sp.Comparison;
        var tolerance = db.Settings.Stats.CategoryTolerance;
        var off = cmp.Families.Count(f => FamilyVerdict(f, cmp.Families).Off);
        var below = cmp.Families.SelectMany(f => f.Players).Count(v => v.Verdict < 0 && v.Stat.Weight >= 0.6);
        var badges = Badges(
            Badge(off == 0 ? "✓ familles équilibrées" : $"{Fmt.Plural(off, "famille")} à revoir", off == 0 ? Tok.Good : Tok.Warn),
            cmp.Peers is null ? null : Badge(below == 0 ? "✓ rien sous la moyenne" : Fmt.Plural(below, "stat utile", "stats utiles") + " sous la moyenne", below == 0 ? Tok.Good : Tok.Bad));

        // Comment lire : chaque mot de la page défini une fois.
        var cls = r.Profile.Class.Name;
        var how = new StackPanel { Spacing = 6 };
        void Define(string term, string text) => how.Children.Add(ColumnsSpaced("150,*", 12, T(term, 12, Tok.Text, FontWeight.SemiBold), T(text, 12, Tok.Text2, wrap: true)));
        Define("Part", "ce que tu as mis dans une famille, sur tes stats ajustables : stats secondaires des pièces, cases Daevanion, titres, stats divines. " +
                       "Les stats fixes des pièces (la DÉF d'une armure, l'ATQ d'une arme) n'y sont pas.");
        Define("Part visée", $"la part visée par famille pour un {cls} ({r.Profile.Role.Name.ToLowerInvariant()}) en {GameDatabase.ModeName(r.Mode)}, tirée des poids de stats de la classe : une base de réglage, pas une moyenne de joueurs. " +
                             "Quand des joueurs sont comparés, ce sont eux qui décident : une famille sous sa part visée mais au niveau des joueurs ne manque de rien (ses stats viennent des stats fixes des pièces).");
        Define("Conseillé ▾", $"la valeur que visent les guides du {cls} pour chaque stat (Précision, CRIT…), triangle vert sur la ligne ; sans chiffre dans " +
                              "les guides, « le plus possible » pour une stat prioritaire, qui n'a pas de plafond. Ce que lisent les guides, pas ce que font les joueurs.");
        Define("Moyenne joueurs", cmp.PeersText is { } who
            ? $"{who[0].ToString().ToUpperInvariant()}{who[1..]}, stats totales calculées comme les tiennes. « Dans la moyenne » : à 3 % près."
            : $"pas d'échantillon de joueurs en {GameDatabase.ModeName(r.Mode)} pour ta classe à ton niveau.");

        var blocks = new List<Control?> { Expander("Comment lire cette page", IsOpen("stats:how"), () => Toggle("stats:how"), () => Card(how, null)), ComparedPlayers(), InGameStats() };
        blocks.AddRange(cmp.Families.Where(f => f.Stats.Count > 0 || Math.Abs(f.Share.Gap) > tolerance).Select(f => FamilyCard(f, cmp, cmp.Families)));
        blocks.Add(DivineCard());
        blocks.Add(Clickable(T(s.AllStats ? "▴ masquer le tableau de toutes les stats" : "▾ toutes les stats en tableau (part, part visée, poids)", 12, Accent.Main),
            () => update(st => st.AllStats = !st.AllStats), hover: Tok.Hover, padding: new Thickness(4, 6)));
        if (s.AllStats) blocks.Add(AllStatsTable());
        return Page($"Stats · {Mode}", badges, blocks.ToArray());
    }

    /// <summary>
    /// « Comparé à » : le choix des joueurs de comparaison (ton niveau par défaut : rien à régler), la liste des joueurs comparés
    /// (sans nom, sauf ceux de ta liste), et ta liste à toi : ajouter un joueur par nom et serveur, en retirer.
    /// </summary>
    Control ComparedPlayers()
    {
        var basis = StatAnalyzer.Basis(r.Profile);
        var mine = savedPeers.Where(x => x.ClassCode == r.Character.ClassCode).ToList();
        var bench = r.Profile.Class.Benchmark;
        void Set(string value) => onInputs(inputs with { Comparison = value });
        var choice = Choice([
            ("ton niveau", inputs.Comparison is not ("best" or "top" or "mine"), () => Set("level")),
            ("les mieux bâtis", inputs.Comparison == "best", () => Set("best")),
            ("top de la classe", inputs.Comparison == "top", () => Set("top")),
            ($"ma liste ({mine.Count})", inputs.Comparison == "mine", () => Set("mine")),
        ]);
        var head = ColumnsSpaced("110,*", 12, T("Comparé à", 13, weight: FontWeight.Medium), choice);
        var note = inputs.Comparison != basis && inputs.Comparison != "level"
            ? T(inputs.Comparison == "mine" ? $"Ta liste n'a pas encore de {r.Profile.Class.Name} : comparaison aux joueurs de ton niveau en attendant."
                : inputs.Comparison == "top" ? "Pas encore de top pour cette classe (il arrive avec le relevé du jeudi) : comparaison aux joueurs de ton niveau."
                : "Pas assez de joueurs notés pour cette classe : comparaison aux joueurs de ton niveau.", 12, Tok.Warn, wrap: true)
            : null;
        // Très en avance sur le relevé : la suggestion du top de la classe, visible sans ouvrir le bloc.
        var ahead = basis == "level" && bench is { ItemLevel.Count: >= 12, Top.Count: >= 3 }
            ? ClassBenchmark.Percentile(bench.ItemLevel, r.Character.ItemLevel) : 0;
        var title = $"Joueurs comparés · {Peers?.Count ?? 0}" +
                    (ahead >= 0.9 ? $" · tu es devant {Fmt.Pct(ahead)} des {r.Profile.Class.Name}s relevés : essaie « top de la classe »" : "");
        return Expander(title, IsOpen("stats:peers"), () => Toggle("stats:peers"), () =>
        {
            var panel = new StackPanel { Spacing = 10 };
            panel.Children.Add(head);
            if (note is not null) panel.Children.Add(note);
            panel.Children.Add(T(basis switch
            {
                "best" => "Les mieux bâtis : parmi les 16 joueurs de ta classe au niveau d'objet le plus proche du tien, les 8 dont le build a la meilleure note du Builder (même calcul que ta note).",
                "top" => $"Top de la classe : {bench?.TopSource}. Leur niveau d'objet peut être bien au-dessus du tien : un objectif, pas une comparaison à équipement égal.",
                "mine" => "Ta liste : les joueurs que tu as ajoutés, gardés sur ton PC seulement.",
                _ => "Les joueurs de ta classe au niveau d'objet le plus proche du tien, relevés chaque semaine au hasard de la recherche du site officiel : des builds ordinaires, pas forcément optimisés.",
            }, 12, Tok.Muted, wrap: true).WithLineHeight(1.4));
            if (Peers is { Count: > 0 } peers)
            {
                const string cols = "*,110,120,110";
                var rows = peers.Select((x, i) => (Control)new Border
                {
                    Padding = new Thickness(20, 4),
                    Child = Columns(cols, T(x.Name ?? $"Joueur {i + 1}", 13, x.Name is null ? Tok.Text2 : Tok.Text),
                        T(Fmt.Big(x.ItemLevel), 12, Tok.Text2, mono: true), T(x.CombatPower is { } cp ? Fmt.Big(cp) : "—", 12, Tok.Text2, mono: true),
                        T((r.Mode == GameMode.PvP ? x.PvpScore : x.Score) is { } sc ? $"{sc}" : "—", 12, Tok.Text2, mono: true)),
                });
                panel.Children.Add(TableCard("Les joueurs de la comparaison", T("sans nom, sauf ta liste", 11, Tok.Muted, mono: true),
                    TableHeader(cols, "Joueur", "Niv. d'objet", "Puissance", "Note Builder"), rows));
            }

            // Ta liste : ajouter par nom et serveur (région de ton perso), retirer.
            var name = new TextBox { Watermark = "nom du perso", Width = 170, FontSize = 12 };
            var server = new TextBox { Watermark = "serveur (facultatif)", Width = 150, FontSize = 12 };
            var add = Clickable(T("+ ajouter à ma liste", 12, Accent.Main, FontWeight.SemiBold, mono: true), () => addPeer(name.Text ?? "", server.Text ?? ""),
                hover: Tok.HoverStrong, padding: new Thickness(8, 4));
            panel.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { T("Ma liste", 13, weight: FontWeight.Medium).WithMargin(0, 4, 18, 0), name, server, add } });
            if (savedPeers.Count > 0)
                foreach (var x in savedPeers.OrderBy(x => x.ClassCode != r.Character.ClassCode).ThenBy(x => x.Name))
                {
                    var id = x.CharacterId;
                    panel.Children.Add(ColumnsSpaced("*,Auto", 8,
                        T($"{x.Name} · {x.ServerName} · {db.FindClass(x.ClassCode)?.Name} · niv. d'objet {Fmt.Big(x.Player.ItemLevel)} · relevé le {x.FetchedAtUtc.ToLocalTime():dd/MM}",
                            12, x.ClassCode == r.Character.ClassCode ? Tok.Text2 : Tok.Muted),
                        Clickable(T("retirer", 11, Tok.Bad, mono: true), () => removePeer(id), hover: Tok.HoverStrong, padding: new Thickness(6, 0))));
                }
            else panel.Children.Add(T("Ta liste est vide : ajoute des joueurs que tu sais bien équipés (guilde, joueurs connus). Ils ne servent que si tu choisis « ma liste ».",
                12, Tok.Muted, wrap: true));
            return Card(panel, null);
        });
    }

    /// <summary>Stats de la fenêtre du jeu proposées à la saisie : celles de l'onglet « Stats principales », puis les autres déjà relevées.</summary>
    static readonly string[] InGameMain = ["Attack", "Defense", "Accuracy", "Evasion", "Critical", "CriticalResist", "HP", "MP", "CombatSpeed", "MoveSpeed"];

    /// <summary>
    /// « Stats en jeu » (replié, rien d'obligatoire) : tes valeurs de la fenêtre Stats du jeu, lues sur tes captures ou tapées.
    /// Le Builder en tire la part de chaque stat qu'il ne voit pas (base de la classe, passifs, ailes…) et juge alors les valeurs
    /// des guides sur ta valeur en jeu ; la comparaison aux joueurs, elle, ne change pas.
    /// </summary>
    Control InGameStats()
    {
        var n = inputs.InGame.Count;
        var title = n == 0 ? "Stats en jeu · pas relevées" : $"Stats en jeu · {Fmt.Plural(n, "relevée")} le {inputs.InGameAt?.ToLocalTime():dd/MM}";
        return Expander(title, IsOpen("stats:ingame"), () => Toggle("stats:ingame"), () =>
        {
            var panel = new StackPanel { Spacing = 10 };
            panel.Children.Add(T("Le site officiel ne donne ni les stats de base de ta classe, ni tes compétences passives, ni les stats de tes ailes : " +
                "les totaux du Builder sont plus bas que ceux du jeu. La comparaison aux joueurs reste juste (leurs totaux sont calculés pareil), " +
                "mais les valeurs conseillées par les guides (« Précision 900 ») sont des valeurs en jeu. Donne tes stats en jeu : captures de la " +
                "fenêtre Stats (touche P, onglets « Stats principales » et « Stats détaillées », sans buff temporaire), ou tape-les. Le Builder en tire " +
                "la part qu'il ne voit pas, la garde (elle ne dépend que de ton niveau et de tes compétences) et juge les guides sur ta valeur en jeu.",
                12, Tok.Muted, wrap: true).WithLineHeight(1.4));
            var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
            actions.Children.Add(Clickable(T("lire mes captures…", 12, Accent.Main, FontWeight.SemiBold, mono: true), importInGame,
                hover: Tok.HoverStrong, padding: new Thickness(8, 4)));
            // La fiche que le jeu envoie au Pet Meter (v0.20.9+) à ta connexion : PV, PM, VIT, Perforation, sans capture. Sur ton clic.
            if (Aion2Builder.Combat.PetMeterSheet.For(r.Character.Name) is { } sheet
                && sheet.Values.Any(kv => !inputs.InGame.TryGetValue(kv.Key, out var had) || Math.Abs(had - kv.Value) > 0.001))
            {
                var what = string.Join(" · ", sheet.Values.Select(kv => $"{db.Stat(kv.Key)?.Name ?? kv.Key} {Fmt.Num(kv.Value)}"));
                actions.Children.Add(Tip(Clickable(T($"reprendre du Pet Meter ({sheet.At.ToLocalTime():dd/MM HH:mm})", 12, Accent.Main, FontWeight.SemiBold, mono: true),
                        () => onInputs(InGameStatsReader.WithInGame(r, inputs, sheet.Values.ToDictionary(kv => kv.Key, kv => (double?)kv.Value))),
                        hover: Tok.HoverStrong, padding: new Thickness(8, 4)),
                    $"Valeurs envoyées par le jeu à ta connexion, notées hors combat par le Pet Meter : {what}. ATQ, DÉF, Précision, CRIT… " +
                    "ne sont pas dans cette fiche (le jeu les calcule) : pour elles, lis tes captures."));
            }
            if (n > 0)
                actions.Children.Add(Clickable(T("tout effacer", 11, Tok.Bad, mono: true),
                    () => onInputs(inputs with { InGame = new(), Hidden = new(), InGameAt = null, InGameItemLevel = null }), hover: Tok.HoverStrong, padding: new Thickness(6, 4)));
            if (n > 0 && inputs.InGameItemLevel is { } level && level != r.Character.ItemLevel)
                actions.Children.Add(T($"relevé au niveau d'objet {level} (aujourd'hui {r.Character.ItemLevel}) : la part cachée reste valable, " +
                    "sauf nouvelle compétence passive ou nouvelles ailes", 11, Tok.Muted, wrap: true));
            panel.Children.Add(actions);

            const string cols = "*,150,120,140";
            var keys = InGameMain.Concat(inputs.InGame.Keys.OrderBy(k => db.Stat(k)?.Name)).Distinct().ToList();
            var rows = new List<Control>();
            foreach (var key in keys)
            {
                if (r.Stats.Stats.FirstOrDefault(x => x.Def.Key == key) is not { } x) continue;
                var box = new TextBox
                {
                    Text = inputs.InGame.TryGetValue(key, out var v) ? Fmt.Num(v) : "", Watermark = "valeur en jeu", Width = 110, FontSize = 12,
                    HorizontalAlignment = HorizontalAlignment.Left,
                };
                void Save()
                {
                    var text = Regex.Replace(box.Text ?? "", @"[^\d,.\-]", "").Replace(',', '.');
                    double? value = text.Length == 0 ? null
                        : double.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var parsed) ? parsed : inputs.InGame.GetValueOrDefault(key);
                    if (value == (inputs.InGame.TryGetValue(key, out var old) ? old : null)) return;
                    onInputs(InGameStatsReader.WithInGame(r, inputs, new Dictionary<string, double?> { [key] = value }));
                }
                box.LostFocus += (_, _) => Save();
                box.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Enter) { e.Handled = true; Save(); } };
                rows.Add(new Border
                {
                    Padding = new Thickness(20, 3),
                    Child = Columns(cols, T(x.Def.Name, 13).WithMargin(0, 4, 0, 0), T(x.Display, 12, Tok.Text2, mono: true).WithMargin(0, 4, 0, 0), box,
                        T(x.Hidden is { } h ? (h >= 0 ? "+" : "") + StatValue(x, h) : "—", 12, x.Hidden is null ? Tok.Faint : Tok.Text2, mono: true).WithMargin(0, 4, 0, 0)),
                });
            }
            panel.Children.Add(TableCard("Tes stats", T("Entrée ou clic ailleurs pour enregistrer", 11, Tok.Muted, mono: true),
                TableHeader(cols, "Stat", "Site officiel", "En jeu", "Part cachée"), rows));
            return Card(panel, null);
        });
    }

    /// <summary>Toutes les stats en tableau (part, part visée, poids), pour qui veut le détail.</summary>
    Control AllStatsTable()
    {
        const string cols = "150,100,90,70,70,150,*";
        var rows = new List<Control>();
        var selected = SelectedStat?.Def.Key;
        foreach (var x in VisibleStats)
        {
            var weight = new StackPanel
            {
                Orientation = Orientation.Horizontal, Spacing = 10,
                Children = { new Border { Width = 140, Child = Bar(x.Weight, Accent.Main, 3) }, T(x.Weight.ToString("0.00"), 12, Tok.Muted, mono: true) },
            };
            var (rank, rankColor, rankTip) = PlayersRank(x);
            rows.Add(TableRow(Columns(cols,
                    T(x.Def.Name, 13), T(GameDatabase.CategoryName(x.Def.Category), 13, Tok.Muted), Tip(T(CompactTotal(x), 13, mono: true), x.Display),
                    T(Fmt.Pct(x.Share), 13, ShareColor(x), mono: true), T(Fmt.Pct(x.ExpectedShare), 13, Tok.Muted, mono: true),
                    Tip(T(rank, 13, rankColor, mono: true), rankTip), weight),
                x.Def.Key == selected, () => update(st => st.Stat = x.Def.Key)));
        }
        return TableCard("Toutes les stats", T("part et part visée : sur tes stats ajustables · clic = détail dans l'inspecteur", 11, Tok.Muted, mono: true),
            TableHeader(cols, "Stat", "Famille", "Total", "Part", "Part visée", "Face aux joueurs", "Poids"), rows);
    }

    /// <summary>
    /// Joueurs de comparaison : ceux de ta classe au niveau d'objet le plus proche du tien (les stats montent avec lui) ;
    /// leurs stats dans le mode de la vue (JcE ou JcJ).
    /// </summary>
    List<BenchPlayer>? Peers => StatAnalyzer.Peers(r.Profile, r.Character);

    /// <summary>Valeurs de la stat chez ces joueurs.</summary>
    List<double>? PlayersSample(StatTotal x) => Peers is { } peers ? ClassBenchmark.Sample(peers, x.Def.Key) : null;

    string StatValue(StatTotal x, double v) => x.Def.Kind == StatKind.Percent ? $"{Fmt.Num(v)} %" : Fmt.Num(Math.Round(v));

    /// <summary>Ta valeur face à la moyenne des joueurs comparés, en mots ; en couleur seulement pour les stats qui comptent.</summary>
    (string Text, IBrush Color, string Tip) PlayersRank(StatTotal x)
    {
        if (Peers is not { } peers || PlayersSample(x) is not { } sample)
            return ("—", Tok.Faint, $"Pas d'échantillon de joueurs en {GameDatabase.ModeName(r.Mode)} pour ta classe à ton niveau.");
        var v = new StatVsPlayers(x, sample);
        var (words, color) = VsWords(v);
        return (words, x.Weight < 0.5 ? Tok.Muted : color,
            $"Toi {StatValue(x, v.Mine)}, moyenne {StatValue(x, v.Average)} : {StatAnalyzer.PeersText(r.Profile, r.Character, peers)}. " +
            $"Tu en as plus que {v.Below} d'entre eux sur {sample.Count} (stats totales calculées comme les tiennes, en {GameDatabase.ModeName(r.Mode)}).");
    }

    static Border TableHeader(string cols, params string[] titles) => new()
    {
        Padding = new Thickness(20, 8), BorderBrush = Tok.Border, BorderThickness = new Thickness(0, 0, 0, 1),
        Child = Columns(cols, titles.Select(t => (Control)Label(t)).ToArray()),
    };

    /// <summary>Ligne de tableau cliquable : survol, et sélection = fond « dim » + bordure gauche de 2 px.</summary>
    static Border TableRow(Control content, bool selected, Action onClick)
    {
        var row = Clickable(content, onClick, selected ? Accent.Dim : null, selected ? null : Tok.Hover, new Thickness(18, 7, 20, 7));
        row.BorderBrush = selected ? Accent.Main : Brushes.Transparent;
        row.BorderThickness = new Thickness(2, 0, 0, 0);
        return row;
    }

    Control StatInspector()
    {
        var panel = new StackPanel { Children = { SectionHeader("Inspecteur · stat") } };
        if (SelectedStat is not { } x) return panel;
        var (verdict, color) = Verdict(x);
        var body = new StackPanel { Spacing = 14, Margin = new Thickness(14) };
        body.Children.Add(new StackPanel { Spacing = 4, Children = { T(x.Def.Name, 17, weight: FontWeight.SemiBold), T(x.Def.Desc, 13, Tok.Text2, wrap: true).WithLineHeight(1.5) } });
        body.Children.Add(KeyValue(
        [
            ("famille", GameDatabase.CategoryName(x.Def.Category), null),
            ("total", x.Display, null),
            ("en jeu", x.Hidden is null ? "—" : StatValue(x, x.GameValue), x.Hidden is null ? Tok.Faint : null),
            ("part", Fmt.Pct(x.Share), ShareColor(x)),
            ("part visée", Fmt.Pct(x.ExpectedShare), null),
            ("poids", x.Weight.ToString("0.00"), null),
        ]));
        body.Children.Add(new Border
        {
            Padding = new Thickness(12, 10), Background = Tok.Frame, BorderBrush = color, BorderThickness = new Thickness(2, 0, 0, 0),
            Child = T(verdict, 13, wrap: true).WithLineHeight(1.5),
        });
        if (PlayersSample(x) is { } sample)
            body.Children.Add(Field("Face aux joueurs comparés",
                $"Toi : {StatValue(x, x.BenchValue)} · moyenne : {StatValue(x, sample.Average())} · de {StatValue(x, sample.Min())} à {StatValue(x, sample.Max())}. " +
                $"{new StatVsPlayers(x, sample).Verdict switch { > 0 => "Au-dessus de la moyenne", < 0 => "En dessous de la moyenne", _ => "Dans la moyenne" }} ; " +
                $"tu en as plus que {StatAnalyzer.Ahead(Peers!, x)} sur {sample.Count}. " +
                $"Joueurs : {StatAnalyzer.PeersText(r.Profile, r.Character, Peers!)} (même calcul, {GameDatabase.ModeName(r.Mode)}).",
                PlayersRank(x).Color));
        // La valeur des guides, sortie du tableau de la page (une ligne par stat depuis le 8 novembre).
        var (advised, advisedColor, advisedTip) = Advised(x, r.Stats.Comparison);
        body.Children.Add(Field($"Conseillé : {advised}", advisedTip, advisedColor));
        body.Children.Add(Field("Où la trouver", x.Def.Where.Count > 0 ? string.Join(", ", x.Def.Where) : "—", Tok.Text2));
        var sources = x.Sources.GroupBy(z => z.Source)
            .Select(g => (Source: g.Key, Flat: g.Where(z => !z.Effect.IsPercent).Sum(z => z.Effect.Value), Pct: g.Where(z => z.Effect.IsPercent).Sum(z => z.Effect.Value)))
            .OrderByDescending(g => g.Flat + g.Pct * 10)
            .Select(g => $"{g.Source} (+{(g.Flat > 0 ? Fmt.Num(g.Flat) : "")}{(g.Flat > 0 && g.Pct > 0 ? " / +" : "")}{(g.Pct > 0 ? Fmt.Num(g.Pct) + " %" : "")})")
            .Take(4).ToList();
        body.Children.Add(Field("Principales sources", sources.Count > 0 ? string.Join(" · ", sources) : "aucune", Tok.Text2));
        panel.Children.Add(body);
        return panel;
    }

    // ----- Compétences -----

    /// <summary>Compétence choisie (null : aucune, l'inspecteur montre la vue d'ensemble) ; une compétence absente de ce personnage passe à la première à changer.</summary>
    string? SelectedSkillName => s.Skill is not { } n ? null
        : r.Skills.Skills.Any(a => a.Skill.Name == n) || r.Skills.Stigmas.Any(a => a.Skill.Name == n) ? n
        : r.Skills.Skills.Where(a => a.Delta != 0).OrderByDescending(a => a.Priority).Select(a => a.Skill.Name).FirstOrDefault()
          ?? r.Skills.Skills.FirstOrDefault()?.Skill.Name;

    static string DeltaText(SkillAdvice a) => a.Delta == 0 ? "=" : a.Delta > 0 ? $"+{a.Delta} → {a.RecommendedBase}" : $"−{-a.Delta} → {a.RecommendedBase}";

    static IBrush DeltaColor(SkillAdvice a) => a.Delta == 0 ? Tok.Muted : a.Delta > 0 ? Tok.Good : Tok.Bad;

    /// <summary>Niveau visé, indépendamment des points disponibles : ↑ à monter, ↓ au-dessus du visé, = atteint.</summary>
    static (string Text, IBrush Color, string Tip) Aim(SkillAdvice a) =>
        !a.Skill.Acquired ? ("—", Tok.Muted, $"Pas encore apprise (niveau {a.Skill.NeedLevel}).")
        : a.Base < a.Target ? ($"↑ {a.Target}", Tok.Good, $"À monter jusqu'au niveau acheté {a.Target}, dès que tu as des points : {a.Role.ToLowerInvariant()}.")
        : a.Base > a.Target ? ($"↓ {a.Target}", Tok.Warn, $"Au-dessus du niveau visé ({a.Target}) : ces points serviront ailleurs dès qu'une compétence plus importante en manque.")
        : ($"= {a.Target}", Tok.Muted, "Au niveau visé.");

    static string Pts(int n) => $"{n} point{(n > 1 ? "s" : "")}";

    static IBrush ImportanceColor(double priority) =>
        priority >= 0.85 ? Tok.Good : priority >= 0.7 ? Tok.Text : priority >= 0.5 ? Tok.Text2 : priority >= 0.3 ? Tok.Muted : Tok.Faint;

    /// <summary>D'où vient le niveau total : points achetés, cases Daevanion, arcanes, autres pièces.</summary>
    static string LevelSources(SkillAdvice a) =>
        $"acheté {(a.Delta == 0 ? $"{a.Base}" : $"{a.Base} → {a.RecommendedBase}")}" + (a.BonusDaevanion > 0 ? $" · Daevanion +{a.BonusDaevanion}" : "") +
        (a.BonusArcana > 0 ? $" · arcanes +{a.BonusArcana}" : "") + (a.BonusGear > 0 ? $" · équipement +{a.BonusGear}" : "");

    /// <summary>Le prochain moyen de monter une compétence : les points jusqu'au niveau 10, puis les cases Daevanion, puis arcanes et équipement.</summary>
    string NextLever(SkillAdvice a)
    {
        var max = db.Settings.Skills.BaseMax;
        if (a.RecommendedBase < max) return $"points : {a.RecommendedBase}/{max}";
        if (a.OpenableNodes > 0) return $"Daevanion : {a.OpenableNodes} case{(a.OpenableNodes > 1 ? "s" : "")} fermée{(a.OpenableNodes > 1 ? "s" : "")}";
        return "arcanes, équipement";
    }

    string NextSpecialty(SkillAdvice a) =>
        db.Settings.Skills.SpecialtyLevels.FirstOrDefault(l => l > a.TotalAfter) is var l and > 0 ? $"→ {l} (+{l - a.TotalAfter} niv.)" : "max";

    /// <summary>
    /// Déplacements groupés par compétence qui reçoit (« +9 Coup de choc ← Défense d'égide −8 »), chacun avec la raison
    /// de l'algorithme ; puis pourquoi les donneuses baissent.
    /// </summary>
    Control SkillMoves(SkillPlan sk)
    {
        var list = new StackPanel { Spacing = 2 };
        Control Entry(Control head, string reason, string skill) => Clickable(new StackPanel
        {
            Spacing = 2, Children = { head, T(reason, 12, Tok.Muted, wrap: true).WithLineHeight(1.4) },
        }, () => update(st => st.Skill = skill), hover: Tok.Hover, padding: new Thickness(6, 4));
        foreach (var group in sk.Moves.GroupBy(m => m.To))
        {
            var moves = group.ToList();
            var sources = string.Join(", ", moves.Select(m => m.From is null ? $"non dépensés −{m.Points}" : $"{m.From.Skill.Name} −{m.Points}"));
            var line = new StackPanel
            {
                Orientation = Orientation.Horizontal, Spacing = 8,
                Children =
                {
                    SkillIcon(group.Key.Skill),
                    T($"+{moves.Sum(m => m.Points)}  {group.Key.Skill.Name}", 13, Tok.Good, FontWeight.SemiBold),
                    T("←", 13, Tok.Muted),
                    T(sources, 13, moves.All(m => m.From is null) ? Tok.Text2 : Tok.Bad),
                },
            };
            list.Children.Add(Entry(line, group.Key.Reason, group.Key.Skill.Name));
        }
        var donors = sk.Moves.Where(m => m.From is not null).Select(m => m.From!).Distinct().OrderBy(d => d.Priority).ToList();
        if (donors.Count > 0)
        {
            list.Children.Add(Label("Pourquoi elles cèdent des points").WithMargin(6, 10, 0, 2));
            foreach (var d in donors)
                list.Children.Add(Entry(WithIcon(SkillIcon(d.Skill), T($"−{-d.Delta}  {d.Skill.Name}", 13, Tok.Bad, FontWeight.SemiBold), 8), d.Decision, d.Skill.Name));
        }
        return list;
    }

    /// <summary>Compétences bonus portées par l'équipement et les arcanes : utiles ou perdues, et quoi chercher ensuite.</summary>
    Control GearBonuses(SkillPlan sk)
    {
        var list = new StackPanel { Spacing = 2 };
        foreach (var b in sk.GearBonuses.OrderBy(b => b.Useful).ThenByDescending(b => b.Skill?.DamageShare ?? 0))
        {
            var color = !b.Useful ? Tok.Bad : b.Strong ? Tok.Good : Tok.Text2;
            list.Children.Add(Clickable(ColumnsSpaced("190,190,*", 8,
                    T(b.Arcana ? $"Arcane · {b.Item}" : db.SlotName(b.Slot), 12, Tok.Muted),
                    WithIcon(SkillIcon(b.SkillName), T($"{b.SkillName} +{b.Levels}", 13, b.Useful ? null : Tok.Bad)),
                    T(b.Verdict, 12, color, wrap: true)),
                () => { if (b.Skill is { } a) update(st => st.Skill = a.Skill.Name); }, hover: Tok.Hover, padding: new Thickness(6, 3)));
        }
        if (sk.GearBonuses.Count == 0)
            list.Children.Add(T("Aucune compétence bonus sur ton équipement ni sur tes arcanes.", 12, Tok.Muted).WithMargin(6, 2, 0, 0));
        if (sk.BonusWanted.Count > 0)
            list.Children.Add(T($"À chercher sur tes prochaines arcanes et pièces : {string.Join(", ", sk.BonusWanted.Select(a => a.DamageShare > 0 ? $"{a.Skill.Name} ({Fmt.Pct(a.DamageShare)})" : a.Skill.Name))}. " +
                $"Un niveau bonus s'ajoute au-dessus des {db.Settings.Skills.BaseMax} achetés : il rapporte le plus sur les sorts qui font le plus de dégâts.",
                12, Tok.Text2, wrap: true).WithLineHeight(1.4).WithMargin(6, 8, 6, 2));
        return list;
    }

    Control NextPoints(SkillPlan sk)
    {
        var list = new StackPanel { Spacing = 2 };
        if (sk.NextPoints.Count == 0)
            list.Children.Add(T($"Tes compétences utiles sont au niveau acheté maximum ({db.Settings.Skills.BaseMax}) : la suite passe par les cases Daevanion et l'équipement.",
                12, Tok.Muted, wrap: true).WithLineHeight(1.4));
        // Points numérotés de bout en bout (« 3–4 ») : le joueur suit la liste jusqu'à épuisement de ses points.
        const int shown = 8;
        var total = 0;
        foreach (var (x, index) in sk.NextPoints.Select((x, i) => (x, i)))
        {
            var first = total + 1;
            total += x.Points;
            if (index >= shown && !s.AllNext) continue;
            var tags = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            if (x.Specialty is { } spec) tags.Children.Add(T($"✦ spé. {spec}", 11, Accent.Main, FontWeight.SemiBold, mono: true));
            if (x.To == x.Skill.Target) tags.Children.Add(T("visé atteint", 11, Tok.Good, mono: true));
            else if (x.BeyondTarget) tags.Children.Add(T("au-delà du visé", 11, Tok.Faint, mono: true));
            tags.Children.Add(T(x.Skill.DamageShare > 0 ? $"{Fmt.Pct(x.Skill.DamageShare)} des dégâts" : SkillAdvisor.Importance(x.Skill.Priority), 11, Tok.Muted, mono: true));
            var name = x.Skill.Skill.Name;
            list.Children.Add(Clickable(ColumnsSpaced("54,*,Auto", 8,
                    T(x.Points == 1 ? $"{first}" : $"{first}–{total}", 12, Tok.Muted, mono: true),
                    WithIcon(SkillIcon(x.Skill.Skill), T($"{name}   {x.From} → {x.To}", 13, x.BeyondTarget ? Tok.Text2 : null)),
                    tags),
                () => update(st => st.Skill = name), hover: Tok.Hover, padding: new Thickness(6, 3)));
        }
        if (sk.NextPoints.Count > shown)
        {
            var rest = sk.NextPoints.Skip(shown).Sum(x => x.Points);
            list.Children.Add(Clickable(T(s.AllNext ? "▴ réduire" : $"▾ voir la suite ({rest} points de plus)", 12, Accent.Main),
                () => update(st => st.AllNext = !st.AllNext), hover: Tok.Hover, padding: new Thickness(6, 4)));
        }
        return list;
    }

    /// <summary>
    /// Compétences, du plus important au plus fin : ce qu'il faut déplacer (schéma retirer → ajouter), ce qui fait les
    /// dégâts, les bonus d'équipement et d'arcanes, les prochains points ; le tableau complet, les raisons et les stigmas sont des sous-pages.
    /// Chaque compétence cliquée montre sa raison dans l'inspecteur.
    /// </summary>
    Control SkillsOverview()
    {
        var sk = r.Skills;
        var set = db.Settings.Skills;
        var page = new StackPanel { Spacing = 14, Margin = new Thickness(20, 14, 20, 24) };

        // 1. En-tête : barre de section (deux badges à droite), puis le budget (points non dépensés à saisir).
        var moved = sk.Moves.Sum(m => m.Points);
        var measured = sk.DamageSource?.StartsWith("mesuré", StringComparison.Ordinal) == true;
        var badges = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        badges.Children.Add(Badge(moved > 0 ? $"{Pts(moved)} à déplacer" : "✓ points bien placés", moved > 0 ? Tok.Warn : Tok.Good));
        badges.Children.Add(Tip(Badge(measured ? "dégâts mesurés" : "dégâts simulés", measured ? Tok.Good : Tok.Text2), sk.DamageSource ?? "pas de rotation à simuler"));
        page.Children.Add(new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 6,
            Children =
            {
                T($"{sk.SpentPoints} points investis +", 12, Tok.Muted, mono: true),
                Stepper(sk.UnspentPoints, v => onInputs(inputs with { UnspentSkillPoints = v })),
                T($"non dépensés · réinitialisation gratuite · niveau acheté max {set.BaseMax}", 12, Tok.Muted, mono: true),
            },
        });

        // 2. D'où viennent les % : écrit en clair, avec ce que deviennent les suites d'enchaînement.
        var source = measured
            ? $"D'où viennent les % : {sk.DamageSource}. Les suites d'enchaînement, que le meter affiche à part, comptent avec la compétence " +
              "qui les lance : c'est elle qu'on monte. Même calcul pour toutes les classes."
            : $"D'où viennent les % : {sk.DamageSource ?? "rien à simuler pour cette classe"}, faute de combat de boss ou de mannequin enregistré pour ce perso. " +
              "Lance le Pet Meter pendant tes combats puis ↻ sur l'écran Combat : tes vrais chiffres remplaceront la simulation.";
        page.Children.Add(new Border
        {
            Background = Tok.Panel, BorderBrush = measured ? Tok.Good : Tok.Warn, BorderThickness = new Thickness(3, 1, 1, 1), CornerRadius = new CornerRadius(Skin.Radius),
            Padding = new Thickness(14, 10), Child = T(source, 13, Tok.Text2, wrap: true).WithLineHeight(1.5),
        });

        // 3. Toutes les compétences en une liste, des dégâts aux passives.
        page.Children.Add(Card(SkillList(sk), "Tes compétences, des dégâts aux passives",
            T("clic = la raison", 12, Tok.Muted), new Thickness(0, 6, 0, 8)));

        // 4. Le reste se déplie : bonus d'équipement et d'arcanes, prochains points.
        page.Children.Add(Expander($"Niveaux bonus : équipement et arcanes ({sk.GearBonuses.Count})", s.SkillBonus, () => update(st => st.SkillBonus = !st.SkillBonus),
            () => Card(BonusSummary(sk))));
        var total = sk.NextPoints.Sum(x => x.Points);
        if (total > 0)
            page.Children.Add(Expander($"Quand tu gagnes des points ({total} à placer, dans l'ordre)", s.SkillNext, () => update(st => st.SkillNext = !st.SkillNext),
                () => Card(NextPoints(sk))));

        return new StackPanel { Children = { SectionHeader($"Compétences · {Mode}", badges, 20), page } };
    }

    /// <summary>
    /// Niveau en cases : acheté et gardé (couleur d'accent), ajouté par le conseil (vert), bonus gratuits (bleu), puis les points
    /// qui partent (rouge pâle, en bout de ligne). Les cases pleines font le niveau après conseil.
    /// </summary>
    static Control LevelPips(SkillAdvice a)
    {
        var removed = Math.Max(0, a.Base - a.RecommendedBase);
        var count = Math.Max(16, a.TotalAfter + removed);
        var keep = Math.Min(a.Base, a.RecommendedBase);
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 1, VerticalAlignment = VerticalAlignment.Center };
        for (var i = 0; i < count; i++)
            row.Children.Add(new Border
            {
                Width = 5, Height = 12, CornerRadius = new CornerRadius(1),
                Background = i < keep ? Accent.Main : i < a.RecommendedBase ? Tok.Good : i < a.TotalAfter ? Tok.Info
                    : i < a.TotalAfter + removed ? Tok.Alpha(Tok.Bad, 0.4) : Tok.HoverStrong,
            });
        row.Children.Add(new Border { Margin = new Thickness(6, 0, 0, 0), Child = T($"{a.TotalAfter}", 12, mono: true) });
        return row;
    }

    /// <summary>
    /// Toutes les compétences en une liste : celles qui font les dégâts (de la plus grosse part à la plus petite, leurs suites
    /// d'enchaînement en dessous), les actives sans dégâts directs, les passives à revoir ; les passives bien placées et les
    /// compétences pas encore apprises se déplient.
    /// </summary>
    Control SkillList(SkillPlan sk)
    {
        const string cols = "1.7*,130,124,*";
        var set = db.Settings.Skills;
        var list = new StackPanel();
        var selected = SelectedSkillName;
        var max = Math.Max(0.0001, sk.Skills.Select(a => a.DamageShare).DefaultIfEmpty(0).Max());
        static string SharePct(double v) => v > 0 && v < 0.005 ? "< 1 %" : Fmt.Pct(v);

        // Légende des cases, puis en-tête de colonnes.
        static Control Swatch(IBrush color, string text) => new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 5,
            Children = { new Border { Width = 5, Height = 12, CornerRadius = new CornerRadius(1), Background = color }, T(text, 11, Tok.Muted) },
        };
        list.Children.Add(new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 14, Margin = new Thickness(20, 4, 20, 6),
            Children = { T("Niveau :", 11, Tok.Muted), Swatch(Accent.Main, "acheté"), Swatch(Tok.Good, "à ajouter"), Swatch(Tok.Info, "bonus gratuit"), Swatch(Tok.Alpha(Tok.Bad, 0.4), "à retirer") },
        });
        list.Children.Add(TableHeader(cols, "Compétence", "Part des dégâts", "Niveau", "À faire"));

        // Court dans la colonne ; la raison entière (qui donne les points, pourquoi) est dans l'infobulle et l'inspecteur.
        string Todo(SkillAdvice a) =>
            !a.Skill.Acquired ? $"au niveau {a.Skill.NeedLevel}"
            : a.Delta > 0 ? $"+{a.Delta} → {a.RecommendedBase}"
            : a.Delta < 0 ? $"−{-a.Delta} → {a.RecommendedBase}"
            : a.RecommendedBase >= set.BaseMax ? "✓ max" : "✓";
        IBrush TodoColor(SkillAdvice a) => !a.Skill.Acquired ? Tok.Faint : a.Delta > 0 ? Tok.Good : a.Delta < 0 ? Tok.Bad : Tok.Muted;
        void Group(string title) => list.Children.Add(new Border { Padding = new Thickness(20, 12, 20, 4), Child = Label(title) });
        void Row(SkillAdvice a)
        {
            var name = a.Skill.Name;
            var share = a.DamageShare > 0
                ? ColumnsSpaced("*,38", 6, Bar(a.DamageShare / max, Accent.Main, 6), T(SharePct(a.DamageShare), 12, Tok.Text2, mono: true).AlignRight())
                : (Control)T("—", 12, Tok.Faint, mono: true);
            list.Children.Add(Tip(TableRow(Columns(cols,
                    WithIcon(SkillIcon(a.Skill), T(name, 13, a.Skill.Acquired ? null : Tok.Muted)), share, LevelPips(a), T(Todo(a), 12, TodoColor(a))),
                name == selected, () => update(st => st.Skill = name)), a.Decision));
            // Suites d'enchaînement de ce sort : déjà comptées dans sa part, montrées en dessous.
            foreach (var c in sk.Chains.Where(c => GameDatabase.NormalizeLabel(c.Parent) == GameDatabase.NormalizeLabel(name)))
                list.Children.Add(Tip(new Border
                {
                    Padding = new Thickness(20, 3, 20, 3),
                    // La flèche sous le nom du sort, après la place de son icône.
                    Child = Columns(cols, T($"↳ {c.Skill}", 12, Tok.Muted).WithMargin(27, 0, 0, 0),
                        ColumnsSpaced("*,38", 6, Bar(c.Share / max, Accent.Dim, 6), T(SharePct(c.Share), 12, Tok.Muted, mono: true).AlignRight()),
                        new Border(), T("sa suite", 12, Tok.Faint)),
                }, $"Le meter l'affiche à part. Elle suit {Fmt.Pct(c.Regular)} des lancers de {name}{(c.Via is null ? "" : $" (après {c.Via})")}, " +
                   $"{Fmt.Num(Math.Round(c.Lag, 1))} s après : c'est la même compétence, on monte {name}."));
        }

        var learned = sk.Skills.Where(a => a.Skill.Acquired).ToList();
        var dealing = learned.Where(a => a.DamageShare > 0).OrderByDescending(a => a.DamageShare).ToList();
        var actives = learned.Where(a => a.Kind != SkillKind.Passive && a.DamageShare <= 0).OrderBy(a => a.Delta == 0).ThenByDescending(a => a.Priority).ToList();
        var review = learned.Where(a => a.Kind == SkillKind.Passive && a.DamageShare <= 0 && a.Delta != 0).OrderByDescending(a => a.Delta).ToList();
        var settled = learned.Where(a => a.Kind == SkillKind.Passive && a.DamageShare <= 0 && a.Delta == 0).OrderByDescending(a => a.Priority).ToList();
        var later = sk.Skills.Where(a => !a.Skill.Acquired).ToList();

        if (dealing.Count > 0) { Group("Elles font tes dégâts"); dealing.ForEach(Row); }
        if (actives.Count > 0) { Group("Sans dégâts directs · utiles à ton rôle"); actives.ForEach(Row); }
        if (review.Count > 0) { Group("Passives à revoir"); review.ForEach(Row); }
        var folded = settled.Count + later.Count;
        if (folded > 0)
        {
            list.Children.Add(Clickable(T(s.SkillsMore ? "▴ réduire"
                    : $"▸ {string.Join(" · ", new[] { settled.Count > 0 ? $"{settled.Count} passive{(settled.Count > 1 ? "s" : "")} bien placée{(settled.Count > 1 ? "s" : "")}" : null, later.Count > 0 ? $"{later.Count} pas encore apprise{(later.Count > 1 ? "s" : "")}" : null }.OfType<string>())}",
                    12, Accent.Main),
                () => update(st => st.SkillsMore = !st.SkillsMore), hover: Tok.Hover, padding: new Thickness(20, 8)));
            if (s.SkillsMore)
            {
                if (settled.Count > 0) { Group("Passives bien placées"); settled.ForEach(Row); }
                if (later.Count > 0) { Group("Pas encore apprises"); later.ForEach(Row); }
            }
        }
        return list;
    }

    /// <summary>Écran Compétences : la vue d'ensemble, ou une sous-page de la barre secondaire.</summary>
    Control Skills()
    {
        var sk = r.Skills;
        var moved = sk.Moves.Sum(m => m.Points);
        var badge = Badge(moved > 0 ? $"{Pts(moved)} à déplacer" : "✓ points bien placés", moved > 0 ? Tok.Warn : Tok.Good);
        return s.SkillPage switch
        {
            SkillPage.Moves => Page($"Compétences · déplacements · {Mode}", badge, sk.Moves.Count > 0
                ? Card(SkillMoves(sk), "Pourquoi ces déplacements, compétence par compétence")
                : Card(T("Rien à déplacer : tes points sont bien placés.", 13, Tok.Good), "Déplacements")),
            SkillPage.Stigmas => Page($"Compétences · stigmas ({db.Settings.Stigmas.Slots} emplacements) · {Mode}", null, StigmasBlock(sk), ShardBudget(sk)),
            SkillPage.Specs => SpecsPage(),
            SkillPage.Macro => MacroPage(),
            SkillPage.Auras => AurasPage(),
            _ => SkillsOverview(),
        };
    }

    /// <summary>Bonus d'équipement et d'arcanes : une barre bons / corrects / perdus, puis les sorts à chercher ; la liste dépliable.</summary>
    Control BonusSummary(SkillPlan sk)
    {
        var panel = new StackPanel { Spacing = 12 };
        var good = sk.GearBonuses.Count(b => b.Strong);
        var lost = sk.GearBonuses.Count(b => !b.Useful);
        var fair = sk.GearBonuses.Count - good - lost;
        if (sk.GearBonuses.Count > 0)
        {
            var bar = new Grid { Height = 12 };
            foreach (var (n, color) in new[] { (good, Tok.Good), (fair, Brush("#5C6068")), (lost, Tok.Bad) }.Where(x => x.Item1 > 0))
            {
                bar.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(n, GridUnitType.Star)));
                var part = new Border { Background = color };
                Grid.SetColumn(part, bar.ColumnDefinitions.Count - 1);
                bar.Children.Add(part);
            }
            panel.Children.Add(new Border { CornerRadius = new CornerRadius(2), ClipToBounds = true, Child = bar });
            panel.Children.Add(new WrapPanel
            {
                Children =
                {
                    T($"{good} bon{(good > 1 ? "s" : "")}", 13, Tok.Good, FontWeight.SemiBold).WithMargin(0, 0, 16, 0),
                    T($"{fair} correct{(fair > 1 ? "s" : "")}", 13, Tok.Text2, FontWeight.SemiBold).WithMargin(0, 0, 16, 0),
                    T($"{lost} perdu{(lost > 1 ? "s" : "")}", 13, lost > 0 ? Tok.Bad : Tok.Text2, FontWeight.SemiBold),
                },
            });
        }
        else panel.Children.Add(T("Aucune compétence bonus sur ton équipement ni sur tes arcanes.", 13, Tok.Muted));
        if (sk.BonusWanted.Count > 0)
        {
            var chips = new WrapPanel();
            foreach (var a in sk.BonusWanted)
                chips.Children.Add(new Border
                {
                    Background = Tok.HoverStrong, CornerRadius = new CornerRadius(3), Padding = new Thickness(8, 2), Margin = new Thickness(0, 0, 6, 6),
                    Child = T(a.DamageShare > 0 ? $"{a.Skill.Name} · {Fmt.Pct(a.DamageShare)}" : a.Skill.Name, 12, Tok.Text, mono: true),
                });
            panel.Children.Add(new StackPanel { Spacing = 6, Children = { T("À chercher sur tes prochaines arcanes et pièces", 12, Tok.Muted), chips } });
        }
        if (sk.GearBonuses.Count > 0)
            panel.Children.Add(Expander($"voir les {sk.GearBonuses.Count} bonus", IsOpen("skills:bonus"), () => Toggle("skills:bonus"), () => GearBonuses(sk)));
        return panel;
    }

    /// <summary>Stigmas conseillés (garder, mettre, retirer) et prochains fragments par paliers (replié par défaut).</summary>
    Control StigmasBlock(SkillPlan sk)
    {
        var panel = new StackPanel();
        var selected = SelectedSkillName;
        const string stigmaCols = "64,*,120,72,100";
        foreach (var g in sk.Stigmas.Where(x => x.Recommended || x.Slotted))
        {
            var (label, color) = g.Recommended ? (g.Slotted ? ("Garder", Tok.Good) : ("Mettre", Tok.Info)) : ("Retirer", Tok.Bad);
            panel.Children.Add(TableRow(Columns(stigmaCols,
                    T(label, 12, color, FontWeight.SemiBold, mono: true), WithIcon(SkillIcon(g.Skill), T(g.Skill.Name, 13, g.Skill.Acquired ? null : Tok.Muted)), T(g.Role, 13, Tok.Text2),
                    T(g.Recommended ? $"{g.Skill.Level} → {g.Target}" : $"{g.Skill.Level}", 13, mono: true),
                    T(g.ShardsToTarget > 0 ? $"{g.ShardsToTarget} fragments" : "", 13, Tok.Muted, mono: true)),
                g.Skill.Name == selected, () => update(st => st.Skill = g.Skill.Name)));
        }
        // Fragments : par paliers de 5 niveaux, là où les effets des stigmas se débloquent.
        if (sk.NextShards.Count > 0)
        {
            panel.Children.Add(new Border { Padding = new Thickness(20, 12, 20, 4), Child = Label("Prochains fragments · par paliers (effets aux niveaux 5, 10, 15, 20)") });
            var i = 0;
            foreach (var x in sk.NextShards)
            {
                var name = x.Stigma.Skill.Name;
                panel.Children.Add(Clickable(ColumnsSpaced("24,*,Auto", 8,
                        T($"{++i}.", 12, Tok.Muted, mono: true),
                        WithIcon(SkillIcon(x.Stigma.Skill), db.Spell(x.Stigma.Skill.Id)?.Specs.FirstOrDefault(sp => sp.Level == x.To) is { } effect
                            ? new StackPanel { Spacing = 2, Children = { T($"{name}   {x.From} → {x.To}", 13), T($"débloque : {effect.Text}", 11, Tok.Text2, wrap: true) } }
                            : T($"{name}   {x.From} → {x.To}", 13)),
                        T($"{x.Shards} fragments · palier {x.To}", 12, Tok.Muted, mono: true)),
                    () => update(st => st.Skill = name), hover: Tok.Hover, padding: new Thickness(20, 4)));
            }
        }
        return new Border { BorderBrush = Tok.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Skin.Radius), ClipToBounds = true, Child = panel };
    }

    /// <summary>Fragments des boutiques : ce qu'il reste à acheter (à cocher), et le niveau de chaque stigma à chaque date.</summary>
    Control? ShardBudget(SkillPlan sk)
    {
        var shops = db.Settings.Stigmas.ShardShops;
        if (shops.Count == 0 || sk.Stigmas.All(x => !x.Recommended)) return null;
        var plan = ShardPlanner.Plan(db, sk, inputs, DateOnly.FromDateTime(DateTime.Today));
        var panel = new StackPanel { Spacing = 12 };

        panel.Children.Add(T("Chaque boutique vend un nombre fixe de fragments par personnage, une seule fois. Clique sur celles où tu as déjà tout acheté : leurs fragments sortent du calcul.", 12, Tok.Text2, wrap: true));
        var chips = new WrapPanel();
        foreach (var shop in shops)
        {
            var bought = inputs.ShardsBought.Contains(shop.Id);
            var date = shop.From is { } from && from > DateOnly.FromDateTime(DateTime.Today) ? $" · dès le {from:dd/MM}" : "";
            var chip = Clickable(T($"{(bought ? "✓ " : "")}{shop.Name} · {shop.Shards}{date}", 12, bought ? Tok.Muted : Tok.Text, mono: true),
                () => onInputs(inputs with { ShardsBought = bought ? inputs.ShardsBought.Where(id => id != shop.Id).ToList() : [.. inputs.ShardsBought, shop.Id] }),
                bought ? null : Tok.HoverStrong, Tok.Hover, new Thickness(8, 3));
            chip.CornerRadius = new CornerRadius(3);
            chip.Margin = new Thickness(0, 0, 6, 6);
            chips.Children.Add(Tip(chip, $"{(bought ? "Déjà acheté : clique pour le remettre à acheter" : "À acheter : clique quand c'est fait")}{(shop.Note is { } note ? $". {char.ToUpper(note[0])}{note[1..]}" : "")}."));
        }
        panel.Children.Add(chips);
        panel.Children.Add(new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 6,
            Children = { T("Déjà dans ton sac", 12, Tok.Muted), Stepper(inputs.ShardsInHand, v => onInputs(inputs with { ShardsInHand = v })), T("fragments", 12, Tok.Muted) },
        });

        // Une colonne par date : le niveau de chaque stigma avec tous les fragments disponibles ce jour-là.
        var cols = "*,80," + string.Join(",", plan.Stages.Select(_ => "120"));
        var table = new StackPanel { Spacing = 6 };
        table.Children.Add(Columns(cols, [T("Stigma", 11, Tok.Muted), T("Ton niveau", 11, Tok.Muted),
            .. plan.Stages.Select(x => T(x.From is { } d ? $"Le {d:dd/MM} · {x.Budget}" : $"Maintenant · {x.Budget}", 11, Tok.Muted))]));
        foreach (var g in plan.Stages[0].Levels.Select(x => x.Stigma))
        {
            var cells = new List<Control> { WithIcon(SkillIcon(g.Skill), T(g.Skill.Name, 13, g.Skill.Acquired ? null : Tok.Muted)), T($"{g.Skill.Level}", 13, Tok.Muted, mono: true) };
            var previous = g.Skill.Level;
            foreach (var level in plan.Stages.Select(x => x.Levels.First(l => l.Stigma.Skill.Id == g.Skill.Id)))
            {
                cells.Add(T(level.Level > previous ? $"→ {level.Level}{(level.BeyondTarget ? " *" : "")}" : "—", 13, level.Level > previous ? level.BeyondTarget ? Tok.Info : Tok.Good : Tok.Muted, mono: true));
                previous = level.Level;
            }
            var name = g.Skill.Name;
            table.Children.Add(Clickable(Columns(cols, [.. cells]), () => update(st => st.Skill = name), hover: Tok.Hover));
        }
        panel.Children.Add(table);

        var last = plan.Stages[^1];
        var notes = new List<string> { "Le nombre à côté de chaque date est le total de fragments dont tu disposes ce jour-là." };
        if (plan.Stages.Any(x => x.Levels.Any(l => l.BeyondTarget))) notes.Add("* au-delà du niveau visé : un bonus, à faire seulement une fois les autres montés.");
        if (last.Levels.Any(l => !l.Stigma.Skill.Acquired && l.Level > l.Stigma.Skill.Level)) notes.Add("Nom grisé : stigma à obtenir d'abord.");
        if (last.Left > 0) notes.Add($"Il te restera {Fmt.Plural(last.Left, "fragment")}.");
        panel.Children.Add(T(string.Join(" ", notes), 11, Tok.Muted, wrap: true));
        return Card(panel, "Fragments des boutiques : quoi monter");
    }

    // ----- Spécialisations : lesquelles équiper, sort par sort -----

    /// <summary>Conseil de spécialisations des compétences actives (calculé une fois par rendu).</summary>
    List<SkillSpecPlan> Specs => specs ??= SpecsMemo.GetValue(r, rep => SpecAdvisor.Plan(db, rep));
    List<SkillSpecPlan>? specs;

    /// <summary>
    /// Une carte par compétence active (ce qui fait les dégâts d'abord) : ses 5 spécialisations dans l'ordre du jeu, celles à
    /// équiper numérotées, celle du prochain emplacement marquée « ensuite », les verrouillées avec leur niveau.
    /// </summary>
    /// <summary>
    /// Macro en jeu conseillée (<see cref="MacroAdvisor"/>) : les lignes de raccourcis à préparer (priorité 0 à 3 par touche),
    /// chacune une étape de la macro, comment la mettre en place, ce qui reste à la main et pourquoi.
    /// </summary>
    Control MacroPage()
    {
        var m = MacroAdvisor.Plan(db, r);
        var title = $"Compétences · macro en jeu · {Mode}";
        if (m.Lines.Count == 0)
            return Page(title, null, T("Pas de rotation connue pour ce build et ce mode : pas de macro à proposer.", 13, Tok.Muted));
        var badges = Badges(
            Badge(Fmt.Plural(m.Lines.Count, "ligne"), Accent.Main),
            m.Manual.Count > 0 ? Badge($"{m.Manual.Count} à la main", Tok.Text2) : null,
            Tip(Badge("à vérifier en jeu", Tok.Info), "Le fonctionnement des macros vient des guides de joueurs (pas de documentation officielle) : " +
                                                     "vérifie sur le mannequin d'entraînement avec l'analyse de combat (Ctrl+X)."));
        var blocks = new List<Control?>
        {
            T("La macro appuie pour toi sur des lignes de raccourcis tant que tu tiens sa touche. Une ligne empile jusqu'à 4 compétences sur une case : " +
              "à chaque appui, la compétence du BAS de la pile part si elle est prête, sinon celle du dessus, et ainsi de suite ; une compétence en recharge est sautée.",
                12, Tok.Muted, wrap: true).WithLineHeight(1.4),
        };
        if (r.Mode == GameMode.PvP)
            blocks.Add(T("En JcJ, une macro ne réagit pas à l'adversaire : garde-la pour le farm et les boss, joue tes contrôles et tes défenses à la main.",
                12, Tok.Warn, wrap: true).WithLineHeight(1.4));
        const string cols = "110,220,*";
        // Icône à gauche de chaque compétence ; une place vide quand une autre de la liste a la sienne (noms alignés), rien sinon.
        var withIcons = m.Lines.SelectMany(l => l.Slots).Select(sl => sl.Skill).Concat(m.Manual.Select(x => x.Skill)).Any(n => OwnSkill(n) is not null);
        for (var i = 0; i < m.Lines.Count; i++)
        {
            var line = m.Lines[i];
            var count = line.Slots.Count;
            // Dans le jeu, la première essayée est EN BAS de la pile (guides allthings.how, mein-mmo, KeenGamer) : la place est dite telle quelle.
            string Place(int k) => k == 0 ? "en bas · 1re" : k == count - 1 ? "en haut" : $"{k + 1}e du bas";
            var rows = line.Slots.Select((sl, k) => (Control)new Border
            {
                Padding = new Thickness(20, 6),
                Child = Columns(cols, T(Place(k), 12, k == 0 ? Accent.Main : Tok.Text2, FontWeight.SemiBold, mono: true),
                    WithIcon(SkillIcon(sl.Skill, 18, withIcons), sl.Detail is { Length: > 0 } detail ? Tip(T(sl.Skill, 13), detail) : T(sl.Skill, 13)),
                    T(sl.Why, 12, Tok.Text2, wrap: true)),
            });
            blocks.Add(TableCard($"Ligne {i + 1} · {line.Name}", T($"étape {i + 1} de la macro", 11, Tok.Muted, mono: true),
                TableHeader(cols, "Place", "Compétence", "Pourquoi là"), rows));
        }

        var setup = new StackPanel { Spacing = 8 };
        void Step(string n, string text) => setup.Children.Add(ColumnsSpaced("24,*", 8, T(n, 13, Accent.Main, FontWeight.Bold, mono: true),
            T(text, 13, wrap: true).WithLineHeight(1.45)));
        Step("1", "Range les compétences de chaque ligne sur une même case de raccourci (fenêtre des compétences, K) : la première du tableau EN BAS de la pile " +
                  "(elle part en premier), la compétence sans recharge tout en haut (en dessous, elle bloquerait les autres). Ces cases n'ont pas besoin d'être sous tes " +
                  "doigts : mets-les sur une barre que tu n'utilises pas à la main, la macro appuie pour toi.");
        Step("2", $"K → Macro → ajouter une macro, puis {(m.Lines.Count == 1 ? "la ligne 1" : $"les lignes 1 à {m.Lines.Count}, dans cet ordre")} " +
                  "(une étape par ligne). Délai : 10 ms, 40 à 50 ms si ton ping dépasse 80 à 100 ms.");
        Step("3", "Lie une touche à la macro : Échap → Paramètres → Touches → Général → Gameplay → Macro. Elle est vide au départ : sans touche, la macro ne fait rien.");
        Step("4", "En combat, tiens la touche de macro (elle s'arrête dès que tu la lâches) ET le clic gauche : les attaques de base s'intercalent entre les compétences.");
        Step("5", "Une compétence lancée à la main passe avant la macro : lance tes buffs et ton burst par-dessus, sans lâcher la touche.");
        blocks.Add(Card(setup, "Mettre la macro en place"));
        blocks.Add(MacroKeys(m));
        blocks.Add(MacroGuides());

        if (m.Manual.Count > 0)
        {
            var list = new StackPanel { Spacing = 6 };
            foreach (var x in m.Manual)
                list.Children.Add(ColumnsSpaced("220,*", 12, WithIcon(SkillIcon(x.Skill, 18, withIcons), T(x.Skill, 13)), T(x.Why, 12, Tok.Text2, wrap: true).WithLineHeight(1.4)));
            blocks.Add(Card(list, $"À la main · {m.Manual.Count}"));
        }
        if (m.Missing.Count > 0)
            blocks.Add(T($"Hors de ta macro faute de les avoir (pas apprises, ou stigmas pas équipés) : {string.Join(", ", m.Missing)}.", 12, Tok.Muted, wrap: true).WithLineHeight(1.4));
        blocks.Add(T($"D'après les {m.Source}. Dans une ligne : ce qui ne part qu'après un autre sort d'abord, puis les recharges par importance, " +
                     "et une seule compétence sans recharge, en dernier (toujours prête, elle bloquerait celles d'après).", 11, Tok.Muted, wrap: true).WithLineHeight(1.4));
        return Page(title, badges, blocks.ToArray());
    }

    /// <summary>
    /// Touches conseillées : la macro sur le clic droit ou un bouton latéral (tenu avec le clic gauche), les compétences à la
    /// main sur des touches autour de ZQSD, dans l'ordre de la liste « À la main ». Une proposition à adapter.
    /// </summary>
    Control MacroKeys(MacroPlan m)
    {
        const string cols = "200,*";
        var rows = new List<Control>
        {
            Columns(cols, T("Touche de macro", 13, Accent.Main, FontWeight.SemiBold),
                T("clic droit, ou bouton latéral de la souris (souris 4) : à tenir. Un bouton de souris demande le mode de contrôle AION 2 ; en mode AION 1, " +
                  "prends une touche du clavier sous un doigt libre (A ou E en AZERTY, Q ou E en QWERTY).", 12, Tok.Text2, wrap: true).WithLineHeight(1.4)),
            Columns(cols, T("Attaque de base", 13, Accent.Main, FontWeight.SemiBold),
                T("clic gauche, tenu en même temps que la macro.", 12, Tok.Text2, wrap: true)),
            Columns(cols, T("Lignes de la macro", 13, Accent.Main, FontWeight.SemiBold),
                T("n'importe quelles cases d'une barre que tu n'utilises pas à la main.", 12, Tok.Text2, wrap: true)),
        };
        string[] keys = ["1", "2", "3", "4", "R", "F", "C", "V", "Maj + 1", "Maj + 2", "Maj + 3", "Maj + 4"];
        for (var i = 0; i < m.Manual.Count && i < keys.Length; i++)
            rows.Add(Columns(cols, WithIcon(SkillIcon(m.Manual[i].Skill, 18, false), T(m.Manual[i].Skill, 13)), T(keys[i], 12, Tok.Text, FontWeight.SemiBold, mono: true)));
        var panel = new StackPanel { Spacing = 6 };
        foreach (var row in rows) panel.Children.Add(row);
        panel.Children.Add(T("Une proposition pour garder la main gauche sur ZQSD : à adapter à ton clavier et à tes habitudes. Les compétences à la main " +
                             "suivent l'ordre de la liste « À la main » ci-dessous.", 11, Tok.Muted, wrap: true).WithLineHeight(1.4));
        return Card(panel, "Touches conseillées");
    }

    /// <summary>
    /// Ce que proposent les guides (settings.json → macros) : la macro d'un guide public pour ta classe, pile par pile, et les
    /// tutos. Les macros des meilleurs joueurs ne se lisent pas (elles restent dans leur jeu) : les guides sont le plus proche.
    /// </summary>
    Control MacroGuides()
    {
        var panel = new StackPanel { Spacing = 8 };
        if (db.Settings.Macros.Classes.TryGetValue(r.Character.ClassCode, out var g))
        {
            // Nom du jeu en français (repris par identifiant sur le site officiel, settings.json → macros.names), l'anglais du guide au survol.
            WrapPanel Skills(string head, List<string> skills, string separator, double size, IBrush? color)
            {
                var line = new WrapPanel { LineSpacing = 4 };
                line.Children.Add(T(head + " ", size, color));
                for (var k = 0; k < skills.Count; k++)
                {
                    var fr = db.Settings.Macros.Names.GetValueOrDefault(skills[k]);
                    line.Children.Add(fr is null ? T(skills[k], size, color) : Tip(T(fr, size, color), $"Dans le guide (anglais) : {skills[k]}"));
                    if (k < skills.Count - 1) line.Children.Add(T(separator, size, color));
                }
                return line;
            }
            for (var i = 0; i < g.Stacks.Count; i++)
                panel.Children.Add(Skills($"{i + 1}. {g.Stacks[i].Name} (du bas vers le haut) :", g.Stacks[i].Skills, " › ", 13, null));
            if (g.Manual.Count > 0)
                panel.Children.Add(Skills("À la main :", g.Manual, ", ", 12, Tok.Text2));
            if (g.Note is { } note) panel.Children.Add(T(note, 12, Tok.Text2, wrap: true));
            panel.Children.Add(T($"Macro : {string.Join(" puis ", g.Stacks.Select(s => s.Name))}, délai 10 ms. Guide {g.Source} du {g.Date} ; noms du jeu en français, " +
                                 "l'anglais du guide au survol.", 11, Tok.Muted, wrap: true).WithLineHeight(1.4));
        }
        panel.Children.Add(T("Les macros des meilleurs joueurs ne se lisent nulle part : elles restent dans leur jeu. Les guides et les tutos sont le plus proche :",
            12, Tok.Text2, wrap: true).WithLineHeight(1.4));
        foreach (var t in db.Settings.Macros.Tutorials)
        {
            var url = t.Url;
            panel.Children.Add(Tip(Clickable(ColumnsSpaced("34,*", 8, T(t.Lang, 11, Tok.Muted, mono: true),
                    T($"{t.Title} ›  {t.What}", 12, Accent.Main, wrap: true)), () => OpenLink(url), hover: Tok.HoverStrong, padding: new Thickness(4, 2)),
                $"Ouvrir dans ton navigateur : {url}"));
        }
        return Card(panel, "Ce que proposent les guides");
    }

    static void OpenLink(string url)
    {
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true }); }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException) { /* pas de navigateur : rien */ }
    }

    Control SpecsPage()
    {
        var plans = Specs;
        var slots = db.Settings.Skills.SpecialtySlots;
        var open = plans.Sum(p => p.Slots);
        var badges = Badges(
            Badge(Fmt.Plural(open, "emplacement ouvert", "emplacements ouverts"), Accent.Main),
            Tip(Badge("à comparer en jeu", Tok.Info), "Le site officiel ne dit pas quelles spécialisations sont équipées : compare avec ta fenêtre de compétence."));
        if (plans.Count == 0)
            return Page($"Compétences · spécialisations · {Mode}", null,
                T("Pas de spécialisations connues pour les compétences de cette classe.", 13, Tok.Muted));
        var grid = new Avalonia.Controls.Primitives.UniformGrid { Columns = 2 };
        foreach (var p in plans) grid.Children.Add(SpecCard(p).WithMargin(0, 0, 10, 10));
        return Page($"Compétences · spécialisations · {Mode}", badges,
            T($"Emplacements : 1 au niveau {slots.ElementAtOrDefault(0)}, 2 au {slots.ElementAtOrDefault(1)}, 3 au {slots.ElementAtOrDefault(2)} (niveau total, bonus compris). " +
              "Rien ne s'équipe tout seul : clique l'option dans la fenêtre de la compétence.", 12, Tok.Muted, wrap: true).WithLineHeight(1.4),
            grid,
            Expander("Comment c'est choisi", IsOpen("specs:how"), () => Toggle("specs:how"), () =>
                T($"Chaque spécialisation est classée d'après son texte (dégâts, enchaînement en plus, recharge, critique, vitesse, contrôle, soin, PM, défense), " +
                  $"puis notée pour ton rôle ({r.Profile.Role.Name}) en {GameDatabase.ModeName(r.Mode)} : en JcE, ce qui fait des dégâts sur un boss d'abord, " +
                  "le contrôle y sert peu ; en JcJ, le contrôle et les dégâts. Un effet conditionnel (« si », « lors d'un coup CRIT », « chances ») compte un peu moins. " +
                  "Spécialisations relevées sur metabot.gg (octobre 2026).", 12, Tok.Text2, wrap: true).WithLineHeight(1.45).WithMargin(22, 0, 0, 0)));
    }

    /// <summary>Carte d'une compétence : niveau et emplacements, puis ses spécialisations ; clic sur le titre = l'inspecteur.</summary>
    Control SpecCard(SkillSpecPlan p)
    {
        var total = db.Settings.Skills.SpecialtySlots.Count;
        var name = p.Skill.Skill.Name;
        var list = new StackPanel { Spacing = 6 };
        foreach (var o in p.Options)
            list.Children.Add(Tip(ColumnsSpaced("56,*", 8, SpecMarker(o),
                T(o.Spec.Text, 12, o.Rank is not null ? Tok.Text : o.Unlocked ? Tok.Text2 : Tok.Muted, o.Rank is not null ? FontWeight.SemiBold : FontWeight.Normal, wrap: true)),
                $"{o.Why} · {(o.Unlocked ? "débloquée" : $"débloquée au niveau {o.Spec.Level}")}"));
        if (p.NextSlot is { } next)
            list.Children.Add(T(p.LevelAfter >= next && p.Level < next
                    ? $"Emplacement {p.Slots + 1} au niveau {next} : atteint avec les déplacements conseillés ({p.Level} → {p.LevelAfter})."
                    : $"Emplacement {p.Slots + 1} au niveau {next} ({next - p.Level} niveau{(next - p.Level > 1 ? "x" : "")} de plus).",
                11, Tok.Muted, wrap: true).WithMargin(0, 2, 0, 0));
        var head = Clickable(new DockPanel
            {
                Children =
                {
                    Tip(new Border { [DockPanel.DockProperty] = Dock.Right, Background = Brushes.Transparent, Child = Pips(p.Slots, total, 10, 8) },
                        $"Emplacements de spécialisation : {p.Slots} ouvert{(p.Slots > 1 ? "s" : "")} sur {total} (vert = ouvert, orange = encore fermé). " +
                        $"Ils s'ouvrent aux niveaux {string.Join(", ", db.Settings.Skills.SpecialtySlots)} de la compétence."),
                    WithIcon(SkillIcon(p.Skill.Skill), T($"{name} · niv. {p.Level}", 13, name == SelectedSkillName ? Accent.Main : Tok.Text, FontWeight.SemiBold)),
                },
            },
            () => update(st => st.Skill = name), hover: Tok.Hover, padding: new Thickness(0, 2));
        return Card(new StackPanel { Spacing = 10, Children = { head, list } }, null);
    }

    /// <summary>Repère d'une option : rang à équiper (1, 2, 3), « ensuite » pour le prochain emplacement, niveau si verrouillée.</summary>
    static Control SpecMarker(SpecChoice o)
    {
        if (o.Rank is { } rank)
            return new Border
            {
                Background = Tok.Alpha(Accent.Main, 0.15), BorderBrush = Tok.Alpha(Accent.Main, 0.5), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(3),
                HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Padding = new Thickness(6, 0),
                Child = T($"✓ {rank}", 11, Accent.Main, FontWeight.SemiBold, mono: true),
            };
        if (o.Later) return T("ensuite", 11, Tok.Info, mono: true).WithMargin(0, 1, 0, 0);
        return T(o.Unlocked ? "·" : $"niv {o.Spec.Level}", 11, Tok.Muted, mono: true).WithMargin(0, 1, 0, 0);
    }

    Control SkillInspector()
    {
        // Sans compétence choisie : la vue d'ensemble (ce qui bouge, ce qui fait les dégâts) plutôt qu'une compétence au hasard.
        if (s.Skill is null) return new StackPanel { Children = { SectionHeader("Inspecteur · compétences"), SkillSummary() } };
        var panel = new StackPanel { Children = { SectionHeader("Inspecteur · compétence") } };
        var name = SelectedSkillName;
        var body = new StackPanel { Spacing = 14, Margin = new Thickness(14) };
        if (r.Skills.Skills.FirstOrDefault(a => a.Skill.Name == name) is { } a)
        {
            body.Children.Add(WithIcon(SkillIcon(a.Skill, 32), T(a.Skill.Name, 17, weight: FontWeight.SemiBold, wrap: true), 10));
            body.Children.Add(Field("Décision", a.Decision, a.Delta > 0 ? Tok.Good : a.Delta < 0 ? Tok.Bad : Tok.Text2));
            // Ce que contient sa part quand le meter montre ses suites d'enchaînement à part.
            var chains = r.Skills.Chains.Where(c => GameDatabase.NormalizeLabel(c.Parent) == GameDatabase.NormalizeLabel(a.Skill.Name)).ToList();
            if (chains.Count > 0)
                body.Children.Add(Field($"Ce que comptent ses {Fmt.Pct(a.DamageShare)}",
                    string.Join("\n", chains.Select(c => $"{c.Skill} (sa suite) : {Fmt.Pct(c.Share)} · suit {Fmt.Pct(c.Regular)} de ses lancers, {Fmt.Num(Math.Round(c.Lag, 1))} s après")
                        .Prepend($"la compétence elle-même : {Fmt.Pct(Math.Max(0, a.DamageShare - chains.Sum(c => c.Share)))}")), Tok.Text2));
            body.Children.Add(KeyValue(
            [
                ("type", a.Kind == SkillKind.Passive ? "Passive" : a.InBar ? "Active (dans la barre)" : "Active", null),
                ("rôle", a.Role, null),
                ("importance", $"{SkillAdvisor.Importance(a.Priority)} ({a.Priority:0.00})", ImportanceColor(a.Priority)),
                ("dégâts", a.DamageShare > 0 ? $"{Fmt.Pct(a.DamageShare)} des dégâts {(r.Skills.MeasuredFights > 0 ? "mesurés" : "simulés")} (n° {a.DamageRank})" : "aucun direct", a.DamageShare > 0 ? Tok.Text : Tok.Muted),
                ("niveau", $"{a.Base} +{a.Bonus} = {a.Total}", null),
                ("provenance", LevelSources(a), Tok.Text2),
                ("visé", Aim(a).Text, Aim(a).Color),
                ("maintenant", a.Delta == 0 ? "rien à changer" : DeltaText(a), DeltaColor(a)),
                ("pour monter", a.Skill.Acquired ? $"{NextLever(a)} · prochaine spé. {NextSpecialty(a)}" : "à apprendre", null),
            ]));
            // Données du sort (niveau 1, metabot.gg) : recharge, % d'ATQ, cibles, et ce que ça représente par seconde.
            if (db.Spell(a.Skill.Id) is { Coef: > 0 } spell)
            {
                var coef = spell.CoefFor(r.Mode);
                var perSecond = spell.Cooldown > 0 ? coef / spell.Cooldown : 0;
                body.Children.Add(KeyValue(
                [
                    ("recharge", spell.Cooldown > 0 ? $"{Fmt.Num(spell.Cooldown)} s" : "aucune", null),
                    ("dégâts", $"{Fmt.Num(coef)} % d'ATQ{(spell.Targets > 1 ? $" · jusqu'à {spell.Targets} cibles" : "")}", null),
                    ("par seconde", perSecond > 0 ? $"{Fmt.Num(perSecond)} % d'ATQ sur une cible" : "sans recharge : limitée par le temps de lancer et les PM", Tok.Text2),
                ]));
            }
            body.Children.Add(Field("Rôle dans la classe", a.Why, a.Unverified ? Tok.Warn : null));
            // Échanges : d'où viennent ses points, ou à qui elle les cède, et pourquoi.
            var exchanges = r.Skills.Moves.Where(m => m.To == a).Select(m => m.From is null
                    ? $"Reçoit {Pts(m.Points)} non {(m.Points > 1 ? "dépensés" : "dépensé")}."
                    : $"Reçoit {Pts(m.Points)} de {m.From.Skill.Name} ({m.From.Role.ToLowerInvariant()}, importance {m.From.Priority:0.00}).")
                .Concat(r.Skills.Moves.Where(m => m.From == a).Select(m =>
                    $"Cède {Pts(m.Points)} à {m.To.Skill.Name} ({m.To.Role.ToLowerInvariant()}, importance {m.To.Priority:0.00} contre {a.Priority:0.00})."))
                .ToList();
            if (exchanges.Count > 0) body.Children.Add(Field("Échanges conseillés", string.Join("\n", exchanges), Tok.Text2));
            var rank = r.Skills.NextPoints.FindIndex(x => x.Skill == a);
            if (rank >= 0)
            {
                var step = r.Skills.NextPoints[rank];
                body.Children.Add(Field("Prochains points", $"N° {rank + 1} dans l'ordre : {step.From} → {step.To}" +
                    (step.Specialty is { } spec ? $", ce qui débloque la spécialisation du niveau {spec}." : "."), Tok.Text2));
            }
            if (Specs.FirstOrDefault(p => p.Skill.Skill.Name == a.Skill.Name) is { } plan)
            {
                // Spécialisations : les conseillées d'abord, puis celle du prochain emplacement.
                var lines = plan.Recommended.Select(o => $"✓ {o.Rank} · {o.Spec.Text}")
                    .Concat(plan.Options.Where(o => o.Later).Select(o => $"ensuite · {o.Spec.Text}")).ToList();
                body.Children.Add(Field($"Spécialisations · {plan.Slots}/{db.Settings.Skills.SpecialtySlots.Count} emplacements",
                    lines.Count > 0 ? string.Join("\n", lines) : "Aucune avant le niveau 8.", Accent.Main));
            }
            body.Children.Add(T("Bonus : niveaux gratuits venant des cases Daevanion et de l'équipement.", 12, Tok.Muted, wrap: true).WithLineHeight(1.5));
        }
        else if (r.Skills.Stigmas.FirstOrDefault(x => x.Skill.Name == name) is { } g)
        {
            body.Children.Add(WithIcon(SkillIcon(g.Skill, 32), T(g.Skill.Name, 17, weight: FontWeight.SemiBold, wrap: true), 10));
            body.Children.Add(KeyValue(
            [
                ("type", "Stigma", null),
                ("rôle", g.Role, null),
                ("niveau", g.Recommended ? $"{g.Skill.Level} → {g.Target}" : g.Skill.Level.ToString(), null),
                ("conseil", g.Recommended ? (g.Slotted ? "garder" : "mettre") : g.Slotted ? "retirer" : "pas utile", g.Recommended ? (g.Slotted ? Tok.Good : Tok.Info) : g.Slotted ? Tok.Bad : Tok.Muted),
                ("fragments", g.ShardsToTarget.ToString(), null),
                ("priorité", g.Priority.ToString("0.00"), null),
            ]));
            body.Children.Add(Field("Pourquoi", g.Why, g.Unverified ? Tok.Warn : null));
        }
        panel.Children.Add(body);
        return panel;
    }

    /// <summary>L'inspecteur des compétences sans sélection : points à déplacer, stigmas, et ce qui fait les dégâts (clic = la compétence).</summary>
    Control SkillSummary()
    {
        var sk = r.Skills;
        var body = new StackPanel { Spacing = 14, Margin = new Thickness(14) };
        body.Children.Add(T("Vue d'ensemble", 17, weight: FontWeight.SemiBold));
        var moved = sk.Moves.Sum(m => m.Points);
        body.Children.Add(KeyValue(
        [
            ("à déplacer", moved > 0 ? $"{Pts(moved)} ({Fmt.Plural(sk.Moves.Count, "échange")})" : "rien", moved > 0 ? Tok.Warn : Tok.Good),
            ("stigmas", $"{sk.Stigmas.Count(x => x.Slotted)}/{db.Settings.Stigmas.Slots} équipés", null),
            ("dégâts", sk.MeasuredFights > 0 ? $"mesurés sur {Fmt.Plural(sk.MeasuredFights, "combat")}" : "simulés (aucun combat importé)", Tok.Text2),
        ]));
        var focus = sk.Focus.Where(a => a.DamageShare >= 0.005).Take(8).ToList();
        if (focus.Count > 0)
        {
            var rows = new StackPanel { Spacing = 2 };
            foreach (var a in focus)
            {
                var name = a.Skill.Name;
                var share = T(Fmt.Pct(a.DamageShare), 11, Tok.Text2, mono: true);
                DockPanel.SetDock(share, Dock.Right);
                rows.Children.Add(Clickable(new DockPanel { Children = { share, WithIcon(SkillIcon(a.Skill), T(name, 12, Tok.Text2)) } },
                    () => update(st => st.Skill = name), hover: Tok.Hover, padding: new Thickness(4, 3)));
            }
            body.Children.Add(new StackPanel { Spacing = 6, Children = { Label("Ce qui fait tes dégâts"), rows } });
        }
        body.Children.Add(T("Clique une compétence, ici ou dans la page, pour son détail.", 12, Tok.Muted, wrap: true));
        return body;
    }

    // ----- Combat : combat NotMeter lu sur des captures -----

    CombatReport? combatReport;

    /// <summary>Séances (donjons) : index des combats, du plus récent au plus ancien.</summary>
    List<List<int>> CombatSessions => combatSessions ??= CombatLog.Sessions(combats.Select(x => x.Log).ToList());
    List<List<int>>? combatSessions;

    /// <summary>
    /// Combat affiché (null : l'historique) : un combat, ou le global d'une séance. Jugé avec le profil JcE (les combats
    /// mesurés sont des combats JcE : mannequin, boss, donjon).
    /// </summary>
    CombatReport? Combat => combatReport ??= CombatLogShown is { } log
        ? new CombatAnalyzer(db).Analyze(log, db.Resolve(r.Character.ClassCode, GameMode.PvE, inputs.UsesDesigned)) : null;

    CombatLog? CombatLogShown =>
        s.CombatList ? null
        : s.CombatGroup is int g && g < CombatSessions.Count ? CombatLog.Merge(CombatSessions[g].Select(i => combats[i].Log).ToList())
        : ShownCombat is int i ? combats[i].Log : null;

    /// <summary>Combat ouvert : celui choisi, sinon le plus récent (la barre secondaire liste les autres).</summary>
    int? ShownCombat => s.CombatList || s.CombatGroup is not null ? null
        : s.CombatIndex is int i && i < combats.Count ? i
        : combats.Count > 0 ? combats.Select((c, index) => (c.Log.ImportedAtUtc, index)).MaxBy(x => x.ImportedAtUtc).index : null;

    static string Duration(double seconds) => seconds >= 60 ? $"{(int)seconds / 60} min {(int)seconds % 60:00}" : $"{seconds:0} s";

    /// <summary>
    /// Historique : les combats gardés (les 20 derniers), regroupés par séance (même carte, moins de 10 min d'écart) ;
    /// un clic ouvre le détail, « global » additionne une séance (un donjon).
    /// </summary>
    Control CombatHistory()
    {
        var list = new StackPanel { Spacing = 14, Margin = new Thickness(20, 14, 20, 24) };
        const string cols = "90,*,80,90,90,70";
        var profile = db.Resolve(r.Character.ClassCode, GameMode.PvE, inputs.UsesDesigned);
        var analyzer = new CombatAnalyzer(db);
        var best = combats.Count > 0 ? combats.Max(x => x.Log.Dps) : 0;
        // Par boss : tes essais sur une même cible (au moins deux), pour voir si tu progresses d'un essai à l'autre.
        var byBoss = combats.Select((c, i) => (c.Log, Index: i))
            .Where(x => x.Log.Target.Length > 0 && x.Log.Target is not ("Monstres" or "Joueur"))
            .GroupBy(x => x.Log.Target)
            .Where(g => g.Count() >= 2)
            .OrderByDescending(g => g.Count()).ThenByDescending(g => g.Max(x => x.Log.ImportedAtUtc))
            .ToList();
        if (byBoss.Count > 0)
        {
            list.Children.Add(BossTrials(byBoss));
            list.Children.Add(BossCurve(byBoss));
        }
        for (var g = 0; g < CombatSessions.Count; g++)
        {
            var session = CombatSessions[g];
            var logs = session.Select(i => combats[i].Log).ToList();
            var first = logs.Min(l => l.ImportedAtUtc).ToLocalTime();
            var last = logs.Max(l => l.ImportedAtUtc.AddSeconds(l.Duration)).ToLocalTime();
            var group = g;
            Control? global = null;
            if (session.Count > 1)
            {
                var total = logs.Sum(l => l.TotalDamage) / Math.Max(1, logs.Sum(l => l.Duration));
                global = Clickable(T($"global · {Fmt.Big(total)} DPS ›", 11, Accent.Main, FontWeight.SemiBold, mono: true),
                    () => update(st => { st.CombatGroup = group; st.CombatIndex = null; st.CombatSkill = null; st.CombatList = false; }), hover: Tok.HoverStrong, padding: new Thickness(6, 0));
            }
            var map = logs.Select(l => l.Map).FirstOrDefault(m => m is not null);
            var rows = new List<Control>();
            foreach (var i in session)
            {
                var (_, log) = combats[i];
                var index = i;
                var todo = TodoCount(analyzer, log, profile);
                // DPS en barre (le meilleur combat gardé = pleine barre) : la séance se lit d'un coup d'œil.
                var dps = ColumnsSpaced("54,*", 6, T(Fmt.Big(log.Dps), 13, Accent.Main, FontWeight.SemiBold, mono: true), RoundBar(log.Dps / Math.Max(1, best), Accent.Main, 4));
                rows.Add(TableRow(Columns(cols,
                        T(log.ImportedAtUtc.ToLocalTime().ToString("HH:mm:ss"), 12, Tok.Muted, mono: true), T(log.Target, 13),
                        T(Duration(log.Duration), 12, mono: true), dps,
                        T(PetMeterFights.KindName(log) ?? (log.Source == "Pet Meter" ? "Pet Meter" : "captures"), 12, Tok.Muted),
                        T(todo == 0 ? "✓" : $"{todo}", 12, todo == 0 ? Tok.Good : Tok.Warn, mono: true)),
                    false, () => update(st => { st.CombatIndex = index; st.CombatGroup = null; st.CombatSkill = null; st.CombatList = false; })));
            }
            list.Children.Add(TableCard($"{first:dd/MM} · {first:HH:mm}–{last:HH:mm} · {session.Count} combat{(session.Count > 1 ? "s" : "")}" +
                $" · {Duration(logs.Sum(l => l.Duration))} de combat" + (map is { } m ? $" · carte {m}" : ""), global,
                TableHeader(cols, "Heure", "Cible", "Durée", "DPS", "Type", "À revoir"), rows));
        }
        list.Children.Add(T($"Seuls les boss, le mannequin et le JcJ sont gardés (les {CombatStore.Keep} derniers) ; une séance = même carte et moins de 10 min entre deux combats (un donjon). Clic = le détail.",
            11, Tok.Muted, wrap: true));
        return list;
    }

    /// <summary>
    /// Tes essais par boss : nombre, meilleur DPS, dernier face au meilleur, et la suite de tes DPS (le plus ancien à gauche,
    /// le meilleur en vert, le dernier en couleur) ; survol : chaque essai ; clic : le dernier.
    /// </summary>
    Control BossTrials(List<IGrouping<string, (CombatLog Log, int Index)>> groups)
    {
        const string cols = "*,56,130,130,150";
        var rows = new List<Control>();
        foreach (var g in groups)
        {
            var tries = g.OrderBy(x => x.Log.ImportedAtUtc).ToList();
            var bestTry = tries.MaxBy(x => x.Log.Dps);
            var lastTry = tries[^1];
            var gap = bestTry.Log.Dps > 0 ? lastTry.Log.Dps / bestTry.Log.Dps - 1 : 0;
            var (lastText, lastColor) = lastTry.Index == bestTry.Index ? ($"{Fmt.Big(lastTry.Log.Dps)} · record", Tok.Good)
                : ($"{Fmt.Big(lastTry.Log.Dps)} ({gap * 100:0} %)", gap >= -0.05 ? Tok.Text2 : Tok.Warn);
            var tip = $"{g.Key} : {Fmt.Plural(tries.Count, "essai")} parmi tes combats gardés.\n" +
                      string.Join("\n", tries.Select(x => $"{x.Log.ImportedAtUtc.ToLocalTime():dd/MM HH:mm} · {Duration(x.Log.Duration)} · {Fmt.Big(x.Log.Dps)} DPS" +
                                                          (x.Index == bestTry.Index ? " (meilleur)" : ""))) +
                      "\nClic : ton dernier essai.";
            var index = lastTry.Index;
            rows.Add(Tip(TableRow(Columns(cols,
                    T(g.Key, 13), T($"{tries.Count}", 12, Tok.Text2, mono: true),
                    T($"{Fmt.Big(bestTry.Log.Dps)} · {bestTry.Log.ImportedAtUtc.ToLocalTime():dd/MM}", 12, Accent.Main, FontWeight.SemiBold, mono: true),
                    T(lastText, 12, lastColor, mono: true),
                    Spark(tries.Select(x => x.Log.Dps).ToList(), tries.IndexOf(bestTry))),
                false, () => update(st => { st.CombatIndex = index; st.CombatGroup = null; st.CombatSkill = null; st.CombatList = false; })), tip));
        }
        return TableCard($"Par boss · {Fmt.Plural(groups.Count, "cible")}", T("le plus ancien à gauche", 11, Tok.Muted, mono: true),
            TableHeader(cols, "Boss", "Essais", "Meilleur DPS", "Dernier", "Tes DPS"), rows);
    }

    /// <summary>Petite suite de barres, une par valeur (la plus ancienne à gauche) : la meilleure en vert, la dernière en couleur.</summary>
    static Control Spark(List<double> values, int best)
    {
        var max = Math.Max(1, values.Max());
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2, VerticalAlignment = VerticalAlignment.Center, Height = 18 };
        for (var i = 0; i < values.Count; i++)
            panel.Children.Add(new Border
            {
                Width = 6, Height = Math.Max(2, 18 * values[i] / max), VerticalAlignment = VerticalAlignment.Bottom, CornerRadius = new CornerRadius(1),
                Background = i == best ? Tok.Good : i == values.Count - 1 ? Accent.Main : Tok.Faint,
            });
        return panel;
    }

    /// <summary>
    /// Courbe d'apprentissage d'un boss : essai par essai (le plus ancien à gauche), ton DPS, la durée du combat et ta part
    /// d'aggro (si le Pet Meter a lu les coups du boss), chacun avec sa tendance (droite des moindres carrés) et un mot clair ;
    /// survol : l'essai ; clic : l'ouvrir. Le boss se choisit au-dessus quand il y en a plusieurs.
    /// </summary>
    Control BossCurve(List<IGrouping<string, (CombatLog Log, int Index)>> groups)
    {
        var group = groups.FirstOrDefault(g => g.Key == s.CombatBoss) ?? groups[0];
        var tries = group.OrderBy(x => x.Log.ImportedAtUtc).ToList();
        var profile = db.Resolve(r.Character.ClassCode, GameMode.PvE, inputs.UsesDesigned);
        var tank = profile.Role.Key == "tank";
        var aggro = tries.Select(x => AggroAnalyzer.Analyze(x.Log, profile, db)).ToList();
        var dps = tries.Select(x => (double?)x.Log.Dps).ToList();
        var durations = tries.Select(x => (double?)x.Log.Duration).ToList();
        var shares = aggro.Select(a => a is null ? null : (double?)a.Share).ToList();
        // Bulles courtes : les trois graphiques sont côte à côte, chacun étroit.
        var tips = tries.Select((x, i) => $"essai {i + 1} · {x.Log.ImportedAtUtc.ToLocalTime():dd/MM HH:mm}\n{Fmt.Big(x.Log.Dps)} DPS\n{Duration(x.Log.Duration)}" +
                                          (shares[i] is { } sh ? $" · aggro {Fmt.Pct(sh)}" : "") + "\nclic : l'ouvrir").ToList();
        void Open(int i) => update(st => { st.CombatIndex = tries[i].Index; st.CombatGroup = null; st.CombatSkill = null; st.CombatList = false; });

        // Les mots : DPS en % par essai (pente ÷ moyenne), durée en secondes par essai, aggro en points par essai.
        (string Text, IBrush Color) DpsWords()
        {
            if (Trend(dps) is not { } t || t.Mean <= 0) return ("Pas de tendance.", Tok.Muted);
            var pct = t.Slope / t.Mean;
            return Math.Abs(pct) < 0.01 ? ("Tu stagnes : moins de 1 % d'écart d'un essai à l'autre.", Tok.Text2)
                : pct > 0 ? ($"Tu progresses de {Fmt.Num(Math.Round(pct * 100, 1))} % par essai.", Tok.Good)
                : ($"Tu baisses de {Fmt.Num(Math.Round(-pct * 100, 1))} % par essai.", Tok.Warn);
        }
        (string Text, IBrush Color) DurationWords()
        {
            if (Trend(durations) is not { } t) return ("Pas de tendance.", Tok.Muted);
            return Math.Abs(t.Slope) < 1 ? ("Durée stable d'un essai à l'autre.", Tok.Text2)
                : t.Slope < 0 ? ($"Le combat raccourcit de {Duration(-t.Slope)} par essai.", Tok.Good)
                : ($"Le combat s'allonge de {Duration(t.Slope)} par essai.", Tok.Warn);
        }
        (string Text, IBrush Color) AggroWords()
        {
            if (Trend(shares) is not { } t) return ("Pas assez d'essais avec les coups du boss pour une tendance.", Tok.Muted);
            var points = t.Slope * 100;
            if (Math.Abs(points) < 1) return (tank ? "Aggro tenue pareil d'un essai à l'autre." : "Aggro prise pareil d'un essai à l'autre.", Tok.Text2);
            var word = $"{Fmt.Num(Math.Round(Math.Abs(points), 1))} point{(Math.Abs(points) >= 2 ? "s" : "")}";
            return tank
                ? points > 0 ? ($"Tu tiens mieux l'aggro : +{word} par essai.", Tok.Good) : ($"Tu tiens moins l'aggro : −{word} par essai.", Tok.Warn)
                : points > 0 ? ($"Tu prends l'aggro plus souvent : +{word} par essai.", Tok.Warn) : ($"Tu prends moins l'aggro : −{word} par essai.", Tok.Good);
        }

        Control Panel(string label, List<double?> values, IBrush color, (string Text, IBrush Color) words, double? scale = null) => new StackPanel
        {
            Spacing = 6,
            Children = { Label(label), new TrendChart(values, tips, color, scale) { Clicked = Open }, T(words.Text, 12, words.Color, wrap: true).WithLineHeight(1.4) },
        };
        var dpsWords = DpsWords();
        var panels = new List<Control>
        {
            Panel("DPS", dps, Accent.Main, dpsWords),
            Panel("Durée du combat", durations, Tok.Info, DurationWords()),
        };
        if (shares.Any(v => v is not null)) panels.Add(Panel(tank ? "Aggro tenue (attaques de tank sur toi)" : "Aggro prise (attaques de tank sur toi)", shares, tank ? Tok.Good : Tok.Warn, AggroWords(), 1));

        var body = new StackPanel { Spacing = 12 };
        if (groups.Count > 1)
        {
            var pick = new WrapPanel();
            pick.Children.Add(T("Boss", 12, Tok.Muted).WithMargin(0, 0, 8, 4));
            foreach (var g in groups)
            {
                var key = g.Key;
                pick.Children.Add(Choice([($"{g.Key} · {g.Count()}", g == group, () => update(st => st.CombatBoss = key))]).WithMargin(0, 0, 6, 4));
            }
            body.Children.Add(pick);
        }
        var first = tries[0].Log.ImportedAtUtc.ToLocalTime();
        var last = tries[^1].Log.ImportedAtUtc.ToLocalTime();
        body.Children.Add(T($"{group.Key} : {char.ToLowerInvariant(dpsWords.Text[0])}{dpsWords.Text[1..^1]} ({Fmt.Plural(tries.Count, "essai")} du {first:dd/MM} au {last:dd/MM})." +
                            (tries.Count == 2 ? " Deux essais seulement : tendance à confirmer." : ""), 13, dpsWords.Color, FontWeight.SemiBold, wrap: true).WithLineHeight(1.4));
        var grid = new Avalonia.Controls.Primitives.UniformGrid { Columns = panels.Count };
        foreach (var p in panels) grid.Children.Add(p.WithMargin(0, 0, 18, 0));
        body.Children.Add(grid);
        body.Children.Add(T("Tendance (pointillés) : droite des moindres carrés sur tes essais gardés, le dernier en couleur. La durée dépend aussi du groupe ; " +
                            "l'aggro vient des coups du boss lus par le Pet Meter (v0.21.2 et plus). Survol : l'essai ; clic : l'ouvrir.", 11, Tok.Muted, wrap: true).WithLineHeight(1.4));
        return Card(body, $"Courbe d'apprentissage · {group.Key}", T(Fmt.Plural(tries.Count, "essai"), 12, Tok.Muted, mono: true));
    }

    /// <summary>
    /// Tendance d'une suite d'essais (0, 1, 2…) : droite des moindres carrés sur les valeurs connues, sa pente par essai, son
    /// ordonnée à l'origine et la moyenne ; null à moins de deux valeurs.
    /// </summary>
    static (double Slope, double Intercept, double Mean)? Trend(IReadOnlyList<double?> values)
    {
        var points = values.Select((v, i) => (X: (double)i, Y: v)).Where(p => p.Y is not null).Select(p => (p.X, Y: p.Y!.Value)).ToList();
        if (points.Count < 2) return null;
        var mx = points.Average(p => p.X);
        var my = points.Average(p => p.Y);
        var sxx = points.Sum(p => (p.X - mx) * (p.X - mx));
        if (sxx <= 0) return null;
        var slope = points.Sum(p => (p.X - mx) * (p.Y - my)) / sxx;
        return (slope, my - slope * mx, my);
    }

    /// <summary>
    /// Essais en barres (le plus ancien à gauche ; le dernier et le survolé en couleur, les autres pâlis ; un essai sans valeur :
    /// un tiret) et la tendance en pointillés ; échelle de 0 à la plus grande valeur, ou à <paramref name="scale"/> ; survol :
    /// l'essai.
    /// </summary>
    sealed class TrendChart(List<double?> values, List<string> tips, IBrush fill, double? scale = null) : HoverChart
    {
        readonly double peak = Math.Max(1e-9, scale ?? values.Max(v => v ?? 0));
        readonly (double Slope, double Intercept, double Mean)? trend = Trend(values);

        protected override Size MeasureOverride(Size available) => new(double.IsInfinity(available.Width) ? 200 : available.Width, 72);

        double Slot(Size size) => size.Width / Math.Max(1, values.Count);

        protected override int HitAt(Point p, Size size) =>
            values.Count == 0 || p.X < 0 || p.X >= size.Width ? -1 : Math.Min(values.Count - 1, (int)(p.X / Slot(size)));

        protected override string? TipOf(int i) => tips[i];

        protected override void Draw(DrawingContext ctx, Size size)
        {
            var slot = Slot(size);
            var bar = Math.Clamp(slot * 0.6, 3, 26);
            double Y(double v) => size.Height - 1 - Math.Clamp(v / peak, 0, 1) * (size.Height - 5);
            for (var i = 0; i < values.Count; i++)
            {
                if (i == Hovered) ctx.FillRectangle(Tok.HoverStrong, new Rect(i * slot, 0, slot, size.Height));
                var x = i * slot + (slot - bar) / 2;
                if (values[i] is not { } v)
                {
                    ctx.FillRectangle(Tok.Faint, new Rect(x, size.Height - 4, bar, 2));
                    continue;
                }
                var y = Y(v);
                ctx.FillRectangle(i == values.Count - 1 || i == Hovered ? fill : Tok.Alpha(fill, 0.45), new Rect(x, y, bar, Math.Max(1, size.Height - 1 - y)));
            }
            ctx.FillRectangle(Tok.Border, new Rect(0, size.Height - 1, size.Width, 1));  // ligne de base
            if (trend is { } t)
                ctx.DrawLine(new Pen(Tok.Text, 1.5, new DashStyle([4, 3], 0)),
                    new Point(slot / 2, Y(t.Intercept)), new Point((values.Count - 0.5) * slot, Y(t.Intercept + t.Slope * (values.Count - 1))));
        }
    }

    static IBrush LevelColor(Severity level) => level switch { Severity.Critical => Tok.Bad, Severity.Important => Tok.Warn, Severity.Advice => Tok.Info, _ => Tok.Text2 };

    Control CombatScreen()
    {
        var panel = new StackPanel();
        var import = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 4,
            Children =
            {
                Tip(Clickable(T("↻ derniers combats", 12, Accent.Main, FontWeight.SemiBold, mono: true), reloadCombats, hover: Tok.HoverStrong, padding: new Thickness(8, 2)),
                    "Reprendre les derniers combats du Pet Meter"),
                Clickable(T("+ captures…", 12, Accent.Main, FontWeight.SemiBold, mono: true), importCombat, hover: Tok.HoverStrong, padding: new Thickness(8, 2)),
            },
        };
        panel.Children.Add(SectionHeader("Combat · Pet Meter ou captures NotMeter", import, 20));
        if (Combat is null && combats.Count > 0)
        {
            panel.Children.Add(CombatHistory());
            return panel;
        }
        if (Combat is not { } cr)
        {
            var steps = new StackPanel { Spacing = 10, Margin = new Thickness(20, 16) };
            steps.Children.Add(T("Analyse un combat (mannequin ou boss) relevé par NotMeter : sorts lancés moins souvent que leur recharge le permet, " +
                "sorts de ta rotation jamais lancés, buffs mal entretenus, placement, et les vraies parts de dégâts de tes sorts " +
                "(elles remplacent alors la simulation dans le focus dégâts des Compétences).", 13, Tok.Text2, wrap: true).WithLineHeight(1.5));
            foreach (var (n, text) in new[]
                     {
                         ("1", "Dans NotMeter, ouvre « Détails du combat » sur ton combat."),
                         ("2", "Capture la fenêtre (Win + Maj + S, ou l'appareil photo de NotMeter). La liste des compétences défile : une capture par écran, jusqu'en bas."),
                         ("3", "« + captures… » et sélectionne-les toutes ensemble."),
                     })
                steps.Children.Add(ColumnsSpaced("24,*", 8, T(n, 13, Accent.Main, FontWeight.Bold, mono: true), T(text, 13, wrap: true)));
            steps.Children.Add(T("Le texte est lu sur ton PC par la reconnaissance de texte de Windows : rien n'est envoyé. NotMeter doit être en français. " +
                "Plus simple : laisse tourner le Pet Meter (v0.7.0 ou plus) pendant tes combats, ils arrivent ici tout seuls, avec tes lancers chronométrés, " +
                "tes combos ratés, tes temps morts et les dégâts subis ; « ↻ derniers combats » reprend ceux écrits depuis.",
                12, Tok.Muted, wrap: true).WithLineHeight(1.4));
            panel.Children.Add(steps);
            return panel;
        }
        panel.Children.Add(CombatDetail(cr));
        return panel;
    }

    bool IsOpen(string id) => s.Open.Contains(id);

    void Toggle(string id) => update(st => { if (!st.Open.Remove(id)) st.Open.Add(id); });

    /// <summary>
    /// Détail d'un combat, du plus important au plus fin : le DPS et ce qu'il faut retenir, au plus 3 choses à corriger,
    /// les dégâts et les recharges en graphiques, la frise du combat ; les tableaux complets et la méthode sont repliés.
    /// </summary>
    Control CombatDetail(CombatReport cr)
    {
        var log = cr.Log;
        var page = new StackPanel { Spacing = 14, Margin = new Thickness(20, 14, 20, 24) };
        page.Children.Add(Clickable(T(s.CombatGroup is not null ? $"‹ tous les combats · global de la séance ({log.Target})" : "‹ tous les combats", 13, Accent.Main),
            () => update(st => { st.CombatIndex = null; st.CombatGroup = null; st.CombatSkill = null; st.CombatList = true; }), hover: Tok.Hover, padding: new Thickness(0, 2)));

        // 0. Un onglet par joueur du combat (en groupe) : le groupe, toi, chaque allié avec la même page que la tienne.
        if (log.Players?.Where(p => !p.Me).ToList() is { Count: > 0 } others)
        {
            page.Children.Add(PlayerTabs(cr, others));
            if (GroupOpen(log)) { page.Children.Add(GroupView(log)); return page; }
            if (OpenAlly(log) is { } ally) { page.Children.Add(AllyView(log, ally)); return page; }
        }

        // 1. Résumé : le DPS, deux badges, quatre chiffres.
        var todo = cr.Findings.Where(f => f.Severity <= Severity.Advice).ToList();
        var idle = todo.FirstOrDefault(f => f.Title.StartsWith("Temps morts", StringComparison.Ordinal));
        if (Skin.Comfort) pageLead = CombatLead(cr, todo);
        var badges = new WrapPanel();
        if (log.Casts is { Count: > 0 })
            badges.Children.Add(Badge(idle is null ? "Bon rythme : aucune pause" : idle.Title, idle is null ? Tok.Good : Tok.Warn).WithMargin(0, 0, 8, 6));
        badges.Children.Add(Badge(todo.Count == 0 ? "✓ rien à corriger" : $"{todo.Count} point{(todo.Count > 1 ? "s" : "")} à corriger", todo.Count == 0 ? Tok.Good : Tok.Warn)
            .WithMargin(0, 0, 8, 6));
        var subtitle = s.CombatGroup is not null
            ? $"{log.Target} du {log.ImportedAtUtc.ToLocalTime():dd/MM HH:mm}, mis bout à bout · {log.Duration:0} s" + (log.Map is { } mapId ? $" · carte {mapId}" : "")
            : $"{log.Target} · {log.ImportedAtUtc.ToLocalTime():dd/MM HH:mm} · {log.Duration:0} s · " + (log.Source == "Pet Meter" ? "Pet Meter" : $"{log.Pages} capture{(log.Pages > 1 ? "s" : "")} NotMeter");
        var hero = Card(new StackPanel
        {
            Spacing = 10,
            Children =
            {
                T(subtitle, 13, Tok.Muted, wrap: true),
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, Children = { T(Fmt.Big(log.Dps), 44, Accent.Main, FontWeight.SemiBold, mono: true), T("DPS", 15, Tok.Text2) } },
                badges,
            },
        }, padding: new Thickness(22, 18));
        var kpis = new List<Control> { Kpi(log.Timeline is null ? "Dégâts" : $"Dégâts sur {Who(log)}", Fmt.Big(log.TotalDamage)), Kpi("Critique", cr.Crit is { } c ? Fmt.Pct(c) : "—") };
        if (log.Heals is not null || log.DamageTaken is not null)
        {
            kpis.Add(Kpi("Soins sur toi", Fmt.Big(log.Heals ?? 0), Tok.Good));
            kpis.Add(Kpi("Dégâts subis", Fmt.Big(log.DamageTaken ?? 0), log.DamageTaken is > 0 ? Tok.Warn : null));
        }
        else
        {
            kpis.Add(Kpi("Coups", log.Hits.ToString()));
            kpis.Add(cr.Back is { } b ? Kpi("De dos", Fmt.Pct(b)) : Kpi("Sorts lus", log.SkillCount > 0 ? $"{log.Skills.Count}/{log.SkillCount}" : $"{log.Skills.Count}"));
        }
        var kpiGrid = new Avalonia.Controls.Primitives.UniformGrid { Columns = 2, Rows = 2 };
        foreach (var k in kpis) kpiGrid.Children.Add(k.WithMargin(0, 0, 10, 10));
        // Présentation Confort : le DPS est déjà la phrase en tête de la page ; les quatre chiffres vont dans « Chiffres clés ».
        if (Skin.Comfort) { (kpiGrid.Columns, kpiGrid.Rows) = (4, 1); page.Children.Add(kpiGrid); }
        else page.Children.Add(Columns("*,*", hero, kpiGrid));
        if (log.Timeline is { Count: > 1 }) page.Children.Add(TargetTimeline(log));
        if (AggroAnalyzer.Analyze(log, db.Resolve(r.Character.ClassCode, log.Kind == "pvp" ? GameMode.PvP : GameMode.PvE), db) is { } aggro)
            page.Children.Add(AggroCard(log, aggro));
        else if (log.Kind == "boss")
        {
            // Sans carte, dire pourquoi : sinon on la cherche sans la trouver.
            var onMe = log.BossHits?.Count(h => h.To == "me") ?? 0;
            page.Children.Add(Card(T(log.BossHits is not { Count: > 0 } bh
                ? "Ce combat ne contient pas les coups du boss : il a été enregistré par un Pet Meter plus ancien que la v0.21.2 (ou le boss n'a frappé " +
                  "personne). Les combats de boss enregistrés avec le Pet Meter à jour montrent ici qui il frappe et chaque perte d'aggro."
                : $"Le boss ne visait personne de façon régulière avec ses attaques sur une seule cible ({Fmt.Plural(onMe, "coup")} sur toi sur {bh.Count}) : " +
                  "pas de tank à suivre sur ce combat. Si tu tankais, il visait surtout d'autres joueurs : regarde « Mécaniques du boss ».",
                12, Tok.Muted, wrap: true).WithLineHeight(1.5), "Aggro du boss", T("rien à montrer", 11, Tok.Muted, mono: true)));
        }
        if (log.Kind != "pvp" && AggroAnalyzer.Mechanics(log) is { } mechanics) page.Children.Add(BossMechanicsCard(log, mechanics));

        // 2. À corriger en priorité : au plus 3 cartes ; le reste replié.
        if (todo.Count > 0)
        {
            page.Children.Add(Label("À corriger en priorité"));
            var cards = new Avalonia.Controls.Primitives.UniformGrid { Columns = 3 };
            for (var i = 0; i < Math.Min(3, todo.Count); i++) cards.Children.Add(FixCard(cr, todo[i], i).WithMargin(0, 0, 12, 0));
            page.Children.Add(cards);
            if (todo.Count > 3)
                page.Children.Add(Expander(Fmt.Plural(todo.Count - 3, "autre conseil", "autres conseils"), IsOpen("combat:more"), () => Toggle("combat:more"), () =>
                {
                    var more = new StackPanel { Spacing = 10 };
                    foreach (var f in todo.Skip(3))
                        more.Children.Add(new StackPanel { Spacing = 3, Children = { T(f.Title, 13, Tok.Text, FontWeight.SemiBold, wrap: true), T(f.Detail, 12, Tok.Text2, wrap: true).WithLineHeight(1.4) } });
                    return more;
                }));
        }

        // 3. Où vont les dégâts, et les sorts à recharge en cases.
        page.Children.Add(DamageAndRecharge(cr, r.Character.ClassCode, true));
        var timed = cr.Skills.Where(x => x.Possible is not null).OrderByDescending(x => x.Spell?.Cooldown ?? 0).ToList();

        // 4. Frise de rotation (tes lancers, et ceux d'un joueur du groupe), puis chaque lancer des sorts à recharge et les pauses.
        if (log.Casts is { Count: > 2 } && log.Duration > 0) page.Children.Add(RotationStrip(log));
        if (log.Casts is { Count: > 2 } casts && log.Duration > 0)
        {
            var frise = new StackPanel { Spacing = 6 };
            var colors = new[] { Accent.Main, Tok.Info, Brush("#A57CF0"), Tok.Good, Brush("#E6C04A"), Brush("#F06BA8") };
            foreach (var (x, i) in timed.OrderByDescending(x => x.Skill.Uses).Take(6).Select((x, i) => (x, i)))
            {
                var track = new TimelineTrack(log.Duration);
                foreach (var t in casts.Where(cast => NotMeterReader.Key(cast.Name) == NotMeterReader.Key(x.Skill.Name))) track.Dot(t.T, colors[i % colors.Length]);
                frise.Children.Add(ColumnsSpaced("190,*", 10, WithIcon(SkillIcon(x.Skill.Name), T(x.Skill.Name, 12, Tok.Text2)), new Border { Background = Tok.Frame, CornerRadius = new CornerRadius(3), Child = track }));
            }
            var pauses = new TimelineTrack(log.Duration);
            var gaps = 0;
            foreach (var (a, b) in casts.Zip(casts.Skip(1)))
                if (b.T - a.T > 2.5) { pauses.Span(a.T, b.T, Tok.Alpha(Tok.Warn, 0.6)); gaps++; }
            frise.Children.Add(ColumnsSpaced("190,*", 10, T("Pauses de plus de 2,5 s", 12, gaps > 0 ? Tok.Warn : Tok.Good),
                new Border { Background = Tok.Frame, CornerRadius = new CornerRadius(3), Child = pauses }));
            var axis = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,*") };
            axis.Children.Add(T("0 s", 11, Tok.Muted, mono: true));
            var mid = T($"{log.Duration / 2:0} s", 11, Tok.Muted, mono: true).Centered();
            Grid.SetColumn(mid, 1);
            axis.Children.Add(mid);
            var end = T($"{log.Duration:0} s", 11, Tok.Muted, mono: true).AlignRight();
            Grid.SetColumn(end, 2);
            axis.Children.Add(end);
            frise.Children.Add(ColumnsSpaced("190,*", 10, new Control(), axis));
            page.Children.Add(Card(frise, "Déroulé du combat", T(gaps == 0 ? "aucune pause de plus de 2,5 s" : $"{gaps} pause{(gaps > 1 ? "s" : "")}", 12, gaps == 0 ? Tok.Good : Tok.Warn)));
        }

        // 5. Replié : tous les chiffres, la méthode, la suppression.
        var folded = new StackPanel { Spacing = 4 };
        folded.Children.Add(Expander($"Tous les chiffres : {cr.Skills.Count} sorts" + (cr.Buffs.Count > 0 ? $" et {cr.Buffs.Count} buffs" : ""), IsOpen("combat:all"), () => Toggle("combat:all"), () => CombatTables(cr)));
        folded.Children.Add(Expander("Comment c'est calculé", IsOpen("combat:how"), () => Toggle("combat:how"), () =>
        {
            var how = new StackPanel { Spacing = 8 };
            foreach (var f in cr.Findings.Where(f => f.Severity == Severity.Info))
                how.Children.Add(T($"{f.Title} — {f.Detail}", 12, Tok.Text2, wrap: true).WithLineHeight(1.4));
            how.Children.Add(T("Lancers possibles = durée du combat ÷ recharge du sort (+1 au départ), sans réduction de recharge ; un sort qui ne part qu'après un autre " +
                "(Jugement après un coup de bouclier) est compté sur ses vraies occasions. Chaque utilisation envoie deux messages (le lancer, puis sa suite) : " +
                "comptés une fois. « Simulé » = part de dégâts prévue par la rotation simulée.", 12, Tok.Muted, wrap: true).WithLineHeight(1.4));
            return how;
        }));
        if (s.CombatGroup is null && s.CombatIndex is int shown && shown < combats.Count)
        {
            var path = combats[shown].Path;
            folded.Children.Add(Clickable(T("supprimer ce combat", 12, Tok.Muted), () => deleteCombat(path), hover: Tok.Hover, padding: new Thickness(0, 6)));
        }
        page.Children.Add(new Border { BorderBrush = Tok.Border, BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(0, 10, 0, 0), Child = folded });
        return page;
    }

    /// <summary>La cible principale d'un combat du Pet Meter, pour les phrases : « le boss », « le mannequin »…</summary>
    static string Who(CombatLog log) => log.Kind switch { "boss" => "le boss", "dummy" => "le mannequin", "pvp" => "le joueur", _ => "la cible" };

    /// <summary>
    /// Quand tu frappais la cible principale (le boss), et combien : tes dégâts sur elle seconde par seconde (un trou =
    /// une seconde sans coup), puis où ce moment se place dans le combat entier (adds et monstres d'avant compris).
    /// </summary>
    Control TargetTimeline(CombatLog log)
    {
        var values = log.Timeline!;
        var who = Who(log);
        var idle = values.Count(v => v <= 0);
        var chart = new Histogram(values, Accent.Main) { Height = 90 };
        var mid = values.Count / 2;
        var axis = ColumnsSpaced("*,*,*", 0, T("0 s", 11, Tok.Muted, mono: true), T(Duration(mid), 11, Tok.Muted, mono: true).Centered(),
            T(Duration(values.Count), 11, Tok.Muted, mono: true).AlignRight());
        var charts = new StackPanel { Spacing = 6, Children = { chart } };
        (Control Strip, Control Text)? survival = log.TakenTimeline is not null || log.HealsTimeline is not null ? Survival(log, values.Count) : null;
        if (survival is not null) charts.Children.Add(survival.Value.Strip);
        charts.Children.Add(axis);
        var text = new StackPanel { Spacing = 4 };
        text.Children.Add(T($"De ton premier à ton dernier coup sur {who} : {Duration(log.Duration)}, {Fmt.Big(log.TotalDamage)} dégâts, " +
                            $"{Fmt.Big(log.Dps)} par seconde.", 13, Tok.Text, wrap: true));
        if (log.WholeDuration is { } whole && log.FocusOffset is { } offset && whole - log.Duration >= 1)
            text.Children.Add(T($"Le combat entier a duré {Duration(whole)} ({Fmt.Big(log.WholeDamage ?? 0)} dégâts, adds et monstres compris) ; " +
                                $"tu as commencé à frapper {who} à {Duration(offset)}. Le reste de l'écran ne compte que {who}.", 12, Tok.Text2, wrap: true).WithLineHeight(1.4));
        if (idle > 0)
            text.Children.Add(T($"{idle} s sans coup sur {who} : mécanique, déplacement, adds ou temps mort.", 12, idle * 10 > values.Count ? Tok.Warn : Tok.Muted, wrap: true));
        if (survival is not null) text.Children.Add(survival.Value.Text);
        return Card(new StackPanel { Spacing = 8, Children = { charts, text } }, $"Tes dégâts sur {who}, seconde par seconde",
            T($"pic {Fmt.Big(values.Max())}/s", 11, Tok.Muted, mono: true));
    }

    /// <summary>
    /// Ta survie sous la courbe de tes dégâts (Pet Meter : dégâts reçus et soins reçus seconde par seconde, sur le même axe) :
    /// la bande, et en mots le total, la part des dégâts reçus que les soins ont rendue, et le pire passage (5 s d'affilée).
    /// </summary>
    (Control Strip, Control Text) Survival(CombatLog log, int seconds)
    {
        var taken = log.TakenTimeline ?? [];
        var heals = log.HealsTimeline ?? [];
        static double At(List<double> v, int i) => i < v.Count ? v[i] : 0;
        var takenTotal = Enumerable.Range(0, seconds).Sum(i => At(taken, i));
        var healsTotal = Enumerable.Range(0, seconds).Sum(i => At(heals, i));
        var lines = new StackPanel { Spacing = 4 };
        lines.Children.Add(T("Sous la courbe, ta survie : soins reçus vers le haut (vert), dégâts reçus vers le bas (orange), même échelle. Survol : la seconde.",
            12, Tok.Muted, wrap: true).WithLineHeight(1.4));
        if (takenTotal <= 0)
            lines.Children.Add(T($"Aucun dégât reçu pendant ce combat ({Fmt.Big(healsTotal)} soins reçus).", 12, Tok.Good, wrap: true));
        else
        {
            var window = Math.Min(5, seconds);
            var (worst, start) = Enumerable.Range(0, Math.Max(1, seconds - window + 1))
                .Select(i => (Sum: Enumerable.Range(i, window).Sum(k => At(taken, k)), Start: i)).MaxBy(x => x.Sum);
            var healed = Enumerable.Range(start, window).Sum(k => At(heals, k));
            var cover = healsTotal / takenTotal;
            lines.Children.Add(T($"{Fmt.Big(takenTotal)} dégâts reçus, {Fmt.Big(healsTotal)} soins reçus : les soins ont rendu {Fmt.Pct(cover)} de ce que tu as pris.",
                12, Tok.Text2, wrap: true).WithLineHeight(1.4));
            lines.Children.Add(T($"Pire passage : {Fmt.Big(worst)} dégâts reçus en {window} s à partir de {Duration(start)} (soins pendant ce temps : {Fmt.Big(healed)}).",
                12, healed < 0.5 * worst ? Tok.Warn : Tok.Text2, wrap: true).WithLineHeight(1.4));
        }
        return (new SurvivalStrip(taken, heals, seconds), lines);
    }

    /// <summary>Instant précis d'un combat, au dixième : « 42,3 s », « 1 min 07,5 ».</summary>
    static string Clock(double t)
    {
        var fr = System.Globalization.CultureInfo.GetCultureInfo("fr-FR");
        var sign = t < 0 ? "−" : "";
        t = Math.Abs(t);
        return t < 60 ? $"{sign}{t.ToString("0.0", fr)} s" : $"{sign}{(int)t / 60} min {(t % 60).ToString("00.0", fr)}";
    }

    /// <summary>
    /// Graphique dessiné directement (léger : pas un élément par lancer ni par seconde) dont le survol montre une bulle, dessinée
    /// elle aussi : <see cref="HitAt"/> dit quel élément est sous la souris, <see cref="TipOf"/> ce qu'en dit la bulle (première
    /// ligne en clair, les suivantes plus pâles) ; un clic sur un élément appelle <see cref="Clicked"/> s'il est donné.
    /// </summary>
    abstract class HoverChart : Control
    {
        static readonly Avalonia.Input.Cursor HandCursor = new(Avalonia.Input.StandardCursorType.Hand);
        static readonly Typeface SansFace = new(Fonts.Sans);
        static readonly Typeface MonoFace = new(Fonts.Mono);
        Point? pointer;

        /// <summary>Dessiné après ses voisins : une bulle qui déborde du graphique passe au-dessus du texte d'en dessous.</summary>
        protected HoverChart() => ZIndex = 1;

        /// <summary>Élément survolé (-1 : aucun).</summary>
        protected int Hovered { get; private set; } = -1;
        public Action<int>? Clicked { get; init; }

        protected abstract int HitAt(Point p, Size size);
        protected abstract string? TipOf(int index);
        protected abstract void Draw(DrawingContext ctx, Size size);

        /// <summary>Texte à dessiner ; avec <paramref name="maxWidth"/>, sur une ligne coupée de points de suspension.</summary>
        protected static FormattedText Text(string text, double size, IBrush color, bool mono = false, double maxWidth = 0)
        {
            var t = new FormattedText(text, System.Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight, mono ? MonoFace : SansFace, size, color);
            if (maxWidth > 0)
            {
                t.MaxTextWidth = maxWidth;
                t.MaxLineCount = 1;
                t.Trimming = TextTrimming.CharacterEllipsis;
            }
            return t;
        }

        protected override void OnPointerMoved(Avalonia.Input.PointerEventArgs e)
        {
            base.OnPointerMoved(e);
            pointer = e.GetPosition(this);
            var hit = HitAt(pointer.Value, Bounds.Size);
            if (hit != Hovered)
            {
                Hovered = hit;
                if (hit >= 0 && Clicked is not null) Cursor = HandCursor;
                else ClearValue(CursorProperty);
            }
            InvalidateVisual();
        }

        protected override void OnPointerExited(Avalonia.Input.PointerEventArgs e)
        {
            base.OnPointerExited(e);
            pointer = null;
            Hovered = -1;
            ClearValue(CursorProperty);
            InvalidateVisual();
        }

        protected override void OnPointerPressed(Avalonia.Input.PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            if (Clicked is null || Hovered < 0 || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
            e.Handled = true;
            Clicked(Hovered);
        }

        public sealed override void Render(DrawingContext ctx)
        {
            var size = Bounds.Size;
            ctx.FillRectangle(Brushes.Transparent, new Rect(size));  // toute la surface réagit au survol
            Draw(ctx, size);
            if (pointer is not { } p || Hovered < 0 || TipOf(Hovered) is not { Length: > 0 } tip) return;
            var lines = tip.Split('\n').Select((l, i) => Text(l, 12, i == 0 ? Tok.Text : Tok.Text2)).ToList();
            var w = lines.Max(l => l.Width) + 18;
            var h = lines.Sum(l => l.Height) + 10;
            // À droite de la souris, sinon à gauche, sinon dans la largeur du graphique (un graphique étroit, côte à côte avec d'autres).
            var x = p.X + 16 + w <= size.Width ? p.X + 16 : p.X - 16 - w >= 0 ? p.X - 16 - w : Math.Clamp(p.X - w / 2, 0, Math.Max(0, size.Width - w));
            var y = Math.Max(0, Math.Min(p.Y - h / 2, size.Height - h));
            ctx.DrawRectangle(Tok.HoverStrong, new Pen(Tok.Faint), new RoundedRect(new Rect(x, y, w, h), 3));
            var ty = y + 5;
            foreach (var l in lines)
            {
                ctx.DrawText(l, new Point(x + 9, ty));
                ty += l.Height;
            }
        }
    }

    /// <summary>
    /// Ta survie seconde par seconde, sous la courbe de tes dégâts et sur le même axe : soins reçus vers le haut (vert), dégâts
    /// reçus vers le bas (orange), sur une même échelle ; survol : la seconde.
    /// </summary>
    sealed class SurvivalStrip(List<double> taken, List<double> heals, int seconds) : HoverChart
    {
        readonly double peak = Math.Max(1e-9, Math.Max(taken.DefaultIfEmpty(0).Max(), heals.DefaultIfEmpty(0).Max()));

        static double At(List<double> v, int i) => i < v.Count ? v[i] : 0;

        protected override Size MeasureOverride(Size available) => new(double.IsInfinity(available.Width) ? 300 : available.Width, 56);

        protected override int HitAt(Point p, Size size) =>
            seconds <= 0 || p.X < 0 || p.X >= size.Width ? -1 : Math.Min(seconds - 1, (int)(p.X / (size.Width / seconds)));

        protected override string? TipOf(int i) => $"à {Duration(i)}\n{Fmt.Big(At(taken, i))} dégâts reçus · {Fmt.Big(At(heals, i))} soins reçus";

        protected override void Draw(DrawingContext ctx, Size size)
        {
            var w = size.Width / Math.Max(1, seconds);
            var gap = w >= 4 ? 1 : 0;
            var mid = Math.Round(size.Height / 2);
            var half = mid - 1;
            if (Hovered >= 0) ctx.FillRectangle(Tok.HoverStrong, new Rect(Hovered * w, 0, Math.Max(1, w), size.Height));
            for (var i = 0; i < seconds; i++)
            {
                var up = At(heals, i) / peak * half;
                var down = At(taken, i) / peak * half;
                if (up > 0) ctx.FillRectangle(Tok.Good, new Rect(i * w, mid - up, Math.Max(1, w - gap), up));
                if (down > 0) ctx.FillRectangle(Tok.Warn, new Rect(i * w, mid + 1, Math.Max(1, w - gap), down));
            }
            ctx.FillRectangle(Tok.Border, new Rect(0, mid, size.Width, 1));  // ligne de base
        }
    }

    /// <summary>Nom d'un joueur du combat : son nom, sinon « Templier 2 » (classe et numéro dans sa classe).</summary>
    string PlayerName(CombatPlayer p) =>
        p.Name ?? (p.ClassCode is { } code && db.FindClass(code)?.Name is { } cls && p.Number is { } n ? $"{cls} {n}" : "joueur inconnu");

    /// <summary>Clé d'un joueur du combat (choix gardés d'un affichage à l'autre) : son nom, sinon sa classe et son numéro.</summary>
    static string PlayerKey(CombatPlayer p) => p.Name ?? $"{p.ClassCode}{p.Number}";

    /// <summary>
    /// Frise de rotation : tes lancers sur une ligne (un trait par lancer, une couleur par sort), et en dessous ceux d'un joueur
    /// du groupe sur le même combat (par défaut le meilleur DPS de ta classe, sinon le meilleur DPS) ; survol : le sort et
    /// l'instant. Un même sort a la même couleur sur les deux lignes ; en mots, le rythme de chacun et, entre joueurs de la
    /// même classe, les sorts que l'un lance plus souvent que l'autre.
    /// </summary>
    Control RotationStrip(CombatLog log, CombatPlayer? forced = null)
    {
        var others = log.Players?.Where(p => !p.Me && p.Casts is { Count: > 2 }).ToList() ?? [];
        var rival = (forced is { Casts.Count: > 2 } ? forced : null) ?? others.FirstOrDefault(p => PlayerKey(p) == s.CombatRival)
                    ?? others.Where(p => p.ClassCode == r.Character.ClassCode).MaxBy(p => p.Dps) ?? others.MaxBy(p => p.Dps);
        // Face à un autre joueur, tes lancers tels que le Pet Meter les date pour le groupe (même départ : le premier coup de
        // quiconque sur la cible) ; seul, ceux de ton combat (départ : ton premier coup).
        var meCasts = rival is not null && log.Players!.FirstOrDefault(p => p.Me)?.Casts is { Count: > 2 } own ? own : log.Casts!;
        var lines = new List<(string Name, IBrush Color, List<CombatCast> Casts, string? Class)> { ("Toi", Accent.Main, meCasts, r.Character.ClassCode) };
        if (rival is not null) lines.Add((PlayerName(rival), Tok.Text, rival.Casts!, rival.ClassCode));
        var start = Math.Min(0, lines.Min(l => l.Casts[0].T));
        var end = Math.Max(rival is not null ? log.GroupDuration ?? log.Duration : log.Duration, lines.Max(l => l.Casts[^1].T));

        // Une couleur par sort pour les plus lancés (sur les deux lignes), la couleur secondaire d'abord ; les autres en gris.
        var palette = AccentTheme.All.Select(a => a.Main).Where(b => !ReferenceEquals(b, Accent.Main)).Prepend(Accent.Main).ToList();
        var colors = lines.SelectMany(l => l.Casts).GroupBy(c => c.Code).OrderByDescending(g => g.Count()).Take(palette.Count)
            .Select((g, i) => (g.Key, Brush: palette[i])).ToDictionary(x => x.Key, x => x.Brush);
        var lanes = new TimeLanes(start, end, 130);
        foreach (var (name, color, casts, _) in lines)
            lanes.Lane(name, color, casts.Select((c, i) => new TimeLanes.Mark(c.T, colors.GetValueOrDefault(c.Code) ?? Tok.Faint,
                $"{c.Name}\n{name} · à {Clock(c.T)}" + (i > 0 ? $" · {Clock(c.T - casts[i - 1].T)} après le lancer d'avant" : ""))));

        var body = new StackPanel { Spacing = 10 };
        if (others.Count > 1 && forced is null)
        {
            var pick = new WrapPanel();
            pick.Children.Add(T("Comparer à", 12, Tok.Muted).WithMargin(0, 0, 8, 4));
            foreach (var p in others.OrderByDescending(p => p.Dps))
            {
                var key = PlayerKey(p);
                pick.Children.Add(Choice([($"{PlayerName(p)} · {Fmt.Big(p.Dps)}", p == rival, () => update(st => st.CombatRival = key))]).WithMargin(0, 0, 6, 4));
            }
            body.Children.Add(pick);
        }
        body.Children.Add(lanes);

        // Légende : par ligne, les sorts en couleur et leur nombre de lancers.
        var legend = new StackPanel { Spacing = 4 };
        foreach (var (name, color, casts, cls) in lines)
        {
            var wrap = new WrapPanel();
            wrap.Children.Add(T(name, 12, color, FontWeight.SemiBold).WithMargin(0, 0, 10, 2));
            foreach (var g in casts.GroupBy(c => c.Code).Where(g => colors.ContainsKey(g.Key)).OrderByDescending(g => g.Count()))
            {
                var item = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, Margin = new Thickness(0, 0, 12, 2) };
                item.Children.Add(new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(2), Background = colors[g.Key], VerticalAlignment = VerticalAlignment.Center });
                if (SpellIcon(g.First().Name, g.Key, cls, 16) is { } icon) item.Children.Add(icon);
                item.Children.Add(T(g.First().Name, 12, Tok.Text2));
                item.Children.Add(T($"×{g.Count()}", 11, Tok.Muted, mono: true));
                wrap.Children.Add(item);
            }
            var rest = casts.Count(c => !colors.ContainsKey(c.Code));
            if (rest > 0) wrap.Children.Add(T($"gris : {Fmt.Plural(rest, "autre lancer", "autres lancers")}", 12, Tok.Muted).WithMargin(0, 0, 0, 2));
            legend.Children.Add(wrap);
        }
        body.Children.Add(legend);

        // En mots : le rythme de chacun ; entre joueurs de la même classe, les sorts lancés nettement plus par l'un que par l'autre.
        static string Pace(List<CombatCast> casts)
        {
            var gaps = casts.Zip(casts.Skip(1)).Select(x => x.Second.T - x.First.T).ToList();
            var pauses = gaps.Count(g => g > 2.5);
            var minutes = Math.Max(1, casts[^1].T - casts[0].T) / 60;
            return $"{Fmt.Plural(casts.Count, "lancer")} ({Fmt.Num(Math.Round(casts.Count / minutes, 1))} par minute), " +
                   (pauses == 0 ? "aucune pause de plus de 2,5 s" : $"{Fmt.Plural(pauses, "pause")} de plus de 2,5 s (la plus longue : {Clock(gaps.Max())})");
        }
        var words = new StackPanel { Spacing = 4 };
        foreach (var (name, _, casts, _) in lines) words.Children.Add(T($"{name} : {Pace(casts)}.", 12, Tok.Text2, wrap: true).WithLineHeight(1.4));
        if (rival is not null && rival.ClassCode == r.Character.ClassCode)
        {
            var mine = meCasts.GroupBy(c => c.Name).ToDictionary(g => g.Key, g => g.Count());
            var theirs = rival.Casts!.GroupBy(c => c.Name).ToDictionary(g => g.Key, g => g.Count());
            var both = mine.Keys.Union(theirs.Keys).Select(k => (Name: k, Me: mine.GetValueOrDefault(k), Them: theirs.GetValueOrDefault(k))).ToList();
            var more = both.Where(x => x.Them - x.Me >= 2).OrderByDescending(x => x.Them - x.Me).Take(3).ToList();
            var less = both.Where(x => x.Me - x.Them >= 2).OrderByDescending(x => x.Me - x.Them).Take(3).ToList();
            var them = lines[1].Name;
            if (more.Count > 0)
                words.Children.Add(T($"{them} lance plus souvent : " + string.Join(", ", more.Select(x => $"{x.Name} ({x.Them} fois, toi {x.Me})")) + ".",
                    12, Tok.Warn, wrap: true).WithLineHeight(1.4));
            if (less.Count > 0)
                words.Children.Add(T("Tu lances plus souvent : " + string.Join(", ", less.Select(x => $"{x.Name} ({x.Me} fois, {them} {x.Them})")) + ".",
                    12, Tok.Text2, wrap: true).WithLineHeight(1.4));
            if (more.Count == 0 && less.Count == 0)
                words.Children.Add(T($"Mêmes sorts, à peu près autant de fois que {them}.", 12, Tok.Good, wrap: true));
        }
        else if (rival is not null)
            words.Children.Add(T($"{lines[1].Name} n'est pas de ta classe : compare surtout le rythme (lancers par minute, pauses).", 12, Tok.Muted, wrap: true));
        else
            words.Children.Add(T("Seul ou sans les lancers des autres joueurs (Pet Meter v0.21.1 et plus, en groupe) : ta ligne seule.", 12, Tok.Muted, wrap: true));
        body.Children.Add(words);
        var title = rival is null ? "Frise de rotation" : $"Frise de rotation · toi et {lines[1].Name}";
        return Card(body, title, T("survol : le sort et l'instant", 11, Tok.Muted, mono: true));
    }

    /// <summary>
    /// Icône d'un sort par son nom (et son code s'il est connu) : celle de ta compétence pour ta classe ; pour un autre joueur,
    /// celle d'un perso de sa classe importé sur ce PC (<see cref="KnownSkillIcons"/>). Rien si l'icône manque (pas d'espace
    /// réservé).
    /// </summary>
    Control? SpellIcon(string name, long? code, string? classCode, double size = 16)
    {
        if ((classCode is null || classCode == r.Character.ClassCode) && SkillIcon(name, size, false) is { } own) return own;
        var (byId, byName) = KnownSkillIcons();
        var key = $"{classCode}|{GameDatabase.NormalizeLabel(name)}";
        var url = code is { } c && byId.TryGetValue(c / 10000 * 10000, out var byCode) ? byCode
            : byName.TryGetValue(key, out var named) ? named
            : SpellCodes().TryGetValue(key, out var spell) && byId.TryGetValue(spell, out var bySpell) ? bySpell : null;
        return url is null ? null : IconCache.Box(url, size, Tok.Border, Tok.Frame);
    }

    /// <summary>« CLASSE|nom » d'un sort des données → son code de compétence (sans variante) : de là, son icône par <see cref="KnownSkillIcons"/>.</summary>
    Dictionary<string, long> SpellCodes() => spellCodes ??= db.Spells
        .GroupBy(x => $"{x.Value.Class}|{GameDatabase.NormalizeLabel(x.Value.Name)}")
        .ToDictionary(g => g.Key, g => g.Min(x => x.Key) / 10000 * 10000);
    Dictionary<string, long>? spellCodes;

    /// <summary>
    /// Icônes des compétences de tous les persos importés sur ce PC (fiches de %APPDATA%\Aion2Builder\characters, toutes
    /// classes), par code de compétence et par « CLASSE|nom » : un sort d'un autre joueur a son icône dès qu'un perso de sa classe
    /// a été importé. Relu seulement quand le dossier change (vérifié une fois par affichage).
    /// </summary>
    (Dictionary<long, string> ById, Dictionary<string, string> ByName) KnownSkillIcons()
    {
        if (iconsChecked) return (iconIndex.ById, iconIndex.ByName);
        iconsChecked = true;
        try
        {
            var dir = new DirectoryInfo(AppPaths.CharactersDir);
            var files = dir.Exists ? dir.GetFiles("*.json") : [];
            var stamp = string.Join("|", files.Select(f => $"{f.Name}:{f.LastWriteTimeUtc.Ticks}"));
            if (stamp == iconIndex.Stamp) return (iconIndex.ById, iconIndex.ByName);
            var byId = new Dictionary<long, string>();
            var byName = new Dictionary<string, string>();
            foreach (var file in files)
            {
                try
                {
                    using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllBytes(file.FullName));
                    var root = doc.RootElement;
                    if (!root.TryGetProperty("classCode", out var cls) || !root.TryGetProperty("skills", out var skills)
                        || skills.ValueKind != System.Text.Json.JsonValueKind.Array) continue;
                    foreach (var k in skills.EnumerateArray())
                    {
                        if (!k.TryGetProperty("icon", out var icon) || icon.ValueKind != System.Text.Json.JsonValueKind.String || icon.GetString() is not { Length: > 0 } url) continue;
                        if (k.TryGetProperty("id", out var id) && id.TryGetInt64(out var skillId)) byId.TryAdd(skillId, url);
                        if (k.TryGetProperty("name", out var n) && n.ValueKind == System.Text.Json.JsonValueKind.String)
                            byName.TryAdd($"{cls.GetString()}|{GameDatabase.NormalizeLabel(n.GetString()!)}", url);
                    }
                }
                catch (Exception ex) when (ex is System.Text.Json.JsonException or IOException or UnauthorizedAccessException or InvalidOperationException or FormatException)
                {
                    // Fiche abîmée ou d'un ancien format : ignorée.
                }
            }
            iconIndex = (stamp, byId, byName);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return (iconIndex.ById, iconIndex.ByName);
    }
    static (string? Stamp, Dictionary<long, string> ById, Dictionary<string, string> ByName) iconIndex = (null, [], []);
    bool iconsChecked;

    /// <summary>Icône du sort qu'un conseil nomme (« Lame déferlante » : …) ; rien sinon.</summary>
    Control? FindingIcon(string title, string? classCode, double size = 16) =>
        Regex.Match(title, "«\\s*(.+?)\\s*»") is { Success: true } m ? SpellIcon(m.Groups[1].Value, null, classCode, size) : null;

    /// <summary>Infobulle d'un joueur du combat : ses dégâts, puis ses sorts principaux avec leur icône, leur part de ses dégâts et leurs lancers.</summary>
    Control PlayerTip(CombatPlayer p, string head)
    {
        var panel = new StackPanel { Spacing = 4 };
        panel.Children.Add(T(head, 12, Tok.Text));
        if (p.Skills.Count > 0) panel.Children.Add(Label("Sorts principaux").WithMargin(0, 4, 0, 0));
        foreach (var k in p.Skills.Take(6))
            panel.Children.Add(ColumnsSpaced("220,44,40", 8, WithIcon(SpellIcon(k.Name, null, p.ClassCode, 16), T(k.Name, 12, Tok.Text2), 6),
                T(Fmt.Pct(k.Share), 12, Tok.Text, mono: true).AlignRight(), T(k.Casts > 0 ? $"{k.Casts}×" : "", 11, Tok.Muted, mono: true).AlignRight()));
        return panel;
    }

    /// <summary>
    /// Frise à plusieurs lignes sur un même axe de temps : nom de la ligne à gauche, un trait par lancer à sa couleur (plus haut
    /// quand il pèse plus : poids de 0 à 1), les temps en dessous ; survol : la bulle du trait le plus proche (à 6 px près) et
    /// un trait vertical à son instant sur toutes les lignes.
    /// </summary>
    sealed class TimeLanes(double start, double end, double labelWidth = 150) : HoverChart
    {
        public sealed record Mark(double T, IBrush Color, string Tip, double Weight = 1);

        readonly List<(string Name, IBrush Color, List<Mark> Marks)> lanes = [];
        const double Row = 24, Axis = 18;
        /// <summary>Numéro d'un trait : ligne × Stride + rang dans la ligne.</summary>
        const int Stride = 1_000_000;

        public TimeLanes Lane(string name, IBrush color, IEnumerable<Mark> marks)
        {
            lanes.Add((name, color, marks.OrderBy(m => m.T).ToList()));
            return this;
        }

        protected override Size MeasureOverride(Size available) => new(double.IsInfinity(available.Width) ? 400 : available.Width, lanes.Count * Row + Axis);

        double X(double t, double width) => labelWidth + 4 + Math.Clamp((t - start) / Math.Max(1, end - start), 0, 1) * Math.Max(1, width - labelWidth - 8);

        protected override int HitAt(Point p, Size size)
        {
            var lane = (int)Math.Floor(p.Y / Row);
            if (p.X < labelWidth || lane < 0 || lane >= lanes.Count) return -1;
            var marks = lanes[lane].Marks;
            var best = -1;
            var distance = 6.0;
            for (var j = 0; j < marks.Count; j++)
            {
                var d = Math.Abs(X(marks[j].T, size.Width) - p.X);
                if (d <= distance) (distance, best) = (d, j);
            }
            return best < 0 ? -1 : lane * Stride + best;
        }

        protected override string? TipOf(int index) => lanes[index / Stride].Marks[index % Stride].Tip;

        protected override void Draw(DrawingContext ctx, Size size)
        {
            var (hoverLane, hoverMark) = Hovered >= 0 ? (Hovered / Stride, Hovered % Stride) : (-1, -1);
            for (var i = 0; i < lanes.Count; i++)
            {
                var (name, color, marks) = lanes[i];
                var y = i * Row;
                var label = Text(name, 12, color, maxWidth: labelWidth - 10);
                ctx.DrawText(label, new Point(0, y + (Row - label.Height) / 2));
                ctx.DrawRectangle(Tok.Frame, null, new RoundedRect(new Rect(labelWidth, y + 3, Math.Max(0, size.Width - labelWidth), Row - 6), 3));
                // Traits de 2 px, affinés jusqu'à 1 px quand les lancers se serrent (un combat de 3 min en compte des centaines).
                var tick = Math.Clamp((size.Width - labelWidth - 8) / Math.Max(1, marks.Count) * 0.6, 1, 2);
                for (var j = 0; j < marks.Count; j++)
                {
                    var m = marks[j];
                    var h = 6 + 10 * Math.Clamp(m.Weight, 0, 1);
                    var on = i == hoverLane && j == hoverMark;
                    var w = on ? 3 : tick;
                    ctx.FillRectangle(on ? Tok.Text : m.Color, new Rect(X(m.T, size.Width) - w / 2, y + (Row - h) / 2, w, h));
                }
            }
            if (hoverLane >= 0)
                ctx.FillRectangle(Tok.Alpha(Tok.Text, 0.3), new Rect(X(lanes[hoverLane].Marks[hoverMark].T, size.Width) - 0.5, 0, 1, lanes.Count * Row));
            // Axe : début, milieu, fin.
            var ay = lanes.Count * Row + 3;
            var first = Text(Duration(start), 11, Tok.Muted, mono: true);
            var middle = Text(Duration((start + end) / 2), 11, Tok.Muted, mono: true);
            var last = Text(Duration(end), 11, Tok.Muted, mono: true);
            var x0 = labelWidth + 4;
            var x1 = Math.Max(x0, size.Width - 4);
            ctx.DrawText(first, new Point(x0, ay));
            ctx.DrawText(middle, new Point((x0 + x1 - middle.Width) / 2, ay));
            ctx.DrawText(last, new Point(x1 - last.Width, ay));
        }
    }

    /// <summary>
    /// « Aggro du boss » : la part de ses attaques de tank (celles qui visent d'habitude une seule cible, toi) que tu as prises,
    /// chaque perte d'aggro (qui, quand, combien de temps, ton sort de menace prêt ou non), et à part ses mécaniques (zone,
    /// cible au hasard) qui ne sont pas des pertes d'aggro.
    /// </summary>
    Control AggroCard(CombatLog log, AggroReport a)
    {
        var who = Who(log);
        var panel = new StackPanel { Spacing = 8 };
        var color = a.YouAreTank ? (a.Share >= 0.95 ? Tok.Good : a.Share >= 0.8 ? Tok.Warn : Tok.Bad) : (a.OnYou > 0 ? Tok.Warn : Tok.Good);
        var head = a.YouAreTank
            ? $"Tu as pris {a.OnYou} des {a.TankAttacks} attaques de tank de {who} ({Fmt.Pct(a.Share)}) : " +
              (a.Losses.Count == 0 ? "aggro tenue tout le combat." : $"{Fmt.Plural(a.Losses.Count, "perte")} d'aggro.")
            : a.OnYou > 0 ? $"{who} t'a visé {Fmt.Plural(a.OnYou, "fois", "fois")} avec ses attaques de tank : tu as pris l'aggro."
            : $"{who} n'a jamais visé que le tank avec ses attaques de tank.";
        panel.Children.Add(T(head, 13, color, FontWeight.SemiBold, wrap: true));
        foreach (var l in a.Losses)
        {
            var span = l.End - l.Start >= 1 ? $" pendant {Duration(l.End - l.Start)}" : "";
            var inlines = new InlineCollection { new Run($"à {Duration(l.Start)} : {who} a frappé {l.Who}{span} ({Fmt.Plural(l.Attacks, "attaque")}, {Fmt.Big(l.Damage)} dégâts)") };
            if (l.Taunt is { } taunt)
            {
                // Ton sort de menace, son icône à gauche de son nom.
                inlines.Add(new Run(" · "));
                if (SpellIcon(taunt, null, r.Character.ClassCode, 14) is { } icon)
                {
                    icon.Margin = new Thickness(0, 0, 4, -3);
                    inlines.Add(new InlineUIContainer(icon));
                }
                inlines.Add(new Run(l.TauntWait is > 0.5 and var w ? $"{taunt} en recharge (encore {w:0} s)"
                    : l.TauntedBack ? $"{taunt} relancée dans les 5 s" : $"{taunt} était prête : relance-la"));
            }
            panel.Children.Add(new Border
            {
                BorderBrush = Tok.Warn, BorderThickness = new Thickness(2, 0, 0, 0), Padding = new Thickness(10, 2),
                Child = new TextBlock { FontSize = 12, Foreground = Tok.Text, TextWrapping = TextWrapping.Wrap, Inlines = inlines },
            });
        }
        panel.Children.Add(T($"À part (pas des pertes d'aggro) : {Fmt.Plural(a.Zone, "sort")} de zone sur plusieurs joueurs à la fois, " +
                             $"{Fmt.Plural(a.Random, "sort")} sur un autre joueur choisi par le boss (mécaniques). Attaque de tank : un sort du boss " +
                             "qui, quand il ne frappe qu'une cible, te vise au moins une fois sur deux. D'après les coups du boss lus par le Pet Meter.",
            11, Tok.Muted, wrap: true).WithLineHeight(1.4));
        return Card(panel, "Aggro du boss", T(a.YouAreTank ? Fmt.Pct(a.Share) : Fmt.Plural(a.OnYou, "fois", "fois"), 12, color, FontWeight.SemiBold, mono: true));
    }

    /// <summary>
    /// Chronologie des mécaniques du boss (coups du boss lus par le Pet Meter v0.21.2) : ses lancers dans le temps, une ligne par
    /// type (attaques de tank, sorts de zone, sorts sur une cible au hasard), le trait plus haut quand il fait plus de dégâts ;
    /// survol : le sort, qui il a touché et combien. En dessous, chaque sort de mécanique : combien de fois, à quel rythme, qui.
    /// </summary>
    Control BossMechanicsCard(CombatLog log, BossMechanics m)
    {
        var who = Who(log);
        // Les sorts des boss n'ont pas de nom dans les données : une lettre par sort, dans l'ordre de sa première apparition.
        var letters = m.Casts.Select(c => c.Skill).Distinct().Select((code, i) => (code, i))
            .ToDictionary(x => x.code, x => x.i < 26 ? ((char)('A' + x.i)).ToString() : $"{x.i + 1}");
        static string Person(string to) => to == "me" ? "toi" : to;
        static string KindWord(BossCastKind k) => k switch
        {
            BossCastKind.Tank => "attaque de tank", BossCastKind.Zone => "sort de zone", _ => "sort sur une cible au hasard",
        };
        string CastTip(BossCast c) =>
            $"à {Clock(c.T)} · sort {letters[c.Skill]} · {KindWord(c.Kind)}\n" +
            string.Join("\n", c.Hits.Take(6).Select(h => $"{Person(h.Who)} : {Fmt.Big(h.Damage)} dégâts")) +
            (c.Hits.Count > 6 ? $"\n… et {Fmt.Plural(c.Hits.Count - 6, "autre joueur", "autres joueurs")}" : "") +
            (c.Hits.Count > 1 ? $"\n{Fmt.Plural(c.Hits.Count, "joueur")} touchés, {Fmt.Big(c.Damage)} dégâts en tout" : "") +
            $"\ncode du sort {c.Skill}";
        IBrush MarkColor(BossCast c) => c.Kind switch
        {
            BossCastKind.Tank => c.Hits[0].Who == m.Tank ? Tok.Text2 : Tok.Warn,
            BossCastKind.Zone => c.Hits.Any(h => h.Who == "me") ? Tok.Bad : Tok.Alpha(Tok.Bad, 0.5),
            _ => c.Hits.Any(h => h.Who == "me") ? Accent.Main : Tok.Info,
        };
        var start = Math.Min(0, m.Casts[0].T);
        var end = Math.Max(log.Duration, m.Casts[^1].T);
        var lanes = new TimeLanes(start, end, 160);
        (BossCastKind Kind, string Label, IBrush Color)[] kinds =
            [(BossCastKind.Tank, "Attaques de tank", Tok.Text2), (BossCastKind.Zone, "Sorts de zone", Tok.Bad), (BossCastKind.Random, "Cible au hasard", Tok.Info)];
        foreach (var (kind, label, color) in kinds)
        {
            var list = m.Casts.Where(c => c.Kind == kind).ToList();
            if (list.Count == 0) continue;
            var max = list.Max(c => c.Damage);
            lanes.Lane($"{label} · {list.Count}", color, list.Select(c => new TimeLanes.Mark(c.T, MarkColor(c), CastTip(c), max > 0 ? c.Damage / max : 1)));
        }
        var tankName = m.Tank is { } t ? Person(t) : null;
        var body = new StackPanel { Spacing = 10 };
        body.Children.Add(lanes);
        body.Children.Add(T("Trait plus haut = plus de dégâts. " +
                            (tankName is null ? "" : $"Attaques de tank : grises sur {tankName}, orange sur un autre joueur. ") +
                            "Zone : rouge vif quand tu as été touché. Cible au hasard : en couleur secondaire quand c'était toi.",
            11, Tok.Muted, wrap: true).WithLineHeight(1.4));

        // Chaque sort de mécanique (zone, cible au hasard) : combien de fois, toutes les combien de secondes, qui il touche.
        const string cols = "54,170,46,110,*";
        var rows = new StackPanel { Spacing = 4 };
        foreach (var g in m.Casts.GroupBy(c => c.Skill)
                     .Select(g => (Skill: g.Key, Casts: g.ToList(), Kind: g.GroupBy(c => c.Kind).MaxBy(k => k.Count())!.Key))
                     .Where(x => x.Kind != BossCastKind.Tank).OrderBy(x => x.Casts[0].T))
        {
            var times = g.Casts.Select(c => c.T).ToList();
            var every = times.Count >= 2 ? (times[^1] - times[0]) / (times.Count - 1) : (double?)null;
            var touched = g.Casts.SelectMany(c => c.Hits).GroupBy(h => h.Who).OrderByDescending(x => x.Count()).ThenByDescending(x => x.Sum(h => h.Damage)).ToList();
            var perCast = g.Casts.Average(c => c.Hits.Count);
            var targets = g.Kind == BossCastKind.Zone
                ? $"{Fmt.Num(Math.Round(perCast, 1))} joueurs par lancer, {Fmt.Big(g.Casts.Sum(c => c.Damage) / Math.Max(1, g.Casts.Sum(c => c.Hits.Count)))} chacun"
                : string.Join(", ", touched.Take(3).Select(x => $"{Person(x.Key)} {x.Count()}×"));
            var onMe = g.Casts.Count(c => c.Hits.Any(h => h.Who == "me"));
            rows.Children.Add(Columns(cols,
                T($"sort {letters[g.Skill]}", 12, g.Kind == BossCastKind.Zone ? Tok.Bad : Tok.Info, FontWeight.SemiBold, mono: true),
                T(KindWord(g.Kind), 12, Tok.Text2),
                T($"{g.Casts.Count}×", 12, Tok.Text, mono: true),
                T(every is { } e ? $"toutes les {Duration(e)}" : $"à {Duration(times[0])}", 12, Tok.Text2, mono: true),
                Tip(T(targets + (onMe > 0 && g.Kind == BossCastKind.Zone ? $" · toi {onMe}×" : ""), 12, onMe > 0 ? Tok.Text : Tok.Muted),
                    $"Sort {letters[g.Skill]} (code {g.Skill}) : 1er lancer à {Clock(times[0])}" + (times.Count > 1 ? $", dernier à {Clock(times[^1])}" : "") + ".\n" +
                    "Touchés : " + string.Join(", ", touched.Select(x => $"{Person(x.Key)} {x.Count()}× ({Fmt.Big(x.Sum(h => h.Damage))})")))));
        }
        if (rows.Children.Count > 0)
        {
            body.Children.Add(Label("Ses mécaniques, sort par sort"));
            body.Children.Add(rows);
        }
        if (m.Tank is not null)
        {
            var tankCasts = m.Casts.Where(c => c.Kind == BossCastKind.Tank).ToList();
            var onTank = tankCasts.Count(c => c.Hits[0].Who == m.Tank);
            var skills = tankCasts.Select(c => c.Skill).Distinct().Select(code => $"sort {letters[code]}");
            body.Children.Add(T($"Attaques de tank ({string.Join(", ", skills)}) : {tankCasts.Count} lancers, {Fmt.Pct((double)onTank / Math.Max(1, tankCasts.Count))} sur {tankName}" +
                                (m.Tank == "me" ? " (toi)." : "."), 12, Tok.Text2, wrap: true).WithLineHeight(1.4));
        }
        body.Children.Add(T($"D'après les coups de {who} sur les joueurs lus par le Pet Meter : un sort qui ne touche personne (esquivé, hors de portée) n'apparaît pas. " +
                            "Les sorts des boss n'ont pas de nom dans les données : une lettre par sort, dans l'ordre où il apparaît.", 11, Tok.Muted, wrap: true).WithLineHeight(1.4));
        return Card(body, "Mécaniques du boss · chronologie", T(Fmt.Plural(m.Casts.Count, "lancer"), 12, Tok.Muted, mono: true));
    }

    /// <summary>Carte « à corriger » : pastille, gain estimé, titre, cases lancés / possibles, ce qu'il faut faire ; « Pourquoi » déplie la raison.</summary>
    Control FixCard(CombatReport cr, Finding f, int index)
    {
        var review = cr.Skills.FirstOrDefault(r => f.Title.StartsWith($"« {r.Skill.Name} »", StringComparison.Ordinal));
        var gain = review is { Possible: { } p } && review.Skill.Uses > 0 && cr.Log.TotalDamage > 0 && p > review.Skill.Uses
            ? (p - review.Skill.Uses) * review.Skill.Damage / review.Skill.Uses / cr.Log.TotalDamage : 0;
        var tag = gain >= 0.005 ? $"+{Fmt.Pct(gain)} DPS"
            : f.Title.StartsWith("Jamais", StringComparison.Ordinal) ? "rotation" : f.Title.StartsWith("Combo", StringComparison.Ordinal) ? "combo"
            : f.Title.StartsWith("Temps morts", StringComparison.Ordinal) ? "rythme" : f.Title.StartsWith("Placement", StringComparison.Ordinal) ? "placement"
            : f.Title.StartsWith("Buff", StringComparison.Ordinal) ? "buff" : "conseil";
        var head = new DockPanel();
        var badge = Badge(tag, Accent.Main);
        DockPanel.SetDock(badge, Dock.Right);
        head.Children.Add(badge);
        head.Children.Add(T($"#{index + 1}", 12, Tok.Muted, mono: true));
        var body = new StackPanel { Spacing = 10, Children = { head, WithIcon(FindingIcon(f.Title, r.Character.ClassCode, 18), T(f.Title, 14, Tok.Text, FontWeight.SemiBold, wrap: true).WithLineHeight(1.3)) } };
        if (review is { Possible: { } possible }) body.Children.Add(Pips(review.Skill.Uses, possible, 18));
        body.Children.Add(T(f.Action ?? f.Detail, 13, Tok.Text2, wrap: true).WithLineHeight(1.4));
        var id = $"combat:why:{index}";
        body.Children.Add(Clickable(T(IsOpen(id) ? "Pourquoi ▾" : "Pourquoi ›", 13, Accent.Main), () =>
        {
            if (review is not null) update(st => { st.CombatSkill = review.Skill.Name; if (!st.Open.Remove(id)) st.Open.Add(id); });
            else Toggle(id);
        }, hover: Tok.Hover));
        if (IsOpen(id)) body.Children.Add(T(f.Detail, 12, Tok.Muted, wrap: true).WithLineHeight(1.4));
        // Liseré à gauche à la couleur de la gravité, comme un marqueur de problème dans un éditeur.
        var stripe = new Border { Width = 3, Background = LevelColor(f.Severity) };
        DockPanel.SetDock(stripe, Dock.Left);
        return new Border
        {
            Background = Tok.Panel, BorderBrush = Tok.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Skin.Radius), ClipToBounds = true,
            Child = new DockPanel { Children = { stripe, new Border { Padding = new Thickness(14, 12), Child = body } } },
        };
    }

    /// <summary>Tableaux complets d'un combat (repliés par défaut) : tous les sorts, puis les buffs.</summary>
    Control CombatTables(CombatReport cr)
    {
        var panel = new StackPanel();
        const string cols = "*,40,80,56,64,90,64,56";
        panel.Children.Add(TableHeader(cols, "Sort", "Niv.", "Dégâts", "Part", "Simulé", "Lancers", "Critique", "Dos"));
        foreach (var x in cr.Skills)
        {
            var name = x.Skill.Name;
            var uses = x.Possible is { } max ? $"{x.Skill.Uses} / {max}" : x.Skill.Uses > 0 ? $"{x.Skill.Uses}" : "—";
            panel.Children.Add(TableRow(Columns(cols,
                    WithIcon(SkillIcon(name), Tip(T(name, 13, x.Spell is null ? Tok.Text2 : null), x.Verdict)), T(x.Skill.Level?.ToString() ?? "—", 12, Tok.Muted, mono: true),
                    T(Fmt.Big(x.Skill.Damage), 12, mono: true), T(Fmt.Pct(x.Skill.Share), 12, Tok.Text, FontWeight.SemiBold, mono: true),
                    T(x.Simulated is { } sim ? Fmt.Pct(sim) : "—", 12, Tok.Muted, mono: true),
                    Tip(T(uses, 12, x.Level <= Severity.Advice ? LevelColor(x.Level) : Tok.Text2, mono: true), x.Verdict),
                    T(x.Skill.Crit is { } c ? Fmt.Pct(c) : "—", 12, Tok.Muted, mono: true), T(x.Skill.Back is { } b ? Fmt.Pct(b) : "—", 12, Tok.Muted, mono: true)),
                name == s.CombatSkill, () => update(st => st.CombatSkill = name)));
        }
        if (cr.Buffs.Count > 0)
        {
            const string buffCols = "220,64,56,*";
            panel.Children.Add(TableHeader(buffCols, "Buff", "Actif", "Fois", "Verdict").WithMargin(0, 12, 0, 0));
            foreach (var b in cr.Buffs)
                panel.Children.Add(new Border
                {
                    Padding = new Thickness(20, 6),
                    Child = Columns(buffCols, T(b.Buff.Name, 13), T(b.Buff.Uptime is { } u ? Fmt.Pct(u) : "?", 12, Tok.Text, mono: true),
                        T(b.Possible is { } m ? $"{b.Buff.Count} / {m}" : $"{b.Buff.Count}", 12, Tok.Muted, mono: true),
                        T(b.Verdict, 12, b.Level <= Severity.Advice ? LevelColor(b.Level) : Tok.Muted, wrap: true)),
                });
        }
        return new Border { BorderBrush = Tok.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Skin.Radius), ClipToBounds = true, Child = panel };
    }

    Control CombatInspector()
    {
        var panel = new StackPanel { Children = { SectionHeader("Inspecteur · combat") } };
        var cr = Combat;
        if (cr is not null && (GroupOpen(cr.Log) || OpenAlly(cr.Log) is not null))
        {
            panel.Children.Add(PlayerInspector(cr.Log, OpenAlly(cr.Log)));
            return panel;
        }
        var body = new StackPanel { Spacing = 14, Margin = new Thickness(14) };
        var name = s.CombatSkill ?? cr?.Skills.Where(x => x.Level <= Severity.Advice).Select(x => x.Skill.Name).FirstOrDefault() ?? cr?.Skills.FirstOrDefault()?.Skill.Name;
        if (cr?.Skills.FirstOrDefault(x => x.Skill.Name == name) is { } x)
        {
            body.Children.Add(WithIcon(SkillIcon(x.Skill.Name, 32, false), T(x.Skill.Name, 17, weight: FontWeight.SemiBold, wrap: true), 10));
            body.Children.Add(Field("Verdict", x.Verdict, x.Level <= Severity.Advice ? LevelColor(x.Level) : Tok.Text2));
            body.Children.Add(KeyValue(
            [
                ("dégâts", $"{Fmt.Big(x.Skill.Damage)} · {Fmt.Pct(x.Skill.Share)}", null),
                ("simulé", x.Simulated is { } sim ? Fmt.Pct(sim) : "—", Tok.Text2),
                ("lancers", x.Possible is { } max ? $"{x.Skill.Uses} sur {max} possibles" : $"{x.Skill.Uses}", null),
                ("recharge", x.Spell is { Cooldown: > 0 } sp ? $"{Fmt.Num(sp.Cooldown)} s" : "aucune", null),
                ("coups", x.Skill.Hits > 0 ? x.Skill.Hits.ToString() : "—", null),
                ("critique", x.Skill.Crit is { } c ? Fmt.Pct(c) : "—", null),
                ("de dos", x.Skill.Back is { } b ? Fmt.Pct(b) : "—", null),
                ("intervalle", x.Skill.IntervalMs is { } ms ? $"{Fmt.Num(ms / 1000)} s entre deux coups" : "—", Tok.Text2),
            ]));
        }
        body.Children.Add(Expander("Lancers possibles, « simulé »", IsOpen("combat:fields"), () => Toggle("combat:fields"), () =>
            T("Lancers possibles = durée du combat ÷ recharge du sort (+1 au départ), sans réduction de recharge : un sort réinitialisé " +
            "(Clone illusoire pour Coup au cœur) peut dépasser. « Simulé » = part de dégâts prévue par la rotation simulée ; les enchaînements " +
            "(sorts absents des données) n'y figurent pas. Combats du Pet Meter : lancers chronométrés (combos, temps morts), dégâts subis et soins ; les captures NotMeter n'ont ni l'un ni l'autre.",
            12, Tok.Muted, wrap: true).WithLineHeight(1.5)));
        panel.Children.Add(body);
        return panel;
    }

    // ----- Build : version des joueurs et version conçue, côte à côte -----

    Control BuildScreen()
    {
        var cls = r.Profile.Class;
        var designed = r.Profile.UsesDesigned;

        Border Segment(string text, bool on, bool enabled, string build)
        {
            var seg = Clickable(T(text, 12, on ? Tok.OnAccent : enabled ? Tok.Muted : Tok.Faint, FontWeight.SemiBold, mono: true),
                () => { if (enabled && !on) onInputs(inputs with { Build = build }); }, on ? Accent.Main : null, padding: new Thickness(12, 3));
            seg.CornerRadius = new CornerRadius(3);
            return seg;
        }
        var choice = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 8,
            Children =
            {
                T("conseils selon", 11, Tok.Muted, mono: true),
                new Border
                {
                    Background = Tok.Window, BorderBrush = Tok.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Skin.Radius), Padding = new Thickness(2),
                    Child = new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        Children = { Segment("Joueurs", !designed, true, "players"), Segment("Conçue", designed, cls.Designed is not null, "designed") },
                    },
                },
            },
        };

        // Les deux builds côte à côte : celui que suivent les conseils est marqué.
        var players = r.Profile with { UsesDesigned = false };
        var mine = r.Profile with { UsesDesigned = true };
        Control Followed(bool active) => active ? Badge("suivi par les conseils", Accent.Main) : new Control();
        var left = Card(BuildColumn("players", cls.SkillsSource ?? "Analyse générique (pas de fiche pour cette classe).", players.Skills, null, cls.Play.GetValueOrDefault(r.Mode)),
            "Build des joueurs", Followed(!designed));
        var right = cls.Designed is { } d
            ? Card(BuildColumn("designed", d.Summary, mine.Skills, players.Skills, d.Play.GetValueOrDefault(r.Mode)), "Build conçu", Followed(designed))
            : Card(T("Pas encore rédigé pour cette classe.", 13, Tok.Muted, wrap: true), "Build conçu");
        var builds = Columns("*,*", left, right);

        // Rotations simulées : même moteur pour les deux, sur une cible ou sur un pack de 4, pendant 2 minutes.
        var targets = s.RotationTargets;
        var sims = new[]
        {
            ("Rotation des joueurs", RotationSimulator.Run(db, cls.Code, RotationSimulator.Priority(cls.Play.GetValueOrDefault(r.Mode)), 120, targets, boss: r.Mode != GameMode.PvP)),
            ("Rotation conçue", RotationSimulator.Run(db, cls.Code, RotationSimulator.Priority(cls.Designed?.Play.GetValueOrDefault(r.Mode)), 120, targets, boss: r.Mode != GameMode.PvP)),
        };
        Control? rotations = null;
        if (sims.Any(x => x.Item2.Damage > 0))
        {
            var pick = Choice([("1 cible (boss)", targets == 1, () => update(st => st.RotationTargets = 1)), ("4 cibles (pack)", targets == 4, () => update(st => st.RotationTargets = 4))]);
            var best = sims.Max(x => x.Item2.PerSecond);
            var cols = new List<Control>();
            foreach (var (title, sim) in sims)
            {
                var col = new StackPanel { Spacing = 6 };
                col.Children.Add(Label(title));
                if (sim.Damage <= 0) { col.Children.Add(T("Pas de rotation à simuler.", 12, Tok.Muted)); }
                else
                {
                    var gap = best > 0 ? sim.PerSecond / best - 1 : 0;
                    col.Children.Add(new StackPanel
                    {
                        Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 0, 0, 4),
                        Children =
                        {
                            T(Fmt.Num(Math.Round(sim.PerSecond)), 22, gap > -0.005 ? Tok.Good : Tok.Text, FontWeight.SemiBold, mono: true),
                            T("% d'ATQ par seconde", 12, Tok.Muted).WithMargin(0, 6, 0, 0),
                            gap < -0.005 ? T($"({Fmt.Pct(gap)})", 12, Tok.Warn, mono: true).WithMargin(0, 6, 0, 0) : new Control(),
                        },
                    });
                    // Part de chaque sort en barres : on voit d'un coup d'œil ce qui porte la rotation.
                    var top = sim.Casts.Take(7).ToList();
                    var max = Math.Max(1e-9, top.Max(c => c.Damage));
                    foreach (var c in top)
                        col.Children.Add(ColumnsSpaced("180,*,40,44", 8, WithIcon(SkillIcon(c.Name), T(c.Triggered ? $"{c.Name} (déclenché)" : c.Name, 12, Tok.Text2)), RoundBar(c.Damage / max, Accent.Main, 6),
                            T($"×{c.Casts}", 11, Tok.Muted, mono: true).AlignRight(), T(Fmt.Pct(c.Damage / sim.Damage), 11, Tok.Muted, mono: true).AlignRight()));
                    foreach (var x in sim.Skipped) col.Children.Add(T($"écarté : {x}", 11, Tok.Faint, wrap: true));
                }
                cols.Add(col);
            }
            rotations = new StackPanel
            {
                Spacing = 6,
                Children =
                {
                    Card(ColumnsSpaced("*,*", 28, cols[0], cols[1]), "Rotations simulées · 2 minutes", pick),
                    Expander("Comment c'est simulé", IsOpen("build:sim"), () => Toggle("build:sim"), () =>
                        T("Les sorts à recharge partent dans l'ordre de la rotation dès qu'ils sont prêts, le meilleur sort sans recharge entre deux ; 1 s par lancer, 2 s pour un sort chargé. Un sort sans dégâts n'est lancé que s'il en ouvre un (Blocage ciblé avant Coup de pied balayé). " +
                          "Données des sorts au niveau 1, équilibrage du 23/12 compris (en JcJ, dégâts comptés à moitié), sans PM ni critiques : sert à comparer les ordres de priorité, pas à prédire tes dégâts.", 12, Tok.Text2, wrap: true)
                            .WithLineHeight(1.45).WithMargin(22, 0, 0, 0)),
                },
            };
        }

        Control? differences = null;
        if (cls.Designed is { Differences.Count: > 0 } diff)
        {
            var list = new StackPanel { Spacing = 6 };
            foreach (var x in diff.Differences) list.Children.Add(ColumnsSpaced("14,*", 6, T("•", 13, Accent.Main), T(x, 13, Tok.Text2, wrap: true).WithLineHeight(1.45)));
            differences = Card(list, $"Différences entre les deux builds, et pourquoi · {diff.Differences.Count}");
        }
        if (Skin.Comfort && s.BuildPage == BuildPage.Compare)
            pageLead = BuildLead(designed, cls.Designed is not null, sims[0].Item2.PerSecond, sims[1].Item2.PerSecond);
        return s.BuildPage switch
        {
            BuildPage.Rotations => Page($"Build · rotations simulées · {Mode}", choice,
                rotations ?? T("Pas de rotation à simuler pour cette classe.", 13, Tok.Muted)),
            BuildPage.Differences when differences is not null => Page($"Build · différences · {Mode}", choice, differences),
            _ => Page($"Build · {cls.Name} · {Mode}", choice, builds),
        };
    }

    /// <summary>Une colonne de build : priorités du mode (niveaux visés), rotation en phases, façon de jouer ; passifs et stigmas repliés.</summary>
    Control BuildColumn(string id, string summary, IReadOnlyList<SkillKnowledge> skills, IReadOnlyList<SkillKnowledge>? reference, PlayGuide? play)
    {
        var col = new StackPanel { Spacing = 12 };
        col.Children.Add(T(summary, 12, Tok.Muted, wrap: true).WithLineHeight(1.45));

        // Ce qui diffère du build des joueurs est marqué « ≠ ».
        bool Differs(SkillKnowledge k) => reference?.FirstOrDefault(x => x.Name == k.Name && x.Kind == k.Kind) is { } o &&
            (Math.Abs(o.Priority.GetValueOrDefault(r.Mode) - k.Priority.GetValueOrDefault(r.Mode)) >= 0.1 || o.Target.GetValueOrDefault(r.Mode) != k.Target.GetValueOrDefault(r.Mode));
        Control? Group(string label, string kind, int take)
        {
            var list = skills.Where(k => k.Kind == kind).OrderByDescending(k => k.Priority.GetValueOrDefault(r.Mode)).Take(take).ToList();
            if (list.Count == 0) return null;
            var box = new StackPanel { Spacing = 3 };
            if (label.Length > 0) box.Children.Add(Label(label));
            foreach (var k in list)
            {
                var p = k.Priority.GetValueOrDefault(r.Mode);
                var differs = Differs(k);
                box.Children.Add(Tip(ColumnsSpaced("*,60,32,14", 6,
                    WithIcon(SkillIcon(k.Name), T(k.Name, 12, p >= 0.5 ? Tok.Text : Tok.Muted)),
                    RoundBar(p, p >= 0.85 ? Accent.Main : p >= 0.5 ? Tok.Text2 : Tok.Faint, 4),
                    T($"→ {k.Target.GetValueOrDefault(r.Mode)}", 11, Tok.Muted, mono: true),
                    T(differs ? "≠" : "", 12, Accent.Main, FontWeight.Bold)), $"importance {p:0.00} · {k.Role} — {k.Why}"));
            }
            return box;
        }
        if (Group("Actives · importance · niveau visé", "Active", 12) is { } actives) col.Children.Add(actives);
        var passives = Group("Passifs", "Passive", 10);
        var stigmas = Group($"Stigmas (les {db.Settings.Stigmas.Slots} premiers sont équipés)", "Stigma", 6);
        if (passives is not null || stigmas is not null)
            col.Children.Add(Expander("Passifs et stigmas", IsOpen($"build:{id}:more"), () => Toggle($"build:{id}:more"), () =>
            {
                var more = new StackPanel { Spacing = 12, Margin = new Thickness(22, 0, 0, 0) };
                if (passives is not null) more.Children.Add(passives);
                if (stigmas is not null) more.Children.Add(stigmas);
                return more;
            }));

        if (play is null)
        {
            col.Children.Add(T("Rotation pas encore rédigée pour ce mode.", 12, Tok.Muted, wrap: true));
            return col;
        }
        var rotation = new StackPanel { Spacing = 10, Children = { Label("Rotation") } };
        foreach (var phase in play.Rotation)
        {
            var chips = new WrapPanel { Orientation = Orientation.Horizontal };
            for (var i = 0; i < phase.Steps.Count; i++)
            {
                if (i > 0) chips.Children.Add(T("→", 12, Tok.Muted).WithMargin(4, 2));
                var icon = SkillIcon(phase.Steps[i], 20, false);
                var chip = new Border
                {
                    Background = Tok.Frame, BorderBrush = Tok.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(3),
                    Padding = new Thickness(icon is null ? 7 : 2, 2, 7, 2), Margin = new Thickness(0, 2), Child = WithIcon(icon, T(phase.Steps[i], 12), 6),
                };
                chips.Children.Add(chip);
            }
            var block = new StackPanel { Spacing = 4, Children = { T(phase.Name, 12, Accent.Main, FontWeight.SemiBold), chips } };
            if (phase.Note.Length > 0) block.Children.Add(T(phase.Note, 12, Tok.Muted, wrap: true).WithLineHeight(1.4));
            rotation.Children.Add(block);
        }
        col.Children.Add(rotation);
        if (play.Tips.Count > 0)
            col.Children.Add(Expander($"Façon de jouer · {Fmt.Plural(play.Tips.Count, "conseil")}", IsOpen($"build:{id}:tips"), () => Toggle($"build:{id}:tips"), () =>
            {
                var tips = new StackPanel { Spacing = 4, Margin = new Thickness(22, 0, 0, 0) };
                foreach (var x in play.Tips) tips.Children.Add(ColumnsSpaced("14,*", 6, T("•", 12, Accent.Main), T(x, 12, Tok.Text2, wrap: true).WithLineHeight(1.4)));
                return tips;
            }));
        return col;
    }

    Control BuildInspector()
    {
        var panel = new StackPanel { Children = { SectionHeader("Inspecteur · build") } };
        var cls = r.Profile.Class;
        var body = new StackPanel { Spacing = 14, Margin = new Thickness(14) };
        body.Children.Add(T("Deux versions du build", 15, weight: FontWeight.SemiBold));
        body.Children.Add(T("Joueurs : guides communautaires croisés avec les compétences réellement montées par des joueurs niveau 45 des serveurs EU.",
            12, Tok.Text2, wrap: true).WithLineHeight(1.45));
        body.Children.Add(T("Conçue : construite à partir des seules données des sorts (dégâts en % d'ATQ, temps de recharge, conditions, spécialisations), " +
            "sans guide ni profil de joueur. Ses rotations et priorités viennent du calcul, pas de l'expérience en jeu : à tester.",
            12, Tok.Text2, wrap: true).WithLineHeight(1.45));
        if (cls.Designed is { } d)
            body.Children.Add(Expander("Méthode du build conçu", IsOpen("build:method"), () => Toggle("build:method"), () => T(d.Method, 12, Tok.Text2, wrap: true).WithLineHeight(1.45)));
        body.Children.Add(Callout(r.Profile.UsesDesigned
            ? "Les conseils de compétences de ce personnage suivent le build conçu. « Joueurs » pour revenir au build des joueurs."
            : "Les conseils de compétences de ce personnage suivent le build des joueurs." + (cls.Designed is null ? "" : " « Conçue » pour suivre le build conçu."),
            Accent.Main));
        body.Children.Add(T("≠ : priorité ou niveau visé différent du build des joueurs. Survole une compétence pour sa raison.", 12, Tok.Muted, wrap: true));
        panel.Children.Add(body);
        return panel;
    }

    // ----- Daevanion -----

    string PoolShort(string pool) => pool switch { "PvE" => "Ariel", "PvP" => "Azphel", "Marchutan" => "Marchutan", _ => "Commun" };

    List<BoardSummary> RelevantBoards => r.Daevanion.Boards.Where(b => b.Relevant && b.Board.Nodes.Count > 0).ToList();

    RespecPlan? WorthRespec(string pool) => r.Daevanion.Respecs.FirstOrDefault(x => x.Pool == pool && x.Remove.Count > 0 && x.Gain >= db.Settings.Daevanion.RespecMinGain);

    BoardSummary? SelectedBoard
    {
        get
        {
            var boards = RelevantBoards;
            return boards.FirstOrDefault(b => b.Board.Id == s.Board)
                   ?? boards.FirstOrDefault(b => WorthRespec(b.Pool) is { } x && (x.Remove.Any(n => n.Board.Id == b.Board.Id) || x.Add.Any(n => n.Board.Id == b.Board.Id)))
                   ?? boards.FirstOrDefault(b => r.Daevanion.Steps.Any(n => n.Board.Id == b.Board.Id))
                   ?? boards.FirstOrDefault();
        }
    }

    /// <summary>Pourquoi une case vaut peu ou beaucoup : importance de sa stat ou de sa compétence pour la classe dans ce mode.</summary>
    string Reason(DaevanionNode n)
    {
        var parts = new List<string>();
        foreach (var e in n.Effects)
        {
            if (e.IsSkill && r.Skills.Skills.FirstOrDefault(a => a.Skill.Name == e.SkillName) is { } a)
                parts.Add($"{a.Role.ToLowerInvariant()}, importance {a.Priority:0.00}");
            else if (e.IsStat)
                parts.Add($"importance {r.Profile.Weight(e.StatKey!):0.00}" +
                          (r.Stats.Categories.FirstOrDefault(c => c.Category == db.Stat(e.StatKey!)?.Category) is { } c && c.Gap > db.Settings.Stats.CategoryTolerance
                              ? $", {GameDatabase.CategoryName(c.Category).ToLowerInvariant()} déjà au-dessus de sa cible" : ""));
        }
        return parts.Count == 0 ? "passage" : string.Join(" ; ", parts.Distinct());
    }

    Control Daeva()
    {
        var panel = new DockPanel();
        var selected = SelectedBoard;
        // Les plateaux et le choix du plan sont dans la barre secondaire ; ici, le plateau ouvert et son plan.
        var header = SectionHeader(selected is null ? $"Daevanion · {Mode}" : $"{selected.Board.Name} · {(s.DaevaRoute ? "route conçue" : "ton plateau")} · {Mode}",
            selected is null ? null : Badge($"{selected.Board.OpenNodes}/{selected.Board.TotalNodes} cases", Tok.Text2), 20);
        DockPanel.SetDock(header, Dock.Top);
        panel.Children.Add(header);
        if (selected is null)
        {
            panel.Children.Add(T("Aucun plateau Daevanion détaillé pour ce personnage.", 13, Tok.Muted).WithMargin(20));
            return panel;
        }

        var info = new StackPanel { Spacing = 10, Width = 250 };
        var opened = selected.Board.OpenNodes / (double)Math.Max(1, selected.Board.TotalNodes);
        info.Children.Add(new Border
        {
            Background = Tok.Panel, BorderBrush = Tok.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Skin.Radius), Padding = new Thickness(14, 10),
            Child = new StackPanel
            {
                Spacing = 6,
                Children =
                {
                    Label($"{selected.Board.Name} · réserve {PoolShort(selected.Pool)}"),
                    T($"{selected.Board.OpenNodes}/{selected.Board.TotalNodes} cases", 20, Tok.Text, FontWeight.SemiBold, mono: true),
                    RoundBar(opened, Accent.Main, 6),
                    T($"{selected.Spent}/{selected.Total} points dépensés", 12, Tok.Muted, mono: true),
                },
            },
        });
        if (WorthRespec(selected.Pool) is { } worth && !s.DaevaRoute)
            info.Children.Add(Badge($"réorganisation : +{Fmt.Pct(worth.Gain)} de valeur", Tok.Warn));
        var legend = new StackPanel
        {
            Spacing = 6,
            Children =
            {
                T("● compétence · ■ stat", 12, Tok.Muted),
                new TextBlock { FontSize = 12, Foreground = Tok.Muted, Inlines = new InlineCollection { new Run("1 2 3") { Foreground = Accent.Main, FontWeight = FontWeight.Bold }, new Run(" à prendre, dans l'ordre") } },
                new TextBlock { FontSize = 12, Foreground = Tok.Muted, TextWrapping = TextWrapping.Wrap, Inlines = new InlineCollection { new Run("━") { Foreground = Accent.Main, FontWeight = FontWeight.Bold }, new Run(" le chemin, de case en case") } },
                T(s.DaevaRoute ? "case teintée : dans tes points" : "case teintée : faisable avec tes points libres", 12, Tok.Muted, wrap: true),
                s.DaevaRoute ? T("chiffres sur les cases pleines : ordre depuis le centre", 12, Tok.Muted) : new Control(),
                T("survole une ligne de la liste : sa case s'allume", 12, Tok.Muted, wrap: true),
                new TextBlock { FontSize = 12, Foreground = Tok.Muted, Inlines = new InlineCollection { new Run("✕") { Foreground = Tok.Bad, FontWeight = FontWeight.Bold }, new Run(" à retirer") } },
                T("coût : gris 1 · vert 2 · bleu 3 · orange 4", 12, Tok.Muted),
            },
        };
        info.Children.Add(Card(legend, "Légende"));

        // Le plateau, puis ses chiffres à droite ; s'il manque de place (barre secondaire et inspecteur ouverts), dessous.
        var body = new WrapPanel { ItemSpacing = 20, LineSpacing = 14, Children = { BoardGrid(selected), info } };
        panel.Children.Add(new StackPanel { Spacing = 14, Margin = new Thickness(20, 14, 20, 24), Children = { body, TodoCards(Area.Daevanion) ?? new Control(), DaevaNext(selected) } });
        return panel;
    }

    /// <summary>
    /// Sous le plateau : les cases à prendre de la réserve, dans l'ordre et avec les mêmes numéros que la grille
    /// (après réinitialisation si elle est conseillée, sinon avec tes prochains points).
    /// </summary>
    Control DaevaNext(BoardSummary selected)
    {
        if (s.DaevaRoute && RouteFor(selected.Pool) is { } route) return RouteList(route, selected);
        var respec = WorthRespec(selected.Pool);
        var steps = respec?.Add ?? r.Daevanion.Steps.Where(x => x.Pool == selected.Pool).ToList();
        var unspent = r.Daevanion.Budgets.FirstOrDefault(x => x.Pool == selected.Pool)?.Unspent ?? 0;
        var title = respec is not null
            ? $"Après réinitialisation ({Fmt.Plural(respec.Remove.Count, "case")} à retirer, +{Fmt.Pct(respec.Gain)} de valeur) · dans cet ordre"
            : unspent > 0
                ? $"Prochaines cases · réserve {PoolShort(selected.Pool)} · tes {unspent} points libres couvrent les cases « faisable »"
                : $"Prochaines cases · réserve {PoolShort(selected.Pool)} · suis la liste jusqu'à épuisement de tes points";
        var list = new StackPanel { Spacing = 0 };
        const int shown = 10;
        foreach (var x in s.AllNext ? steps : steps.Take(shown))
        {
            var tag = x.Affordable ? ("faisable", Tok.Good) : x.IsPassage ? ("passage", Tok.Faint) : ("", Tok.Muted);
            list.Children.Add(NodeRow(x.Step.ToString(), Accent.Main, x, selected, tag));
        }
        if (steps.Count > shown) list.Children.Add(MoreToggle(steps.Count - shown, "cases"));
        if (steps.Count == 0)
            list.Children.Add(T("Rien à prendre : la réserve est pleine, ou ce qui reste vaut peu pour ta classe.", 12, Tok.Muted, wrap: true));
        return Card(list, title, padding: new Thickness(8, 6));
    }

    DesignedRoute? RouteFor(string pool) => r.Daevanion.Routes.FirstOrDefault(x => x.Pool == pool && x.Nodes.Count > 0);

    /// <summary>Une case sur une ligne : numéro, plateau, effet, coût et cumul ; la raison passe en infobulle.</summary>
    Border NodeRow(string number, IBrush numberColor, PlannedNode x, BoardSummary selected, (string Text, IBrush Color) tag)
    {
        var boardId = x.Board.Id;
        var row = Clickable(ColumnsSpaced("34,70,*,100,70", 8,
                T(number, 12, numberColor, FontWeight.Bold, mono: true),
                T(x.Board.Name, 12, boardId == selected.Board.Id ? Tok.Text : Tok.Muted),
                T(x.Effects, 13, x.IsPassage ? Tok.Muted : null),
                T($"{x.Cost:0} pt · Σ {Fmt.Num(x.Cumulative)}", 11, Tok.Muted, mono: true),
                T(tag.Text, 11, tag.Color, mono: true)),
            () => update(st => st.Board = boardId), hover: Tok.Hover, padding: new Thickness(6, 3));
        // Survol de la ligne : sa case s'allume sur le plateau affiché (s'il s'agit du même plateau).
        IBrush? brush = null;
        var thickness = default(Thickness);
        row.PointerEntered += (_, _) =>
        {
            if (!boardCells.TryGetValue(x.Node.Id, out var cell)) return;
            (brush, thickness) = (cell.BorderBrush, cell.BorderThickness);
            cell.BorderBrush = Tok.Text;
            cell.BorderThickness = new Thickness(3);
        };
        row.PointerExited += (_, _) =>
        {
            if (brush is null || !boardCells.TryGetValue(x.Node.Id, out var cell)) return;
            (cell.BorderBrush, cell.BorderThickness) = (brush, thickness);
            brush = null;
        };
        return Tip(row, $"{x.Board.Name} ligne {x.Node.Row} col. {x.Node.Col} — {(x.IsPassage ? "case de passage vers les suivantes" : Reason(x.Node))}");
    }

    /// <summary>Cases du plateau affiché, par identifiant : la liste des prochaines cases les allume au survol.</summary>
    readonly Dictionary<long, Border> boardCells = [];

    Border MoreToggle(int hidden, string what) =>
        Clickable(T(s.AllNext ? "▴ réduire" : $"▾ voir la suite ({hidden} {what} de plus)", 12, Accent.Main), () => update(st => st.AllNext = !st.AllNext),
            hover: Tok.Hover, padding: new Thickness(6, 5));

    /// <summary>
    /// Route conçue : cases à ouvrir pour la suivre, cases ouvertes hors route, puis la suite ; l'ordre complet depuis le
    /// centre (utile après une réinitialisation) se déplie.
    /// </summary>
    Control RouteList(DesignedRoute route, BoardSummary selected)
    {
        var panel = new StackPanel { Spacing = 14 };
        var inBudget = route.InBudget.ToList();
        var toOpen = inBudget.Where(x => !x.Node.Open).ToList();
        var inRoute = inBudget.Select(x => x.Node.Id).ToHashSet();
        var outside = r.Daevanion.Boards.Where(b => b.Pool == route.Pool)
            .SelectMany(b => b.Board.Nodes.Where(n => n.Open && !n.IsStart && !inRoute.Contains(n.Id)).Select(n => (b.Board, Node: n))).ToList();
        var later = route.Nodes.Where(x => !x.Affordable && !x.Node.Open).ToList();

        if (s.AllNext)
        {
            var allTitle = $"Ordre complet depuis le centre · {inBudget.Count} cases pour tes {route.Budget} points, puis la suite";
            var all = new StackPanel();
            foreach (var x in route.Nodes)
                all.Children.Add(NodeRow(x.Step.ToString(), x.Node.Open ? Tok.Muted : Accent.Main, x, selected,
                    x.Node.Open ? ("ouverte", Tok.Faint) : x.Affordable ? ("à ouvrir", Tok.Good) : ("suite", Tok.Muted)));
            all.Children.Add(MoreToggle(0, ""));
            panel.Children.Add(Card(all, allTitle, padding: new Thickness(8, 6)));
            return panel;
        }

        var openTitle = $"À ouvrir pour suivre la route · {Fmt.Plural(toOpen.Count, "case")}, {Fmt.Num(toOpen.Sum(x => x.Cost))} points";
        var list = new StackPanel();
        foreach (var x in toOpen) list.Children.Add(NodeRow(x.Step.ToString(), Accent.Main, x, selected, ("à ouvrir", Tok.Good)));
        if (toOpen.Count == 0) list.Children.Add(T("Tes cases ouvertes suivent déjà la route conçue.", 12, Tok.Good).WithMargin(6, 4));
        panel.Children.Add(Card(list, openTitle, padding: new Thickness(8, 6)));

        if (outside.Count > 0)
        {
            var offTitle = $"Ouvertes chez toi, hors de la route · {Fmt.Plural(outside.Count, "case")}";
            var off = new StackPanel();
            foreach (var (board, node) in outside)
            {
                var boardId = board.Id;
                off.Children.Add(Tip(Clickable(ColumnsSpaced("34,70,*", 8, T("✕", 12, Tok.Bad, FontWeight.Bold, mono: true), T(board.Name, 12, Tok.Muted),
                        T(string.Join(", ", node.Effects.Select(e => e.Raw)), 13, Tok.Text2)),
                    () => update(st => st.Board = boardId), hover: Tok.Hover, padding: new Thickness(6, 3)), Reason(node)));
            }
            panel.Children.Add(Card(off, offTitle, padding: new Thickness(8, 6)));
        }

        var nextTitle = $"La suite, avec tes prochains points · {Fmt.Plural(later.Count, "case")}";
        var next = new StackPanel();
        foreach (var x in later.Take(12)) next.Children.Add(NodeRow(x.Step.ToString(), Tok.Text2, x, selected, ("suite", Tok.Muted)));
        next.Children.Add(Clickable(T("▾ ordre complet depuis le centre (pour suivre la route après une réinitialisation)", 12, Accent.Main),
            () => update(st => st.AllNext = true), hover: Tok.Hover, padding: new Thickness(6, 5)));
        panel.Children.Add(Card(next, nextTitle, padding: new Thickness(8, 6)));
        return panel;
    }

    /// <summary>
    /// Grille 15 × 15 : case ouverte pleine, fermée en contour, à prendre numérotée et teintée (plus fort si tes points libres la
    /// couvrent), à retirer barrée ; un trait relie chaque case à prendre à la case d'où on l'atteint (ouverte, ou prise juste
    /// avant dans le plan) : le chemin se lit de case en case, dans l'ordre des numéros.
    /// </summary>
    Control BoardGrid(BoardSummary summary)
    {
        const int size = 30, gap = 2;
        var board = summary.Board;
        var route = s.DaevaRoute ? RouteFor(summary.Pool) : null;
        var respec = route is null ? WorthRespec(summary.Pool) : null;
        Dictionary<long, int> numbers;
        HashSet<long> removed;
        HashSet<long> affordable;
        if (route is not null)
        {
            // Route conçue : toutes les cases de la route numérotées dans l'ordre depuis le centre (ouvertes comprises).
            var inBudget = route.InBudget.Where(x => x.Board.Id == board.Id).ToList();
            numbers = inBudget.ToDictionary(x => x.Node.Id, x => x.Step);
            var kept = inBudget.Select(x => x.Node.Id).ToHashSet();
            removed = board.Nodes.Where(n => n.Open && !n.IsStart && !kept.Contains(n.Id)).Select(n => n.Id).ToHashSet();
            affordable = kept;
        }
        else
        {
            var steps = respec is not null ? respec.Add.Where(x => x.Board.Id == board.Id).ToList() : r.Daevanion.Steps.Where(x => x.Board.Id == board.Id).ToList();
            numbers = steps.ToDictionary(x => x.Node.Id, x => x.Step);
            affordable = steps.Where(x => x.Affordable).Select(x => x.Node.Id).ToHashSet();
            removed = respec?.Remove.Where(x => x.Board.Id == board.Id).Select(x => x.Node.Id).ToHashSet() ?? [];
        }
        var canvas = new Canvas { Width = 15 * (size + gap) - gap, Height = 15 * (size + gap) - gap };
        static double Center(int index) => (index - 1) * (size + gap) + size / 2.0;
        boardCells.Clear();
        var labels = new List<Control>();
        foreach (var n in board.Nodes)
        {
            var open = n.Open || n.IsStart;
            var grade = n.IsStart ? Brushes.White : Tok.B(db.Grade(n.Grade).Color);
            var isRemoved = removed.Contains(n.Id);
            int? step = numbers.TryGetValue(n.Id, out var st) ? st : null;
            // Une case déjà ouverte qui fait partie de la route garde sa couleur, avec son numéro en sombre.
            var openStep = open && step is not null;
            var planned = step is not null && !open;
            var cell = new Border
            {
                Width = size, Height = size,
                CornerRadius = new CornerRadius(n.IsSkill ? size / 2.0 : 3),
                Background = isRemoved ? Tok.CellOff : open ? grade : planned ? Tok.Alpha(Accent.Main, affordable.Contains(n.Id) ? 0.34 : 0.14) : Tok.CellOff,
                BorderBrush = isRemoved ? Tok.Bad : planned ? Accent.Main : open ? grade : Tok.Alpha(grade, 0.33),
                BorderThickness = new Thickness(isRemoved || planned ? 2 : 1),
                Opacity = open || step is not null || isRemoved ? 1 : 0.55,
            };
            Tip(cell, $"{(n.Name.Length > 0 ? n.Name : n.Type)} — {Fmt.Plural(db.Settings.Daevanion.NodeCost.GetValueOrDefault(n.Grade, 0), "point")}\n" +
                      string.Join("\n", n.Effects.Select(e => e.Raw)) +
                      (isRemoved ? "\nÀ retirer : " + Reason(n) : n.Open ? "\n(ouverte)" : step is not null
                          ? $"\nÉtape {step} du plan{(affordable.Contains(n.Id) ? (route is null ? " · faisable avec tes points libres" : " · dans tes points") : "")}" : ""));
            Canvas.SetLeft(cell, (n.Col - 1) * (size + gap));
            Canvas.SetTop(cell, (n.Row - 1) * (size + gap));
            canvas.Children.Add(cell);
            boardCells[n.Id] = cell;
            // Numéros et croix au-dessus du chemin : posés après les traits.
            var text = isRemoved ? T("✕", 11, Tok.Bad, FontWeight.SemiBold, mono: true).Centered()
                : step is null ? null : T(step.ToString()!, step >= 100 ? 9 : 11, openStep ? Tok.OnAccent : planned && affordable.Contains(n.Id) ? Tok.Text : Accent.Main, FontWeight.SemiBold, mono: true).Centered();
            if (text is null) continue;
            var label = new Border { Width = size, Height = size, Child = text, IsHitTestVisible = false };
            Canvas.SetLeft(label, (n.Col - 1) * (size + gap));
            Canvas.SetTop(label, (n.Row - 1) * (size + gap));
            labels.Add(label);
        }

        // Le chemin : pour chaque case à prendre, la case voisine d'où on l'atteint — la dernière prise avant elle dans le plan,
        // sinon une case ouverte (ou le centre).
        var byPos = board.Nodes.GroupBy(n => (n.Row, n.Col)).ToDictionary(g => g.Key, g => g.First());
        foreach (var (id, step) in numbers.OrderBy(x => x.Value))
        {
            var n = board.Nodes.FirstOrDefault(x => x.Id == id);
            if (n is null || n.IsStart || route is null && n.Open) continue;
            DaevanionNode? from = null;
            var best = -1;
            foreach (var (dr, dc) in new[] { (-1, 0), (1, 0), (0, -1), (0, 1) })
            {
                if (!byPos.TryGetValue((n.Row + dr, n.Col + dc), out var m) || removed.Contains(m.Id)) continue;
                if (numbers.TryGetValue(m.Id, out var ms) && ms < step && ms > best) (from, best) = (m, ms);
                else if (best < 0 && from is null && (m.IsStart || route is null && m.Open)) from = m;
            }
            if (from is null) continue;
            canvas.Children.Add(new Line
            {
                StartPoint = new Point(Center(from.Col), Center(from.Row)), EndPoint = new Point(Center(n.Col), Center(n.Row)),
                Stroke = Tok.Alpha(Accent.Main, affordable.Contains(n.Id) ? 0.85 : 0.5), StrokeThickness = 4, StrokeLineCap = PenLineCap.Round,
                IsHitTestVisible = false,
            });
        }
        foreach (var label in labels) canvas.Children.Add(label);
        return new Border
        {
            Padding = new Thickness(12), Background = Tok.Frame, BorderBrush = Tok.Border, BorderThickness = new Thickness(1),
            VerticalAlignment = VerticalAlignment.Top, Child = canvas,
        };
    }

    Control DaevaInspector()
    {
        var panel = new StackPanel { Children = { SectionHeader("Points") } };
        var points = new StackPanel { Spacing = 8 };
        var budgets = r.Daevanion.Budgets.Where(b => DaevanionPlanner.Relevant(b.Pool, r.Mode)).ToList();
        foreach (var b in budgets)
        {
            var right = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Children = { T($"{b.Spent} dépensés · ", 12, mono: true), T(b.Unspent.ToString(), 12, Accent.Main, FontWeight.Bold, mono: true), T(" libres", 12, mono: true) },
            };
            DockPanel.SetDock(right, Dock.Right);
            points.Children.Add(new DockPanel { Children = { right, T(PoolShort(b.Pool), 12, Tok.Muted, mono: true) } });
        }
        foreach (var b in budgets)
        {
            var pool = b.Pool;
            points.Children.Add(new StackPanel
            {
                Orientation = Orientation.Horizontal, Spacing = 10, Margin = new Thickness(0, 4, 0, 0),
                Children =
                {
                    T($"libres {PoolShort(pool)}", 12, Tok.Muted, mono: true),
                    Stepper(b.Unspent, v => onInputs(pool switch
                    {
                        "PvE" => inputs with { UnspentAriel = v },
                        "PvP" => inputs with { UnspentAzphel = v },
                        "Marchutan" => inputs with { UnspentMarchutan = v },
                        _ => inputs with { UnspentDaevanion = v },
                    }), Tok.Window),
                },
            });
        }
        panel.Children.Add(new Border { Padding = new Thickness(14, 12), BorderBrush = Tok.Border, BorderThickness = new Thickness(0, 0, 0, 1), Child = points });

        var board = SelectedBoard;
        if (board is null) return panel;
        if (s.DaevaRoute && RouteFor(board.Pool) is { } route)
        {
            var inBudget = route.InBudget.ToList();
            var open = inBudget.Count(x => x.Node.Open);
            panel.Children.Add(SectionHeader("Route conçue", T($"{(route.Gain >= 0 ? "+" : "")}{Fmt.Pct(route.Gain)}", 12, route.Gain > 0.005 ? Tok.Good : Tok.Muted, mono: true)));
            panel.Children.Add(new StackPanel
            {
                Spacing = 10, Margin = new Thickness(14, 12),
                Children =
                {
                    T($"Construite depuis le centre pour tes {route.Budget} points, sans tenir compte de ton placement : {inBudget.Count} cases, dont {open} déjà ouvertes chez toi.",
                        13, Tok.Text2, wrap: true).WithLineHeight(1.5),
                    T(route.Gain > 0.005 ? $"Elle vaut {Fmt.Pct(route.Gain)} de plus que ton placement actuel : à suivre si tu réinitialises."
                        : "Ton placement actuel vaut autant : inutile de réinitialiser, continue simplement par la suite de la route.", 13, wrap: true).WithLineHeight(1.5),
                    T("Chaque case vaut selon l'importance de sa stat ou de sa compétence pour ta classe (build suivi) et ce mode, rapportée à son coût, chemins d'accès compris.",
                        12, Tok.Muted, wrap: true).WithLineHeight(1.45),
                },
            });
            return panel;
        }
        if (WorthRespec(board.Pool) is { } respec)
        {
            panel.Children.Add(SectionHeader("Réorganisation", T($"+{Fmt.Pct(respec.Gain)}", 12, Tok.Good, mono: true)));
            var lines = new StackPanel { Spacing = 6, Margin = new Thickness(14, 10) };
            foreach (var x in respec.Remove)
                lines.Children.Add(Line("−", Tok.Bad, $"{x.Board.Name} l.{x.Node.Row} c.{x.Node.Col} — {x.Effects} · {Reason(x.Node)}", null, null));
            foreach (var x in respec.Add)
                lines.Children.Add(Line(x.Step.ToString(), Accent.Main, $"{x.Board.Name} l.{x.Node.Row} c.{x.Node.Col} — {x.Effects}", null, null));
            panel.Children.Add(lines);
        }
        else
        {
            panel.Children.Add(SectionHeader("Réorganisation"));
            panel.Children.Add(T($"Aucune case à retirer sur {board.Board.Name} : ton chemin fait déjà partie de la meilleure répartition de tes points.",
                13, Tok.Text2, wrap: true).WithLineHeight(1.5).WithMargin(14, 12));
        }
        // Les prochaines cases, dans l'ordre, sont sous le plateau (contenu central).
        return panel;
    }

    static TextBlock Line(string prefix, IBrush prefixColor, string text, IBrush? color, string? tag)
    {
        var inlines = new InlineCollection { new Run(prefix + " ") { Foreground = prefixColor, FontWeight = FontWeight.Bold }, new Run(text) };
        if (tag is not null) inlines.Add(new Run("  " + tag) { Foreground = Tok.Good });
        var block = new TextBlock { FontFamily = Fonts.Mono, FontSize = 12, TextWrapping = TextWrapping.Wrap, Inlines = inlines };
        block.LineHeight = 12 * 1.45;
        if (color is not null) block.Foreground = color;
        return block;
    }

    // ----- Familiers -----

    GenusPlan? SelectedGenus => r.Pets.For(s.Genus ?? "") ?? r.Pets.Best ?? r.Pets.Genera.FirstOrDefault();

    Control Pets()
    {
        if (r.Pets.Collection is not { } c)
            return Page("Familiers", Badge("non reliés", Tok.Warn), Card(PetLink(), "Relier ta collection"));

        var genera = r.Pets.Genera.Where(g => g.Total > 0).ToList();
        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 14,
            Children =
            {
                Clickable(T("actualiser", 11, Accent.Main), () => onPets(null)),
                Tip(Clickable(T("oublier la clé", 11, Tok.Muted), () => onPets("")), $"Retire la clé Aion 2 Todo {petKeyHint} de ce PC."),
            },
        };
        // Chiffres clés : collection, niveau 3, espèce à farmer.
        var owned = genera.Sum(g => g.Owned);
        var total = genera.Sum(g => g.Total);
        var maxed = genera.Sum(g => g.Maxed);
        var kpis = new Avalonia.Controls.Primitives.UniformGrid { Columns = 3 };
        kpis.Children.Add(Kpi("Obtenus", $"{owned} / {total}").WithMargin(0, 0, 10, 0));
        kpis.Children.Add(Kpi("Au niveau 3", $"{maxed}").WithMargin(0, 0, 10, 0));
        kpis.Children.Add(Kpi("À farmer en premier", r.Pets.Best?.Name ?? "—", Accent.Main));

        const string cols = "100,80,110,*,150";
        var rows = new List<Control>();
        var selected = SelectedGenus?.Key;
        var best = r.Pets.Best;
        var maxValue = Math.Max(0.01, genera.Max(g => g.PetValue));
        foreach (var g in genera)
        {
            var now = string.Join(", ", g.Stats.Where(x => x.Now > 0).Select(x => $"{x.Name} +{Fmt.Num(x.Now)}"));
            var interest = new StackPanel
            {
                Orientation = Orientation.Horizontal, Spacing = 8,
                Children =
                {
                    new Border { Width = 70, Child = Bar(g.PetValue / maxValue, g == best ? Accent.Main : Tok.Text2, 3) },
                    T(g == best ? "à farmer" : g.PetValue.ToString("0.00"), 12, g == best ? Accent.Main : Tok.Muted, mono: true),
                },
            };
            rows.Add(TableRow(Columns(cols, T(g.Name, 13), T($"{g.Owned}/{g.Total}", 13, mono: true),
                    T($"{g.Counts[1]} · {g.Counts[2]} · {g.Counts[3]}", 13, Tok.Text2, mono: true), T(now.Length > 0 ? now : "—", 12, Tok.Text2), interest),
                g.Key == selected, () => update(st => st.Genus = g.Key)));
        }

        Control? farm = null;
        if (best is not null)
        {
            const string pcols = "240,100,*";
            var farmRows = new List<Control>();
            foreach (var x in best.Next.Take(8))
                farmRows.Add(TableRow(Columns(pcols, T(x.Pet.Name, 13),
                        T(x.Level == 0 ? "à obtenir" : $"{x.Level} → {x.Level + 1}", 12, x.Level == 0 ? Tok.Warn : Tok.Text2, mono: true),
                        T($"{x.Missing}  ({x.Souls}/{c.Tiers[x.Level]})", 12, Tok.Text2, mono: true)),
                    false, () => update(st => st.Genus = best.Key)));
            farm = TableCard($"À farmer en premier · {best.Name} · les plus proches du niveau suivant", null, TableHeader(pcols, "Familier", "Niveau", "Âmes manquantes"), farmRows);
        }
        var how = Expander("Ce que donnent les familiers", IsOpen("pets:how"), () => Toggle("pets:how"), () =>
            T("Chaque familier obtenu donne des stats selon son espèce et son niveau (effets de possession), cumulées sur toute la collection. " +
              "Les stats secondaires comptent dans ta répartition ; les stats principales sont déjà dans les totaux du site officiel. " +
              "Non compté : les stats tirées par l'analyse de perception d'espèce (ni le site officiel ni le Pet Meter ne les lisent).",
                12, Tok.Text2, wrap: true).WithLineHeight(1.45).WithMargin(22, 0, 0, 0));
        // La route de farm (base des monstres) remplace la simple liste dès qu'elle est lue.
        return Page($"Familiers · lus le {c.FetchedAtUtc.ToLocalTime():dd/MM HH:mm}", actions, kpis, PetFarmCard(c, best) ?? farm,
            TableCard("Espèces", T("clic = détail dans l'inspecteur", 11, Tok.Muted, mono: true), TableHeader(cols, "Espèce", "Obtenus", "Niv. 1 · 2 · 3", "Stats données", "Intérêt"), rows),
            how);
    }

    /// <summary>Relier la collection : clé de synchro Aion 2 Todo (celle du Pet Meter).</summary>
    Control PetLink()
    {
        var box = new TextBox { PasswordChar = '•', PlaceholderText = "a2t_…", FontFamily = Fonts.Mono, FontSize = 13, Width = 320 };
        void Submit() { if (!string.IsNullOrWhiteSpace(box.Text)) onPets(box.Text.Trim()); }
        box.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Enter) { e.Handled = true; Submit(); } };
        var link = Clickable(T("Relier", 12, Tok.OnAccent, FontWeight.SemiBold), Submit, Accent.Main, padding: new Thickness(14, 6));
        link.CornerRadius = new CornerRadius(Skin.Radius);
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Children = { box, link } };

        var panel = new StackPanel
        {
            Spacing = 12,
            Children =
            {
                T("Les stats de tes familiers ne sont pas encore comptées. Le Pet Meter les lit en jeu et les envoie à Aion 2 Todo : " +
                  "l'application les y relit avec ta clé de synchro.", 13, Tok.Text2, wrap: true).WithLineHeight(1.5),
                T("1. Sur Aion 2 Todo : onglet Familiers → Pet Meter → « Créer ma clé ». Elle n'est affichée qu'une fois et remplace l'ancienne : " +
                  "recolle-la aussi dans le Pet Meter (menu ⋯ → Clé de synchro).\n2. Colle-la ici, puis « Relier ». Elle reste sur ce PC (%APPDATA%\\Aion2Builder\\pets.json).",
                    12, Tok.Muted, wrap: true).WithLineHeight(1.5),
                row,
            },
        };
        if (PetStore.PetMeterKey() is { } meterKey)
            panel.Children.Add(Clickable(T($"Utiliser la clé du Pet Meter de ce PC (…{meterKey[^4..]})", 12, Accent.Main), () => onPets(meterKey)));
        return panel;
    }

    /// <summary>Effets d'une espèce par niveau : « PV +10 / +20 / +30 ».</summary>
    string PerLevel(PetEffect e) => $"{db.StatName(e.Stat)} " + string.Join(" / ", e.Levels.Select(v => v == 0 ? "—" : $"+{Fmt.Num(v)}"));

    Control PetInspector()
    {
        var panel = new StackPanel { Children = { SectionHeader("Inspecteur · espèce") } };
        var body = new StackPanel { Spacing = 14, Margin = new Thickness(14) };
        panel.Children.Add(body);
        var rules = db.Progression.Pets.Genera;
        if (!r.Pets.Linked)
        {
            body.Children.Add(T("Ce que donne chaque familier obtenu, au niveau 1 / 2 / 3 :", 12, Tok.Text2, wrap: true));
            foreach (var genus in rules.Values.Where(x => x.Effects.Count > 0))
            {
                var block = new StackPanel { Spacing = 3, Children = { Label(genus.Name) } };
                foreach (var e in genus.Effects) block.Children.Add(T(PerLevel(e), 12, Tok.Text2, mono: true, wrap: true));
                body.Children.Add(block);
            }
            return panel;
        }
        if (SelectedGenus is not { } g) return panel;

        body.Children.Add(new StackPanel { Spacing = 4, Children = { T("espèce de familiers", 12, Tok.Muted), T(g.Name, 17, weight: FontWeight.SemiBold) } });
        body.Children.Add(KeyValue(
        [
            ("obtenus", $"{g.Owned} / {g.Total}", null),
            ("niveau 3", g.Maxed.ToString(), null),
            ("à obtenir", g.Counts[0].ToString(), g.Counts[0] > 0 ? Tok.Warn : null),
            ("intérêt", g.PetValue.ToString("0.00"), g == r.Pets.Best ? Accent.Main : null),
        ]));
        if (rules.GetValueOrDefault(g.Key) is { } rule)
        {
            var effects = new StackPanel { Spacing = 3, Children = { Label("Par familier · niv. 1 / 2 / 3") } };
            foreach (var e in rule.Effects) effects.Children.Add(T(PerLevel(e), 12, Tok.Text2, mono: true, wrap: true));
            if (rule.Other is { } other) effects.Children.Add(T(other, 11, Tok.Faint, wrap: true));
            body.Children.Add(effects);
        }
        var totals = new StackPanel { Spacing = 3, Children = { Label("Ta collection · au maximum") } };
        foreach (var x in g.Stats)
            totals.Children.Add(Tip(T($"{x.Name} +{Fmt.Num(x.Now)}  ·  +{Fmt.Num(x.Max)}{(x.Counted ? "" : "  (déjà dans tes stats principales)")}", 12,
                x.Counted ? Tok.Text2 : Tok.Muted, mono: true, wrap: true), x.Counted ? "Compté dans ta répartition de stats." : "Stat principale : déjà comprise dans les totaux du site officiel."));
        body.Children.Add(totals);
        if (g == r.Pets.Best)
            body.Children.Add(Callout($"Espèce la plus utile pour un {r.Profile.Class.Name} en {GameDatabase.ModeName(r.Mode)} : farme-la en premier, " +
                "en commençant par les familiers les plus proches du niveau suivant.", Accent.Main));
        if (g.Next.Count > 0)
        {
            var next = new StackPanel { Spacing = 3, Children = { Label("Les plus proches") } };
            foreach (var x in g.Next.Take(8)) next.Children.Add(T(PetAdvisor.Missing(x), 12, x.Level == 0 ? Tok.Warn : Tok.Text2, wrap: true));
            body.Children.Add(next);
        }
        return panel;
    }

    // ----- Détails -----

    // ----- Simulation « et si » -----

    /// <summary>Choix exclusifs en boutons (l'actif en couleur secondaire).</summary>
    /// <param name="wrap">Boutons à la ligne quand la place manque (colonne étroite).</param>
    static Control Choice(IEnumerable<(string Text, bool On, Action Do)> options, bool wrap = false)
    {
        Panel row = wrap ? new WrapPanel() : new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        foreach (var (text, on, act) in options)
        {
            var b = Clickable(T(text, 12, on ? Tok.OnAccent : Tok.Text2, FontWeight.SemiBold, mono: true), act, on ? Accent.Main : Tok.Window, on ? null : Tok.HoverStrong, new Thickness(10, 3));
            b.CornerRadius = new CornerRadius(3);
            b.BorderBrush = Tok.Border;
            b.BorderThickness = new Thickness(1);
            if (wrap) b.Margin = new Thickness(0, 0, 6, 6);
            row.Children.Add(b);
        }
        return row;
    }

    void Sim(Func<SimulationOptions, SimulationOptions> change) => update(st => st.Sim = change(st.Sim));

    Control Simulate()
    {
        var o = s.Sim;
        var reset = Clickable(T("tout remettre", 11, Accent.Main), () => Sim(_ => new SimulationOptions()), hover: Tok.HoverStrong, padding: new Thickness(4, 0));
        var title = $"Simulation « et si » · {Mode} · sur une copie de ton personnage";

        // Ce qu'on change (choix « A » du 8 novembre) : une case par changement, en phrase ; les variantes d'un même sujet
        // (Daevanion, arcanes) s'excluent. Le tableau avant / après est à côté dès l'ouverture.
        var designedNow = inputs.UsesDesigned;
        var options = new StackPanel { Spacing = 4 };
        void Option(bool on, string text, Action toggle, Control? extra = null, string? tip = null)
        {
            var line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Children = { Tick(on), T(text, 13, on ? Tok.Text : Tok.Text2, wrap: true) } };
            var row = Clickable(line, toggle, on ? Accent.Dim : null, Tok.Hover, new Thickness(10, 6));
            row.CornerRadius = new CornerRadius(3);
            Control item = extra is null ? row : new StackPanel { Spacing = 2, Children = { row, extra.WithMargin(36, 0, 0, 4) } };
            options.Children.Add(tip is null ? item : Tip(item, tip));
        }
        void Group(string name) => options.Children.Add(Label(name).WithMargin(10, options.Children.Count == 0 ? 2 : 10, 0, 2));
        Group("Équipement");
        Option(o.GearAtStage, "Remettre à niveau tes pièces en retard", () => Sim(x => x with { GearAtStage = !x.GearAtStage }),
            tip: "Ne change que la note d'équipement : les stats des futures pièces ne sont pas connues.");
        var arcana = ArcanaWhatIfs();
        foreach (var w in arcana)
        {
            var on = o.ArcanaGrade == w.Options.ArcanaGrade && o.ArcanaSlot == w.Options.ArcanaSlot;
            Option(on, $"Arcanes : {w.Label}", () => Sim(x => on ? x with { ArcanaGrade = null, ArcanaSlot = null } : x with { ArcanaGrade = w.Options.ArcanaGrade, ArcanaSlot = w.Options.ArcanaSlot }));
        }
        Group("Daevanion");
        Option(o.Daevanion == DaevanionChoice.Next, $"Prendre les {o.NextNodes} prochaines cases de chaque réserve",
            () => Sim(x => x with { Daevanion = x.Daevanion == DaevanionChoice.Next ? DaevanionChoice.None : DaevanionChoice.Next }),
            o.Daevanion == DaevanionChoice.Next
                ? new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { Stepper(o.NextNodes, v => Sim(x => x with { NextNodes = Math.Clamp(v, 1, 200) })), T("cases par réserve", 12, Tok.Muted, mono: true) } }
                : null);
        Option(o.Daevanion == DaevanionChoice.Respec, "Réorganiser tes plateaux (retirer des cases pour de meilleures)",
            () => Sim(x => x with { Daevanion = x.Daevanion == DaevanionChoice.Respec ? DaevanionChoice.None : DaevanionChoice.Respec }));
        Option(o.Daevanion == DaevanionChoice.Route, "Suivre la route conçue depuis le centre (réinitialisation)",
            () => Sim(x => x with { Daevanion = x.Daevanion == DaevanionChoice.Route ? DaevanionChoice.None : DaevanionChoice.Route }));
        Group("Compétences et build");
        Option(o.Skills, "Refaire la répartition conseillée des compétences (gratuit)", () => Sim(x => x with { Skills = !x.Skills }));
        var designedAfter = o.Designed ?? designedNow;
        Option(designedAfter != designedNow, designedNow ? "Suivre le build des joueurs au lieu du conçu" : "Suivre le build conçu au lieu de celui des joueurs",
            () => Sim(x => x with { Designed = x.Designed is null ? !designedNow : null }));
        var choices = Card(options, "Ce que tu changes", o.Any ? reset : T("rien pour l'instant", 11, Tok.Muted, mono: true));

        var after = o.Any ? simulate(o) : r;
        if (Skin.Comfort) pageLead = SimulateLead(o.Any, r.Scores.Overall, after.Scores.Overall);
        // Notes aujourd'hui → après, à côté des cases, dès l'ouverture (« = » partout tant que rien n'est coché).
        const string sc = "*,90,90,64";
        var scoreRows = new StackPanel();
        scoreRows.Children.Add(new Border { Padding = new Thickness(14, 6), BorderBrush = Tok.Border, BorderThickness = new Thickness(0, 0, 0, 1),
            Child = Columns(sc, Label("Note"), Label("Aujourd'hui"), Label("Après"), Label("Écart")) });
        foreach (var (label, before, now, main) in new[]
                 {
                     ("Globale", r.Scores.Overall, after.Scores.Overall, true), ("Stats", r.Scores.Stats, after.Scores.Stats, false),
                     ("Équipement", r.Scores.Gear, after.Scores.Gear, false), ("Compétences", r.Scores.Skills, after.Scores.Skills, false),
                     ("Daevanion", r.Scores.Daevanion, after.Scores.Daevanion, false),
                 })
        {
            var delta = now - before;
            scoreRows.Children.Add(new Border
            {
                Padding = new Thickness(14, main ? 9 : 6), Background = main ? Accent.Dim : null, BorderBrush = Tok.RowLine, BorderThickness = new Thickness(0, 0, 0, 1),
                Child = Columns(sc, T(label, main ? 14 : 13, null, main ? FontWeight.SemiBold : FontWeight.Normal),
                    T(before.ToString(), main ? 16 : 13, Tok.Muted, mono: true), T(now.ToString(), main ? 20 : 14, Tok.Score(now), FontWeight.SemiBold, mono: true),
                    T(delta == 0 ? "=" : $"{(delta > 0 ? "+" : "")}{delta}", main ? 15 : 13, delta > 0 ? Tok.Good : delta < 0 ? Tok.Bad : Tok.Muted, FontWeight.SemiBold, mono: true)),
            });
        }
        var scoreCard = Card(new StackPanel { Children = { scoreRows,
            T(o.Any ? "Recalculé sur une copie de ton personnage : rien n'est enregistré." : "Coche un ou plusieurs changements : les notes se recalculent ici, sur une copie de ton personnage.",
                12, Tok.Muted, wrap: true).WithMargin(14, 10, 14, 4) } }, "Avant / après", null, new Thickness(0));
        var top = Columns("*,*", choices.WithMargin(0, 0, 12, 0), scoreCard);
        if (!o.Any) return Page(title, null, top);

        // Ce que ça demande en jeu.
        var cost = new StackPanel { Spacing = 4 };
        switch (o.Daevanion)
        {
            case DaevanionChoice.Next:
                foreach (var pool in r.Daevanion.ByPool)
                {
                    var taken = pool.Take(o.NextNodes).ToList();
                    cost.Children.Add(T($"Daevanion ({PoolShort(pool.Key)}) : ouvrir {Fmt.Plural(taken.Count, "case")}, {Fmt.Num(taken.Sum(x => x.Cost))} points.", 12, Tok.Text2));
                }
                break;
            case DaevanionChoice.Respec:
                foreach (var x in r.Daevanion.Respecs.Where(x => x.Remove.Count > 0))
                    cost.Children.Add(T($"Daevanion ({PoolShort(x.Pool)}) : retirer {Fmt.Plural(x.Remove.Count, "case")} et en prendre {x.Add.Count} (réinitialisation du plateau).", 12, Tok.Text2));
                break;
            case DaevanionChoice.Route:
                foreach (var x in r.Daevanion.Routes.Where(x => x.Nodes.Count > 0))
                {
                    var inBudget = x.InBudget.ToList();
                    cost.Children.Add(T($"Daevanion ({PoolShort(x.Pool)}) : réinitialiser et suivre la route conçue, {inBudget.Count} cases pour {x.Budget} points ({inBudget.Count(n => !n.Node.Open)} à ouvrir).", 12, Tok.Text2));
                }
                break;
        }
        if (o.Skills) cost.Children.Add(T($"Compétences : réinitialiser (gratuit) et refaire la répartition conseillée ({Fmt.Plural(r.Skills.Skills.Count(a => a.Delta != 0), "compétence change", "compétences changent")}).", 12, Tok.Text2));
        if (o.Designed is { } designed) cost.Children.Add(T($"Build : suivre le build {(designed ? "conçu" : "des joueurs")} (écran Build).", 12, Tok.Text2));
        if (o.GearAtStage)
            cost.Children.Add(T($"Équipement : {Fmt.Plural(r.Gear.Slots.Count(x => x.Status is SlotStatus.Empty or SlotStatus.Replace or SlotStatus.Weak), "pièce")} à remplacer ou monter (note seulement : leurs stats futures sont inconnues).", 12, Tok.Text2));
        foreach (var x in Simulator.ArcanaChanges(db, r.Character, o))
        {
            var kind = ArcanaSlots.FirstOrDefault(a => a.Slot == x.Before.Slot).Kind?.ToLowerInvariant() ?? x.Before.Name;
            var extra = x.ExtraSkills > 0 ? $", et {Fmt.Plural(x.ExtraSkills, "compétence bonus tirée", "compétences bonus tirées")} au hasard (non comptée{(x.ExtraSkills > 1 ? "s" : "")})" : "";
            cost.Children.Add(T($"Arcanes : {kind} {GradeWord(db.Grade(x.Before.Grade))} → {GradeWord(db.Grade(x.After.Grade))}, niveau d'objet {x.Before.ItemLevel} → {x.After.ItemLevel}" +
                                (x.Divinity is null ? "" : $", {x.Divinity} {x.DivineBefore} → {x.DivineAfter} points") + extra + ".", 12, Tok.Text2, wrap: true));
        }
        // Familles de stats avant → après.
        var families = new StackPanel { Spacing = 8 };
        foreach (var (b, a) in r.Stats.Categories.Zip(after.Stats.Categories))
        {
            var d = (int)Math.Round((a.Share - b.Share) * 100);
            families.Children.Add(ColumnsSpaced("80,*,240", 12, T(GameDatabase.CategoryName(b.Category), 13),
                new StackPanel { Spacing = 3, Children = { Bar(b.Share * 1.6, Tok.Muted, 4, b.Target * 1.6), Bar(a.Share * 1.6, Accent.Main, 4, a.Target * 1.6) } },
                T($"{Fmt.Pct(b.Share)} → {Fmt.Pct(a.Share)} ({(d >= 0 ? "+" : "")}{d}) · visé {Fmt.Pct(a.Target)}", 12, d == 0 ? Tok.Muted : Tok.Text2, mono: true)));
        }
        // Stats qui changent.
        var changes = Simulator.StatChanges(r, after);
        const string cols = "*,150,150,90";
        Control statChanges;
        if (changes.Count == 0)
            statChanges = Card(T("Aucune stat ne change : ce choix agit sur les niveaux de compétences ou sur la note seulement.", 12, Tok.Muted, wrap: true), "Stats qui changent · 0");
        else
            statChanges = TableCard($"Stats qui changent · {changes.Count}", null, TableHeader(cols, "Stat", "Avant", "Après", "Poids"), changes.Select(x =>
            {
                var (b, a) = x;
                var up = a.Budget > b.Budget;
                return (Control)new Border
                {
                    Padding = new Thickness(20, 5),
                    // Valeur plate et % : une stat divine (arcanes) ajoute un % à une stat plate comme les PV.
                    Child = Columns(cols, T(a.Def.Name, 13), T(b.Display, 13, Tok.Muted, mono: true), T(a.Display, 13, up ? Tok.Good : Tok.Bad, FontWeight.SemiBold, mono: true),
                        T(a.Weight.ToString("0.00"), 12, Tok.Muted, mono: true)),
                };
            }));
        return Page(title, null, top, Card(cost, "Ce que ça demande en jeu"),
            Card(families, "Familles de stats", T("gris = avant · couleur = après", 11, Tok.Muted, mono: true)), statChanges);
    }

    Control SimulateInspector()
    {
        var panel = new StackPanel { Children = { SectionHeader("Comment ça marche") } };
        panel.Children.Add(new StackPanel
        {
            Spacing = 10, Margin = new Thickness(14, 12),
            Children =
            {
                T("Les changements choisis sont appliqués à une copie de ton personnage, puis toute l'analyse est refaite : notes, familles de stats, stats.", 13, Tok.Text2, wrap: true).WithLineHeight(1.5),
                T("Daevanion : les stats viennent des effets réels des cases ouvertes ou retirées. Compétences : les niveaux de la répartition conseillée. Build : les priorités du build choisi.", 13, Tok.Text2, wrap: true).WithLineHeight(1.5),
                T("Équipement : une pièce « remise à niveau » ne change que la note d'équipement ; ses stats futures ne sont pas connues, elles ne sont donc pas ajoutées.", 13, Tok.Text2, wrap: true).WithLineHeight(1.5),
                T("Arcanes : une carte d'un grade plus haut prend le niveau d'objet et les points de stat divine de ce grade (relevés sur des joueurs), sur la même divinité ; " +
                  "ses compétences bonus en plus sont tirées au hasard, elles ne sont pas comptées.", 13, Tok.Text2, wrap: true).WithLineHeight(1.5),
                T("Rien n'est enregistré : ton personnage et tes conseils ne changent pas.", 12, Tok.Muted, wrap: true).WithLineHeight(1.45),
            },
        });
        return panel;
    }

    // ----- Progression -----

    /// <summary>Un point d'une courbe de progression : date de l'import, valeur, et ce que dit son survol.</summary>
    sealed record ChartPoint(DateTime At, double Value, string Tip);

    /// <summary>
    /// Courbe dans le temps : l'abscisse suit les dates (deux imports le même jour sont proches, une semaine sans import se voit),
    /// l'ordonnée la valeur. En grand : quadrillage léger, trois repères de valeur à gauche et les dates en bas. En petit
    /// (inspecteur) : la courbe seule. Le survol met en avant le point le plus proche (date et valeur dessinées, détail en infobulle).
    /// Dessinée directement : un élément par point coûterait à chaque affichage.
    /// </summary>
    sealed class TimeChart : Control
    {
        readonly IReadOnlyList<ChartPoint> points;
        readonly Func<double, string> format;
        readonly IBrush stroke;
        readonly bool compact;
        int hover = -1;
        static readonly Typeface Mono = new(Fonts.Mono);

        public TimeChart(IReadOnlyList<ChartPoint> points, Func<double, string> format, IBrush stroke, double height, bool compact = false)
        {
            (this.points, this.format, this.stroke, this.compact) = (points, format, stroke, compact);
            Height = height;
            Background = Brushes.Transparent;
            PointerMoved += (_, e) =>
            {
                var x = e.GetPosition(this).X;
                var nearest = Enumerable.Range(0, points.Count).MinBy(i => Math.Abs(At(i).X - x));
                if (nearest == hover) return;
                hover = nearest;
                ToolTip.SetTip(this, points[nearest].Tip);
                InvalidateVisual();
            };
            PointerExited += (_, _) => { hover = -1; InvalidateVisual(); };
            ToolTip.SetShowDelay(this, 250);
        }

        /// <summary>Fond transparent : le survol est reçu sur toute la zone, pas seulement sur le trait.</summary>
        public IBrush Background { get; }

        protected override Size MeasureOverride(Size available) => new(double.IsInfinity(available.Width) ? 300 : available.Width, Height);

        Rect Plot => compact ? new Rect(4, 5, Math.Max(1, Bounds.Width - 8), Math.Max(1, Bounds.Height - 10))
            : new Rect(56, 10, Math.Max(1, Bounds.Width - 70), Math.Max(1, Bounds.Height - 32));

        (double Lo, double Hi) Range
        {
            get
            {
                var lo = points.Min(p => p.Value);
                var hi = points.Max(p => p.Value);
                var pad = hi - lo < 1e-9 ? Math.Max(1, Math.Abs(hi) * 0.02) : (hi - lo) * 0.12;
                return (lo - pad, hi + pad);
            }
        }

        Point At(int i)
        {
            var plot = Plot;
            var t0 = points[0].At;
            var span = (points[^1].At - t0).TotalSeconds;
            var x = span < 1 ? plot.X + plot.Width / 2 : plot.X + (points[i].At - t0).TotalSeconds / span * plot.Width;
            var (lo, hi) = Range;
            return new Point(x, plot.Bottom - (points[i].Value - lo) / (hi - lo) * plot.Height);
        }

        FormattedText Text(string s, IBrush color, double size = 10) =>
            new(s, System.Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Mono, size, color);

        public override void Render(DrawingContext ctx)
        {
            ctx.FillRectangle(Background, new Rect(Bounds.Size));
            if (points.Count == 0) return;
            var plot = Plot;
            var grid = new Pen(Tok.RowLine2, 1);
            if (!compact)
            {
                // Trois repères de valeur (bas, milieu, haut) et les dates : première, dernière, et celle du milieu s'il y a la place.
                var (lo, hi) = Range;
                for (var k = 0; k <= 2; k++)
                {
                    var v = lo + (hi - lo) * k / 2;
                    var y = plot.Bottom - plot.Height * k / 2;
                    ctx.DrawLine(grid, new Point(plot.X, y), new Point(plot.Right, y));
                    var label = Text(format(Math.Round(v)), Tok.Muted);
                    ctx.DrawText(label, new Point(plot.X - 8 - label.Width, y - label.Height / 2));
                }
                var dates = new List<DateTime> { points[0].At, points[^1].At };
                if ((points[^1].At - points[0].At).TotalDays >= 4 && plot.Width > 300) dates.Insert(1, points[0].At + (points[^1].At - points[0].At) / 2);
                for (var k = 0; k < dates.Count; k++)
                {
                    var label = Text(dates[k].ToLocalTime().ToString("dd/MM"), Tok.Muted);
                    var x = dates.Count == 1 || points[^1].At == points[0].At ? plot.X + plot.Width / 2 : plot.X + plot.Width * (dates[k] - points[0].At).TotalSeconds / (points[^1].At - points[0].At).TotalSeconds;
                    ctx.DrawText(label, new Point(Math.Clamp(x - label.Width / 2, 0, Math.Max(0, Bounds.Width - label.Width)), plot.Bottom + 6));
                }
            }
            var coords = Enumerable.Range(0, points.Count).Select(At).ToList();
            // Aire légère sous la courbe, puis le trait et les points.
            var area = new StreamGeometry();
            using (var g = area.Open())
            {
                g.BeginFigure(new Point(coords[0].X, plot.Bottom), true);
                foreach (var c in coords) g.LineTo(c);
                g.LineTo(new Point(coords[^1].X, plot.Bottom));
                g.EndFigure(true);
            }
            ctx.DrawGeometry(Tok.Alpha(stroke, 0.10), null, area);
            var line = new StreamGeometry();
            using (var g = line.Open())
            {
                g.BeginFigure(coords[0], false);
                foreach (var c in coords.Skip(1)) g.LineTo(c);
                g.EndFigure(false);
            }
            ctx.DrawGeometry(null, new Pen(stroke, compact ? 1.5 : 2, lineJoin: PenLineJoin.Round), line);
            for (var i = 0; i < coords.Count; i++)
                if (!compact || i == coords.Count - 1 || i == hover)
                    ctx.DrawEllipse(stroke, null, coords[i], i == hover ? 4.5 : compact ? 2.5 : 3, i == hover ? 4.5 : compact ? 2.5 : 3);
            if (hover < 0 || compact) return;
            // Point survolé : trait vertical et « date · valeur » au-dessus du graphique.
            var h = coords[hover];
            ctx.DrawLine(new Pen(Tok.Alpha(Tok.Text2, 0.4), 1), new Point(h.X, plot.Y), new Point(h.X, plot.Bottom));
            var tag = Text($"{points[hover].At.ToLocalTime():dd/MM HH:mm} · {format(points[hover].Value)}", Tok.Text, 11);
            var box = new Rect(Math.Clamp(h.X - tag.Width / 2 - 6, 0, Math.Max(0, Bounds.Width - tag.Width - 12)), 0, tag.Width + 12, tag.Height + 4);
            ctx.FillRectangle(Tok.HoverStrong, box, 3);
            ctx.DrawText(tag, new Point(box.X + 6, box.Y + 2));
        }
    }

    /// <summary>« +215 depuis le 23/10 » : l'écart entre le premier et le dernier point, en couleur.</summary>
    static TextBlock SinceText(IReadOnlyList<ChartPoint> points, Func<double, string> format)
    {
        var delta = points[^1].Value - points[0].Value;
        return T($"{(delta > 0 ? "+" : delta < 0 ? "−" : "±")}{format(Math.Abs(delta))} depuis le {points[0].At.ToLocalTime():dd/MM}", 12,
            delta > 0 ? Tok.Good : delta < 0 ? Tok.Bad : Tok.Muted, mono: true);
    }

    /// <summary>
    /// Les trois courbes de la progression : niveau d'objet, puissance et note globale de la vue (quand elle a été gardée à
    /// l'import). Survol d'un point : sa date, sa valeur, l'écart avec l'import d'avant et ce qui a changé.
    /// </summary>
    List<(string Title, List<ChartPoint> Points, Func<double, string> Format)> ProgressSeries()
    {
        var key = r.Mode.ToString();
        string Changes(int i) => i == 0 ? "premier import enregistré"
            : progress[i].ChangesSince(progress[i - 1], db.SlotName) is { Count: > 0 } c ? string.Join("\n", c.Take(8).Select(x => $"· {x}")) + (c.Count > 8 ? $"\n· et {c.Count - 8} de plus" : "")
            : "rien d'autre de visible";
        List<ChartPoint> Series(string what, Func<ProgressPoint, int?> value)
        {
            var list = new List<ChartPoint>();
            int? before = null;
            for (var i = 0; i < progress.Count; i++)
            {
                if (value(progress[i]) is not { } v) continue;
                var delta = before is { } b && v != b ? $" ({(v > b ? "+" : "")}{v - b})" : "";
                list.Add(new ChartPoint(progress[i].FetchedAtUtc, v, $"{progress[i].FetchedAtUtc.ToLocalTime():dd/MM/yyyy HH:mm} · {what} {Fmt.Big(v)}{delta}\n{Changes(i)}"));
                before = v;
            }
            return list;
        }
        return
        [
            ("Niveau d'objet", Series("niveau d'objet", p => p.ItemLevel), v => Fmt.Big(v)),
            ("Puissance", Series("puissance", p => p.CombatPower), v => Fmt.Big(v)),
            ($"Note globale · {Mode}", Series("note globale", p => p.Scores?.GetValueOrDefault(key)?.Overall), v => Fmt.Num(v)),
        ];
    }

    /// <summary>
    /// Récolte : le résumé de chaque jour écrit par le Pet Meter (jour de jeu, remis à zéro à 08:00 heure de Paris), ou des 7 / 30
    /// derniers jours. Récoltes (compteur du jeu), ratées, rang supérieur, éclatantes (jaunes, rareté Unique dans le jeu), puis la
    /// quantité par rang et par ressource, et les Kinah de monstres. Le serveur du perso ouvert d'abord.
    /// </summary>
    Control GatherScreen()
    {
        var days = PetMeterGathering.Merge(accountGather.Days, PetMeterGathering.Load());
        if (s.GatherDay == "prix") return MarketScreen(days);  // ancien lien : l'hôtel des ventes a maintenant son écran (rail « HdV »)
        // D'où vient la récolte : ton compte (tous tes PC) avec ta clé Aion 2 Todo, sinon ce PC.
        var source = T(accountGather.Status
            ?? (accountGather.Linked ? "Récolte de ton compte : tous tes PC additionnés (Aion 2 Todo, Pet Meter v0.18.0 ou plus), plus les jours gardés sur ce PC."
                : "Récolte de ce PC seulement. Pour celle de tous tes PC : colle ta clé Aion 2 Todo dans l'écran Familiers du Builder " +
                  "(sur le site : onglet Familiers → Pet Meter → « Afficher ma clé »)."),
            12, accountGather.Status is { } st && !st.EndsWith('…') ? Tok.Warn : Tok.Muted, wrap: true);
        if (days.Count == 0)
            return Page("Récolte", Choice([("Prix HdV", false, () => update(st => st.Screen = Screen.Market))]), Card(new StackPanel { Spacing = 10, Children = {
                T("Le Pet Meter (v0.17.0 ou plus) garde le résumé de ta récolte de chaque jour : récoltes, ratées, rang supérieur, chaque ressource " +
                  "avec son rang, et les Kinah de monstres. Lance-le et récolte : le résumé apparaît ici, jour par jour.", 13, Tok.Muted, wrap: true).WithLineHeight(1.5),
                source } }), GatherStock(days));
        var fr = System.Globalization.CultureInfo.GetCultureInfo("fr-FR");
        var gameToday = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-7));  // jour de jeu : reset à 07:00 UTC
        string DayLabel(GatherDay d) => d.Date == gameToday ? "aujourd'hui" : d.Date == gameToday.AddDays(-1) ? "hier" : d.Date.ToString("ddd dd/MM", fr);
        var pick = s.GatherDay is "7" or "30" ? s.GatherDay : days.FirstOrDefault(d => d.Day == s.GatherDay)?.Day ?? days[0].Day;
        var span = pick switch { "7" => 7, "30" => 30, _ => 0 };
        var chosen = span > 0 ? days.Where(d => d.Date > gameToday.AddDays(-span)).ToList() : days.Where(d => d.Day == pick).ToList();
        void Pick(string v) => update(st => st.GatherDay = v);
        var options = days.Take(6).Select(d => (DayLabel(d), pick == d.Day, (Action)(() => Pick(d.Day)))).ToList();
        if (days.Count > 1)
        {
            options.Add(("7 jours", pick == "7", () => Pick("7")));
            options.Add(("30 jours", pick == "30", () => Pick("30")));
        }
        options.Add(("Prix HdV", false, () => update(st => st.Screen = Screen.Market)));
        var period = span > 0 ? $"{span} derniers jours ({Fmt.Plural(chosen.Count, "jour enregistré", "jours enregistrés")})"
            : chosen.Count > 0 ? $"{DayLabel(chosen[0])} ({chosen[0].Date.ToString("dddd d MMMM", fr)})" : pick;

        // Serveurs (la limite de récolte est par serveur) : celui du perso ouvert d'abord, puis le plus récolté.
        var servers = chosen.SelectMany(d => d.Servers ?? new Dictionary<string, GatherServer>()).GroupBy(kv => kv.Key)
            .Select(g => (Key: g.Key, Sum: PetMeterGathering.Sum(g.Select(kv => kv.Value))))
            .OrderByDescending(x => x.Sum.Chars?.Contains(r.Character.Name) == true).ThenByDescending(x => x.Sum.Count).ToList();
        static string ServerLabel(string key, GatherServer g) => g.Chars is { Count: > 0 } c ? string.Join(", ", c)
            : key.StartsWith('#') ? $"serveur n° {key[1..]}" : key.TrimStart('@');
        var server = servers.FirstOrDefault(x => x.Key == s.GatherServer);
        if (server.Key is null) server = servers.FirstOrDefault();

        var blocks = new List<Control?> { source };
        if (servers.Count > 1)
            blocks.Add(ColumnsSpaced("110,*", 12, T("Serveur", 13, weight: FontWeight.Medium),
                Choice(servers.Select(x => (ServerLabel(x.Key, x.Sum), x.Key == server.Key, (Action)(() => update(st => st.GatherServer = x.Key)))))));
        var unique = Tok.B(db.Grade("Unique").Color);
        // Couleur du nom en jeu (captures du 04/11) : normal blanc (Commun), « d'une grande pureté » / « fraîche » vert (Rare),
        // « pur » bleu (Épique), « éclatant » jaune (Unique).
        var rankColors = new[] { Tok.Text, Tok.Text, Tok.B(db.Grade("Rare").Color), Tok.B(db.Grade("Legend").Color), unique };
        IBrush RankColor(int rank) => rankColors[Math.Clamp(rank, 1, 4)];
        if (server.Sum is { } g)
        {
            var cap = chosen.FirstOrDefault()?.Cap ?? 1000;
            var items = g.Items ?? [];
            var total = items.Sum(i => i.Qty);
            var radiant = items.Where(i => i.Rank == 4).Sum(i => i.Qty);
            var seen = g.Failed + items.Count;  // au moins une récolte par ressource : seulement pour savoir si le Pet Meter a vu quelque chose
            if (Skin.Comfort)
                pageLead = GatherLead(g, cap, span, span == 0 && chosen.FirstOrDefault()?.Date == gameToday,
                    market.Data is { } priced ? LotValue(priced.Latest(MarketShown(priced)), items.Where(i => i.Id is not null).Select(i => ((long)i.Id!.Value, (long)i.Qty)))?.Value : null);
            var kpis = new Avalonia.Controls.Primitives.UniformGrid { Columns = 4 };
            kpis.Children.Add(Kpi(span > 0 ? "Récoltes" : "Récoltes du jour", span > 0 ? Fmt.Big(g.Count) : $"{Fmt.Big(g.Count)} / {Fmt.Big(cap)}",
                span == 0 && g.Count >= cap ? Tok.Good : null).WithMargin(0, 0, 10, 0));
            kpis.Children.Add(Kpi("Ratées", g.Count > 0 ? $"{Fmt.Big(g.Failed)} · {Fmt.Pct((double)g.Failed / g.Count)}" : Fmt.Big(g.Failed),
                g.Failed > 0 ? Tok.Warn : null).WithMargin(0, 0, 10, 0));
            kpis.Children.Add(Kpi("Rang supérieur", Fmt.Big(g.Better), g.Better > 0 ? Tok.Info : null).WithMargin(0, 0, 10, 0));
            // Avec leur fréquence (« 1 sur 200 récoltes ») : comparer ses journées, ses zones.
            kpis.Children.Add(Kpi("Éclatantes (jaunes)", radiant > 0 && g.Count >= radiant
                ? $"{Fmt.Big(radiant)} · 1 sur {Fmt.Big(Math.Round((double)g.Count / radiant))}" : Fmt.Big(radiant), radiant > 0 ? unique : null));
            blocks.Add(kpis);
            blocks.Add(MarketValue(items.Where(i => i.Id is not null).Select(i => ((long)i.Id!.Value, (long)i.Qty)), "de cette récolte"));
            blocks.Add(T("Récoltes : le compteur du jeu (récoltes commencées, ratées comprises, même faites sans le Pet Meter). Ratées, rang " +
                "supérieur et ressources : ce que le Pet Meter a vu. Éclatantes : les ressources de rang 4 (« … éclatant »), de rareté Unique, " +
                "en jaune dans le jeu.", 12, Tok.Muted, wrap: true).WithLineHeight(1.4));
            blocks.Add(GatherDays(days, pick, server.Key, gameToday, span == 30 ? 30 : 14, unique, Pick));
            if (items.Count > 0)
            {
                const string rankCols = "*,110,200";
                var byRank = Enumerable.Range(1, 4).Reverse().Select(rank => (rank, qty: items.Where(i => i.Rank == rank).Sum(i => i.Qty)))
                    .Where(x => x.qty > 0).Select(x => (Control)new Border
                    {
                        Padding = new Thickness(20, 5),
                        Child = Columns(rankCols,
                            T(x.rank switch { 4 => "Éclatant", 3 => "Pur", 2 => "Grande pureté / fraîche", _ => "Normal" }, 13, RankColor(x.rank)),
                            T(Fmt.Big(x.qty), 12, Tok.Text2, mono: true),
                            RoundBar((double)x.qty / total, x.rank == 1 ? Tok.Muted : RankColor(x.rank), 6).WithMargin(0, 5, 0, 0)),
                    });
                blocks.Add(TableCard("Par rang", T($"{Fmt.Big(total)} ressources", 11, Tok.Muted, mono: true),
                    TableHeader(rankCols, "Rang", "Quantité", "Part"), byRank));
                // Par ressource, toutes qualités ensemble : laquelle te donne le plus d'éclatantes (et de rang supérieur).
                var families = items.GroupBy(PetMeterGathering.Family)
                    .Select(f => (Name: PetMeterGathering.BaseName(f.OrderBy(i => i.Rank).First().Name), Qty: f.Sum(i => i.Qty),
                        Better: f.Where(i => i.Rank >= 2).Sum(i => i.Qty), Radiant: f.Where(i => i.Rank == 4).Sum(i => i.Qty)))
                    .OrderByDescending(f => f.Radiant).ThenByDescending(f => f.Qty).ToList();
                if (families.Count > 1 && families.Count < items.Count)
                {
                    const string famCols = "*,90,120,130";
                    blocks.Add(TableCard("Par ressource, toutes qualités", T("où tombent tes éclatantes", 11, Tok.Muted),
                        TableHeader(famCols, "Ressource", "Quantité", "Rang supérieur", "Éclatantes"),
                        families.Select(f => (Control)new Border
                        {
                            Padding = new Thickness(20, 4),
                            Child = Columns(famCols, T(f.Name, 13, Tok.Text), T(Fmt.Big(f.Qty), 12, Tok.Text2, mono: true),
                                T($"{Fmt.Big(f.Better)} · {Fmt.Pct((double)f.Better / f.Qty)}", 12, f.Better > 0 ? Tok.Text2 : Tok.Muted, mono: true),
                                T(f.Radiant > 0 ? $"{Fmt.Big(f.Radiant)} · {Fmt.Pct((double)f.Radiant / f.Qty)}" : "—", 12, f.Radiant > 0 ? unique : Tok.Muted, mono: true)),
                        })));
                }
                const string cols = "*,130,90";
                var rows = items.Select(i => (Control)new Border
                {
                    Padding = new Thickness(20, 4),
                    Child = Columns(cols, T(i.Name, 13, RankColor(i.Rank)),
                        T(PetMeterGathering.RankName(i.Rank, i.Fresh), 12, i.Rank == 1 ? Tok.Text2 : RankColor(i.Rank)), T(Fmt.Big(i.Qty), 12, Tok.Text2, mono: true)),
                });
                blocks.Add(TableCard("Ressources", T(Fmt.Plural(items.Count, "ressource"), 11, Tok.Muted, mono: true),
                    TableHeader(cols, "Ressource", "Rang", "Quantité"), rows));
            }
            else if (seen == 0)
                blocks.Add(T("Le Pet Meter n'a vu aucune récolte sur cette période (seul le compteur du jeu est connu) : lance-le avant de récolter.", 12, Tok.Muted, wrap: true));
        }
        else blocks.Add(T("Pas de récolte sur cette période.", 13, Tok.Muted));

        // Kinah de monstres : par perso (tous serveurs).
        var kinah = chosen.SelectMany(d => d.Kinah ?? new Dictionary<string, long>()).GroupBy(kv => kv.Key).Select(kv => (Name: kv.Key, Amount: kv.Sum(x => x.Value)))
            .Where(x => x.Amount > 0).OrderByDescending(x => x.Amount).ToList();
        if (kinah.Count > 0)
        {
            const string cols = "*,160";
            var rows = kinah.Select(x => (Control)new Border
                { Padding = new Thickness(20, 4), Child = Columns(cols, T(x.Name, 13), T(Fmt.Big(x.Amount), 12, Tok.Text2, mono: true)) }).ToList();
            blocks.Add(TableCard("Kinah de monstres", T(kinah.Count > 1 ? $"{Fmt.Big(kinah.Sum(x => x.Amount))} en tout" : "par perso", 11, Tok.Muted, mono: true),
                TableHeader(cols, "Perso", "Kinah"), rows));
        }
        blocks.Add(GatherStock(days));
        return Page($"Récolte · {period}", Choice(options), blocks.ToArray());
    }

    static readonly GatherStockStore StockStore = new();

    /// <summary>
    /// Ton stock de récolte : les ressources (numéros 6106xxxxx) de ton sac et de ton coffre, lues dans l'inventaire noté par le
    /// Pet Meter (v0.21.0 ou plus), par rang puis par ressource, avec l'écart depuis le jour relevé précédent (historique gardé sur
    /// ce PC, un relevé par jour de jeu) et la courbe du total. Rien sans fichier d'inventaire ni ressource.
    /// </summary>
    Control? GatherStock(IReadOnlyList<GatherDay> days)
    {
        if (PetMeterInventory.Load() is not { } inv) return null;
        var owners = inv.Chars.Values.Where(c => c.Items.Any(i => GatherCatalog.IsResource(i.Item) && i.Qty > 0)).OrderByDescending(c => c.At).ToList();
        if (owners.Count == 0) return null;
        var who = owners.FirstOrDefault(c => c.Character == s.GatherStockChar)
                  ?? owners.FirstOrDefault(c => string.Equals(c.Character, r.Character.Name, StringComparison.OrdinalIgnoreCase)) ?? owners[0];
        var stacks = who.Items.Where(i => GatherCatalog.IsResource(i.Item) && i.Qty > 0).ToList();
        var totals = stacks.GroupBy(i => i.Item).ToDictionary(g => g.Key, g => g.Sum(i => i.Qty));
        var history = StockStore.Record(who.Character, who.At, totals);
        var today = GatherStockStore.GameDay(who.At);
        var prevDay = history.Keys.LastOrDefault(k => string.CompareOrdinal(k, today) < 0);
        var prev = prevDay is null ? null : history[prevDay];
        var fr = System.Globalization.CultureInfo.GetCultureInfo("fr-FR");
        var since = prevDay is null ? null : DateOnly.ParseExact(prevDay, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture).ToString("dd/MM", fr);

        var items = totals.Select(kv => GatherCatalog.Item(kv.Key, kv.Value, days)).ToList();
        var unique = Tok.B(db.Grade("Unique").Color);
        var rankColors = new[] { Tok.Text, Tok.Text, Tok.B(db.Grade("Rare").Color), Tok.B(db.Grade("Legend").Color), unique };
        IBrush RankColor(int rank) => rankColors[Math.Clamp(rank, 1, 4)];
        static string RankLabel(int rank) => rank switch { 4 => "Éclatant", 3 => "Pur", 2 => "Grande pureté / fraîche", _ => "Normal" };
        // Écart depuis le relevé précédent, pour un ensemble de ressources.
        Control Change(IEnumerable<long> ids)
        {
            if (prev is null) return T("—", 12, Tok.Faint, mono: true);
            var list = ids.ToList();
            var d = list.Sum(id => totals.GetValueOrDefault(id)) - list.Sum(id => prev.GetValueOrDefault(id));
            return Tip(T(d == 0 ? "=" : $"{(d > 0 ? "+" : "−")}{Fmt.Big(Math.Abs(d))}", 12, d > 0 ? Tok.Good : d < 0 ? Tok.Bad : Tok.Muted, mono: true).AlignRight(),
                $"Depuis le relevé du {since} : {(d >= 0 ? "+" : "−")}{Fmt.Big(Math.Abs(d))}.");
        }
        long Qty(IEnumerable<GatherItem> list) => list.Sum(i => totals.GetValueOrDefault(i.Id ?? 0));

        // Conteneurs : sac d'abord, puis coffre, puis les autres (rangements), sans les pièces portées.
        var containers = stacks.Select(i => inv.ContainerName(i.Cont)).Distinct()
            .OrderBy(n => n == "sac" ? 0 : n == "coffre" ? 1 : 2).ThenBy(n => n, StringComparer.Ordinal).ToList();
        long In(string container, IEnumerable<long> ids)
        {
            var set = ids.ToHashSet();
            return stacks.Where(i => inv.ContainerName(i.Cont) == container && set.Contains(i.Item)).Sum(i => i.Qty);
        }

        var blocks = new StackPanel { Spacing = 12 };
        if (owners.Count > 1)
            blocks.Children.Add(ColumnsSpaced("110,*", 12, T("Perso", 13, weight: FontWeight.Medium),
                Choice(owners.Select(c => (c.Character, c == who, (Action)(() => update(st => st.GatherStockChar = c.Character)))))));
        var total = totals.Values.Sum();
        var kpis = new Avalonia.Controls.Primitives.UniformGrid { Columns = 4 };
        kpis.Children.Add(Kpi("En stock", Fmt.Big(total)).WithMargin(0, 0, 10, 0));
        kpis.Children.Add(Kpi("Éclatantes (jaunes)", Fmt.Big(Qty(items.Where(i => i.Rank == 4))), Qty(items.Where(i => i.Rank == 4)) > 0 ? unique : null).WithMargin(0, 0, 10, 0));
        kpis.Children.Add(Kpi("Pures", Fmt.Big(Qty(items.Where(i => i.Rank == 3))), Qty(items.Where(i => i.Rank == 3)) > 0 ? RankColor(3) : null).WithMargin(0, 0, 10, 0));
        var change = prev is null ? 0 : total - prev.Values.Sum();
        kpis.Children.Add(Kpi(since is null ? "Évolution" : $"Depuis le {since}", prev is null ? "—" : change == 0 ? "=" : $"{(change > 0 ? "+" : "−")}{Fmt.Big(Math.Abs(change))}",
            change > 0 ? Tok.Good : change < 0 ? Tok.Bad : null));
        blocks.Children.Add(kpis);
        if (MarketValue(totals.Select(kv => (kv.Key, kv.Value)), "de ton stock") is { } worth) blocks.Children.Add(worth);

        // Par rang : une colonne par conteneur, le total et l'écart.
        var rankCols = "*," + string.Join(",", containers.Select(_ => "90")) + ",90,90";
        var byRank = Enumerable.Range(1, 4).Reverse().Select(rank => (rank, ids: items.Where(i => i.Rank == rank).Select(i => (long)(i.Id ?? 0)).ToList()))
            .Where(x => x.ids.Count > 0).Select(x => (Control)new Border
            {
                Padding = new Thickness(20, 5),
                Child = Columns(rankCols, [T(RankLabel(x.rank), 13, RankColor(x.rank)),
                    .. containers.Select(c => (Control)T(Fmt.Big(In(c, x.ids)), 12, Tok.Text2, mono: true).AlignRight()),
                    T(Fmt.Big(x.ids.Sum(id => totals.GetValueOrDefault(id))), 12, Tok.Text, FontWeight.SemiBold, mono: true).AlignRight(), Change(x.ids)]),
            }).ToList();
        blocks.Children.Add(TableCard("Par rang", null, TableHeader(rankCols, ["Rang", .. containers, "Total", since is null ? "Écart" : $"vs {since}"]), byRank));

        // Par ressource, une colonne par rang : où est ton stock, et ce qui a bougé.
        var families = items.GroupBy(PetMeterGathering.Family)
            .Select(f => (Name: PetMeterGathering.BaseName(f.OrderBy(i => i.Rank).First().Name), Items: f.ToList()))
            .OrderByDescending(f => f.Items.Where(i => i.Rank == 4).Sum(i => (long)totals.GetValueOrDefault(i.Id ?? 0)))
            .ThenByDescending(f => Qty(f.Items)).ToList();
        const string famCols = "*,80,80,80,80,90,90";
        var famRows = families.Select(f =>
        {
            Control Cell(int rank)
            {
                var q = Qty(f.Items.Where(i => i.Rank == rank));
                return q == 0 ? T("—", 12, Tok.Faint, mono: true).AlignRight() : T(Fmt.Big(q), 12, rank == 1 ? Tok.Text2 : RankColor(rank), mono: true).AlignRight();
            }
            var where = string.Join(" · ", containers.Select(c => (c, q: In(c, f.Items.Select(i => (long)(i.Id ?? 0))))).Where(x => x.q > 0).Select(x => $"{x.c} {Fmt.Big(x.q)}"));
            return (Control)Tip(new Border
            {
                Padding = new Thickness(20, 4),
                Child = Columns(famCols, T(f.Name, 13), Cell(1), Cell(2), Cell(3), Cell(4),
                    T(Fmt.Big(Qty(f.Items)), 12, Tok.Text, FontWeight.SemiBold, mono: true).AlignRight(), Change(f.Items.Select(i => (long)(i.Id ?? 0)))),
            }, $"{f.Name} : {where}\n" + string.Join("\n", f.Items.OrderBy(i => i.Rank).Select(i => $"{i.Name} : {Fmt.Big(totals.GetValueOrDefault(i.Id ?? 0))}")));
        }).ToList();
        blocks.Children.Add(TableCard("Par ressource", T(Fmt.Plural(families.Count, "ressource"), 11, Tok.Muted, mono: true),
            TableHeader(famCols, "Ressource", "Normal", "Gr. pureté", "Pur", "Éclatant", "Total", since is null ? "Écart" : $"vs {since}"), famRows));

        // Le total, jour par jour (un relevé par jour de jeu où tu as ouvert cette page avec un inventaire à jour).
        if (history.Count >= 2)
        {
            var points = history.Select(kv => new ChartPoint(DateOnly.ParseExact(kv.Key, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture).ToDateTime(new TimeOnly(7, 0), DateTimeKind.Utc),
                kv.Value.Values.Sum(), $"{kv.Key} : {Fmt.Big(kv.Value.Values.Sum())} ressources en stock, dont " +
                                       $"{Fmt.Big(kv.Value.Where(x => GatherCatalog.Item(x.Key, x.Value, days).Rank == 4).Sum(x => x.Value))} éclatantes")).ToList();
            blocks.Children.Add(Card(new TimeChart(points, v => Fmt.Big(v), Accent.Main, 110), "Ton stock, jour par jour", SinceText(points, v => Fmt.Big(v)), new Thickness(8, 8, 12, 6)));
        }
        blocks.Children.Add(T($"Lu dans l'inventaire noté par le Pet Meter{(who.Version is { } v ? $" v{v}" : "")} le {who.At.ToLocalTime():dd/MM à HH:mm} (à l'entrée en jeu, puis à chaque " +
                              "changement) : ressources de récolte dans ton sac et ton coffre, quantités seulement (le Builder ne connaît pas leur prix). " +
                              "L'écart compare au dernier relevé d'un jour précédent, gardé sur ce PC.", 12, Tok.Muted, wrap: true).WithLineHeight(1.4));
        return Card(blocks, $"Ton stock de récolte · {who.Character}", T($"relevé du {who.At.ToLocalTime():dd/MM HH:mm}", 11, Tok.Muted, mono: true));
    }

    /// <summary>
    /// Récolte jour par jour : une colonne par jour de jeu (les plus récents à droite), la barre = récoltes du jour sur le plafond
    /// (verte au plafond), en jaune dessous les éclatantes ; le survol donne le détail, un clic ouvre le jour.
    /// </summary>
    Control GatherDays(IReadOnlyList<GatherDay> days, string pick, string? serverKey, DateOnly today, int count, IBrush unique, Action<string> open)
    {
        var fr = System.Globalization.CultureInfo.GetCultureInfo("fr-FR");
        var byDay = days.ToDictionary(d => d.Day);
        var cap = days.FirstOrDefault()?.Cap ?? 1000;
        var grid = new Grid();
        for (var i = 0; i < count; i++) grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        for (var i = 0; i < count; i++)
        {
            var date = today.AddDays(i - count + 1);
            var key = date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            var day = byDay.GetValueOrDefault(key);
            // Le serveur montré par la page ; sans serveur choisi, tous.
            var servers = day?.Servers is not { } all ? new List<GatherServer>()
                : serverKey is null ? all.Values.ToList()
                : all.TryGetValue(serverKey, out var one) ? [one] : [];
            var gathered = servers.Sum(s => s.Count);
            var radiant = servers.SelectMany(s => s.Items ?? []).Where(x => x.Rank == 4).Sum(x => x.Qty);
            var selected = pick == key;
            // Le fond de la colonne = le plafond (1 000) : la barre se lit comme une jauge.
            var bar = new Border
            {
                Height = gathered > 0 ? Math.Max(2, 80.0 * Math.Min(1, gathered / (double)cap)) : 0, VerticalAlignment = VerticalAlignment.Bottom,
                Background = gathered >= cap ? Tok.Good : Accent.Main, CornerRadius = new CornerRadius(2, 2, 0, 0),
            };
            var track = new Border
            {
                Height = 80, Width = 22, HorizontalAlignment = HorizontalAlignment.Center, Child = bar, CornerRadius = new CornerRadius(2),
                Background = Tok.Alpha(selected ? Accent.Main : Tok.Text2, selected ? 0.18 : 0.07),
            };
            var column = new StackPanel
            {
                Spacing = 2,
                Children =
                {
                    T(gathered > 0 ? Fmt.Big(gathered) : " ", 10, selected ? Tok.Text : Tok.Text2, mono: true).Centered(),
                    track,
                    T(date.Day.ToString(fr), 10, selected ? Tok.Text : Tok.Muted, mono: true).Centered(),
                    T(radiant > 0 ? $"{radiant}" : " ", 10, unique, FontWeight.SemiBold, mono: true).Centered(),
                },
            };
            var tip = $"{date.ToString("dddd d MMMM", fr)} : " + (day is null ? "rien d'enregistré"
                : $"{Fmt.Big(gathered)} récoltes sur {Fmt.Big(cap)}, {Fmt.Big(servers.Sum(s => s.Failed))} ratées, " +
                  $"{Fmt.Big(servers.Sum(s => s.Better))} au rang supérieur, {Fmt.Plural(radiant, "éclatante")}");
            Control cell = day is null ? column : Clickable(column, () => open(key), hover: Tok.HoverStrong);
            cell = Tip(cell, tip);
            Grid.SetColumn(cell, i);
            grid.Children.Add(cell);
        }
        var legend = T($"Hauteur : récoltes du jour sur {Fmt.Big(cap)} (verte au plafond) · en jaune : les éclatantes · clic : ouvrir le jour",
            11, Tok.Muted, wrap: true);
        return Card(new StackPanel { Spacing = 8, Children = { grid, legend } }, "Jour par jour", T($"{count} derniers jours", 11, Tok.Muted, mono: true));
    }

    /// <summary>« dans le temps · côte à côte » : les deux vues de la Progression.</summary>
    Control ProgressModes() => Choice([
        ("dans le temps", !s.ProgressCompare, () => update(st => st.ProgressCompare = false)),
        ("côte à côte", s.ProgressCompare, () => update(st => st.ProgressCompare = true)),
    ]);

    Control ProgressScreen()
    {
        if (s.ProgressCompare) return ComparePage();
        if (progress.Count < 2)
            return Page($"Progression · {progress.Count} import", ProgressModes(),
                T("Un seul import pour l'instant. Actualise ton personnage (Ctrl+R) après tes progrès : chaque import qui change quelque chose " +
                  "(pièces, compétences, cases Daevanion, niveau d'objet) ajoute un point ici, avec ce qui a changé.", 13, Tok.Muted, wrap: true).WithLineHeight(1.5));
        var first = progress[0];
        var key = r.Mode.ToString();
        // Une courbe par carte, sur toute la largeur : la valeur actuelle et l'écart depuis le premier import en tête.
        var charts = new List<Control>();
        var colors = new[] { Accent.Main, Tok.Info, Tok.Good };
        var series = ProgressSeries();
        for (var i = 0; i < series.Count; i++)
        {
            var (title, points, format) = series[i];
            if (points.Count < 2)
            {
                charts.Add(Card(T(i == 2 ? $"La courbe de la note apparaît dès deux imports notés en {Mode} (la note est gardée à chaque calcul)."
                    : "Pas assez d'imports pour une courbe.", 12, Tok.Muted, wrap: true), title));
                continue;
            }
            var head = new StackPanel
            {
                Orientation = Orientation.Horizontal, Spacing = 10,
                Children = { T(format(points[^1].Value), 12, Tok.Text, FontWeight.SemiBold, mono: true), SinceText(points, format) },
            };
            charts.Add(Card(new TimeChart(points, format, colors[i], 130), title, head, new Thickness(8, 8, 12, 6)));
        }
        var curvesBlock = new StackPanel { Spacing = 10 };
        foreach (var c in charts) curvesBlock.Children.Add(c);
        curvesBlock.Children.Add(T("Une courbe par mesure, dans le temps (deux imports le même jour sont proches). Survole un point : sa date, sa valeur et ce qui a changé à cet import.",
            12, Tok.Muted, wrap: true));

        static string Delta(int d) => d == 0 ? "" : d > 0 ? $" (+{d})" : $" ({d})";
        // Les 6 derniers imports visibles, les plus anciens repliés.
        const int shown = 6;
        var recent = new StackPanel();
        var older = new StackPanel();
        for (var i = progress.Count - 1; i >= 0; i--)
        {
            var p = progress[i];
            var prev = i > 0 ? progress[i - 1] : null;
            var score = p.Scores?.GetValueOrDefault(key);
            var prevScore = prev?.Scores?.GetValueOrDefault(key);
            var head = ColumnsSpaced("120,*", 12, T(p.FetchedAtUtc.ToLocalTime().ToString("dd/MM/yyyy HH:mm"), 12, Tok.Muted, mono: true),
                T($"niv. {p.Level} · objet {p.ItemLevel}{Delta(p.ItemLevel - (prev?.ItemLevel ?? p.ItemLevel))} · puissance {p.CombatPower}{Delta(p.CombatPower - (prev?.CombatPower ?? p.CombatPower))}" +
                  (score is null ? "" : $" · score {score.Overall}{(prevScore is null ? "" : Delta(score.Overall - prevScore.Overall))}"), 13, mono: true));
            var block = new StackPanel { Spacing = 3, Children = { head } };
            if (prev is not null)
            {
                var changes = p.ChangesSince(prev, db.SlotName);
                foreach (var change in changes.Take(10)) block.Children.Add(T($"· {change}", 12, Tok.Text2).WithMargin(132, 0, 0, 0));
                if (changes.Count > 10) block.Children.Add(Tip(T($"· et {Fmt.Plural(changes.Count - 10, "autre changement", "autres changements")}", 12, Tok.Muted).WithMargin(132, 0, 0, 0), string.Join("\n", changes.Skip(10))));
                if (changes.Count == 0 && p.Gear is not null && prev.Gear is not null) block.Children.Add(T("· rien d'autre de visible", 12, Tok.Faint).WithMargin(132, 0, 0, 0));
                var reached = p.DoneSince(prev, key);
                foreach (var t in reached.Take(6)) block.Children.Add(T($"✓ réalisé : {t}", 12, Tok.Good, wrap: true).WithMargin(132, 0, 0, 0));
                if (reached.Count > 6) block.Children.Add(Tip(T($"✓ et {Fmt.Plural(reached.Count - 6, "autre conseil réalisé", "autres conseils réalisés")}", 12, Tok.Good).WithMargin(132, 0, 0, 0),
                    string.Join("\n", reached.Skip(6))));
            }
            else block.Children.Add(T("· premier import enregistré", 12, Tok.Faint).WithMargin(132, 0, 0, 0));
            (progress.Count - 1 - i < shown ? recent : older).Children.Add(new Border
                { Padding = new Thickness(14, 8), BorderBrush = Tok.RowLine, BorderThickness = new Thickness(0, 0, 0, 1), Child = block });
        }
        if (older.Children.Count > 0)
            recent.Children.Add(Expander(Fmt.Plural(older.Children.Count, "import plus ancien", "imports plus anciens"),
                IsOpen("progress:older"), () => Toggle("progress:older"), () => older, new Thickness(10, 4)));
        if (Skin.Comfort) pageLead = ProgressLead(series);
        return Page($"Progression · {progress.Count} imports depuis le {first.FetchedAtUtc.ToLocalTime():dd/MM/yyyy}", ProgressModes(),
            curvesBlock, Card(recent, "Imports, du plus récent au plus ancien", padding: new Thickness(0)));
    }

    // ----- Progression : comparaison côte à côte -----

    /// <summary>Analyses des persos comparés (fichier, date de l'import, mode) : refaites seulement quand l'un d'eux change.</summary>
    static readonly Dictionary<string, AdviceReport> CompareMemo = [];

    /// <summary>Un perso enregistré, analysé dans le mode de la vue avec ses propres réglages (sans familiers ni combats).</summary>
    AdviceReport? Analyzed(SavedCharacter saved)
    {
        var key = $"{saved.Path}|{saved.FetchedAtUtc.Ticks}|{r.Mode}";
        lock (CompareMemo)
            if (CompareMemo.TryGetValue(key, out var known)) return known;
        try
        {
            var store = new CharacterStore();
            var other = store.Load(saved.Path);
            var report = new Advisor(db).Analyze(other, r.Mode, store.LoadInputs(other));
            lock (CompareMemo)
            {
                if (CompareMemo.Count >= 8) CompareMemo.Clear();
                CompareMemo[key] = report;
            }
            return report;
        }
        catch (Exception ex) when (ex is IOException or System.Text.Json.JsonException or InvalidDataException or InvalidOperationException or KeyNotFoundException)
        {
            return null;
        }
    }

    /// <summary>« +12 » en vert, « −5 » en rouge, « = » en gris : l'écart de toi à l'autre (plus haut = mieux, sauf <paramref name="lowerIsBetter"/>).</summary>
    static TextBlock Gap(double d, string unit = "", bool lowerIsBetter = false)
    {
        var good = lowerIsBetter ? d < 0 : d > 0;
        return T(Math.Abs(d) < 0.05 ? "=" : $"{(d > 0 ? "+" : "−")}{Fmt.Num(Math.Abs(Math.Round(d, 1)))}{unit}", 12,
            Math.Abs(d) < 0.05 ? Tok.Muted : good ? Tok.Good : Tok.Bad, Math.Abs(d) < 0.05 ? FontWeight.Normal : FontWeight.SemiBold, mono: true).AlignRight();
    }

    /// <summary>
    /// Toi et un autre perso enregistré (un onglet ouvert d'abord, ou tout perso importé : ami, joueur ouvert depuis un combat),
    /// sur deux colonnes : l'essentiel (niveau d'objet, puissance, notes), les stats principales de ta classe, les pièces et leur
    /// enchantement, les compétences (même classe) et le Daevanion ; l'écart en couleur (vert : tu es devant).
    /// </summary>
    Control ComparePage()
    {
        var me = r.Character;
        var tabs = UiPrefs.Load().Tabs ?? [];
        var saved = new CharacterStore().List()
            .Where(c => !(c.Name.Equals(me.Name, StringComparison.OrdinalIgnoreCase) && c.ServerName == me.ServerName && c.Region == me.Region))
            .OrderByDescending(c => tabs.Contains(c.Path)).ThenByDescending(c => c.ClassCode == me.ClassCode).ThenByDescending(c => c.FetchedAtUtc).ToList();
        if (saved.Count == 0)
            return Page("Progression · côte à côte", ProgressModes(), T("Aucun autre perso enregistré. Ouvre d'abord celui à comparer (écran d'import, ou « ouvrir sa fiche » " +
                "d'un joueur dans l'écran Combat) : il apparaît ici, à côté de toi.", 13, Tok.Muted, wrap: true).WithLineHeight(1.5));
        var pick = saved.FirstOrDefault(c => c.Path == s.CompareWith) ?? saved[0];
        string ClassName(string code) => db.FindClass(code)?.Name ?? code;
        var picker = new ComboBox
        {
            ItemsSource = saved.Select(c => $"{c.Name} · {ClassName(c.ClassCode)} · niv. d'objet {Fmt.Big(c.ItemLevel)} · {c.ServerName}{(tabs.Contains(c.Path) ? " · onglet ouvert" : "")}").ToList(),
            SelectedIndex = saved.IndexOf(pick), FontSize = 12, MinHeight = 0, Padding = new Thickness(8, 2), MinWidth = 320,
        };
        picker.SelectionChanged += (_, _) =>
        {
            if (picker.SelectedIndex >= 0 && saved[picker.SelectedIndex].Path != pick.Path) update(st => st.CompareWith = saved[picker.SelectedIndex].Path);
        };
        var head = ColumnsSpaced("110,*", 12, T("Comparer à", 13, weight: FontWeight.Medium), picker);
        if (Analyzed(pick) is not { } o)
            return Page("Progression · côte à côte", ProgressModes(), head, T($"Le fichier de {pick.Name} est illisible.", 13, Tok.Warn));
        var other = o.Character;
        var sameClass = other.ClassCode == me.ClassCode;
        const string cols = "*,190,190,90";
        Border Header() => TableHeader(cols, "", "Toi", other.Name, "Écart");
        Border Row(Control label, Control mine, Control theirs, Control gap) => new()
        {
            Padding = new Thickness(20, 5), BorderBrush = Tok.RowLine, BorderThickness = new Thickness(0, 0, 0, 1),
            Child = Columns(cols, label, mine, theirs, gap),
        };
        Border NumRow(string label, double mine, double theirs, Func<double, string> show, string unit = "") =>
            Row(T(label, 13), T(show(mine), 12, Tok.Text, mono: true), T(show(theirs), 12, Tok.Text2, mono: true), Gap(mine - theirs, unit));

        // L'essentiel : classe, niveaux, notes.
        int Nodes(AdviceReport x) => x.Daevanion.Boards.Where(b => b.Pool == DaevanionPlanner.NormalPool).Sum(b => b.Board.OpenNodes);
        var summary = new List<Control>
        {
            Row(T("Classe", 13), T($"{r.Profile.Class.Name} · niv. {me.Level}", 12, Tok.Text), T($"{o.Profile.Class.Name} · niv. {other.Level}", 12, Tok.Text2),
                T(sameClass ? "" : "≠ classe", 12, Tok.Warn, mono: true).AlignRight()),
            NumRow("Niveau d'objet", me.ItemLevel, other.ItemLevel, v => Fmt.Big(v)),
            NumRow("Puissance", me.CombatPower, other.CombatPower, v => Fmt.Big(v)),
            NumRow($"Note globale ({Mode})", r.Scores.Overall, o.Scores.Overall, v => Fmt.Num(v)),
            NumRow("Note Stats", r.Scores.Stats, o.Scores.Stats, v => Fmt.Num(v)),
            NumRow("Note Équipement", r.Scores.Gear, o.Scores.Gear, v => Fmt.Num(v)),
            NumRow("Note Compétences", r.Scores.Skills, o.Scores.Skills, v => Fmt.Num(v)),
            NumRow("Note Daevanion", r.Scores.Daevanion, o.Scores.Daevanion, v => Fmt.Num(v)),
            NumRow("Cases Daevanion", Nodes(r), Nodes(o), v => Fmt.Big(v)),
        };

        // Stats principales : celles qui comptent pour ta classe dans ce mode, la plus importante d'abord.
        var stats = r.Stats.Stats.Where(x => x.Weight >= 0.5 && (x.Budget > 0 || o.Stats.Get(x.Def.Key) is { Budget: > 0 }))
            .OrderByDescending(x => x.Weight).Take(16).Select(x =>
            {
                var t = o.Stats.Get(x.Def.Key);
                var unit = x.Def.Kind == StatKind.Percent ? " %" : "";
                return (Control)Tip(Row(T(x.Def.Name, 13), T(x.Display, 12, Tok.Text, mono: true), T(t?.Display ?? "—", 12, Tok.Text2, mono: true),
                        Gap(x.BenchValue - (t?.BenchValue ?? 0), unit)),
                    $"{x.Def.Name} : importance {x.Weight:0.00} pour ta classe en {GameDatabase.ModeName(r.Mode)}. Comparé sur la valeur des joueurs " +
                    $"({(x.Def.Kind == StatKind.Percent ? "le %" : "la valeur chiffrée")}).");
            }).ToList();

        // Pièces : une ligne par emplacement, nom dans la couleur du grade, niveau d'objet + enchantement ; écart de niveau d'objet effectif.
        Control Piece(EquippedItem? i) => i is null ? T("vide", 12, Tok.Bad)
            : Tip(T($"{i.ItemLevel} +{i.EnchantLevel} · {i.Name}", 12, Tok.B(db.Grade(i.Grade).Color), mono: true), $"{i.Name} — {db.Grade(i.Grade).Name}, niveau {i.ItemLevel} +{i.EnchantLevel} / {i.MaxEnchantLevel}\n{string.Join("\n", i.MainStats.Select(e => e.Raw))}");
        var slots = me.Equipment.Select(i => i.Slot).Union(other.Equipment.Select(i => i.Slot))
            .OrderBy(sl => DollLayout.Select(d => d.Slot).ToList().IndexOf(sl) is var k and >= 0 ? k : 100 + (sl.StartsWith("Arcana") ? sl[^1] : 0)).ToList();
        var pieces = slots.Select(sl =>
        {
            var a = me.Equipment.FirstOrDefault(i => i.Slot == sl);
            var b = other.Equipment.FirstOrDefault(i => i.Slot == sl);
            return (Control)Row(T(db.SlotName(sl), 13), Piece(a), Piece(b), Gap((a?.Power ?? 0) - (b?.Power ?? 0)));
        }).ToList();

        // Compétences (même classe) : niveau total de chaque compétence utile, la plus importante d'abord ; les différences d'abord.
        var skills = new List<Control>();
        if (sameClass)
        {
            var theirs = other.Skills.Where(x => x.Acquired).GroupBy(x => x.Name).ToDictionary(g => g.Key, g => g.Max(x => x.Level));
            foreach (var a in r.Skills.Skills.Where(a => a.Priority > 0 && (a.Skill.Acquired || theirs.ContainsKey(a.Skill.Name)))
                         .OrderByDescending(a => a.Skill.Level != theirs.GetValueOrDefault(a.Skill.Name)).ThenByDescending(a => a.Priority).Take(24))
            {
                var mine = a.Skill.Acquired ? a.Skill.Level : 0;
                var t = theirs.GetValueOrDefault(a.Skill.Name);
                skills.Add(Tip(Row(WithIcon(SkillIcon(a.Skill, 18), T(a.Skill.Name, 13)), T(mine > 0 ? $"niv. {mine}" : "non apprise", 12, mine > 0 ? Tok.Text : Tok.Muted, mono: true),
                        T(t > 0 ? $"niv. {t}" : "non apprise", 12, t > 0 ? Tok.Text2 : Tok.Muted, mono: true), Gap(mine - t)),
                    $"{a.Skill.Name} — {a.Role}, importance {a.Priority:0.00} en {GameDatabase.ModeName(r.Mode)} ; niveau visé {a.Target}. Niveau total (points, Daevanion, équipement)."));
            }
        }

        // Daevanion : cases ouvertes par plateau.
        var boards = me.Boards.Select(b => b.Name).Union(other.Boards.Select(b => b.Name)).Select(name =>
        {
            var a = me.Boards.FirstOrDefault(b => b.Name == name);
            var b = other.Boards.FirstOrDefault(x => x.Name == name);
            return (Name: name, Mine: a?.OpenNodes ?? 0, Theirs: b?.OpenNodes ?? 0, Total: Math.Max(a?.TotalNodes ?? 0, b?.TotalNodes ?? 0));
        }).Where(x => x.Mine + x.Theirs > 0).Select(x => (Control)Row(T(x.Name, 13), T($"{x.Mine} / {x.Total}", 12, Tok.Text, mono: true),
            T($"{x.Theirs} / {x.Total}", 12, Tok.Text2, mono: true), Gap(x.Mine - x.Theirs))).ToList();

        return Page($"Progression · toi et {other.Name} · {Mode}", ProgressModes(),
            head,
            T($"{other.Name} : importé le {other.FetchedAtUtc.ToLocalTime():dd/MM/yyyy HH:mm}, analysé dans la même vue avec ses réglages (sans familiers ni combats). " +
              "Écart : toi moins lui, en vert quand tu es devant." + (sameClass ? "" : " Classes différentes : stats jugées selon ta classe, compétences non comparées."),
                12, Tok.Muted, wrap: true).WithLineHeight(1.4),
            TableCard("L'essentiel", null, Header(), summary),
            stats.Count > 0 ? TableCard($"Stats principales de ta classe · {stats.Count}", T("importance ≥ 0,5", 11, Tok.Muted, mono: true), Header(), stats) : null,
            TableCard($"Pièces et enchantements · {pieces.Count}", T("niveau d'objet +enchantement", 11, Tok.Muted, mono: true), Header(), pieces),
            skills.Count > 0 ? TableCard($"Compétences · {skills.Count}", T("différences d'abord", 11, Tok.Muted, mono: true), Header(), skills) : null,
            boards.Count > 0 ? TableCard($"Daevanion · {boards.Count} plateaux", T("cases ouvertes", 11, Tok.Muted, mono: true), Header(), boards) : null);
    }

    Control Details()
    {
        // Les simples informations (bilans chiffrés) sont repliées par défaut : la liste montre d'abord ce qu'il y a à faire.
        var infos = r.Findings.Count(f => f.Severity == Severity.Info);
        var toggle = Clickable(T(s.ShowInfo ? $"masquer les {Fmt.Plural(infos, "info")}" : $"afficher aussi les {Fmt.Plural(infos, "info")}", 11, Accent.Main), () => update(st => st.ShowInfo = !st.ShowInfo),
            hover: Tok.HoverStrong, padding: new Thickness(4, 0));
        var bySeverity = Badges(
            new[] { Severity.Critical, Severity.Important, Severity.Advice }
                .Select(level => (level, n: r.Findings.Count(f => f.Severity == level && !IsDone(f))))
                .Where(x => x.n > 0)
                .Select(x => (Control)Badge($"{Sev(x.level).Icon} " + (x.level switch
                {
                    Severity.Critical => Fmt.Plural(x.n, "critique"),
                    Severity.Important => Fmt.Plural(x.n, "important"),
                    _ => $"{x.n} à suivre",
                }), LevelColor(x.level))).Append(Arrange()).Append(toggle).ToArray());
        var groups = new List<Control>();
        var shown = r.Findings.Where(f => s.ShowInfo || f.Severity != Severity.Info);
        // Par écran (comme le reste de l'appli) ou par ressource : ce que chaque conseil demande, du plus immédiat (gratuit) au
        // plus long (sorties en donjon) ; les infos à part, à la fin.
        var grouped = s.ByNeed
            ? shown.GroupBy(f => (int)(f.Severity == Severity.Info ? Need.Info : f.Need ?? Need.Info)).OrderBy(g => g.Key).ToList()
            : shown.GroupBy(f => (int)f.Area).OrderBy(g => g.Key).ToList();
        foreach (var group in grouped)
        {
            string name;
            string? hint = null;
            Control? fold = null;
            var collapsed = false;
            if (s.ByNeed) (name, hint) = Fmt.NeedLabel((Need)group.Key);
            else
            {
                var key = (Area)group.Key;
                name = Fmt.Area(key);
                collapsed = s.Collapsed.Contains(key);
                fold = Clickable(T(collapsed ? "ouvrir ▸" : "replier ▾", 11, Tok.Muted, mono: true),
                    () => update(st => { if (!st.Collapsed.Remove(key)) st.Collapsed.Add(key); }), hover: Tok.HoverStrong, padding: new Thickness(4, 0));
            }
            var list = new StackPanel();
            groups.Add(Card(list, $"{name} · {group.Count()}", fold, new Thickness(0)));
            if (collapsed) continue;
            if (hint is not null)
            {
                var line = T(hint, 12, Tok.Muted, wrap: true).WithMargin(14, 8, 14, 6);
                list.Children.Add(line);
            }
            foreach (var f in group.OrderBy(IsDone).ThenBy(f => f.Severity))
            {
                // Une ligne par conseil (choix « A » du 8 novembre) : son titre, ce qu'il demande ; le reste dans l'inspecteur. Fait = grisé, en bas.
                var (icon, color) = Sev(f.Severity);
                var done = IsDone(f);
                var title = new TextBlock
                {
                    Text = f.Title, FontSize = 13, FontWeight = FontWeight.Medium, Foreground = done ? Tok.Muted : Tok.Text,
                    TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center,
                };
                if (done) title.TextDecorations = TextDecorations.Strikethrough;
                var tag = s.ByNeed ? Fmt.Area(f.Area) : NeedWord(f);
                var chip = tag is null ? (Control)new Border() : Badge(tag, f.Need == Need.Free && !s.ByNeed ? Tok.Good : Tok.Text2);
                var lead = f.Severity == Severity.Info ? (Control)new Border() : Check(f);
                var on = f.Title == SelectedFinding?.Title;
                var row = Clickable(ColumnsSpaced("22,18,*,Auto", 6, lead, T(icon, 13, color, FontWeight.SemiBold, mono: true), title, chip),
                    () => update(st => st.DetailsItem = f.Title), on ? Accent.Dim : null, Tok.Hover, new Thickness(14, 6));
                row.BorderBrush = Tok.RowLine;
                row.BorderThickness = on ? new Thickness(2, 0, 0, 1) : new Thickness(0, 0, 0, 1);
                if (on) row.BorderBrush = Accent.Main;
                list.Children.Add(Tip(row, f.Action is { } act ? $"→ {act}" : f.Detail));
            }
        }
        // Réalisés depuis l'import précédent : repliés en tête, la liste montre d'abord ce qu'il reste à faire.
        if (Achieved.Titles is { Count: > 0 } reached)
            groups.Insert(0, Expander($"✓ {Fmt.Plural(reached.Count, "conseil réalisé", "conseils réalisés")} depuis l'import du {Achieved.Since.ToLocalTime():dd/MM}",
                IsOpen("details:achieved"), () => Toggle("details:achieved"), () =>
                {
                    var list = new StackPanel { Spacing = 4, Margin = new Thickness(22, 0, 0, 0) };
                    foreach (var t in reached)
                    {
                        var line = T($"☑ {t}", 12, Tok.Muted, wrap: true);
                        line.TextDecorations = TextDecorations.Strikethrough;
                        list.Children.Add(line);
                    }
                    list.Children.Add(T("Ces conseils de l'import précédent ne ressortent plus de l'analyse de celui-ci.", 11, Tok.Faint, wrap: true));
                    return list;
                }));
        if (Skin.Comfort) pageLead = DetailsLead();
        return Page($"À faire · {Mode} · {Fmt.CountsText(r.Findings)}", bySeverity, groups.ToArray());
    }

    /// <summary>Le conseil choisi dans Détails ; à défaut, le premier qui reste à faire.</summary>
    Finding? SelectedFinding => r.Findings.FirstOrDefault(f => f.Title == s.DetailsItem)
        ?? r.Findings.Where(f => f.Severity != Severity.Info && !IsDone(f)).OrderBy(f => f.Severity).FirstOrDefault();

    /// <summary>Ce qu'un conseil demande, en un ou deux mots (pastille de Détails rangé par écran).</summary>
    static string? NeedWord(Finding f) => f.Need switch
    {
        Need.Free => "gratuit", Need.Combat => "prochaine sortie", Need.Rolls => "relances", Need.Engraving => "gravures",
        Need.Stones => "pierres", Need.Enchant => "enchantement", Need.Points => "points à gagner", Need.Farm => "donjon",
        Need.Pets => "familiers", _ => null,
    };

    /// <summary>Inspecteur de Détails : le conseil choisi en entier — quoi faire, le détail chiffré, ce qu'il demande, l'écran où agir.</summary>
    Control DetailsInspector()
    {
        var panel = new StackPanel { Children = { SectionHeader("Inspecteur · conseil") } };
        if (SelectedFinding is not { } f) return panel;
        var (icon, color) = Sev(f.Severity);
        var body = new StackPanel { Spacing = 14, Margin = new Thickness(14) };
        body.Children.Add(ColumnsSpaced("18,*", 6, T(icon, 15, color, FontWeight.SemiBold, mono: true), T(f.Title, 16, weight: FontWeight.SemiBold, wrap: true)));
        if (f.Action is { } act) body.Children.Add(Field("Quoi faire", act, Tok.Text));
        body.Children.Add(Field("Le détail", f.Detail.Replace('\n', ' '), Tok.Text2));
        if (f.Need is { } need && need != Need.Info)
        {
            var (needTitle, needHint) = Fmt.NeedLabel(need);
            body.Children.Add(Field($"Ce que ça demande : {needTitle.ToLowerInvariant()}", needHint, Tok.Text2));
        }
        body.Children.Add(KeyValue([("écran", Fmt.Area(f.Area), null), ("importance", f.Severity switch
        {
            Severity.Critical => "critique", Severity.Important => "important", Severity.Advice => "à suivre", _ => "pour info",
        }, color)]));
        var go = Clickable(T($"ouvrir l'écran {Fmt.Area(f.Area)} ›", 12, Accent.Main, FontWeight.SemiBold, mono: true), () => Go(f), hover: Tok.HoverStrong, padding: new Thickness(8, 4));
        go.BorderBrush = Accent.Main;
        go.BorderThickness = new Thickness(1);
        go.CornerRadius = new CornerRadius(3);
        go.HorizontalAlignment = HorizontalAlignment.Left;
        body.Children.Add(go);
        if (f.Severity != Severity.Info)
            body.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { Check(f), T(IsDone(f) ? "fait" : "marquer comme fait", 12, Tok.Text2).WithMargin(0, 2, 0, 0) } });
        panel.Children.Add(body);
        return panel;
    }

    /// <summary>« rangés par écran · par ressource » : le choix de rangement de Détails.</summary>
    Control Arrange()
    {
        Control Choice(string text, bool by)
        {
            var on = s.ByNeed == by;
            return Tip(Clickable(T(text, 11, on ? Accent.Main : Tok.Muted, on ? FontWeight.SemiBold : FontWeight.Normal), () => update(st => st.ByNeed = by),
                    hover: Tok.HoverStrong, padding: new Thickness(4, 0)),
                by ? "Par ce que chaque conseil demande : gratuit tout de suite, à ta prochaine sortie, relances de stats, gravures, enchantement, points à gagner, donjons…"
                   : "Par écran de l'appli : Stats, Équipement, Compétences, Daevanion…");
        }
        return new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 2, VerticalAlignment = VerticalAlignment.Center,
            Children = { T("rangés", 11, Tok.Muted), Choice("par écran", false), T("·", 11, Tok.Faint), Choice("par ressource", true) },
        };
    }
}

static class LayoutExtensions
{
    public static T WithMargin<T>(this T control, double uniform) where T : Control
    {
        control.Margin = new Thickness(uniform);
        return control;
    }

    public static T WithMargin<T>(this T control, double horizontal, double vertical) where T : Control
    {
        control.Margin = new Thickness(horizontal, vertical);
        return control;
    }

    public static T WithMargin<T>(this T control, double left, double top, double right, double bottom) where T : Control
    {
        control.Margin = new Thickness(left, top, right, bottom);
        return control;
    }
}
