using System.Globalization;
using System.Text;
using System.Text.Json;
using Aion2Builder.Analysis;
using Aion2Builder.Cli;
using Aion2Builder.Combat;
using Aion2Builder.GameData;
using Aion2Builder.Import;
using Aion2Builder.Model;
using Aion2Builder.Storage;

Console.OutputEncoding = Encoding.UTF8;

var cli = Args.Parse(args);
try
{
    return cli.Command switch
    {
        "servers" or "serveurs" => await Servers(cli),
        "search" => await Search(cli),
        "import" => await Import(cli),
        "import-raw" => ImportRaw(cli),
        "advise" or "conseils" => await Advise(cli),
        "list" => List(),
        "data" => Data(cli),
        "pets" or "familiers" => await Pets(cli),
        "simulate" or "simuler" => Simulate(cli),
        "enchant" or "enchanter" => await EnchantCommand(cli),
        "progress" or "progression" => Progress(cli),
        "rotation" => Rotation(cli),
        "combat" => CombatCommand(cli),
        "hdv" => HdvCommand(cli),
        "stats-jeu" or "ingame" => InGameCommand(cli),
        "perf" => PerfCommand(cli),
        "route" or "feuille" => RouteCommand(cli),
        "specs" or "specialisations" => SpecsCommand(cli),
        "bench" => await BenchCommand.Run(cli),
        _ => Help(),
    };
}
catch (Exception ex) when (ex is ArmoryException or InvalidDataException or InvalidOperationException or FileNotFoundException)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.Error.WriteLine(ex.Message);
    Console.ResetColor();
    return 1;
}

static int Help()
{
    Console.WriteLine("""
        Aion 2 Builder — conseils de build par personnage (JcE / JcJ)

          servers [--region eu] [--filter <texte>] [--refresh] Liste des serveurs (gardée en cache une semaine)
          search <nom> [--server <serveur>] [--region eu]     Cherche un personnage sur le site officiel
          import <nom> [--server <serveur>] [--region eu]     Importe et enregistre le personnage
                 [--raw <dossier>]                            (garde aussi les réponses brutes du site)
          import-raw <dossier> [--region eu]                  Réimporte des réponses brutes sauvegardées
          advise <nom|fichier.json> [--server <serveur>]      Analyse et conseils
                 [--mode pve|pvp|both] [--refresh] [--json]   (importe le personnage s'il n'est pas enregistré)
                 [--sp N] [--dp N] [--ariel N] [--azphel N] [--marchutan N]  points non dépensés (compétences, Daevanion), gardés par personnage
                 [--build joueurs|concu]                      build qui guide les conseils (joueurs ou conçu), gardé par personnage
                 [--md <fichier.md>]                          écrit le rapport en Markdown (à garder ou partager)
                 [--resume]                                   résumé court à coller dans Discord (bouton de l'Accueil)
          simulate <nom> [--daevanion next|respec|route] [--n 20] [--skills] [--build joueurs|concu] [--gear] [--mode pvp]
                 [--arcanes epique|unique] [--carte calice|manuscrit|boussole|cloche|miroir]
                                                              Et si… : notes, familles et stats avant → après
          enchant <nom> <emplacement> [--mode pvp]            Simulateur d'enchantement : stats (site officiel), niveau d'objet et note, niveau par niveau
          progress <nom>                                      Imports successifs et ce qui a changé
          rotation <classe|nom> [--targets 4] [--duration 120] [--mode pvp]
                                                              Rotations simulées : joueurs contre conçue
          combat <nom> [mots-ocr.tsv…]                        Combat NotMeter lu sur des captures (l'appli les lit seule)
          stats-jeu <nom> <mots-ocr.tsv…> [--save]            Fenêtre Stats du jeu lue sur des captures : site, en jeu, part cachée
          perf <nom>                                          Temps de chaque étape d'un recalcul de l'appli (diagnostic)
          route <nom> [--mode pvp]                            Feuille de route d'équipement : palier de score suivant, pièces, enchantement
          specs <nom> [--mode pvp]                            Spécialisations à équiper, sort par sort
          list                                                Personnages enregistrés
          data [export]                                       Fichiers de données (poids, paliers…) modifiables
          bench --out <benchmark.json> [--count 48] [--class <classe>] [--region eu]
                                                              Refait les joueurs de comparaison (niveau 45, site officiel)
          pets [--key <clé>] [--refresh] [--forget]            Familiers du Pet Meter, lus sur Aion 2 Todo (clé : onglet
                                                              Familiers → Pet Meter) ; comptés ensuite par « advise »

        Régions : eu, naw, nae, la, as. Données : %APPDATA%\Aion2Builder
        """);
    return 0;
}

static async Task<int> Servers(Args cli)
{
    using var client = ArmoryClient.Create();
    var servers = await new ServerCache().Get(client, cli.Region, cli.Has("refresh"));
    var filter = cli.Get("filter") ?? cli.Positional(0);
    var shown = servers.Where(s => filter is null || s.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)).ToList();
    foreach (var race in shown.GroupBy(s => s.Race).OrderBy(g => g.Key))
    {
        Console.WriteLine($"{(race.Key.Length == 0 ? "Race inconnue" : race.Key)} ({race.Count()}) :");
        Console.WriteLine("  " + string.Join(", ", race.Select(s => s.Name).Order()));
    }
    if (shown.Count == 0) Console.WriteLine($"Aucun serveur ne contient « {filter} » en région {cli.Region}.");
    return 0;
}

