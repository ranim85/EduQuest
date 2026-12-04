using EduQuest.Application.Abstractions;
using EduQuest.Application.Common;
using EduQuest.Application.Services;
using EduQuest.Application.Telemetry;
using EduQuest.Contracts;
using EduQuest.Domain.Enums;

namespace EduQuest.Application.Hints;

public interface IHintService
{
    Task<HintDto> GetHintAsync(Guid accountId, Guid playerId, Guid sessionId, HintRequest request, CancellationToken ct);
}

/// <summary>
/// Chain of responsibility over hint providers (AI first when configured, templates last), each answer
/// filtered by <see cref="HintSafetyPolicy"/>. A slow or failing provider never blocks the child.
/// </summary>
public sealed class HintService(
    IPlayerRepository players,
    IChallengeSessionRepository sessions,
    IEnumerable<IHintProvider> providers,
    IUnitOfWork uow,
    IClock clock) : IHintService
{
    public static readonly TimeSpan ProviderTimeout = TimeSpan.FromSeconds(5);

    public async Task<HintDto> GetHintAsync(Guid accountId, Guid playerId, Guid sessionId, HintRequest request, CancellationToken ct)
    {
        using var activity = EduQuestTelemetry.Start("hint.get");
        var player = await players.LoadOwnedAsync(accountId, playerId, ct);
        var session = await sessions.GetAsync(sessionId, ct);
        if (session is null || session.PlayerId != playerId) throw new NotFoundException("challenge");

        var question = session.UseHint(request.QuestionIndex, clock.UtcNow);
        var context = new HintContext(question.Subject, question.SkillCode, question.Prompt, question.Visual,
            question.Options, question.CorrectAnswer, player.Age, player.Language);

        foreach (var provider in providers.OrderBy(p => p.Order))
        {
            string? raw;
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
                timeout.CancelAfter(ProviderTimeout);
                raw = await provider.GetHintAsync(context, timeout.Token);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                EduQuestTelemetry.HintsRejected.Add(1, EduQuestTelemetry.Tag("provider", provider.Name), EduQuestTelemetry.Tag("reason", "error"));
                continue;
            }

            var verdict = HintSafetyPolicy.Check(raw, context);
            if (!verdict.Accepted)
            {
                EduQuestTelemetry.HintsRejected.Add(1, EduQuestTelemetry.Tag("provider", provider.Name), EduQuestTelemetry.Tag("reason", verdict.Reason));
                continue;
            }

            await uow.SaveChangesAsync(ct);
            EduQuestTelemetry.Hints.Add(1, EduQuestTelemetry.Tag("provider", provider.Name));
            activity?.SetTag("hint.provider", provider.Name);
            return new HintDto(verdict.Text, provider.Name);
        }

        await uow.SaveChangesAsync(ct);
        return new HintDto(Fallback(player.Language), "template");
    }

    private static string Fallback(GameLanguage language) => language switch
    {
        GameLanguage.English => "Read the question again calmly and rule out the impossible answers.",
        GameLanguage.Arabic => "اقرأ السؤال مرة أخرى بهدوء واستبعد الإجابات المستحيلة.",
        _ => "Relis la question tranquillement et élimine les réponses impossibles."
    };
}
