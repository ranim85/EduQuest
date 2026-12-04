using System.Globalization;
using EduQuest.Application.Abstractions;
using EduQuest.Application.Challenges.Content;
using EduQuest.Application.Common;
using EduQuest.Domain.Entities;
using EduQuest.Domain.Enums;
using static EduQuest.Application.Challenges.QuestionBuilder;

namespace EduQuest.Application.Challenges.Generators;

/// <summary>Patterns, number sequences, comparisons and "odd one out" classification.</summary>
public sealed class LogicQuestionGenerator : SkillBasedGenerator
{
    public override Subject Subject => Subject.Logic;

    protected override IReadOnlyList<SkillRule> DefineRules() =>
    [
        new("logic.patterns", 1, 1, 50, (_, l, r) => Pattern(l, r, "AB")),
        new("logic.patterns", 2, 2, 40, (_, l, r) => Pattern(l, r, r.Chance(50) ? "AB" : "AAB")),
        new("logic.patterns", 3, 4, 35, (_, l, r) => Pattern(l, r, r.Pick(new[] { "ABC", "AAB", "ABB" }))),
        new("logic.patterns", 5, 6, 20, (_, l, r) => Pattern(l, r, "ABCD")),
        new("logic.odd_one_out", 1, 1, 30, (_, l, r) => OddOneOut(l, r)),
        new("logic.odd_one_out", 2, 2, 35, (_, l, r) => OddOneOut(l, r)),
        new("logic.odd_one_out", 3, 4, 30, (_, l, r) => OddOneOut(l, r)),
        new("logic.compare", 1, 1, 20, (_, l, r) => Biggest(l, r, 10)),
        new("logic.compare", 2, 2, 25, (_, l, r) => Biggest(l, r, 20)),
        new("logic.compare", 5, 6, 20, (_, l, r) => Biggest(l, r, 1000)),
        new("logic.arithmetic_seq", 3, 4, 35, (_, l, r) => Arithmetic(l, r, 1, 3, 20)),
        new("logic.arithmetic_seq", 5, 6, 60, (_, l, r) => Arithmetic(l, r, 2, 10, 50)),
        new("logic.arithmetic_seq", 7, 8, 35, (_, l, r) => Arithmetic(l, r, 3, 25, 100)),
        new("logic.geometric_seq", 7, 8, 40, (_, l, r) => Geometric(l, r)),
        new("logic.geometric_seq", 9, 10, 20, (_, l, r) => Geometric(l, r)),
        new("logic.growing_seq", 7, 8, 25, (_, l, r) => GrowingStep(l, r)),
        new("logic.growing_seq", 9, 10, 20, (_, l, r) => GrowingStep(l, r)),
        new("logic.squares", 9, 10, 30, (_, l, r) => Squares(l, r)),
        new("logic.alternating", 9, 10, 30, (_, l, r) => Alternating(l, r))
    ];

    private static string N(int v) => v.ToString(CultureInfo.InvariantCulture);

    private static ChallengeQuestion Sequence(GameLanguage l, IRandomSource rng, IReadOnlyList<int> terms, string rule)
    {
        var shown = string.Join(", ", terms.Take(terms.Count - 1).Select(N)) + ", ?";
        var answer = terms[^1];
        return Create(Subject.Logic,
            T(l, "Quel nombre continue la suite ?", "Which number comes next?", "ما العدد التالي في المتتالية؟"),
            shown, N(answer), NumericDistractors(answer, rng, Math.Max(2, Math.Abs(terms[^1] - terms[^2]) / 2)),
            rule, rng);
    }

    private static ChallengeQuestion Arithmetic(GameLanguage l, IRandomSource rng, int minStep, int maxStep, int maxStart)
    {
        var step = rng.Next(minStep, maxStep + 1);
        var descending = rng.Chance(30);
        var start = descending ? rng.Next(step * 5, step * 5 + maxStart) : rng.Next(0, maxStart);
        var terms = Enumerable.Range(0, 5).Select(i => descending ? start - i * step : start + i * step).ToList();
        return Sequence(l, rng, terms, descending
            ? T(l, $"On enlève {step} à chaque fois.", $"Subtract {step} each time.", $"نطرح {step} في كل مرة.")
            : T(l, $"On ajoute {step} à chaque fois.", $"Add {step} each time.", $"نضيف {step} في كل مرة."));
    }