static async Task<int> Search(Args cli)
{
    var name = cli.Positional(0) ?? throw new InvalidOperationException("Précise un nom : search <nom>");
    using var client = ArmoryClient.Create();
    var db = GameDataStore.Load();
    var hits = await client.Search(cli.Region, name, cli.Get("server"));
    if (hits.Count == 0) { Console.WriteLine("Aucun résultat."); return 0; }
    foreach (var h in hits)
        Console.WriteLine($"{h.Name,-20} niv. {h.Level,-3} {(h.ClassCode is null ? "?" : db.FindClass(h.ClassCode)?.Name),-14} {h.ServerName,-14} {h.Race}");
    return 0;
}

static async Task<int> Import(Args cli)
{
    var name = cli.Positional(0) ?? throw new InvalidOperationException("Précise un nom : import <nom> --server <serveur>");
    var db = GameDataStore.Load();
    var (snapshot, raw) = await Fetch(db, cli, name);
    if (cli.Get("raw") is { } rawDir) { raw.SaveTo(rawDir); Console.WriteLine($"Réponses brutes : {Path.GetFullPath(rawDir)}"); }
    var path = new CharacterStore().Save(snapshot);
    PrintImported(snapshot, db, path);
    return 0;
}

static int ImportRaw(Args cli)
{
    var dir = cli.Positional(0) ?? throw new InvalidOperationException("Précise le dossier : import-raw <dossier>");
    var db = GameDataStore.Load();
    var snapshot = ArmoryMapper.Map(RawCharacter.LoadFrom(dir, cli.Get("region")), db);
    var path = new CharacterStore().Save(snapshot);
    PrintImported(snapshot, db, path);
    return 0;
}

static async Task<int> Advise(Args cli)
{
    var target = cli.Positional(0) ?? throw new InvalidOperationException("Précise un personnage : advise <nom> [--server <serveur>]");
    var db = GameDataStore.Load();
    var store = new CharacterStore();
    CharacterSnapshot snapshot;
    if (File.Exists(target)) snapshot = store.Load(target);
    else if (!cli.Has("refresh") && store.Find(target, cli.Get("server")) is { } saved) snapshot = store.Load(saved.Path);
    else
    {
        (snapshot, _) = await Fetch(db, cli, target);
        store.Save(snapshot);
    }

    var modes = (cli.Get("mode") ?? "pve").ToLowerInvariant() switch
    {
        "pvp" or "jcj" => new[] { GameMode.PvP },
        "both" or "les2" => [GameMode.PvE, GameMode.PvP],
        _ => [GameMode.PvE],
    };
    // Points non dépensés (relevés en jeu) : gardés par personnage, mis à jour par les options.
    var inputs = store.LoadInputs(snapshot);
    int Opt(string key, int current) => int.TryParse(cli.Get(key), out var v) ? Math.Max(0, v) : current;
    var updated = inputs with
    {
        UnspentSkillPoints = Opt("sp", inputs.UnspentSkillPoints),
        UnspentDaevanion = Opt("dp", inputs.UnspentDaevanion),
        UnspentAriel = Opt("ariel", inputs.UnspentAriel),
        UnspentAzphel = Opt("azphel", inputs.UnspentAzphel),
        UnspentMarchutan = Opt("marchutan", inputs.UnspentMarchutan),
        Build = cli.Get("build")?.ToLowerInvariant() switch
        {
            "designed" or "concu" or "conçu" => "designed",
            "players" or "joueurs" => "players",
            _ => inputs.Build,
        },
    };
    if (updated != inputs) store.SaveInputs(snapshot, inputs = updated);

    // Comme l'appli : combats gardés du perso (ceux du Pet Meter repris d'abord), pour les parts de dégâts mesurées.
    var combatStore = new CombatStore();
    var key = Path.GetFileNameWithoutExtension(store.Find(snapshot.Name, snapshot.ServerName)?.Path ?? snapshot.Name);
    PetMeterFights.Sync(combatStore, key, snapshot.Name, db);
    var combats = combatStore.List(key).Select(x => x.Log).ToList();

    var advisor = new Advisor(db);
    var pets = new PetStore().Load().Collection;
    var reports = modes.Select(m => advisor.Analyze(snapshot, m, inputs, pets, combats)).ToList();
    foreach (var r in reports) store.RecordScores(snapshot, r.Mode, r.Scores);
    if (cli.Has("json"))
    {
        Console.WriteLine(JsonSerializer.Serialize<object>(reports.Count == 1 ? reports[0] : reports, GameDataStore.Json));
        return 0;
    }
    if (cli.Has("resume"))
    {
        foreach (var r in reports) Console.WriteLine(ReportMarkdown.Summary(r));
        return 0;
    }
    if (cli.Get("md") is { } mdPath)
    {
        File.WriteAllText(mdPath, string.Join(Environment.NewLine, reports.Select(r => ReportMarkdown.Write(r, db, inputs))));
        Console.WriteLine($"Rapport Markdown : {Path.GetFullPath(mdPath)}");
        return 0;
    }
    foreach (var r in reports) new ReportPrinter(db, inputs).Print(r);
    return 0;
}

