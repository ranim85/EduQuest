using EduQuest.Application.Abstractions;
using EduQuest.Application.Challenges.Content;
using EduQuest.Application.Common;
using EduQuest.Domain.Entities;
using EduQuest.Domain.Enums;
using static EduQuest.Application.Challenges.QuestionBuilder;

namespace EduQuest.Application.Challenges.Generators;

/// <summary>
/// Reading &amp; spelling: picture-word matching and first letters for pre-readers, then missing letters,
/// spotting the correct spelling, anagrams and alphabetical order for confident readers.
/// Each language has its own alphabet and its own typical spelling mistakes.
/// </summary>
public sealed class LanguageQuestionGenerator : SkillBasedGenerator
{
    private const string LatinLetters = "abcdefghijlmnoprstuv";
    private const string LatinVowels = "aeiou";
    private const string ArabicLetters = "ابتثجحخدذرزسشصضطظعغفقكلمنهوي";

    /// <summary>Letters Arabic-speaking children typically confuse when writing.</summary>
    private static readonly Dictionary<char, char[]> ArabicConfusions = new()
    {
        ['ت'] = ['ط', 'ة'], ['ط'] = ['ت'], ['ة'] = ['ه', 'ت'], ['ه'] = ['ة', 'ح'], ['س'] = ['ص', 'ث'], ['ص'] = ['س'],
        ['ذ'] = ['ز', 'د'], ['ز'] = ['ذ'], ['د'] = ['ض', 'ذ'], ['ض'] = ['د', 'ظ'], ['ق'] = ['ك'], ['ك'] = ['ق'],
        ['ح'] = ['ه', 'خ'], ['ا'] = ['ى', 'ة'], ['ي'] = ['ى'], ['ث'] = ['س', 'ت']
    };

    public override Subject Subject => Subject.Language;

    protected override IReadOnlyList<SkillRule> DefineRules() =>
    [
        new("lang.picture_word", 1, 1, 60, (_, l, r) => PictureWord(l, r, 5)),
        new("lang.picture_word", 2, 2, 40, (_, l, r) => PictureWord(l, r, 6)),
        new("lang.picture_word", 3, 4, 20, (_, l, r) => PictureWord(l, r, 8)),
        new("lang.first_letter", 1, 1, 40, (_, l, r) => FirstLetter(l, r)),
        new("lang.first_letter", 2, 2, 30, (_, l, r) => FirstLetter(l, r)),
        new("lang.missing_letter", 2, 2, 30, (_, l, r) => MissingLetter(l, r, 5)),
        new("lang.missing_letter", 3, 4, 50, (_, l, r) => MissingLetter(l, r, 7)),
        new("lang.missing_letter", 5, 6, 25, (_, l, r) => MissingLetter(l, r, 10)),
        new("lang.spelling", 3, 4, 30, (_, l, r) => Spelling(l, r, 7)),
        new("lang.spelling", 5, 6, 50, (_, l, r) => Spelling(l, r, 9)),
        new("lang.spelling", 7, 8, 40, (_, l, r) => Spelling(l, r, 12)),
        new("lang.spelling", 9, 10, 30, (_, l, r) => Spelling(l, r, 12)),
        new("lang.anagram", 5, 6, 25, (_, l, r) => Anagram(l, r, 6)),
        new("lang.anagram", 7, 8, 40, (_, l, r) => Anagram(l, r, 7)),
        new("lang.anagram", 9, 10, 35, (_, l, r) => Anagram(l, r, 10)),
        new("lang.alphabetical", 7, 8, 20, (_, l, r) => Alphabetical(l, r)),
        new("lang.alphabetical", 9, 10, 35, (_, l, r) => Alphabetical(l, r))
    ];

    private static string Letters(GameLanguage l) => l == GameLanguage.Arabic ? ArabicLetters : LatinLetters;

    private static string Quote(GameLanguage l, string word) => l == GameLanguage.English ? $"“{word}”" : $"« {word} »";

    private static List<WordEntry> Candidates(GameLanguage lang, int maxLength) =>
        WordBank.Words.Where(w => WordBank.WordFor(w, lang).Length <= maxLength).ToList();

