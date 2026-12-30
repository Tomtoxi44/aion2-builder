using Aion2Builder.GameData;
using Aion2Builder.Model;

namespace Aion2Builder.Analysis;

/// <summary>Niveau atteint par un stigma avec un budget de fragments.</summary>
public sealed record ShardLevel(StigmaAdvice Stigma, int Level)
{
    public bool BeyondTarget => Level > Stigma.Skill.Level && Level > Stigma.Target;
}

/// <summary>
/// Ce que permettent les fragments disponibles à une date (<see cref="From"/> null : dès maintenant) : le niveau de chaque
/// stigma conseillé, dans le même ordre pour toutes les dates, et les fragments qui restent.
/// </summary>
public sealed record ShardStage(DateOnly? From, int Budget, List<ShardLevel> Levels, int Left);

/// <summary>Plan de dépense des fragments : une étape par date où une boutique relève sa limite.</summary>
public sealed record ShardPlan(List<ShardStage> Stages);

/// <summary>
/// Quoi monter avec les fragments en main et ceux qu'il reste à acheter dans les boutiques. Même ordre que « Prochains
/// fragments » : palier par palier jusqu'aux niveaux visés, le plus important d'abord ; le reste va au-delà des niveaux visés.
/// </summary>
public static class ShardPlanner
{
    public static ShardPlan Plan(GameDatabase db, SkillPlan skills, PlayerInputs inputs, DateOnly today)
    {
        var st = db.Settings.Stigmas;
        var open = st.ShardShops.Where(x => !inputs.ShardsBought.Contains(x.Id)).ToList();
        var advised = skills.Stigmas.Where(x => x.Recommended).ToList();
        var steps = Steps(st, advised);

        var budget = inputs.ShardsInHand + open.Where(x => x.From is null || x.From <= today).Sum(x => x.Shards);
        var stages = new List<ShardStage> { Stage(st, advised, steps, null, budget) };
        foreach (var later in open.Where(x => x.From > today).GroupBy(x => x.From).OrderBy(g => g.Key))
            stages.Add(Stage(st, advised, steps, later.Key, budget += later.Sum(x => x.Shards)));
        return new ShardPlan(stages);
    }

    static List<StigmaStep> Steps(StigmaSettings st, List<StigmaAdvice> advised)
    {
        var within = new List<StigmaStep>();
        var beyond = new List<StigmaStep>();
        foreach (var g in advised)
        {
            var target = Math.Min(g.Target, st.MaxLevel);
            for (var level = g.Skill.Level; level < st.MaxLevel;)
            {
                var to = Math.Min(st.MaxLevel, (level / 5 + 1) * 5);
                if (level < target) to = Math.Min(to, target);
                (level < target ? within : beyond).Add(new StigmaStep(g, level, to, st.ShardCost(level, to)));
                level = to;
            }
        }
        static IEnumerable<StigmaStep> Sort(List<StigmaStep> list) => list.OrderBy(x => x.To).ThenByDescending(x => x.Stigma.Priority);
        return [.. Sort(within), .. Sort(beyond)];
    }

    static ShardStage Stage(StigmaSettings st, List<StigmaAdvice> advised, List<StigmaStep> steps, DateOnly? from, int budget)
    {
        var levels = advised.ToDictionary(x => x.Skill.Id, x => x.Skill.Level);
        var left = budget;
        foreach (var step in steps)
        {
            // Palier trop cher : les niveaux payables quand même, puis on s'arrête là (le palier passe avant la suite).
            var level = step.From;
            while (level < step.To && st.ShardCost(level, level + 1) is var cost && cost <= left)
            {
                left -= cost;
                level++;
            }
            levels[step.Stigma.Skill.Id] = level;
            if (level < step.To) break;
        }
        return new ShardStage(from, budget, advised.Select(x => new ShardLevel(x, levels[x.Skill.Id])).ToList(), left);
    }
}