/// <summary>Personnage enregistré (nom ou fichier), sans import.</summary>
static (CharacterStore Store, CharacterSnapshot Snapshot) Saved(Args cli, string usage)
{
    var target = cli.Positional(0) ?? throw new InvalidOperationException(usage);
    var store = new CharacterStore();
    if (File.Exists(target)) return (store, store.Load(target));
    var saved = store.Find(target, cli.Get("server")) ?? throw new InvalidOperationException($"« {target} » n'est pas enregistré : advise {target} --server <serveur> l'importe.");
    return (store, store.Load(saved.Path));
}

static int Simulate(Args cli)
{
    var (store, snapshot) = Saved(cli, "Précise un personnage : simulate <nom> [--daevanion next|respec|route] [--n 20] [--skills] [--build joueurs|concu] [--gear] [--arcanes epique|unique] [--carte miroir]");
    var db = GameDataStore.Load();
    var mode = (cli.Get("mode") ?? "pve").ToLowerInvariant() is "pvp" or "jcj" ? GameMode.PvP : GameMode.PvE;
    var inputs = store.LoadInputs(snapshot);
    var pets = new PetStore().Load().Collection;
    var before = new Advisor(db).Analyze(snapshot, mode, inputs, pets);
    var options = new SimulationOptions(
        cli.Get("daevanion")?.ToLowerInvariant() switch { "next" or "suite" => DaevanionChoice.Next, "respec" => DaevanionChoice.Respec, "route" => DaevanionChoice.Route, _ => DaevanionChoice.None },
        int.TryParse(cli.Get("n"), out var n) ? Math.Max(1, n) : 20,
        cli.Has("skills"),
        cli.Get("build")?.ToLowerInvariant() switch { "designed" or "concu" or "conçu" => true, "players" or "joueurs" => false, _ => null },
        cli.Has("gear"),
        cli.Get("arcanes")?.ToLowerInvariant() switch { "commun" or "common" => "Common", "rare" => "Rare", "epique" or "épique" or "legend" => "Legend", "unique" => "Unique", _ => null },
        cli.Get("carte")?.ToLowerInvariant() switch { "calice" => "Arcana1", "manuscrit" => "Arcana2", "boussole" => "Arcana3", "cloche" => "Arcana4", "miroir" => "Arcana5", _ => null });
    if (!options.Any) throw new InvalidOperationException("Rien à simuler : --daevanion next|respec|route, --skills, --build joueurs|concu, --gear ou --arcanes epique|unique.");
    var after = Simulator.Run(db, before, inputs, pets, options);
    foreach (var x in Simulator.ArcanaChanges(db, snapshot, options))
        Console.WriteLine($"Arcane {x.Before.Name} : {db.Grade(x.Before.Grade).Name} → {db.Grade(x.After.Grade).Name}, niveau {x.Before.ItemLevel} → {x.After.ItemLevel}" +
                          (x.Divinity is null ? "" : $", {x.Divinity} {x.DivineBefore} → {x.DivineAfter}") + (x.ExtraSkills > 0 ? $", +{x.ExtraSkills} compétence(s) bonus au hasard (non comptées)" : ""));

    Console.WriteLine($"Simulation {snapshot.Name} ({GameDatabase.ModeName(mode)}) : {options}");
    string Line(string label, int b, int a) => $"  {label,-12} {b,3} → {a,3}  ({(a - b >= 0 ? "+" : "")}{a - b})";
    Console.WriteLine(Line("Global", before.Scores.Overall, after.Scores.Overall));
    Console.WriteLine(Line("Stats", before.Scores.Stats, after.Scores.Stats));
    Console.WriteLine(Line("Équipement", before.Scores.Gear, after.Scores.Gear));
    Console.WriteLine(Line("Compétences", before.Scores.Skills, after.Scores.Skills));
    Console.WriteLine(Line("Daevanion", before.Scores.Daevanion, after.Scores.Daevanion));
    Console.WriteLine("Familles :");
    foreach (var (b, a) in before.Stats.Categories.Zip(after.Stats.Categories))
        Console.WriteLine($"  {GameDatabase.CategoryName(b.Category),-9} {Fmt.Pct(b.Share),5} → {Fmt.Pct(a.Share),5}  (visé {Fmt.Pct(a.Target)})");
    var changes = Simulator.StatChanges(before, after);
    Console.WriteLine($"Stats qui changent ({changes.Count}) :");
    foreach (var (b, a) in changes.Take(25))
        Console.WriteLine($"  {a.Def.Name,-30} {b.Display,-16} → {a.Display}");
    return 0;
}

static List<IReadOnlyList<OcrWord>> OcrPages(Args cli) =>
    Enumerable.Range(1, 20).Select(cli.Positional).OfType<string>()
        .Select(f => (IReadOnlyList<OcrWord>)File.ReadAllLines(f).Select(l => l.Split('\t')).Where(p => p.Length >= 5)
            .Select(p => new OcrWord(p[4], double.Parse(p[0], CultureInfo.InvariantCulture), double.Parse(p[1], CultureInfo.InvariantCulture),
                double.Parse(p[2], CultureInfo.InvariantCulture), double.Parse(p[3], CultureInfo.InvariantCulture))).ToList()).ToList();

