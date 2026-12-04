using EduQuest.Application.Abstractions;
using EduQuest.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence;

public sealed class EduQuestDbContext(DbContextOptions<EduQuestDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Player> Players => Set<Player>();
    public DbSet<ChallengeSession> ChallengeSessions => Set<ChallengeSession>();
    public DbSet<Classroom> Classrooms => Set<Classroom>();
    public DbSet<CustomQuestion> CustomQuestions => Set<CustomQuestion>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(EduQuestDbContext).Assembly);

    Task IUnitOfWork.SaveChangesAsync(CancellationToken ct) => SaveChangesAsync(ct);
}
