namespace EduQuest.Domain.Common;

/// <summary>
/// Raised when a business rule is violated (e.g. not enough coins, zone locked).
/// <see cref="Code"/> is a stable machine-readable identifier the UI can translate.
/// </summary>
public sealed class DomainException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

public static class DomainErrors
{
    public const string InvalidName = "player.invalid_name";
    public const string InvalidAge = "player.invalid_age";
    public const string InvalidLimit = "player.invalid_limit";
    public const string InvalidColor = "player.invalid_color";
    public const string NotEnoughCoins = "shop.not_enough_coins";
    public const string AlreadyOwned = "shop.already_owned";
    public const string LevelTooLow = "shop.level_too_low";
    public const string NotOwned = "shop.not_owned";
    public const string ZoneLocked = "world.zone_locked";
    public const string StationLocked = "world.station_locked";
    public const string ChestAlreadyClaimed = "daily.already_claimed";
    public const string SessionCompleted = "challenge.completed";
    public const string SessionExpired = "challenge.expired";
    public const string QuestionAnswered = "challenge.already_answered";
    public const string InvalidAnswer = "challenge.invalid_answer";
    public const string InvalidEmail = "account.invalid_email";
    public const string PlaytimeExceeded = "player.playtime_exceeded";
    public const string TooManyProfiles = "player.too_many_profiles";
    public const string HintAlreadyUsed = "challenge.hint_used";
    public const string InvalidClassroom = "classroom.invalid";
    public const string TooManyClassrooms = "classroom.too_many";
    public const string InvalidAssignment = "assignment.invalid";
    public const string InvalidQuestion = "question.invalid";
    public const string Forbidden = "account.forbidden";
}
