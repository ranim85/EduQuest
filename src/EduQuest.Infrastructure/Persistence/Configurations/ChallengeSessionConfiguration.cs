using System.Text.Json;
using EduQuest.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations;

internal sealed class ChallengeSessionConfiguration : IEntityTypeConfiguration<ChallengeSession>
{
    public void Configure(EntityTypeBuilder<ChallengeSession> builder)
    {
        builder.ToTable("ChallengeSessions");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.ZoneCode).HasMaxLength(32).IsRequired();
        builder.Property(s => s.Subject).HasConversion<string>().HasMaxLength(16);
        builder.HasIndex(s => new { s.PlayerId, s.CompletedAtUtc });
        builder.HasIndex(s => s.CreatedAtUtc);

        builder.HasOne<Player>()
            .WithMany()
            .HasForeignKey(s => s.PlayerId)
            .OnDelete(DeleteBehavior.Cascade);

        var optionsComparer = new ValueComparer<IReadOnlyList<string>>(
            (a, b) => a != null && b != null && a.SequenceEqual(b),
            v => v.Aggregate(0, (hash, s) => HashCode.Combine(hash, s.GetHashCode())),
            v => (IReadOnlyList<string>)v.ToList());

        builder.OwnsMany(s => s.Questions, q =>
        {
            q.ToTable("ChallengeQuestions");
            q.WithOwner().HasForeignKey("SessionId");
            q.Property<int>("Id");
            q.HasKey("Id");
            q.Property(x => x.Subject).HasConversion<string>().HasMaxLength(16);
            q.Property(x => x.Prompt).HasMaxLength(400).IsRequired();
            q.Property(x => x.Visual).HasMaxLength(200);
            q.Property(x => x.Explanation).HasMaxLength(400);
            q.Property(x => x.SkillCode).HasMaxLength(48);
            q.Property(x => x.Options)
                .HasConversion(
                    v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                    v => (IReadOnlyList<string>)(JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions?)null) ?? new List<string>()))
                .Metadata.SetValueComparer(optionsComparer);
        });

    }
}