/// <summary>« hdv mots.tsv… » : les lignes lues sur des captures de l'hôtel des ventes (mots de « Aion2Builder.exe --ocr »).</summary>
static int HdvCommand(Args cli)
{
    var pages = Enumerable.Range(0, 20).Select(cli.Positional).OfType<string>()
        .Select(f => (IReadOnlyList<OcrWord>)File.ReadAllLines(f).Select(l => l.Split('	')).Where(p => p.Length >= 5)
            .Select(p => new OcrWord(p[4], double.Parse(p[0], CultureInfo.InvariantCulture), double.Parse(p[1], CultureInfo.InvariantCulture),
                double.Parse(p[2], CultureInfo.InvariantCulture), double.Parse(p[3], CultureInfo.InvariantCulture))).ToList()).ToList();
    if (pages.Count == 0) { Console.Error.WriteLine("hdv <mots.tsv>… : mots reconnus d'une capture du Marché du jeu"); return 1; }
    foreach (var words in pages)
    {
        var lines = MarketShotReader.Read(words, out var problem);
        if (problem is not null) Console.WriteLine("capture refusée : " + problem);
        Console.WriteLine($"{lines.Count} ligne(s)");
        foreach (var l in lines) Console.WriteLine($"  {l.Name} | annonces {l.Listings?.ToString() ?? "?"} | {l.Price} Kinah");
    }
    return 0;
}

/// <summary>Fenêtre Stats du jeu (mots reconnus par « Aion2Builder.exe --ocr ») : chaque stat lue, sa valeur sur le site, en jeu,
/// et la part que le site ne montre pas ; --save la garde dans les réglages du perso (comme l'appli).</summary>
/// <summary>Diagnostic : le temps de chaque étape d'un recalcul de l'appli (moyenne sur 5), pour repérer ce qui ralentit.</summary>
static int PerfCommand(Args cli)
{
    var (store, snapshot) = Saved(cli, "Précise un personnage : perf <nom>");
    var db = GameDataStore.Load();
    var key = Path.GetFileNameWithoutExtension(store.Find(snapshot.Name, snapshot.ServerName)?.Path ?? snapshot.Name);
    var combats = new CombatStore();
    var inputs = store.LoadInputs(snapshot);
    var pets = new PetStore().Load().Collection;
    double Time(Action a)
    {
        a();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        for (var i = 0; i < 5; i++) a();
        return sw.Elapsed.TotalMilliseconds / 5;
    }
    void Line(string label, Action a) => Console.WriteLine($"  {label,-32} {Time(a),8:0.0} ms");
    var logs = combats.List(key).Select(x => x.Log).ToList();
    Console.WriteLine($"{snapshot.Name} : {logs.Count} combats gardés, {PetMeterFights.For(snapshot.Name).Count} combats du Pet Meter, familiers {(pets is null ? "non reliés" : "reliés")}");
    Line("combats gardés (lecture)", () => combats.List(key));
    Line("combats du Pet Meter (lecture)", () => PetMeterFights.For(snapshot.Name));
    Line("progression (lecture)", () => store.Progress(snapshot));
    var advisor = new Advisor(db);
    Line("analyse complète", () => advisor.Analyze(snapshot, GameMode.PvE, inputs, pets, logs));
    // Les étapes de l'analyse, comme Advisor.Analyze.
    var profile = db.Resolve(snapshot.ClassCode, GameMode.PvE, inputs.UsesDesigned) with { PeerBasis = inputs.Comparison, Hidden = inputs.Hidden };
    var petAdvisor = new PetAdvisor(db);
    var stats = new StatAnalyzer(db, petAdvisor.Sources(pets));
    var sp = stats.Profile(snapshot, profile);
    Line("  stats", () => stats.Profile(snapshot, profile));
    var gearAdvisor = new GearAdvisor(db, stats);
    var gear = gearAdvisor.Plan(snapshot, profile, sp);
    Line("  équipement", () => gearAdvisor.Plan(snapshot, profile, sp));
    var skillAdvisor = new SkillAdvisor(db);
    var skills = skillAdvisor.Plan(snapshot, profile, inputs, logs);
    Line("  compétences", () => skillAdvisor.Plan(snapshot, profile, inputs, logs));
    var planner = new DaevanionPlanner(db, stats);
    var dae = planner.Plan(snapshot, profile, sp, inputs);
    Line("  Daevanion", () => planner.Plan(snapshot, profile, sp, inputs));
    var engr = new EngravingAdvisor(db);
    var engravings = engr.Plan(snapshot, profile, gear, sp);
    Line("  gravures", () => engr.Plan(snapshot, profile, gear, sp));
    var petPlan = petAdvisor.Plan(pets, profile, sp);
    Line("  familiers", () => petAdvisor.Plan(pets, profile, sp));
    Line("  conseils stats", () => stats.Findings(sp, profile, snapshot).ToList());
    Line("  conseils équipement", () => gearAdvisor.Findings(gear, snapshot, profile).ToList());
    Line("  conseils compétences", () => skillAdvisor.Findings(skills, snapshot, profile).ToList());
    Line("  conseils Daevanion", () => planner.Findings(dae, snapshot, profile).ToList());
    Line("  conseils gravures", () => engr.Findings(engravings, profile).ToList());
    Line("  conseils familiers", () => petAdvisor.Findings(petPlan, profile).ToList());
    if (logs.FirstOrDefault(l => l.Kind is null or "boss" or "dummy") is { Skills.Count: > 0 } combat)
        Line("  dernier combat", () => new CombatAnalyzer(db).Analyze(combat, profile));
    return 0;
}