    private static ChallengeQuestion PictureWord(GameLanguage l, IRandomSource rng, int maxLength)
    {
        var picks = rng.Sample(Candidates(l, maxLength), 4);
        var answer = WordBank.WordFor(picks[0], l);
        return Create(Subject.Language,
            T(l, "Quel mot correspond à l'image ?", "Which word matches the picture?", "أيّ كلمة تناسب الصورة؟"),
            picks[0].Emoji, answer, picks.Skip(1).Select(p => WordBank.WordFor(p, l)),
            $"{picks[0].Emoji} = {Quote(l, answer)}", rng);
    }

    private static ChallengeQuestion FirstLetter(GameLanguage l, IRandomSource rng)
    {
        var entry = rng.Pick(Candidates(l, 7));
        var word = WordBank.WordFor(entry, l);
        var first = RemoveDiacritics(word[..1]).ToUpperInvariant();
        var distractors = rng.Sample(Letters(l).ToUpperInvariant().Where(c => c.ToString() != first), 3).Select(c => c.ToString());
        return Create(Subject.Language,
            T(l, $"Par quelle lettre commence le mot {Quote(l, word)} ?", $"Which letter does {Quote(l, word)} start with?", $"بأيّ حرف تبدأ كلمة {Quote(l, word)}؟"),
            entry.Emoji, first, distractors,
            T(l, $"{Quote(l, word)} commence par {first}.", $"{Quote(l, word)} starts with {first}.", $"كلمة {Quote(l, word)} تبدأ بحرف {first}."), rng);
    }

    private static ChallengeQuestion MissingLetter(GameLanguage l, IRandomSource rng, int maxLength)
    {
        var entry = rng.Pick(Candidates(l, maxLength).Where(w => WordBank.WordFor(w, l).Length >= 3).ToList());
        var word = WordBank.WordFor(entry, l);
        var positions = Enumerable.Range(1, word.Length - 1).Where(i => char.IsLetter(word[i])).ToList();
        var index = rng.Pick(positions);
        var missing = word[index].ToString();
        var masked = $"{word[..index]}_{word[(index + 1)..]}";
        var distractors = rng.Sample(Letters(l).Where(c => c.ToString() != missing), 3).Select(c => c.ToString());
        return Create(Subject.Language,
            T(l, "Quelle lettre manque ?", "Which letter is missing?", "ما الحرف الناقص؟"),
            $"{entry.Emoji}  {masked}", missing, distractors,
            T(l, $"On écrit {Quote(l, word)}.", $"It is spelled {Quote(l, word)}.", $"نكتب {Quote(l, word)}."), rng);
    }

    private static ChallengeQuestion Spelling(GameLanguage l, IRandomSource rng, int maxLength)
    {
        var entry = rng.Pick(Candidates(l, maxLength).Where(w => WordBank.WordFor(w, l).Length >= (l == GameLanguage.Arabic ? 3 : 4)).ToList());
        var word = WordBank.WordFor(entry, l);
        return Create(Subject.Language,
            T(l, "Quel mot est bien écrit ?", "Which word is spelled correctly?", "أيّ كلمة مكتوبة بشكل صحيح؟"),
            entry.Emoji, word, Misspellings(word, rng, l),
            T(l, $"La bonne orthographe est {Quote(l, word)}.", $"The correct spelling is {Quote(l, word)}.", $"الكتابة الصحيحة هي {Quote(l, word)}."), rng);
    }

