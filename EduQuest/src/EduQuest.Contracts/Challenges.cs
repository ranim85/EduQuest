namespace EduQuest.Contracts;

public sealed record StartChallengeRequest(string ZoneCode, int StationIndex);

/// <summary>Questions are sent without their correct answer: grading happens on the server.</summary>
public sealed record QuestionDto(int Index, SubjectKind Subject, string Prompt, string? Visual, IReadOnlyList<string> Options,
    bool IsReview = false, string? SkillName = null);

public sealed record HintRequest(int QuestionIndex);

/// <summary>A hint that never gives the answer away. Source is "ai" or "template".</summary>
public sealed record HintDto(string Text, string Source);

public sealed record ChallengeDto(
    Guid SessionId,
    string ZoneCode,
    string ZoneName,
    int StationIndex,
    SubjectKind Subject,
    int Difficulty,
    bool ReadAloud,
    IReadOnlyList<QuestionDto> Questions);

public sealed record AnswerRequest(int QuestionIndex, int AnswerIndex);

public sealed record AnswerResultDto(bool IsCorrect, int CorrectIndex, string Explanation);

public sealed record ChallengeResultDto(
    int Correct,
    int Total,
    int Stars,
    int CoinsEarned,
    int BonusCoins,
    int XpEarned,
    bool LeveledUp,
    int NewLevel,
    int Coins,
    int NextDifficulty,
    IReadOnlyList<AchievementDto> NewAchievements,
    IReadOnlyList<string> UnlockedZones,
    bool DailyQuestCompleted,
    bool KeyEarned,
    int KeysEarned);
