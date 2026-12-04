namespace EduQuest.Application.Common;

/// <summary>Base class for application errors that map to an HTTP status in the API layer.</summary>
public abstract class AppException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

/// <summary>Resource missing, or owned by another family (we answer 404 so we never leak existence).</summary>
public sealed class NotFoundException(string resource) : AppException($"{resource}.not_found", $"{resource} was not found.");

public sealed class ConflictException(string code, string message) : AppException(code, message);

public sealed class UnauthorizedException(string message) : AppException("auth.unauthorized", message);

/// <summary>Authenticated but not allowed (wrong role). Ownership problems answer 404 instead.</summary>
public sealed class ForbiddenException(string message) : AppException("auth.forbidden", message);

public sealed class ValidationException(IDictionary<string, string[]> errors)
    : AppException("validation.failed", "One or more validation errors occurred.")
{
    public IDictionary<string, string[]> Errors { get; } = errors;

    public static ValidationException For(string field, string message) =>
        new(new Dictionary<string, string[]> { [field] = [message] });
}
