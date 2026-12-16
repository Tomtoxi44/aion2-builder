using System.Text.Json;
using Aion2Builder.GameData;

namespace Aion2Builder.Combat;

/// <summary>
/// Combats écrits par le Pet Meter (lus dans le trafic du jeu) : %LOCALAPPDATA%\AION2-pet-meter\fights\*.json, un fichier
/// par combat. Convertis en <see cref="CombatLog"/> avec les noms de sorts de spells.json ; un sort absent des données
/// (enchaînement, effet déclenché) garde son code.
/// </summary>
public static class PetMeterFights
{
    public static string Dir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AION2-pet-meter", "fights");

    /// <summary>Version de la conversion (2 : lancers groupés à 0,6 s, noms des enchaînements du Templier ; 3 : type du combat ;
    /// 4 : dégâts seconde par seconde sur la cible principale et combat entier ; 5 : « Boss (code …) » pour un boss sans nom ;
    /// 6 : nom du boss d'après bosses.json ; 7 : de nouveau « Boss (code …) », les noms relevés sans permission étant retirés ;
    /// 8 : joueurs du combat, Pet Meter v0.19.0 ; 11 : dégâts reçus et soins reçus seconde par seconde).</summary>
    public const int Version = 11;

    /// <summary>Types de combats gardés : boss, mannequin, JcJ (« other » : un pack de monstres, un monstre achevé).</summary>
    public static readonly HashSet<string> KeptKinds = ["boss", "dummy", "pvp"];

    /// <summary>
    /// Type d'un combat : écrit par le Pet Meter depuis la v0.7.3 ; pour un fichier plus ancien, déduit de ce qu'il garde
    /// (mannequin connu ; boss = cible principale d'un combat d'au moins 25 s qui prend au moins la moitié des dégâts).
    /// </summary>
    public static string KindOf(Fight f) => f.Kind
        ?? (Creatures.ContainsKey(f.Target.Code) ? "dummy"
            : f.Target.Code > 0 && f.Duration >= 25 && f.Target.Damage >= 0.5 * f.Damage ? "boss" : "other");

    /// <summary>
    /// Combat gardé à l'écran : captures NotMeter (importées à la main), et combats du Pet Meter contre un boss, le mannequin
    /// ou un joueur. Un ancien combat sans type : le mannequin, ou un combat d'au moins 25 s.
    /// </summary>
    public static bool Kept(CombatLog log) => log.Source != "Pet Meter"
        || (log.Kind is { } kind ? KeptKinds.Contains(kind) : log.Target == Creatures[2400032] || log.Duration >= 25);

    /// <summary>Nom du type pour l'affichage.</summary>
    public static string? KindName(CombatLog log) => log.Kind switch { "boss" => "boss", "dummy" => "mannequin", "pvp" => "JcJ", _ => null };

