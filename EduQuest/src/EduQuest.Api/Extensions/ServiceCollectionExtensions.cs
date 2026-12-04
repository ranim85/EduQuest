using System.Threading.RateLimiting;
using EduQuest.Api.Security;
using EduQuest.Application.Abstractions;
using EduQuest.Application.Challenges;
using EduQuest.Application.Challenges.Generators;
using EduQuest.Application.Common;
using EduQuest.Application.Hints;
using EduQuest.Application.QuestionBank;
using EduQuest.Application.Services;
using EduQuest.Api.Background;
using EduQuest.Api.Hubs;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace EduQuest.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public const string AuthRateLimitPolicy = "auth";

    /// <summary>Registers the use cases of the Application layer.</summary>
    public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IRandomSource, SystemRandomSource>();

        services.AddSingleton<IQuestionGenerator, MathQuestionGenerator>();
        services.AddSingleton<IQuestionGenerator, LanguageQuestionGenerator>();
        services.AddSingleton<IQuestionGenerator, LogicQuestionGenerator>();
        services.AddSingleton<IQuestionGenerator, ScienceQuestionGenerator>();
        services.AddSingleton<ChallengeFactory>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IPlayerService, PlayerService>();
        services.AddScoped<IChallengeService, ChallengeService>();
        services.AddScoped<IShopService, ShopService>();
        services.AddScoped<IStatsService, StatsService>();

        // v2 use cases
        services.AddSingleton<IHintProvider, TemplateHintProvider>();   // offline fallback, always available
        services.AddScoped<IHintService, HintService>();
        services.AddScoped<IClassroomService, ClassroomService>();
        services.AddScoped<IQuestionBankService, QuestionBankService>();
        services.AddScoped<IPrivacyService, PrivacyService>();
        services.AddScoped<IDataRetentionService, DataRetentionService>();
        services.AddSingleton(configuration.GetSection(RetentionOptions.SectionName).Get<RetentionOptions>() ?? new RetentionOptions());
        services.AddSingleton<IAdminDirectory, ConfigAdminDirectory>();

        // Real-time adapter for the IAccountNotifier port + daily GDPR purge.
        services.AddSignalR();
        services.AddSingleton<IAccountNotifier, SignalRAccountNotifier>();
        services.AddHostedService<RetentionWorker>();
        return services;
    }

    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        var jwt = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
        if (string.IsNullOrWhiteSpace(jwt.Key) || jwt.Key.Length < 32)
        {
            if (!environment.IsDevelopment())
                throw new InvalidOperationException("Jwt:Key must be configured (>= 32 chars) outside Development.");
            jwt.Key = "dev-only-insecure-key-change-me-0123456789";
        }

        services.Configure<JwtOptions>(o =>
        {
            o.Issuer = jwt.Issuer;
            o.Audience = jwt.Audience;
            o.Key = jwt.Key;
            o.ExpiryMinutes = jwt.ExpiryMinutes;
        });
        services.AddSingleton<ITokenService, JwtTokenService>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = jwt.SigningKey(),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(1),
                    NameClaimType = "name",
                    RoleClaimType = AppRoles.ClaimType
                };

                // Browsers cannot set headers on WebSocket upgrades: SignalR sends the token in the query string.
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var token = context.Request.Query["access_token"];
                        if (!string.IsNullOrEmpty(token) && context.HttpContext.Request.Path.StartsWithSegments(LiveHub.Path))
                            context.Token = token;
                        return Task.CompletedTask;
                    }
                };
            });
        services.AddAuthorizationBuilder()
            .AddPolicy(AppRoles.TeacherPolicy, p => p.RequireRole(AppRoles.Teacher, AppRoles.Admin))
            .AddPolicy(AppRoles.AdminPolicy, p => p.RequireRole(AppRoles.Admin));
        return services;
    }

    /// <summary>Brute-force protection on login/register: N requests per minute per IP (RateLimiting:AuthPermitPerMinute, default 10).</summary>
    public static IServiceCollection AddAuthRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        var permit = Math.Max(1, configuration.GetValue("RateLimiting:AuthPermitPerMinute", 10));
        return services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(AuthRateLimitPolicy, http =>
                RateLimitPartition.GetFixedWindowLimiter(
                    http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = permit, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
        });
    }
}
