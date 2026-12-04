using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace EduQuest.Application.Telemetry;

/// <summary>
/// Business telemetry (OpenTelemetry-compatible, BCL only): traces for use cases and learning metrics.
/// The API exports them over OTLP; the Aspire dashboard (docker-compose) displays them live.
/// </summary>
public static class EduQuestTelemetry
{
    public const string SourceName = "EduQuest";

    public static readonly ActivitySource ActivitySource = new(SourceName, "2.0.0");
    private static readonly Meter Meter = new(SourceName, "2.0.0");

    public static readonly Counter<long> ChallengesStarted =
        Meter.CreateCounter<long>("eduquest.challenges.started", description: "Challenges started");
    public static readonly Counter<long> ChallengesCompleted =
        Meter.CreateCounter<long>("eduquest.challenges.completed", description: "Challenges completed, tagged by subject and stars");
    public static readonly Counter<long> Answers =
        Meter.CreateCounter<long>("eduquest.answers", description: "Answers, tagged by subject, correctness and review");
    public static readonly Counter<long> Hints =
        Meter.CreateCounter<long>("eduquest.hints", description: "Hints served, tagged by provider");
    public static readonly Counter<long> HintsRejected =
        Meter.CreateCounter<long>("eduquest.hints.rejected", description: "Hints blocked by the safety policy, tagged by provider and reason");
    public static readonly Counter<long> CoinsEarned =
        Meter.CreateCounter<long>("eduquest.coins.earned", unit: "{coin}", description: "Coins earned by players");
    public static readonly Histogram<double> ChallengeAccuracy =
        Meter.CreateHistogram<double>("eduquest.challenge.accuracy", unit: "%", description: "Accuracy per completed challenge");

    public static Activity? Start(string name) => ActivitySource.StartActivity(name);

    public static KeyValuePair<string, object?> Tag(string key, object? value) => new(key, value);
}