    /// <summary>
    /// Met à jour les combats gardés d'un perso : reconvertit ceux qu'une version plus ancienne a convertis (leur fichier
    /// existe encore), puis reprend les nouveaux (les 20 plus récents au plus). Rend le nombre de nouveaux combats.
    /// </summary>
    public static int Sync(Storage.CombatStore store, string characterKey, string character, GameDatabase db)
    {
        foreach (var (path, log) in store.List(characterKey))
            if (log.Source == "Pet Meter" && log.ImportVersion < Version && log.SourceFile is { } file && File.Exists(Path.Combine(Dir, file)))
            {
                try
                {
                    if (JsonSerializer.Deserialize<Fight>(File.ReadAllText(Path.Combine(Dir, file)), GameDataStore.Json) is { } f)
                        store.Overwrite(path, ToLog(f, Path.Combine(Dir, file), db));
                }
                catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException) { }
            }
        // Les packs de monstres ne sont pas gardés : ceux importés avant le tri sont retirés (ils restent dans le dossier du
        // Pet Meter, marqués importés pour ne pas revenir).
        var dropped = store.List(characterKey).Where(x => !Kept(x.Log)).ToList();
        foreach (var (path, _) in dropped) store.Delete(path);
        if (dropped.Count > 0) store.MarkImported(characterKey, dropped.Select(x => x.Log.SourceFile).OfType<string>());
        var known = store.Imported(characterKey);
        known.UnionWith(store.List(characterKey).Select(x => x.Log.SourceFile).OfType<string>());
        var fresh = For(character).Where(x => !known.Contains(Path.GetFileName(x.Path)) && KeptKinds.Contains(KindOf(x.Fight)))
            .Take(Storage.CombatStore.Keep).ToList();
        foreach (var (path, fight) in fresh) store.Save(characterKey, ToLog(fight, path, db));
        if (fresh.Count == 0) return 0;
        store.MarkImported(characterKey, fresh.Select(x => Path.GetFileName(x.Path)));
        store.Prune(characterKey);
        return fresh.Count;
    }

    /// <summary>
    /// Créatures connues : code du Pet Meter → nom. Boss : noms des guides publics (allthings.how, bo3.gg, wikily.gg), rattachés
    /// aux codes d'après l'ordre des combats de l'utilisateur ; « (probable) » tant qu'il ne l'a pas confirmé en jeu (carte
    /// « Noms des boss »). Jamais de relevé en masse d'un site tiers.
    /// </summary>
    static readonly Dictionary<long, string> Creatures = new()
    {
        [2400032] = "Mannequin d'entraînement",
        // Temple Divin du Feu
        [2300311] = "Red Spark Ignus (probable)",
        [2300312] = "Black Smoke Murute (probable)",
        [2300371] = "Désir de Kromede",
        // Shattered Arkanis
        [2300908] = "Siliator of Deceit (probable)",
        [2300909] = "Ruthilis of Pain (probable)",
    };

    /// <summary>
    /// Nom à afficher pour la cible d'un combat enregistré : « Boss (code 2300371) » devient le nom du boss une fois connu, même
    /// pour les combats importés avant (le nom n'est pas réécrit dans le fichier).
    /// </summary>
    public static string Label(string target) =>
        target.StartsWith("Boss (code ", StringComparison.Ordinal) && target.EndsWith(')')
        && long.TryParse(target.AsSpan(11, target.Length - 12), out var code) && Creatures.TryGetValue(code, out var name) ? name : target;

    public sealed record Fight(int Version, string Meter, string Character, long Entity, string Start, string StartUtc, double Duration,
        double Damage, int Hits, FightTarget Target, List<FightSkill> Skills, List<double[]> Casts, FightTaken Taken, FightHeals Heals, long Map = 0,
        string? Kind = null, List<double>? Timeline = null, FightWhole? Whole = null, List<FightPlayer>? Players = null, FightGroup? Group = null,
        List<FightBossHit>? Aggro = null, List<double>? TakenTimeline = null, List<double>? HealsTimeline = null);
    /// <summary>Un coup du boss (Pet Meter v0.21.2) : secondes depuis ton premier coup, sort, cible (« me », un nom, « Classe n » ;
    /// null pour une créature), joueur ou non, dégâts.</summary>
    public sealed record FightBossHit(double T, long Skill, string? To, bool Player, double Damage);
    /// <summary>
    /// Un joueur du combat (Pet Meter v0.19.0), toi compris, vu par son compteur en direct sur la cible principale : nom (null
    /// s'il n'est pas apparu près de toi), préfixe de classe de ses sorts, numéro dans sa classe, puissance de combat, dégâts,
    /// DPS et part sur le combat du groupe, sorts principaux (code 0 : ses invocations).
    /// </summary>
    public sealed record FightPlayer(bool Me, string? Name, int? Cls, string? Class, int? Number, double? Power, double Damage, double Dps,
        double Share, double Hits = 0, double Crits = 0, List<FightPlayerSkill>? Skills = null, List<double[]>? Timeline = null);
    public sealed record FightPlayerSkill(long Code, double Damage, double Hits, double Casts);
    /// <summary>Combat du groupe sur la cible principale : du premier au dernier coup de quiconque, dégâts de tous.</summary>
    public sealed record FightGroup(double Duration, double Damage);

    /// <summary>Classe d'un joueur d'après le préfixe de ses sorts (11 : Gladiateur… ; skills.json du Pet Meter).</summary>
    static readonly Dictionary<int, string> ClassByPrefix = new()
    {
        [11] = "GLADIATOR", [12] = "TEMPLAR", [13] = "ASSASSIN", [14] = "RANGER", [15] = "SORCERER", [16] = "ELEMENTALIST", [17] = "CLERIC", [18] = "CHANTER", [19] = "BRAWLER",
    };

    static CombatPlayer Player(FightPlayer p, GameDatabase db)
    {
        // Pet Meter v0.21.1 : ses lancers datés (comme les tiens, une utilisation = les lancers d'un sort à moins de 0,6 s).
        var casts = p.Timeline is { Count: > 0 } timeline ? Casts(timeline, db) : null;
        return new(p.Me, p.Name,
            p.Cls is { } c && ClassByPrefix.TryGetValue(c, out var code) ? code : p.Class is { } n ? db.FindClass(n)?.Code : null,
            p.Number, p.Power is > 0 ? (long)p.Power : null, p.Damage, p.Dps, p.Share, p.Hits > 0 ? p.Crits / p.Hits : null,
            (p.Skills ?? []).Select(k => new CombatPlayerSkill(k.Code == 0 ? "Invocations" : Name(db, k.Code), p.Damage > 0 ? k.Damage / p.Damage : 0,
                casts?.Count(x => x.Code == k.Code) ?? (int)k.Casts, k.Damage, (int)k.Hits)).ToList())
        { Casts = casts };
    }

    /// <summary>Lancers datés : chaque utilisation envoie deux messages (le lancer, puis sa suite 0,15 à 0,4 s après) : un même
    /// sort à moins de 0,6 s ne compte qu'une fois (recoupé avec NotMeter).</summary>
    static List<CombatCast> Casts(IEnumerable<double[]> raw, GameDatabase db)
    {
        var casts = new List<CombatCast>();
        foreach (var c in raw.Where(c => c.Length >= 2).OrderBy(c => c[0]))
        {
            var code = (long)c[1];
            if (casts.LastOrDefault(x => x.Code == code) is { } previous && c[0] - previous.T < 0.6) continue;
            casts.Add(new CombatCast(c[0], code, Name(db, code)));
        }
        return casts;
    }
    /// <summary>Combat entier (Pet Meter v0.7.4) : durée et dégâts adds compris, et à quel moment la cible principale a été frappée.</summary>
    public sealed record FightWhole(double Duration, double Damage, double Offset);
    public sealed record FightTarget(long Entity, long Code, double Damage);
    public sealed record FightSkill(long Code, int Hits, double Damage, int Crits, int Back, int Front, int Positioned, double Max, bool Summon);
    public sealed record FightTaken(double Damage, int Hits, double Max);
    public sealed record FightHeals(double Amount, int Hits);

    /// <summary>Combats du Pet Meter pour ce personnage (nom), le plus récent d'abord.</summary>
    public static List<(string Path, Fight Fight)> For(string character) =>
        All().Where(x => string.Equals(x.Fight.Character, character, StringComparison.OrdinalIgnoreCase)).ToList();

    /// <summary>Tous les combats du dossier, le plus récent d'abord ; relus seulement quand un fichier a changé (l'appli les
    /// demande à chaque recalcul).</summary>
    static List<(string Path, Fight Fight)> All()
    {
        if (!Directory.Exists(Dir)) return [];
        var files = new DirectoryInfo(Dir).GetFiles("*.json").OrderByDescending(f => f.Name, StringComparer.Ordinal).ToList();
        var stamp = Storage.CombatStore.Stamp(files);
        lock (ReadLock)
            if (Read.Stamp == stamp) return Read.List;
        var list = new List<(string, Fight)>();
        foreach (var path in files.Select(f => f.FullName))
        {
            try
            {
                if (JsonSerializer.Deserialize<Fight>(File.ReadAllText(path), GameDataStore.Json) is { } f) list.Add((path, f));
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException) { }
        }
        lock (ReadLock) Read = (stamp, list);
        return list;
    }

    static (string? Stamp, List<(string Path, Fight Fight)> List) Read = (null, []);
    static readonly object ReadLock = new();

    static string Name(GameDatabase db, long code) =>
        code >= 10_000_000 && db.Spell(code) is { } s ? s.Name : $"Sort {code}";

    public static CombatLog ToLog(Fight f, string path, GameDatabase db)
    {
        var casts = Casts(f.Casts, db);
        var skills = f.Skills.Select(s => new CombatSkill(Name(db, s.Code), null, s.Damage, f.Damage > 0 ? s.Damage / f.Damage : 0,
            casts.Count(c => c.Code == s.Code), s.Hits, s.Hits > 0 ? (double)s.Crits / s.Hits : null,
            s.Positioned > 0 ? (double)s.Back / s.Positioned : null, null)).ToList();
        var start = DateTime.TryParse(f.StartUtc, null, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out var t)
            ? t : File.GetLastWriteTimeUtc(path);
        return new CombatLog
        {
            Source = "Pet Meter", ImportedAtUtc = start, Character = f.Character, ImportVersion = Version, Kind = KindOf(f),
            Target = Creatures.TryGetValue(f.Target.Code, out var n) ? n
                : KindOf(f) == "pvp" ? "Joueur" : f.Target.Code > 0 ? $"{(KindOf(f) == "boss" ? "Boss" : "Créature")} (code {f.Target.Code})" : "Monstres",
            Duration = f.Duration, TotalDamage = f.Damage, Dps = f.Duration > 0 ? f.Damage / f.Duration : 0, Hits = f.Hits,
            SkillCount = skills.Count, Skills = skills.OrderByDescending(s => s.Damage).ToList(), Pages = 0,
            SourceFile = Path.GetFileName(path), DamageTaken = f.Taken.Damage, HitsTaken = f.Taken.Hits, MaxTaken = f.Taken.Max,
            Heals = f.Heals.Amount, Casts = casts, Map = f.Map > 0 ? f.Map : null,
            Timeline = f.Timeline, TakenTimeline = f.TakenTimeline, HealsTimeline = f.HealsTimeline, WholeDuration = f.Whole?.Duration, WholeDamage = f.Whole?.Damage, FocusOffset = f.Whole?.Offset,
            Players = f.Players is { Count: > 0 } players ? players.Select(p => Player(p, db)).ToList() : null, GroupDuration = f.Group?.Duration,
            BossHits = f.Aggro is { Count: > 0 } aggro ? aggro.Select(h => new CombatBossHit(h.T, h.Skill, h.To, h.Player, h.Damage)).ToList() : null,
        };
    }
}