    private static ChallengeQuestion Geometric(GameLanguage l, IRandomSource rng)
    {
        var factor = rng.Next(2, 4);
        var start = rng.Next(1, 6);
        var terms = Enumerable.Range(0, 5).Select(i => start * (int)Math.Pow(factor, i)).ToList();
        return Sequence(l, rng, terms, T(l, $"On multiplie par {factor} à chaque fois.", $"Multiply by {factor} each time.", $"نضرب في {factor} في كل مرة."));
    }

    private static ChallengeQuestion GrowingStep(GameLanguage l, IRandomSource rng)
    {
        var value = rng.Next(1, 10);
        var terms = new List<int> { value };
        for (var step = 1; terms.Count < 6; step++)
        {
            value += step;
            terms.Add(value);
        }
        return Sequence(l, rng, terms, T(l, "On ajoute 1, puis 2, puis 3, puis 4…", "Add 1, then 2, then 3, then 4…", "نضيف 1 ثم 2 ثم 3 ثم 4…"));
    }

    private static ChallengeQuestion Squares(GameLanguage l, IRandomSource rng)
    {
        var offset = rng.Next(1, 4);
        var terms = Enumerable.Range(offset, 5).Select(i => i * i).ToList();
        return Sequence(l, rng, terms, T(l, "Ce sont les carrés : 1×1, 2×2, 3×3…", "These are square numbers: 1×1, 2×2, 3×3…", "هذه هي الأعداد المربعة: 1×1، 2×2، 3×3…"));
    }

    private static ChallengeQuestion Alternating(GameLanguage l, IRandomSource rng)
    {
        var up = rng.Next(3, 10);
        var down = rng.Next(1, up);
        var value = rng.Next(5, 30);
        var terms = new List<int> { value };
        for (var i = 0; terms.Count < 7; i++)
        {
            value += i % 2 == 0 ? up : -down;
            terms.Add(value);
        }
        return Sequence(l, rng, terms, T(l, $"On ajoute {up}, puis on enlève {down}, et on recommence.", $"Add {up}, then subtract {down}, and repeat.", $"نضيف {up} ثم نطرح {down} ونعيد."));
    }

    private static ChallengeQuestion Pattern(GameLanguage l, IRandomSource rng, string shape)
    {
        var distinct = shape.Distinct().Count();
        var symbols = rng.Sample(EmojiCategories.Shapes, distinct);
        var map = shape.Distinct().Select((c, i) => (c, s: symbols[i])).ToDictionary(x => x.c, x => x.s);

        var length = shape.Length * 2 + rng.Next(1, shape.Length + 1);
        var sequence = Enumerable.Range(0, length).Select(i => map[shape[i % shape.Length]]).ToList();
        var answer = sequence[^1];
        var shown = string.Join(" ", sequence.Take(sequence.Count - 1)) + " ❓";
        var distractors = EmojiCategories.Shapes.Where(s => s != answer).OrderBy(s => symbols.Contains(s) ? 0 : 1).Take(3);
        var motif = string.Join(" ", shape.Select(c => map[c]));
        return Create(Subject.Logic,
            T(l, "Quelle forme vient ensuite ?", "Which shape comes next?", "ما الشكل التالي؟"),
            shown, answer, distractors,
            T(l, $"Le motif se répète : {motif}", $"The pattern repeats: {motif}", $"النمط يتكرر: {motif}"), rng);
    }

    private static ChallengeQuestion OddOneOut(GameLanguage l, IRandomSource rng)
    {
        var categories = rng.Sample(EmojiCategories.All, 2);
        var group = rng.Sample(categories[0].Items, 3);
        var intruder = rng.Pick(categories[1].Items);
        var shown = new List<string>(group) { intruder };
        rng.Shuffle(shown);
        return Create(Subject.Logic,
            T(l, "Lequel n'est pas de la même famille ?", "Which one does not belong?", "أيّها لا ينتمي إلى المجموعة؟"),
            string.Join(" ", shown), intruder, group,
            T(l, $"Les autres sont {categories[0].Fr}.", $"The others are {categories[0].En}.", $"البقية كلها {categories[0].Ar}."), rng);
    }

    private static ChallengeQuestion Biggest(GameLanguage l, IRandomSource rng, int max)
    {
        var numbers = new HashSet<int>();
        while (numbers.Count < 4) numbers.Add(rng.Next(1, max + 1));
        var biggest = numbers.Max();
        return Create(Subject.Logic,
            T(l, "Quel est le plus grand nombre ?", "Which is the biggest number?", "ما هو أكبر عدد؟"),
            "⚖️", N(biggest), numbers.Where(n => n != biggest).Select(N),
            T(l, $"{biggest} est le plus grand.", $"{biggest} is the biggest.", $"{biggest} هو الأكبر."), rng);
    }
}
