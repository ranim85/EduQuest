using EduQuest.Application.Abstractions;
using EduQuest.Application.Common;
using EduQuest.Domain.Entities;
using EduQuest.Domain.Enums;

namespace EduQuest.Application.Challenges;

/// <summary>
/// Strategy pattern: one generator per subject. Difficulty is a 1..10 scale derived from age + adaptivity.
/// Every generated question is tagged with a skill code from SkillCatalog.
/// </summary>
public interface IQuestionGenerator
{
    Subject Subject { get; }

    /// <summary>Skills this generator can produce at a given difficulty.</summary>
    IReadOnlyList<string> SkillsAt(int difficulty);

    /// <summary>Generates a question; when <paramref name="skillCode"/> is given, that skill is targeted.</summary>
    ChallengeQuestion Generate(int difficulty, GameLanguage language, IRandomSource rng, string? skillCode = null);
}

/// <summary>
/// Base class for generators described as a table of skill rules: each rule covers a difficulty band
/// and has a weight. Untargeted generation picks a rule by weight; targeted generation picks the rule
/// of the requested skill closest to the requested difficulty.
/// </summary>
public abstract class SkillBasedGenerator : IQuestionGenerator
{
    protected delegate ChallengeQuestion Builder(int difficulty, GameLanguage language, IRandomSource rng);

    protected sealed record SkillRule(string Code, int MinDifficulty, int MaxDifficulty, int Weight, Builder Build)
    {
        public bool Covers(int difficulty) => difficulty >= MinDifficulty && difficulty <= MaxDifficulty;
        public int DistanceTo(int difficulty) => Covers(difficulty) ? 0 : Math.Min(Math.Abs(difficulty - MinDifficulty), Math.Abs(difficulty - MaxDifficulty));
    }

    private IReadOnlyList<SkillRule>? _rules;
    private IReadOnlyList<SkillRule> AllRules => _rules ??= DefineRules();

    public abstract Subject Subject { get; }

    protected abstract IReadOnlyList<SkillRule> DefineRules();

    public IReadOnlyList<string> SkillsAt(int difficulty) =>
        AllRules.Where(r => r.Covers(Math.Clamp(difficulty, 1, 10))).Select(r => r.Code).Distinct().ToList();

    public ChallengeQuestion Generate(int difficulty, GameLanguage language, IRandomSource rng, string? skillCode = null)
    {
        difficulty = Math.Clamp(difficulty, 1, 10);
        SkillRule? rule = null;

        if (!string.IsNullOrEmpty(skillCode))
        {
            rule = AllRules.Where(r => r.Code == skillCode)
                .OrderBy(r => r.DistanceTo(difficulty))
                .FirstOrDefault();
        }

        rule ??= PickWeighted(AllRules.Where(r => r.Covers(difficulty)).ToList(), rng)
                 ?? AllRules.OrderBy(r => r.DistanceTo(difficulty)).First();

        var effective = rule.Covers(difficulty) ? difficulty : (difficulty < rule.MinDifficulty ? rule.MinDifficulty : rule.MaxDifficulty);
        return rule.Build(effective, language, rng).WithSkill(rule.Code);
    }

    private static SkillRule? PickWeighted(IReadOnlyList<SkillRule> rules, IRandomSource rng)
    {
        if (rules.Count == 0) return null;
        var total = rules.Sum(r => r.Weight);
        var roll = rng.Next(0, total);
        foreach (var rule in rules)
        {
            if (roll < rule.Weight) return rule;
            roll -= rule.Weight;
        }
        return rules[^1];
    }
}