static int InGameCommand(Args cli)
{
    var (store, snapshot) = Saved(cli, "Précise un personnage : stats-jeu <nom> <mots-ocr.tsv…> [--save]");
    var db = GameDataStore.Load();
    var values = InGameStatsReader.Read(db, OcrPages(cli));
    var inputs = store.LoadInputs(snapshot);
    var report = new Advisor(db).Analyze(snapshot, GameMode.PvE, inputs, new PetStore().Load().Collection);
    Console.WriteLine($"{values.Count} stats lues · {snapshot.Name}, niveau d'objet {snapshot.ItemLevel}");
    Console.WriteLine($"  {"Stat",-28} {"Site officiel",-20} {"En jeu",10} {"Part cachée",14}");
    foreach (var x in report.Stats.Stats.Where(x => values.ContainsKey(x.Def.Key)).OrderBy(x => x.Def.Name))
    {
        var v = values[x.Def.Key];
        var h = StatAnalyzer.HiddenPart(x, v);
        Console.WriteLine($"  {x.Def.Name,-28} {x.Display,-20} {Fmt.Num(v),10} {(h >= 0 ? "+" : "") + Fmt.Num(Math.Round(h, 1)),14}");
    }
    if (cli.Has("save"))
    {
        store.SaveInputs(snapshot, InGameStatsReader.WithInGame(report, inputs, values.ToDictionary(kv => kv.Key, kv => (double?)kv.Value)));
        Console.WriteLine("Gardé dans les réglages du perso.");
    }
    return 0;
}

static int CombatCommand(Args cli)
{
    var (store, snapshot) = Saved(cli, "Précise un personnage : combat <nom> [mots-ocr.tsv…] [--dry]");
    var db = GameDataStore.Load();
    var combats = new CombatStore();
    var key = Path.GetFileNameWithoutExtension(store.Find(snapshot.Name, snapshot.ServerName)?.Path ?? snapshot.Name);
    // Fichiers de mots reconnus (x, y, largeur, hauteur, texte par ligne, séparés par des tabulations) : une capture par fichier.
    var files = Enumerable.Range(1, 20).Select(cli.Positional).OfType<string>().ToList();
    CombatLog log;
    if (files.Count > 0)
    {
        var pages = files.Select(f => (IReadOnlyList<OcrWord>)File.ReadAllLines(f).Select(l => l.Split('\t')).Where(p => p.Length >= 5)
            .Select(p => new OcrWord(p[4], double.Parse(p[0], CultureInfo.InvariantCulture), double.Parse(p[1], CultureInfo.InvariantCulture),
                double.Parse(p[2], CultureInfo.InvariantCulture), double.Parse(p[3], CultureInfo.InvariantCulture))).ToList());
        log = NotMeterReader.Read(pages);
        if (!cli.Has("dry")) Console.WriteLine($"Enregistré : {combats.Save(key, log)}");
    }
    else
    {
        // Comme l'appli : les nouveaux combats du Pet Meter pour ce perso sont repris d'abord (les anciens reconvertis).
        if (PetMeterFights.Sync(combats, key, snapshot.Name, db) is > 0 and var fresh) Console.WriteLine($"{fresh} combat(s) du Pet Meter repris.");
        log = combats.Latest(key) ?? throw new InvalidOperationException($"Aucun combat pour {snapshot.Name} : lance le Pet Meter pendant tes combats, ou combat {snapshot.Name} <mots-ocr.tsv>.");
    }

    var inputs = store.LoadInputs(snapshot);
    var profile = db.Resolve(snapshot.ClassCode, GameMode.PvE, inputs.UsesDesigned);
    var report = new CombatAnalyzer(db).Analyze(log, profile);
    Console.WriteLine($"Combat de {log.Character} contre {log.Target} : {log.Duration:0} s, {Fmt.Big(log.TotalDamage)} dégâts, DPS {Fmt.Big(log.Dps)}, {log.Hits} coups, " +
                      (log.Source == "Pet Meter" ? $"{log.Skills.Count} sorts, {log.Casts?.Count ?? 0} lancers (Pet Meter)" : $"{log.Skills.Count}/{log.SkillCount} sorts lus sur {log.Pages} capture(s)") +
                      (report.Crit is { } c ? $", critique {Fmt.Pct(c)}" : "") + (report.Back is { } back ? $", de dos {Fmt.Pct(back)}" : ""));
    Console.WriteLine();
    foreach (var s in report.Skills)
        Console.WriteLine($"  {s.Skill.Name,-30} niv. {s.Skill.Level?.ToString() ?? "?",-3} {Fmt.Big(s.Skill.Damage),9} {Fmt.Pct(s.Skill.Share),5}" +
                          $"  ×{s.Skill.Uses,-3}{(s.Possible is { } m ? $"/{m,-3}" : "    ")} crit {(s.Skill.Crit is { } sc ? Fmt.Pct(sc) : "?"),5}  dos {(s.Skill.Back is { } sb ? Fmt.Pct(sb) : "?"),5}" +
                          $"{(s.Simulated is { } sim ? $"  simulé {Fmt.Pct(sim)}" : "")}  {s.Verdict}");
    Console.WriteLine();
    foreach (var b in report.Buffs)
        Console.WriteLine($"  buff {b.Buff.Name,-32} {(b.Buff.Uptime is { } u ? Fmt.Pct(u) : "?"),5} ×{b.Buff.Count} niv. {b.Buff.Level?.ToString() ?? "?"}  {b.Verdict}");
    Console.WriteLine();
    foreach (var f in report.Findings)
    {
        Console.WriteLine($"[{Fmt.Severity(f.Severity)}] {f.Title}");
        Console.WriteLine($"    {f.Detail}");
        if (f.Action is not null) Console.WriteLine($"    → {f.Action}");
    }
    return 0;
}

