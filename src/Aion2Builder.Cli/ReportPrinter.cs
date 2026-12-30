using Aion2Builder.Analysis;
using Aion2Builder.GameData;
using Aion2Builder.Model;

namespace Aion2Builder.Cli;

/// <summary>Affichage console d'un rapport de conseils.</summary>
sealed class ReportPrinter(GameDatabase db, PlayerInputs inputs)
{
    public void Print(AdviceReport r)
    {
        var c = r.Character;
        Title($"{c.Name} — {r.Profile.Class.Name} niv. {c.Level} · {c.ServerName} ({c.Region}) · niveau d'objet {c.ItemLevel} · PC {c.CombatPower}");
        Console.WriteLine($"Vue {GameDatabase.ModeName(r.Mode)} · rôle {r.Profile.Role.Name} · lu le {c.FetchedAtUtc.ToLocalTime():dd/MM/yyyy HH:mm}");
        Console.WriteLine($"Score {r.Scores.Overall}/100  (stats {r.Scores.Stats} · équipement {r.Scores.Gear} · compétences {r.Scores.Skills} · Daevanion {r.Scores.Daevanion})");
        var gains = WhatIf.Gains(r).Where(g => g.Delta > 0).ToList();
        if (gains.Count > 0)
            Console.WriteLine("Et si : " + string.Join(" · ", gains.Select(g => $"{g.Label} → {g.Overall} (+{g.Delta})")));
        var roadmap = GearRoadmap.Build(db, r);
        foreach (var hours in db.Settings.Week.Choices)
        {
            var week = WeekGoal.Plan(db, r, roadmap, hours);
            Console.WriteLine($"Semaine ({hours} h) : " + (week.Actions.Count == 0 ? "rien qui tienne" : string.Join(" · ", week.Actions.Select(a =>
                $"{a.Title} [{a.Hours:0.##} h{(a.Note != 0 ? $", {a.Note:+0;-0} note" : "")}{(a.ItemLevel > 0 ? $", +{a.ItemLevel} niv." : "")}{(a.Other is { } o ? $", {o}" : "")}]"))));
        }
        if (r.Profile.Class.Benchmark is { ItemLevel.Count: > 0 } bench && c.Level >= 45)
        {
            var nodes = r.Daevanion.Boards.Where(b => b.Pool == DaevanionPlanner.NormalPool).Sum(b => b.Board.OpenNodes);
            string Pos(int mine, List<int> sample) => $"{mine} (médiane {ClassBenchmark.Median(sample)}, devant {Fmt.Pct(ClassBenchmark.Percentile(sample, mine))})";
            Console.WriteLine($"Comparé à {bench.ItemLevel.Count} {r.Profile.Class.Name}s niv. 45 : niveau d'objet {Pos(c.ItemLevel, bench.ItemLevel)} · " +
                              $"PC {Pos(c.CombatPower, bench.CombatPower)} · cases Daevanion {Pos(nodes, bench.DaevanionNodes)}");
        }

        Section("Plan d'action — du plus rentable au moins rentable");
        var i = 0;
        foreach (var f in r.ActionPlan.Take(10))
        {
            Colored(Color(f.Severity), $"{++i,2}. [{Fmt.Severity(f.Severity)}] {f.Title}");
            foreach (var line in f.Detail.Split('\n')) Console.WriteLine($"    {line}");
            Console.WriteLine($"    → {f.Action}");
        }

        Section("Répartition des stats ajustables (stats secondaires, Daevanion, titres, stats divines)");
        foreach (var cat in r.Stats.Categories)
        {
            var bar = Bar(cat.Share, 24);
            var marker = Math.Abs(cat.Gap) <= db.Settings.Stats.CategoryTolerance ? "ok" : cat.Gap > 0 ? "trop" : "manque";
            Console.WriteLine($"  {GameDatabase.CategoryName(cat.Category),-9} {bar} {Fmt.Pct(cat.Share),5}  visé {Fmt.Pct(cat.Target),5}  {marker}");
        }
        Console.WriteLine($"  Efficacité : {Fmt.Pct(r.Stats.Efficiency)} de tes stats ajustables dans des stats utiles à ta classe (stats fixes des pièces hors calcul).");
        Console.WriteLine();
        Console.WriteLine($"  {"Stat",-30} {"Total",-16} {"Ajustable",9} {"Repère",8} {"Poids",6}");
        foreach (var s in r.Stats.Stats.Where(s => s.Budget > 0 || s.ExpectedShare >= 0.03).Take(18))
            Console.WriteLine($"  {s.Def.Name,-30} {s.Display,-16} {Fmt.Pct(s.Share),9} {s.TargetDisplay,8} {s.Weight,6:0.00}");

        Section($"Équipement — palier « {r.Gear.Stage.Name} »" + (r.Gear.NextStage is null ? "" : $" → « {r.Gear.NextStage.Name} » à {r.Gear.NextStage.MinItemLevel}"));
        foreach (var s in r.Gear.Slots.OrderByDescending(s => s.Priority))
        {
            var item = s.Item is null ? "—" : $"{s.Item.Name} — {db.Grade(s.Item.Grade).Name}, niv. {s.Power}, +{s.Item.EnchantLevel}";
            Colored(SlotColor(s.Status), $"  {s.SlotName,-19} {Fmt.Status(s.Status),-12} {item}");
            if (s.Status != SlotStatus.Ok) Console.WriteLine($"  {"",-19} {s.Advice}");
            if (s.Status is SlotStatus.Empty or SlotStatus.Replace or SlotStatus.Weak && s.NextSource is not null)
                Console.WriteLine($"  {"",-19} → {s.NextSource}");
        }

        if (r.Engravings.Items.Count > 0)
        {
            Section("Gravures d'âme et pierres — ✓ utile · ~ moyen · ✕ à remplacer");
            foreach (var e in r.Engravings.Items.OrderByDescending(e => e.NeedsWork).ThenByDescending(e => e.Priority))
            {
                var rate = e.HasSoulBinding ? $"lien d'âme {Fmt.Num(e.SoulBindRate ?? 0)} %" : "";
                var stones = e.StoneSlots > 0 ? $"{e.StoneKind} {e.Stones.Count}/{e.StoneSlots}" : "";
                Colored(e.NeedsWork ? ConsoleColor.Yellow : ConsoleColor.Gray, $"  {e.SlotName,-19} {rate,-20} {stones}");
                if (e.SoulLines.Count > 0) Console.WriteLine($"  {"",-19} {(e.HasSoulBinding ? "" : "options fixes : ")}{string.Join(" · ", e.SoulLines.Select(EngravingAdvisor.Describe))}");
                if (e.Stones.Count > 0) Console.WriteLine($"  {"",-19} {string.Join(" · ", e.Stones.Select(EngravingAdvisor.Describe))}");
                if (e.Action != SoulAction.None) Console.WriteLine($"  {"",-19} → {e.SoulAdvice}");
                if (e.StoneAdvice is not null) Console.WriteLine($"  {"",-19} → {e.StoneAdvice}");
                if (e.StoneUpgrade is not null) Console.WriteLine($"  {"",-19}   {e.StoneUpgrade}");
            }
        }

        Section($"Compétences — {r.Skills.SpentPoints} points investis + {r.Skills.UnspentPoints} non dépensés (niveau acheté max {db.Settings.Skills.BaseMax})");
        if (r.Skills.Focus.Count > 0)
        {
            Console.WriteLine($"  Focus dégâts ({r.Skills.DamageSource}) : un niveau rapporte le plus sur les sorts qui pèsent le plus");
            foreach (var a in r.Skills.Focus.Take(6))
                Console.WriteLine($"   {a.DamageRank,2}. {a.Skill.Name,-32} {Fmt.Pct(a.DamageShare),6}  niv. {a.TotalAfter,2} (acheté {a.RecommendedBase}, Daevanion +{a.BonusDaevanion}, arcanes +{a.BonusArcana}, équipement +{a.BonusGear})" +
                                  (a.OpenableNodes > 0 ? $"  · {a.OpenableNodes} case(s) Daevanion fermée(s)" : ""));
            foreach (var link in r.Skills.Chains) Console.WriteLine($"   suite comptée avec son sort : {link.Text}");
            Console.WriteLine();
        }
        Console.WriteLine($"  {"Compétence",-36} {"Importance",-14} {"Dégâts",6} {"Acheté",6} {"Bonus",6} {"Conseil",8}");
        foreach (var a in r.Skills.Skills)
        {
            var delta = a.Delta == 0 ? "=" : a.Delta > 0 ? $"+{a.Delta}" : a.Delta.ToString();
            Colored(a.Delta < 0 ? ConsoleColor.Red : a.Delta > 0 ? ConsoleColor.Green : a.Skill.Acquired ? ConsoleColor.Gray : ConsoleColor.DarkGray,
                $"  {(a.Kind == SkillKind.Passive ? "(P) " : "")}{a.Skill.Name,-32} {SkillAdvisor.Importance(a.Priority),-14} {(a.DamageShare > 0 ? Fmt.Pct(a.DamageShare) : "—"),6} {a.Base,6} {"+" + a.Bonus,6} {delta,8}");
            if (a.Delta != 0) Console.WriteLine($"      {a.Decision}");
        }
        if (r.Skills.Moves.Count > 0)
        {
            Console.WriteLine();
            Console.WriteLine("  Maintenant (réinitialisation gratuite) :");
            foreach (var g in r.Skills.Moves.GroupBy(m => m.To))
                Console.WriteLine($"   +{g.Sum(m => m.Points)} {g.Key.Skill.Name} ← " +
                    string.Join(", ", g.Select(m => m.From is null ? $"non dépensés −{m.Points}" : $"{m.From.Skill.Name} −{m.Points}")));
        }
        if (r.Skills.GearBonuses.Count > 0 || r.Skills.BonusWanted.Count > 0)
        {
            Console.WriteLine();
            Console.WriteLine($"  Niveaux bonus de l'équipement et des arcanes ({r.Skills.GearBonuses.Count(b => b.Strong)} bons, {r.Skills.GearBonuses.Count(b => !b.Useful)} perdus sur {r.Skills.GearBonuses.Count}) :");
            foreach (var b in r.Skills.GearBonuses.OrderBy(b => b.Useful))
                Colored(!b.Useful ? ConsoleColor.Red : b.Strong ? ConsoleColor.Green : ConsoleColor.Gray, $"   {(b.Arcana ? $"arcane {b.Item}" : db.SlotName(b.Slot)),-28} {b.SkillName + " +" + b.Levels,-30} {b.Verdict}");
            if (r.Skills.BonusWanted.Count > 0)
                Console.WriteLine($"   à chercher : {string.Join(", ", r.Skills.BonusWanted.Select(a => a.Skill.Name))}");
        }
        Console.WriteLine();
        Console.WriteLine("  Prochains points, dans l'ordre :");
        var n = 0;
        foreach (var x in r.Skills.NextPoints)
            Console.WriteLine($"   {++n,2}. {x.Skill.Skill.Name} {x.From} → {x.To}" + (x.Specialty is { } spec ? $"  (spécialisation du niveau {spec})" : "") +
                              (x.BeyondTarget ? "  (au-delà du visé)" : ""));
        if (n == 0) Console.WriteLine($"   compétences utiles au maximum achetable ({db.Settings.Skills.BaseMax}) : la suite passe par le Daevanion et l'équipement");
        Console.WriteLine();
        Console.WriteLine($"  Stigmas ({db.Settings.Stigmas.Slots} emplacements, fragments) :");
        foreach (var s in r.Skills.Stigmas.Where(s => s.Recommended || s.Skill.Equipped))
            Colored(s.Recommended == s.Skill.Equipped ? ConsoleColor.Gray : s.Recommended ? ConsoleColor.Green : ConsoleColor.Red,
                $"   {(s.Recommended ? (s.Skill.Equipped ? "garder " : "mettre ") : "retirer")} {s.Skill.Name,-36} niv. {s.Skill.Level,2} → {s.Target,-2} {s.Role}");
        if (r.Skills.NextShards.Count > 0)
            Console.WriteLine("  Prochains fragments : " + string.Join(" · ", r.Skills.NextShards.Select(x => $"{x.Stigma.Skill.Name} {x.From} → {x.To} ({x.Shards})")));
        if (db.Settings.Stigmas.ShardShops.Count > 0)
            foreach (var stage in ShardPlanner.Plan(db, r.Skills, inputs, DateOnly.FromDateTime(DateTime.Today)).Stages)
                Console.WriteLine($"  Fragments des boutiques, {(stage.From is { } from ? $"le {from:dd/MM}" : "maintenant")} ({stage.Budget}) : " +
                                  string.Join(" · ", stage.Levels.Where(x => x.Level > x.Stigma.Skill.Level).Select(x => $"{x.Stigma.Skill.Name} {x.Stigma.Skill.Level} → {x.Level}{(x.BeyondTarget ? "*" : "")}")) +
                                  (stage.Left > 0 ? $" · reste {stage.Left}" : ""));

        if (r.Profile.Play is { } play)
        {
            var designed = r.Profile.UsesDesigned ? r.Profile.Class.Designed : null;
            Section($"Rotation et façon de jouer — {(designed is null ? "build des joueurs" : "build conçu")} ({GameDatabase.ModeName(r.Mode)})");
            if (designed is not null) Console.WriteLine($"  {designed.Summary}");
            foreach (var phase in play.Rotation)
            {
                Console.WriteLine($"  {phase.Name} : {string.Join(" → ", phase.Steps)}");
                if (phase.Note.Length > 0) Console.WriteLine($"      {phase.Note}");
            }
            foreach (var tip in play.Tips) Console.WriteLine($"  • {tip}");
            if (designed is not null && designed.Differences.Count > 0)
            {
                Console.WriteLine("  Différences avec le build des joueurs :");
                foreach (var d in designed.Differences) Console.WriteLine($"   - {d}");
            }
            else if (designed is null && r.Profile.Class.Designed is not null)
                Console.WriteLine("  Un build conçu à partir des données des sorts existe aussi : advise <nom> --build concu");
        }

        Section("Daevanion");
        foreach (var b in r.Daevanion.Budgets.Where(b => DaevanionPlanner.Relevant(b.Pool, r.Mode)))
            Console.WriteLine($"  {db.Settings.Daevanion.PoolNames.GetValueOrDefault(b.Pool, b.Pool)} : {b.Spent} dépensés + {b.Unspent} non dépensés (tout remplir : {b.FillCost})");
        foreach (var b in r.Daevanion.Boards.Where(b => b.Relevant))
            Console.WriteLine($"  {b.Board.Name,-10} {b.Board.OpenNodes,3}/{b.Board.TotalNodes,-3} cases · {b.Spent,3}/{b.Total} points · {b.Reachable} accessibles");
        foreach (var respec in r.Daevanion.Respecs.Where(x => x.Remove.Count > 0 && x.Gain >= db.Settings.Daevanion.RespecMinGain))
        {
            Console.WriteLine();
            Colored(ConsoleColor.Yellow, $"  Réorganisation {db.Settings.Daevanion.PoolNames.GetValueOrDefault(respec.Pool, respec.Pool)} : +{Fmt.Pct(respec.Gain)} de valeur avec les mêmes {respec.Budget} points");
            foreach (var x in respec.Remove)
                Colored(ConsoleColor.Red, $"   retirer  {x.Board.Name,-9} ligne {x.Node.Row,2} col. {x.Node.Col,2}  {x.Effects}");
            foreach (var x in respec.Add)
                Colored(ConsoleColor.Green, $"   {x.Step,2}. prendre {x.Board.Name,-9} ligne {x.Node.Row,2} col. {x.Node.Col,2}  {x.Effects}");
        }
        foreach (var pool in r.Daevanion.ByPool)
        {
            var unspent = r.Daevanion.Budgets.First(b => b.Pool == pool.Key).Unspent;
            Console.WriteLine();
            Console.WriteLine($"  Prochaines cases — {db.Settings.Daevanion.PoolNames.GetValueOrDefault(pool.Key, pool.Key)}" +
                              (unspent > 0 ? $" (tes {unspent} points non dépensés couvrent les cases « faisable maintenant ») :" : " (suis la liste jusqu'à épuisement de tes points) :"));
            foreach (var s in pool)
                Colored(s.IsPassage ? ConsoleColor.DarkGray : ConsoleColor.Gray,
                    $"   {s.Step,3}. {s.Board.Name,-9} ligne {s.Node.Row,2} col. {s.Node.Col,2}  {Fmt.Num(s.Cumulative),4} pts  {s.Effects}{(s.IsPassage ? "  (passage)" : "")}{(s.Affordable ? "  [faisable maintenant]" : "")}");
        }
        foreach (var route in r.Daevanion.Routes.Where(x => x.Nodes.Count > 0))
        {
            Console.WriteLine();
            var inBudget = route.InBudget.ToList();
            Colored(ConsoleColor.Cyan, $"  Route conçue {db.Settings.Daevanion.PoolNames.GetValueOrDefault(route.Pool, route.Pool)} : depuis le centre, " +
                $"{inBudget.Count} cases pour tes {route.Budget} points ({(route.Gain >= 0 ? "+" : "")}{Fmt.Pct(route.Gain)} de valeur par rapport à ton placement actuel)");
            var open = inBudget.Count(x => x.Node.Open);
            var inRoute = inBudget.Select(x => x.Node.Id).ToHashSet();
            var outside = r.Daevanion.Boards.Where(b => b.Pool == route.Pool).SelectMany(b => b.Board.Nodes.Where(n => n.Open && !n.IsStart && !inRoute.Contains(n.Id))
                .Select(n => (b.Board, Node: n))).ToList();
            Console.WriteLine($"   {open} de ces cases sont déjà ouvertes chez toi ; {inBudget.Count - open} à ouvrir, {outside.Count} ouvertes chez toi hors de la route. " +
                              "L'ordre complet est dans l'écran Daevanion → Route conçue.");
            foreach (var x in inBudget.Where(x => !x.Node.Open))
                Colored(ConsoleColor.Green, $"   {x.Step,3}. ouvrir  {x.Board.Name,-9} ligne {x.Node.Row,2} col. {x.Node.Col,2}  {x.Effects}{(x.IsPassage ? "  (passage)" : "")}");
            foreach (var (board, node) in outside)
                Colored(ConsoleColor.Red, $"        retirer {board.Name,-9} ligne {node.Row,2} col. {node.Col,2}  {string.Join(", ", node.Effects.Select(e => e.Raw))}");
            foreach (var x in route.Nodes.Where(x => !x.Affordable && !x.Node.Open).Take(10))
                Colored(ConsoleColor.DarkCyan, $"   {x.Step,3}. suite   {x.Board.Name,-9} ligne {x.Node.Row,2} col. {x.Node.Col,2}  {Fmt.Num(x.Cumulative),4} pts  {x.Effects}{(x.IsPassage ? "  (passage)" : "")}");
        }

        Section("Familiers — effets de possession (Pet Meter via Aion 2 Todo)");
        if (!r.Pets.Linked) Console.WriteLine("  Non reliés : « pets --key <clé> » (clé : Aion 2 Todo, onglet Familiers → Pet Meter).");
        else
        {
            var best = r.Pets.Best;
            foreach (var g in r.Pets.Genera.Where(g => g.Total > 0))
            {
                var now = string.Join(", ", g.Stats.Where(s => s.Now > 0).Select(s => $"{s.Name} +{Fmt.Num(s.Now)}"));
                Colored(g == best ? ConsoleColor.Green : ConsoleColor.Gray,
                    $"  {g.Name,-8} {g.Owned,3}/{g.Total,-4} niv. 3 : {g.Maxed,-3} intérêt {g.PetValue,5:0.00}  {now}{(g == best ? "  ← à farmer" : "")}");
            }
            foreach (var f in r.Findings.Where(f => f.Area == Area.Pets && f.Severity == Severity.Advice))
            {
                foreach (var line in f.Detail.Split('\n')) Console.WriteLine($"  {line}");
                Console.WriteLine($"  → {f.Action}");
            }
        }

        Section("Détails et repères");
        foreach (var f in r.Findings.Where(f => f.Action is null || f.Severity == Severity.Info))
        {
            Colored(Color(f.Severity), $"  • {f.Title}");
            Console.WriteLine("    " + f.Detail.Replace("\n", "\n    "));
        }
        Console.WriteLine();
    }

    static string Bar(double ratio, int width)
    {
        var n = (int)Math.Round(Math.Clamp(ratio, 0, 1) * width);
        return new string('█', n) + new string('░', width - n);
    }

    static ConsoleColor Color(Severity s) => s switch
    {
        Severity.Critical => ConsoleColor.Red,
        Severity.Important => ConsoleColor.Yellow,
        Severity.Advice => ConsoleColor.Cyan,
        _ => ConsoleColor.Gray,
    };

    static ConsoleColor SlotColor(SlotStatus s) => s switch
    {
        SlotStatus.Empty => ConsoleColor.Red,
        SlotStatus.Replace or SlotStatus.Weak => ConsoleColor.Yellow,
        SlotStatus.Enchant => ConsoleColor.Cyan,
        _ => ConsoleColor.Gray,
    };

    static void Title(string text)
    {
        Console.WriteLine();
        Colored(ConsoleColor.White, $"══ {text} ══");
    }

    static void Section(string text)
    {
        Console.WriteLine();
        Colored(ConsoleColor.White, $"▌ {text}");
    }

    static void Colored(ConsoleColor color, string text)
    {
        Console.ForegroundColor = color;
        Console.WriteLine(text);
        Console.ResetColor();
    }
}