    private static ChallengeQuestion Anagram(GameLanguage l, IRandomSource rng, int maxLength)
    {
        var entry = rng.Pick(Candidates(l, maxLength).Where(w => WordBank.WordFor(w, l).Length >= (l == GameLanguage.Arabic ? 3 : 4)).ToList());
        var word = WordBank.WordFor(entry, l);

        var scrambled = Scramble(word, rng);
        var distractors = new HashSet<string>();
        for (var attempt = 0; attempt < 30 && distractors.Count < 3; attempt++)
        {
            var candidate = Scramble(word, rng);
            if (candidate != word) distractors.Add(candidate);
        }
        return Create(Subject.Language,
            T(l, "Remets les lettres dans l'ordre pour trouver le mot :", "Unscramble the letters to find the word:", "رتّب الحروف لتجد الكلمة:"),
            string.Join(" ", scrambled.ToUpperInvariant().ToCharArray()), word, distractors.Concat(Misspellings(word, rng, l)),
            T(l, $"Le mot était {Quote(l, word)} {entry.Emoji}", $"The word was {Quote(l, word)} {entry.Emoji}", $"الكلمة هي {Quote(l, word)} {entry.Emoji}"), rng);
    }

    private static ChallengeQuestion Alphabetical(GameLanguage l, IRandomSource rng)
    {
        var words = rng.Sample(WordBank.Words, 4).Select(w => WordBank.WordFor(w, l)).ToList();
        var ordered = words.OrderBy(w => RemoveDiacritics(w), StringComparer.Ordinal).ToList();
        var first = ordered[0];
        return Create(Subject.Language,
            T(l, "Quel mot vient en premier dans le dictionnaire ?", "Which word comes first in the dictionary?", "أيّ كلمة تأتي أولًا في القاموس؟"),
            "📚", first, words.Where(w => w != first),
            T(l, $"Dans l'ordre alphabétique : {string.Join(", ", ordered)}.", $"In alphabetical order: {string.Join(", ", ordered)}.",
                 $"بالترتيب الأبجدي: {string.Join("، ", ordered)}."), rng);
    }

    private static string Scramble(string word, IRandomSource rng)
    {
        var chars = word.ToCharArray().ToList();
        for (var attempt = 0; attempt < 10; attempt++)
        {
            rng.Shuffle(chars);
            var result = new string(chars.ToArray());
            if (result != word) return result;
        }
        return new string(chars.AsEnumerable().Reverse().ToArray());
    }

    /// <summary>Generates typical child spelling mistakes: doubled/missing letters, swapped letters, confused letters.</summary>
    internal static IEnumerable<string> Misspellings(string word, IRandomSource rng, GameLanguage language = GameLanguage.French)
    {
        var results = new HashSet<string>(StringComparer.Ordinal);
        for (var attempt = 0; attempt < 60 && results.Count < 3; attempt++)
        {
            var i = rng.Next(1, word.Length);
            var candidate = rng.Next(0, 4) switch
            {
                0 => word.Insert(i, word[i].ToString()),                                         // double
                1 when word.Length > 3 => word.Remove(i, 1),                                     // drop
                2 when i < word.Length - 1 => $"{word[..i]}{word[i + 1]}{word[i]}{word[(i + 2)..]}", // swap
                _ => language == GameLanguage.Arabic ? ConfuseArabicLetter(word, rng) : ReplaceVowel(word, rng)
            };
            if (candidate != word) results.Add(candidate);
        }
        var suffix = language == GameLanguage.Arabic ? new[] { "ا", "ي", "و" } : ["e", "s", "t"];
        foreach (var extra in suffix)
        {
            if (results.Count >= 3) break;
            results.Add(word + extra);
        }
        return results;
    }

    private static string ReplaceVowel(string word, IRandomSource rng)
    {
        var vowelPositions = Enumerable.Range(0, word.Length).Where(i => LatinVowels.Contains(word[i])).ToList();
        if (vowelPositions.Count == 0) return word + "e";
        var pos = rng.Pick(vowelPositions);
        var replacement = rng.Pick(LatinVowels.Where(v => v != word[pos]).ToList());
        return $"{word[..pos]}{replacement}{word[(pos + 1)..]}";
    }

    private static string ConfuseArabicLetter(string word, IRandomSource rng)
    {
        var positions = Enumerable.Range(0, word.Length).Where(i => ArabicConfusions.ContainsKey(word[i])).ToList();
        if (positions.Count == 0) return word + "ا";
        var pos = rng.Pick(positions);
        var replacement = rng.Pick(ArabicConfusions[word[pos]]);
        return $"{word[..pos]}{replacement}{word[(pos + 1)..]}";
    }
}