static int Rotation(Args cli)
{
    var db = GameDataStore.Load();
    var name = cli.Positional(0) ?? throw new InvalidOperationException("Précise une classe ou un personnage : rotation <classe|nom> [--targets 4] [--duration 120] [--mode pvp]");
    var store = new CharacterStore();
    var cls = db.FindClass(name)
              ?? (store.Find(name, cli.Get("server")) is { } saved ? db.FindClass(store.Load(saved.Path).ClassCode) : null)
              ?? throw new InvalidOperationException($"« {name} » : ni une classe, ni un personnage enregistré.");
    var mode = (cli.Get("mode") ?? "pve").ToLowerInvariant() is "pvp" or "jcj" ? GameMode.PvP : GameMode.PvE;
    var targets = int.TryParse(cli.Get("targets"), out var t) ? Math.Max(1, t) : 1;
    var duration = double.TryParse(cli.Get("duration"), out var d) ? Math.Max(10, d) : 120;
    Console.WriteLine($"Rotations simulées — {cls.Name}, {GameDatabase.ModeName(mode)}, {targets} cible(s), {duration:0} s (sorts au niveau 1, sans critiques ; seul buff : Esprit combatif du Pugiliste)");
    foreach (var (title, play) in new[] { ("Rotation des joueurs", cls.Play.GetValueOrDefault(mode)), ("Rotation conçue", cls.Designed?.Play.GetValueOrDefault(mode)) })
    {
        var sim = RotationSimulator.Run(db, cls.Code, RotationSimulator.Priority(play), duration, targets, boss: mode != GameMode.PvP);
        Console.WriteLine();
        Console.WriteLine($"  {title} : {(sim.Damage > 0 ? $"{Fmt.Num(Math.Round(sim.PerSecond))} % d'ATQ par seconde" : "rien à simuler")}");
        foreach (var c in sim.Casts)
            Console.WriteLine($"    {(c.Triggered ? $"{c.Name} (déclenché)" : c.Name),-40} ×{c.Casts,-4} {Fmt.Pct(c.Damage / sim.Damage),6}");
        foreach (var x in sim.Skipped) Console.WriteLine($"    écarté : {x}");
    }
    return 0;
}

static int Progress(Args cli)
{
    var (store, snapshot) = Saved(cli, "Précise un personnage : progress <nom> [--server <serveur>]");
    var db = GameDataStore.Load();
    var points = store.Progress(snapshot);
    Console.WriteLine($"Progression de {snapshot.Name} : {points.Count} import(s)");
    for (var i = 0; i < points.Count; i++)
    {
        var p = points[i];
        var score = p.Scores is null ? "" : " · score " + string.Join(" / ", p.Scores.Select(s => $"{GameDatabase.ModeName(Enum.Parse<GameMode>(s.Key))} {s.Value.Overall}"));
        Console.WriteLine($"  {p.FetchedAtUtc.ToLocalTime():dd/MM/yyyy HH:mm}  niv. {p.Level} · obj {p.ItemLevel} · pc {p.CombatPower}{score}");
        if (i > 0)
            foreach (var change in p.ChangesSince(points[i - 1], db.SlotName)) Console.WriteLine($"      · {change}");
    }
    return 0;
}

static int List()
{
    var list = new CharacterStore().List();
    if (list.Count == 0) { Console.WriteLine("Aucun personnage enregistré. Utilise : import <nom> --server <serveur>"); return 0; }
    var db = GameDataStore.Load();
    foreach (var c in list)
        Console.WriteLine($"{c.Name,-20} {db.FindClass(c.ClassCode)?.Name,-14} niv. {c.Level,-3} NO {c.ItemLevel,-5} {c.ServerName} ({c.Region})  lu le {c.FetchedAtUtc.ToLocalTime():dd/MM HH:mm}");
    return 0;
}

static int Data(Args cli)
{
    if (cli.Positional(0) == "export")
    {
        var written = GameDataStore.ExportDefaults(overwrite: cli.Has("force"));
        Console.WriteLine(written.Count == 0 ? "Fichiers déjà présents (ajoute --force pour les remplacer)." : string.Join(Environment.NewLine, written.Select(w => $"Écrit : {w}")));
    }
    Console.WriteLine($"Dossier des données : {AppPaths.DataDir}");
    foreach (var (file, overridden) in GameDataStore.Sources())
        Console.WriteLine($"  {file,-18} {(overridden ? "personnalisé" : "par défaut (intégré)")}");
    Console.WriteLine("Un fichier présent dans ce dossier remplace la version intégrée. « data export » y copie les valeurs par défaut.");
    return 0;
}

static async Task<int> Pets(Args cli)
{
    var store = new PetStore();
    if (cli.Has("forget")) { store.Forget(); Console.WriteLine("Clé et collection de familiers oubliées."); return 0; }
    var saved = store.Load();
    var collection = cli.Get("key") is not null || cli.Has("refresh") || saved.Collection is null
        ? await store.Refresh(cli.Get("key"))
        : saved.Collection;
    var db = GameDataStore.Load();
    var plan = new PetAdvisor(db).Plan(collection);
    var genera = plan.Genera.Where(g => g.Total > 0).ToList();
    Console.WriteLine($"Familiers (Aion 2 Todo{(store.Load().KeyHint is { } hint ? $", clé {hint}" : "")}, lus le {collection.FetchedAtUtc.ToLocalTime():dd/MM HH:mm}) : " +
                      $"{genera.Sum(g => g.Owned)}/{genera.Sum(g => g.Total)} obtenus, {genera.Sum(g => g.Maxed)} au niveau 3");
    foreach (var g in genera)
        Console.WriteLine($"  {g.Name,-8} {g.Owned,3}/{g.Total,-4} niv. 1/2/3 : {g.Counts[1],2}/{g.Counts[2],2}/{g.Counts[3],2}   " +
                          string.Join(", ", g.Stats.Where(s => s.Now > 0).Select(s => $"{s.Name} +{Fmt.Num(s.Now)}")));
    Console.WriteLine("Les conseils (espèce à farmer, familiers les plus proches) sont dans « advise ».");
    return 0;
}

static int RouteCommand(Args cli)
{
    var (store, snapshot) = Saved(cli, "Précise un personnage : route <nom> [--mode pvp]");
    var db = GameDataStore.Load();
    var mode = (cli.Get("mode") ?? "pve").ToLowerInvariant() is "pvp" or "jcj" ? GameMode.PvP : GameMode.PvE;
    var report = new Advisor(db).Analyze(snapshot, mode, store.LoadInputs(snapshot), new PetStore().Load().Collection);
    var plan = GearRoadmap.Build(db, report);
    Console.WriteLine($"{snapshot.Name} : niveau {plan.Level}, score d'équipement {plan.Score}" +
                      (plan.Reached is { } reached ? $" (atteint : {reached.Score} · {reached.Unlocks})" : ""));
    if (plan.Next is { } next) Console.WriteLine($"Prochain palier : {next.Score} (+{next.Score - plan.Score}) · {next.Unlocks}");
    Console.WriteLine();
    var total = plan.Score;
    var gates = db.Progression.Roadmap.Gates.Where(g => g.Score > plan.Score).ToList();
    foreach (var step in plan.Steps)
    {
        total += step.Gain;
        Console.WriteLine($"  {(step.Gain > 0 ? $"+{step.Gain}" : ""),4}  {step.Title}  (= {total})");
        Console.WriteLine($"        {step.Detail}");
        while (gates.Count > 0 && gates[0].Score <= total)
        {
            Console.WriteLine($"  ── {gates[0].Score} atteint : {gates[0].Unlocks}");
            gates.RemoveAt(0);
        }
    }
    Console.WriteLine();
    Console.WriteLine("Enchantement :");
    foreach (var e in plan.Enchants) Console.WriteLine($"  {e.SlotName,-20} +{e.Item.EnchantLevel}/{e.Max}  {e.Verdict,-9} {e.Text}");
    if (plan.SacredSlots.Count > 0)
        Console.WriteLine($"\nPierre sacrée : {string.Join(", ", plan.SacredSlots.Select(x => $"{x.SlotName} ({x.Count})"))} · {db.Progression.Roadmap.Stones.SacredFor(snapshot.ClassCode, mode)}");
    return 0;
}

static int SpecsCommand(Args cli)
{
    var (store, snapshot) = Saved(cli, "Précise un personnage : specs <nom> [--mode pvp]");
    var db = GameDataStore.Load();
    var mode = (cli.Get("mode") ?? "pve").ToLowerInvariant() is "pvp" or "jcj" ? GameMode.PvP : GameMode.PvE;
    var report = new Advisor(db).Analyze(snapshot, mode, store.LoadInputs(snapshot), new PetStore().Load().Collection);
    var slots = db.Settings.Skills.SpecialtySlots;
    Console.WriteLine($"Spécialisations de {snapshot.Name} ({GameDatabase.ModeName(mode)}, {report.Profile.Role.Name}) · emplacements aux niveaux {string.Join(", ", slots)}");
    foreach (var p in SpecAdvisor.Plan(db, report))
    {
        Console.WriteLine();
        Console.WriteLine($"  {p.Skill.Skill.Name} · niv. {p.Level}{(p.LevelAfter != p.Level ? $" ({p.LevelAfter} après déplacements)" : "")} · {p.Slots}/{slots.Count} emplacement(s)");
        foreach (var o in p.Options)
            Console.WriteLine($"    {(o.Rank is { } rank ? $"✓ {rank}" : o.Later ? "ensuite" : o.Unlocked ? "·" : $"niv {o.Spec.Level}"),-8} {o.Spec.Text}  [{o.Why} · {o.Score:0.00}]");
    }
    return 0;
}

static async Task<(CharacterSnapshot, RawCharacter)> Fetch(GameDatabase db, Args cli, string name)
{
    using var client = ArmoryClient.Create();
    var progress = new Progress<string>(m => Console.Error.Write($"\r{m,-40}"));
    var result = await client.FetchByName(db, cli.Region, name, cli.Get("server"), progress);
    Console.Error.Write($"\r{new string(' ', 40)}\r");
    return result;
}

static void PrintImported(CharacterSnapshot s, GameDatabase db, string path)
{
    Console.WriteLine($"Importé : {s.Name} — {db.FindClass(s.ClassCode)?.Name} niv. {s.Level}, niveau d'objet {s.ItemLevel}, PC {s.CombatPower}");
    Console.WriteLine($"  {s.Equipment.Count} pièces ({s.Equipment.Count(i => i.HasDetail)} détaillées), {s.Skills.Count} compétences, " +
                      $"{s.Boards.Count(b => b.Nodes.Count > 0)}/{s.Boards.Count} plateaux Daevanion détaillés");
    Console.WriteLine($"  Enregistré : {path}");
}

/// <summary>Simulateur d'enchantement d'une pièce : stats lues sur le site officiel à chaque niveau, niveau d'objet et note recalculée.</summary>
static async Task<int> EnchantCommand(Args cli)
{
    var (store, snapshot) = Saved(cli, "Précise un personnage et un emplacement : enchant <nom> <emplacement> (ex. Torso, Ring1)");
    var slot = cli.Positional(1) ?? throw new InvalidOperationException("Précise un emplacement : enchant <nom> <emplacement> (ex. Torso, Ring1)");
    var db = GameDataStore.Load();
    var item = snapshot.Equipment.FirstOrDefault(i => i.Slot.Equals(slot, StringComparison.OrdinalIgnoreCase) || db.SlotName(i.Slot).Equals(slot, StringComparison.OrdinalIgnoreCase))
               ?? throw new InvalidOperationException($"Pas de pièce « {slot} » : {string.Join(", ", snapshot.Equipment.Select(i => i.Slot))}.");
    var mode = (cli.Get("mode") ?? "pve").ToLowerInvariant() is "pvp" or "jcj" ? GameMode.PvP : GameMode.PvE;
    var inputs = store.LoadInputs(snapshot);
    var pets = new PetStore().Load().Collection;
    var before = new Advisor(db).Analyze(snapshot, mode, inputs, pets);
    var max = Math.Min(15, item.MaxEnchantLevel);
    Console.WriteLine($"{db.SlotName(item.Slot)} : {item.Name} ({item.Grade}, niveau {item.ItemLevel} +{item.EnchantLevel} / {item.MaxEnchantLevel}) · {string.Join(", ", item.MainStats.Select(e => e.Raw))}");
    var table = await EnchantTables.Load(db, snapshot, item, item.EnchantLevel + 1, max);
    foreach (var (level, stats) in table.OrderBy(kv => kv.Key))
    {
        var after = Simulator.Run(db, before, inputs, pets, new SimulationOptions { Item = item with { EnchantLevel = level, MainStats = stats } });
        Console.WriteLine($"  +{level,-3} {string.Join(", ", stats.Select(e => e.Raw)),-44} niveau d'objet {after.Character.ItemLevel} · note {before.Scores.Overall} → {after.Scores.Overall} " +
                          $"(stats {after.Scores.Stats}, équipement {after.Scores.Gear})");
    }
    return 0;
}

namespace Aion2Builder.Cli
{
    /// <summary>Arguments : commande, valeurs positionnelles et options --clé [valeur].</summary>
    sealed class Args
    {
        readonly List<string> positional = [];
        readonly Dictionary<string, string?> options = new(StringComparer.OrdinalIgnoreCase);
        public string Command { get; private init; } = "";

        public static Args Parse(string[] args)
        {
            var result = new Args { Command = args.Length > 0 ? args[0].ToLowerInvariant() : "" };
            for (var i = 1; i < args.Length; i++)
            {
                if (args[i].StartsWith("--"))
                {
                    var key = args[i][2..];
                    var value = i + 1 < args.Length && !args[i + 1].StartsWith("--") ? args[++i] : null;
                    result.options[key] = value;
                }
                else result.positional.Add(args[i]);
            }
            return result;
        }

        public string? Positional(int i) => i < positional.Count ? positional[i] : null;
        public string? Get(string key) => options.GetValueOrDefault(key);
        public bool Has(string key) => options.ContainsKey(key);
        public string Region => Get("region") ?? "eu";
    }
}
