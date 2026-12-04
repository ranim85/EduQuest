using EduQuest.Application.Abstractions;
using EduQuest.Application.Common;
using EduQuest.Domain.Catalog;
using EduQuest.Domain.Entities;
using EduQuest.Domain.Enums;
using EduQuest.Domain.Rules;

namespace EduQuest.Application.Challenges;

/// <summary>
/// Builds a full challenge for a station. Pedagogical policy, in order of priority:
/// <list type="number">
/// <item>Spaced repetition: a skill due for review (Leitner) takes the last slot.</item>
/// <item>Interleaving: from the key station on, otherwise the last slot reviews the weakest other subject.</item>
/// <item>Targeting: some slots focus the child's weakest skill available at this difficulty.</item>
/// <item>Variety: curated bank questions are mixed in; no duplicate question inside a challenge.</item>
/// </list>
/// </summary>
public sealed class ChallengeFactory
{
    private static readonly Subject[] MixedPool = [Subject.Math, Subject.Language, Subject.Logic, Subject.Science];

    /// <summary>Share of slots that target the weakest skill (the rest keep the curriculum's natural mix).</summary>
    internal const int TargetWeakSkillPercent = 35;
    /// <summary>Share of slots served from the curated question bank when it has a fitting question.</summary>
    internal const int BankQuestionPercent = 20;

    private readonly IReadOnlyDictionary<Subject, IQuestionGenerator> _generators;
    private readonly IRandomSource _rng;

    public ChallengeFactory(IEnumerable<IQuestionGenerator> generators, IRandomSource rng)
    {
        _generators = generators.ToDictionary(g => g.Subject);
        _rng = rng;
    }

    public ChallengeSession Create(Player player, ZoneDefinition zone, int stationIndex, DateTime nowUtc,
        IReadOnlyList<CustomQuestion>? bank = null)
    {
        var today = DateOnly.FromDateTime(nowUtc);
        var difficulty = Math.Clamp(player.EffectiveDifficulty(zone.Subject) + zone.StationDifficultyBonus(stationIndex),
            AgePolicy.MinDifficulty, AgePolicy.MaxDifficulty);

        var count = AgePolicy.QuestionsPerChallenge(difficulty);
        var questions = new List<ChallengeQuestion>(count);
        var seen = new HashSet<string>();
        var usedBank = new HashSet<Guid>();

        for (var i = 0; i < count; i++)
        {
            var subject = zone.Subject == Subject.Mixed ? MixedPool[i % MixedPool.Length] : zone.Subject;
            var questionDifficulty = zone.Subject == Subject.Mixed
                ? Math.Clamp(player.EffectiveDifficulty(subject) + zone.StationDifficultyBonus(stationIndex), 1, 10)
                : difficulty;

            ChallengeQuestion question;
            var attempts = 0;
            do
            {
                question = NextQuestion(player, subject, questionDifficulty, bank, usedBank);
                attempts++;
            } while (!seen.Add(Key(question)) && attempts < 8);

            questions.Add(question);
        }

        if (zone.Subject != Subject.Mixed && questions.Count >= 4)
        {
            var review = ReviewQuestion(player, zone.Subject, stationIndex, today);
            if (review is not null && !seen.Contains(Key(review))) questions[^1] = review;
        }

        if (zone.Subject == Subject.Mixed) _rng.Shuffle(questions);
        return ChallengeSession.Start(player.Id, zone.Code, stationIndex, zone.Subject, difficulty, questions, nowUtc);
    }

    private static string Key(ChallengeQuestion q) => $"{q.Prompt}|{q.Visual}";

    private ChallengeQuestion NextQuestion(Player player, Subject subject, int difficulty,
        IReadOnlyList<CustomQuestion>? bank, HashSet<Guid> usedBank)
    {
        if (bank is { Count: > 0 } && _rng.Chance(BankQuestionPercent))
        {
            var fitting = bank.Where(q => !usedBank.Contains(q.Id) && q.Fits(subject, player.Language, difficulty)).ToList();
            if (fitting.Count > 0)
            {
                var custom = _rng.Pick(fitting);
                usedBank.Add(custom.Id);
                return FromBank(custom);
            }
        }

        var skill = _rng.Chance(TargetWeakSkillPercent) ? WeakestSkill(player, subject, difficulty) : null;
        return Generate(subject, difficulty, player.Language, skill);
    }

    /// <summary>
    /// The skill to reinforce among those available at this difficulty: lowest mastery first;
    /// a never-practised skill counts as 50 % so new skills also get explored.
    /// </summary>
    internal string? WeakestSkill(Player player, Subject subject, int difficulty)
    {
        if (!_generators.TryGetValue(subject, out var generator)) return null;
        var skills = generator.SkillsAt(difficulty).ToList();
        if (skills.Count == 0) return null;
        _rng.Shuffle(skills);
        return skills.OrderBy(s => player.MasteryPercent(s) ?? 50).First();
    }

    private ChallengeQuestion? ReviewQuestion(Player player, Subject zoneSubject, int stationIndex, DateOnly today)
    {
        // 1) Spaced repetition: the most urgent due skill (other subjects preferred, they get less practice here).
        var due = player.DueReviews(today)
            .OrderBy(r => r.Subject == zoneSubject ? 1 : 0)
            .FirstOrDefault(r => _generators.ContainsKey(r.Subject));
        if (due is not null)
            return Generate(due.Subject, Math.Min(due.Difficulty, player.EffectiveDifficulty(due.Subject)), player.Language, due.SkillCode).AsReview();

        // 2) Interleaving from the key station on: the weakest other subject.
        if (stationIndex < WorldCatalog.KeyStationIndex) return null;
        var reviewSubject = PickReviewSubject(player, zoneSubject);
        return Generate(reviewSubject, player.EffectiveDifficulty(reviewSubject), player.Language).AsReview();
    }

    /// <summary>The other subject with the lowest adaptive offset; ties broken randomly.</summary>
    internal Subject PickReviewSubject(Player player, Subject current)
    {
        var others = MixedPool.Where(s => s != current).ToList();
        _rng.Shuffle(others);
        return others
            .OrderBy(s => player.Skills.FirstOrDefault(k => k.Subject == s)?.Offset ?? 0)
            .First();
    }

    private ChallengeQuestion FromBank(CustomQuestion custom) =>
        QuestionBuilder.Create(custom.Subject, custom.Prompt, custom.Visual, custom.CorrectAnswer, custom.Distractors,
            string.IsNullOrEmpty(custom.Explanation) ? custom.CorrectAnswer : custom.Explanation, _rng,
            string.IsNullOrEmpty(custom.SkillCode) ? $"bank.{custom.Subject.ToString().ToLowerInvariant()}" : custom.SkillCode);

    public ChallengeQuestion Generate(Subject subject, int difficulty, GameLanguage language, string? skillCode = null)
    {
        if (!_generators.TryGetValue(subject, out var generator))
            throw new InvalidOperationException($"No question generator registered for {subject}.");
        return generator.Generate(difficulty, language, _rng, skillCode);
    }
}
