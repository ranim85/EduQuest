using System.Globalization;
using EduQuest.Application.Abstractions;
using EduQuest.Application.Common;
using EduQuest.Domain.Entities;
using EduQuest.Domain.Enums;
using static EduQuest.Application.Challenges.QuestionBuilder;

namespace EduQuest.Application.Challenges.Generators;

/// <summary>
/// Arithmetic progression aligned on primary-school curricula, described as a table of skills:
/// 1 counting → 2 sums ≤ 10 → 3-4 add/sub ≤ 20/50 → 5 ≤ 100 + tables 2/5/10 → 6-7 tables &amp; division
/// → 8 multi-digit &amp; word problems → 9 missing factor &amp; fractions → 10 percentages &amp; order of operations.
/// </summary>
public sealed class MathQuestionGenerator : SkillBasedGenerator
{
    private static readonly string[] CountingEmojis = ["🍎", "⭐", "🐟", "🐚", "🌸", "🦀", "🍓", "🎈"];

    public override Subject Subject => Subject.Math;

    protected override IReadOnlyList<SkillRule> DefineRules() =>
    [
        new("math.counting", 1, 1, 50, (_, l, r) => Counting(l, r, 1, 6)),
        new("math.counting", 2, 2, 30, (_, l, r) => Counting(l, r, 4, 11)),
        new("math.add_small", 1, 1, 50, (_, l, r) => EmojiAddition(l, r, 5)),
        new("math.add_small", 2, 2, 70, (_, l, r) => AddSub(l, r, 10, allowSubtraction: r.Chance(30))),
        new("math.add_sub_20", 3, 3, 100, (_, l, r) => AddSub(l, r, 20, allowSubtraction: true)),
        new("math.add_sub_100", 4, 4, 75, (_, l, r) => AddSub(l, r, 50, allowSubtraction: true)),
        new("math.add_sub_100", 5, 5, 60, (_, l, r) => AddSub(l, r, 100, allowSubtraction: true)),
        new("math.add_sub_100", 6, 6, 30, (_, l, r) => AddSub(l, r, 100, allowSubtraction: true)),
        new("math.doubles", 4, 4, 25, (_, l, r) => Double(l, r, 25)),
        new("math.tables", 5, 5, 40, (_, l, r) => Multiplication(l, r, [2, 5, 10])),
        new("math.tables", 6, 6, 70, (_, l, r) => Multiplication(l, r, [2, 3, 4, 5, 6, 7, 8, 9, 10])),
        new("math.tables", 7, 7, 50, (_, l, r) => Multiplication(l, r, [3, 4, 6, 7, 8, 9])),
        new("math.division", 7, 7, 50, (_, l, r) => Division(l, r)),
        new("math.division", 8, 8, 33, (_, l, r) => Division(l, r)),
        new("math.long_mult", 8, 8, 33, (_, l, r) => LongMultiplication(l, r)),
        new("math.word_problems", 8, 9, 34, (_, l, r) => WordProblem(l, r)),
        new("math.missing_factor", 9, 9, 34, (_, l, r) => MissingFactor(l, r)),
        new("math.fractions", 9, 9, 33, (_, l, r) => FractionOf(l, r)),
        new("math.percentages", 10, 10, 34, (_, l, r) => Percentage(l, r)),
        new("math.order_ops", 10, 10, 33, (_, l, r) => OrderOfOperations(l, r)),
        new("math.add_sub_1000", 10, 10, 33, (_, l, r) => AddSub(l, r, 1000, allowSubtraction: true))
    ];

