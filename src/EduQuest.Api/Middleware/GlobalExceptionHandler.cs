using EduQuest.Application.Common;
using EduQuest.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Middleware;

/// <summary>Translates application/domain exceptions into RFC 7807 problem details with a stable <c>code</c>.</summary>
public sealed class GlobalExceptionHandler(IProblemDetailsService problemDetails, ILogger<GlobalExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title, code) = exception switch
        {
            ValidationException e => (StatusCodes.Status400BadRequest, "Validation failed", e.Code),
            NotFoundException e => (StatusCodes.Status404NotFound, "Not found", e.Code),
            ConflictException e => (StatusCodes.Status409Conflict, "Conflict", e.Code),
            UnauthorizedException e => (StatusCodes.Status401Unauthorized, "Unauthorized", e.Code),
            ForbiddenException e => (StatusCodes.Status403Forbidden, "Forbidden", e.Code),
            DomainException e when e.Code == DomainErrors.Forbidden => (StatusCodes.Status403Forbidden, "Forbidden", e.Code),
            DomainException e when e.Code == DomainErrors.HintAlreadyUsed => (StatusCodes.Status409Conflict, "Hint already used", e.Code),
            DomainException e when e.Code == DomainErrors.PlaytimeExceeded => (StatusCodes.Status423Locked, "Playtime limit reached", e.Code),
            DomainException e => (StatusCodes.Status400BadRequest, "Business rule violated", e.Code),
            _ => (StatusCodes.Status500InternalServerError, "Unexpected error", "server.error")
        };

        if (status >= 500) logger.LogError(exception, "Unhandled exception");
        else logger.LogInformation("Request rejected ({Code}): {Message}", code, exception.Message);

        var problem = exception is ValidationException validation
            ? new ValidationProblemDetails(validation.Errors) { Status = status, Title = title }
            : new ProblemDetails { Status = status, Title = title };

        problem.Detail = status >= 500 ? "An unexpected error occurred." : exception.Message;
        problem.Extensions["code"] = code;

        httpContext.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception
        });
    }
}
