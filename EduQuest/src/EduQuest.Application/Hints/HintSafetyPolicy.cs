using System.Text.RegularExpressions;
using EduQuest.Application.Abstractions;
using EduQuest.Application.Challenges;

namespace EduQuest.Application.Hints;

public sealed record HintVerdict(bool Accepted, string Text, string? Reason);

/// <summary>
/// Last line of defence before a hint reaches a child, whatever its source (AI model or template):
/// short plain text, no links or contact details, no unkind words, and never the answer itself.
/// </summary>
public static partial class HintSafetyPolicy
{
    public const int MaxLength = 220;

    private static readonly string[] BlockedWords =
    [
        "idiot", "stupid", "dumb", "hate", "kill", "die", "bête", "stupide", "nul", "tuer", "mourir", "déteste",
        "غبي", "أكره", "اقتل", "موت"
    ];

    public static HintVerdict Check(string? rawText, HintContext context)
    {
        var text = Sanitize(rawText);
        if (text.Length == 0) return Reject(text, "empty");
        if (text.Length > MaxLength) return Reject(text, "too_long");
        if (LinkRegex().IsMatch(text)) return Reject(text, "link");

        var normalized = Normalize(text);
        if (BlockedWords.Any(w => Regex.IsMatch(normalized, $@"(^|[^\p{{L}}]){Regex.Escape(Normalize(w))}([^\p{{L}}]|$)")))
            return Reject(text, "blocked_word");
        if (LeaksAnswer(normalized, context.CorrectAnswer)) return Reject(text, "answer_leak");

        return new HintVerdict(true, text, null);
    }

    /// <summary>The answer must not appear as a whole token (a number inside another number is fine).</summary>
    internal static bool LeaksAnswer(string normalizedHint, string correctAnswer)
    {
        var answer = Normalize(correctAnswer).Trim();
        if (answer.Length == 0) return false;

        if (answer.All(char.IsDigit))
            return Regex.IsMatch(normalizedHint, $@"(?<!\d){Regex.Escape(answer)}(?!\d)");

        if (answer.Length == 1) // a single letter (first-letter questions): standalone letter only
            return Regex.IsMatch(normalizedHint, $@"(^|[^\p{{L}}]){Regex.Escape(answer)}([^\p{{L}}]|$)");

        return normalizedHint.Contains(answer, StringComparison.Ordinal);
    }

    private static string Sanitize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        var cleaned = MarkdownRegex().Replace(text, string.Empty);
        cleaned = WhitespaceRegex().Replace(cleaned, " ").Trim().Trim('"', '“', '”', '«', '»').Trim();
        return cleaned;
    }

    private static string Normalize(string text) => QuestionBuilder.RemoveDiacritics(text).ToLowerInvariant();

    private static HintVerdict Reject(string text, string reason) => new(false, text, reason);

    [GeneratedRegex(@"https?://|www\.|@|\.(com|net|org|fr|tn)\b", RegexOptions.IgnoreCase)]
    private static partial Regex LinkRegex();

    [GeneratedRegex(@"[*_#`>\[\]]")]
    private static partial Regex MarkdownRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