    private static string N(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Compute(GameLanguage l) => T(l, "Calcule :", "Work it out:", "احسب:");

    private static ChallengeQuestion Counting(GameLanguage l, IRandomSource rng, int min, int maxExclusive)
    {
        var emoji = rng.Pick(CountingEmojis);
        var count = rng.Next(min, maxExclusive);
        return Create(Subject.Math,
            T(l, $"Combien y a-t-il de {emoji} ?", $"How many {emoji} can you count?", $"كم عدد {emoji}؟"),
            string.Concat(Enumerable.Repeat(emoji, count)),
            N(count), NumericDistractors(count, rng, 2),
            T(l, $"Il y en a {count}.", $"There are {count}.", $"عددها {count}."), rng);
    }

    private static ChallengeQuestion EmojiAddition(GameLanguage l, IRandomSource rng, int maxSum)
    {
        var emoji = rng.Pick(CountingEmojis);
        var a = rng.Next(1, maxSum);
        var b = rng.Next(1, maxSum - a + 1);
        var sum = a + b;
        return Create(Subject.Math,
            T(l, "Combien en tout ?", "How many altogether?", "كم المجموع؟"),
            $"{string.Concat(Enumerable.Repeat(emoji, a))} ➕ {string.Concat(Enumerable.Repeat(emoji, b))}",
            N(sum), NumericDistractors(sum, rng, 2), $"{a} + {b} = {sum}", rng);
    }

    private static ChallengeQuestion AddSub(GameLanguage l, IRandomSource rng, int max, bool allowSubtraction)
    {
        if (allowSubtraction && rng.Chance(50))
        {
            var a = rng.Next(max / 4 + 1, max + 1);
            var b = rng.Next(1, a + 1);
            var diff = a - b;
            return Create(Subject.Math, Compute(l), $"{a} − {b} = ?", N(diff), NumericDistractors(diff, rng), $"{a} − {b} = {diff}", rng);
        }

        var x = rng.Next(1, max);
        var y = rng.Next(1, Math.Max(2, max - x + 1));
        var sum = x + y;
        return Create(Subject.Math, Compute(l), $"{x} + {y} = ?", N(sum), NumericDistractors(sum, rng), $"{x} + {y} = {sum}", rng);
    }

    private static ChallengeQuestion Double(GameLanguage l, IRandomSource rng, int max)
    {
        var n = rng.Next(2, max + 1);
        return Create(Subject.Math,
            T(l, $"Quel est le double de {n} ?", $"What is double {n}?", $"ما هو ضعف العدد {n}؟"), $"{n} × 2 = ?",
            N(n * 2), NumericDistractors(n * 2, rng), $"{n} + {n} = {n * 2}", rng);
    }

    private static ChallengeQuestion Multiplication(GameLanguage l, IRandomSource rng, int[] tables)
    {
        var table = rng.Pick(tables);
        var n = rng.Next(1, 11);
        var product = table * n;
        return Create(Subject.Math, T(l, "Table de multiplication :", "Times table:", "جدول الضرب:"), $"{n} × {table} = ?",
            N(product), NumericDistractors(product, rng, table), $"{n} × {table} = {product}", rng);
    }

    private static ChallengeQuestion Division(GameLanguage l, IRandomSource rng)
    {
        var divisor = rng.Next(2, 10);
        var quotient = rng.Next(2, 11);
        var dividend = divisor * quotient;
        return Create(Subject.Math, T(l, "Partage en parts égales :", "Share equally:", "اقسم بالتساوي:"), $"{dividend} ÷ {divisor} = ?",
            N(quotient), NumericDistractors(quotient, rng),
            T(l, $"{quotient} × {divisor} = {dividend}, donc {dividend} ÷ {divisor} = {quotient}",
                 $"{quotient} × {divisor} = {dividend}, so {dividend} ÷ {divisor} = {quotient}",
                 $"{quotient} × {divisor} = {dividend}، إذن {dividend} ÷ {divisor} = {quotient}"), rng);
    }

    private static ChallengeQuestion LongMultiplication(GameLanguage l, IRandomSource rng)
    {
        var a = rng.Next(11, 50);
        var b = rng.Next(2, 10);
        var product = a * b;
        return Create(Subject.Math, Compute(l), $"{a} × {b} = ?", N(product), NumericDistractors(product, rng, b), $"{a} × {b} = {product}", rng);
    }

    private static ChallengeQuestion WordProblem(GameLanguage l, IRandomSource rng)
    {
        var kind = rng.Next(0, 3);
        if (kind == 0)
        {
            var bags = rng.Next(3, 9);
            var per = rng.Next(3, 10);
            var total = bags * per;
            return Create(Subject.Math,
                T(l, $"Le pirate a {bags} sacs avec {per} pièces d'or dans chaque sac. Combien de pièces en tout ?",
                     $"The pirate has {bags} bags with {per} gold coins in each. How many coins altogether?",
                     $"لدى القرصان {bags} أكياس، في كل كيس {per} قطع ذهبية. كم قطعة في المجموع؟"),
                "🏴‍☠️💰", N(total), NumericDistractors(total, rng, per), $"{bags} × {per} = {total}", rng);
        }
        if (kind == 1)
        {
            var shells = rng.Next(30, 90);
            var given = rng.Next(5, shells - 5);
            var left = shells - given;
            return Create(Subject.Math,
                T(l, $"Lina ramasse {shells} coquillages et en donne {given} à son frère. Combien lui en reste-t-il ?",
                     $"Lina picks up {shells} shells and gives {given} to her brother. How many are left?",
                     $"جمعت لينا {shells} صدفة وأعطت أخاها {given}. كم بقي لها؟"),
                "🐚", N(left), NumericDistractors(left, rng), $"{shells} − {given} = {left}", rng);
        }

        var friends = rng.Next(2, 7);
        var each = rng.Next(2, 9);
        var cookies = friends * each;
        return Create(Subject.Math,
            T(l, $"On partage {cookies} biscuits entre {friends} amis. Combien chacun en reçoit-il ?",
                 $"{cookies} cookies are shared between {friends} friends. How many does each get?",
                 $"نوزّع {cookies} قطعة بسكويت على {friends} أصدقاء. كم يأخذ كل واحد؟"),
            "🍪", N(each), NumericDistractors(each, rng), $"{cookies} ÷ {friends} = {each}", rng);
    }

    private static ChallengeQuestion MissingFactor(GameLanguage l, IRandomSource rng)
    {
        var a = rng.Next(3, 10);
        var b = rng.Next(3, 10);
        return Create(Subject.Math, T(l, "Trouve le nombre manquant :", "Find the missing number:", "أوجد العدد الناقص:"), $"? × {b} = {a * b}",
            N(a), NumericDistractors(a, rng), $"{a} × {b} = {a * b}", rng);
    }

    private static ChallengeQuestion FractionOf(GameLanguage l, IRandomSource rng)
    {
        var (fr, en, ar, denominator) = rng.Next(0, 3) switch
        {
            0 => ("la moitié", "half", "نصف", 2),
            1 => ("le tiers", "a third", "ثلث", 3),
            _ => ("le quart", "a quarter", "ربع", 4)
        };
        var result = rng.Next(2, 13);
        var whole = result * denominator;
        return Create(Subject.Math,
            T(l, $"Combien vaut {fr} de {whole} ?", $"What is {en} of {whole}?", $"كم يساوي {ar} العدد {whole}؟"),
            $"1/{denominator} × {whole}", N(result), NumericDistractors(result, rng), $"{whole} ÷ {denominator} = {result}", rng);
    }

    private static ChallengeQuestion Percentage(GameLanguage l, IRandomSource rng)
    {
        var percent = rng.Pick(new[] { 10, 25, 50 });
        var whole = percent switch { 25 => rng.Next(1, 13) * 4, 10 => rng.Next(1, 21) * 10, _ => rng.Next(1, 30) * 2 };
        var result = whole * percent / 100;
        return Create(Subject.Math,
            T(l, $"Combien font {percent} % de {whole} ?", $"What is {percent}% of {whole}?", $"كم يساوي {percent}% من {whole}؟"),
            $"{percent} % × {whole}", N(result), NumericDistractors(result, rng),
            $"{whole} × {percent} ÷ 100 = {result}", rng);
    }

    private static ChallengeQuestion OrderOfOperations(GameLanguage l, IRandomSource rng)
    {
        var a = rng.Next(2, 20);
        var b = rng.Next(2, 10);
        var c = rng.Next(2, 10);
        var correct = a + b * c;
        var classicMistake = (a + b) * c;
        var distractors = new List<string> { N(classicMistake) };
        distractors.AddRange(NumericDistractors(correct, rng));
        return Create(Subject.Math, T(l, "Attention aux priorités !", "Mind the order of operations!", "انتبه لأولوية العمليات!"), $"{a} + {b} × {c} = ?",
            N(correct), distractors,
            T(l, $"On multiplie d'abord : {b} × {c} = {b * c}, puis {a} + {b * c} = {correct}",
                 $"Multiply first: {b} × {c} = {b * c}, then {a} + {b * c} = {correct}",
                 $"نضرب أولًا: {b} × {c} = {b * c}، ثم {a} + {b * c} = {correct}"), rng);
    }
}
