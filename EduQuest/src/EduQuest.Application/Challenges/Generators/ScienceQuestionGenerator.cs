using EduQuest.Application.Abstractions;
using EduQuest.Application.Challenges.Content;
using EduQuest.Application.Common;
using EduQuest.Domain.Entities;
using EduQuest.Domain.Enums;
using static EduQuest.Application.Challenges.QuestionBuilder;

namespace EduQuest.Application.Challenges.Generators;

/// <summary>Picks a fact whose level is close to (and not above) the player's difficulty, optionally for one skill.</summary>
public sealed class ScienceQuestionGenerator : IQuestionGenerator
{
    public Subject Subject => Subject.Science;

    public IReadOnlyList<string> SkillsAt(int difficulty) =>
        Pool(difficulty, null).Select(f => f.Skill).Distinct().ToList();

    public ChallengeQuestion Generate(int difficulty, GameLanguage lang, IRandomSource rng, string? skillCode = null)
    {
        var fact = rng.Pick(Pool(difficulty, skillCode));
        var text = fact.In(lang);
        var correct = text.Options[0];
        var explanation = T(lang, $"Bonne réponse : {correct}.", $"Correct answer: {correct}.", $"الإجابة الصحيحة: {correct}.")
                          + (string.IsNullOrEmpty(text.Fact) ? string.Empty : " " + text.Fact);

        return Create(Subject.Science, text.Question, fact.Visual, correct, text.Options.Skip(1), explanation, rng, fact.Skill);
    }

    private static List<ScienceFact> Pool(int difficulty, string? skill)
    {
        IEnumerable<ScienceFact> facts = ScienceBank.Facts;
        if (!string.IsNullOrEmpty(skill) && facts.Any(f => f.Skill == skill)) facts = facts.Where(f => f.Skill == skill);

        var list = facts.ToList();
        var pool = list.Where(f => f.MinDifficulty <= difficulty && f.MinDifficulty >= difficulty - 3).ToList();
        if (pool.Count == 0) pool = list.Where(f => f.MinDifficulty <= difficulty).ToList();
        if (pool.Count == 0) pool = list.OrderBy(f => f.MinDifficulty).Take(3).ToList();
        return pool;
    }
}
