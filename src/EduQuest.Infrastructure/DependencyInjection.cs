using EduQuest.Application.Abstractions;
using EduQuest.Infrastructure.Ai;
using EduQuest.Infrastructure.Persistence;
using EduQuest.Infrastructure.Persistence.Repositories;
using EduQuest.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EduQuest.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registers persistence (SQLite or PostgreSQL), security and the AI hint adapter.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var dbOptions = configuration.GetSection(DatabaseOptions.SectionName).Get<DatabaseOptions>() ?? new DatabaseOptions();
        services.Configure<DatabaseOptions>(configuration.GetSection(DatabaseOptions.SectionName));

        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("ConnectionStrings:Default is missing.");

        services.AddDbContext<EduQuestDbContext>(options =>
        {
            switch (dbOptions.Provider)
            {
                case DatabaseProvider.Postgres:
                    options.UseNpgsql(connectionString, npgsql => npgsql.EnableRetryOnFailure(3));
                    break;
                default:
                    options.UseSqlite(connectionString);
                    break;
            }
        });

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<EduQuestDbContext>());
        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<IPlayerRepository, PlayerRepository>();
        services.AddScoped<IChallengeSessionRepository, ChallengeSessionRepository>();
        services.AddScoped<IClassroomRepository, ClassroomRepository>();
        services.AddScoped<ICustomQuestionRepository, CustomQuestionRepository>();
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();

        // AI companion (optional). Registered as one more IHintProvider; it returns null when disabled.
        services.Configure<AiHintOptions>(configuration.GetSection(AiHintOptions.SectionName));
        services.AddHttpClient<OpenAiCompatibleHintProvider>((sp, client) =>
        {
            var ai = sp.GetRequiredService<IOptions<AiHintOptions>>().Value;
            client.Timeout = TimeSpan.FromSeconds(Math.Clamp(ai.TimeoutSeconds, 1, 30));
        });
        services.AddTransient<IHintProvider>(sp => sp.GetRequiredService<OpenAiCompatibleHintProvider>());

        return services;
    }
}
