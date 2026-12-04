using EduQuest.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations;

/// <summary>The Player aggregate and its owned collections (one table each, cascade-deleted with the player).</summary>
internal sealed class PlayerConfiguration : IEntityTypeConfiguration<Player>
{
    public void Configure(EntityTypeBuilder<Player> builder)
    {
        builder.ToTable("Players");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.DisplayName).HasMaxLength(24).IsRequired();
        builder.Property(p => p.AvatarColor).HasMaxLength(7).IsRequired();
        builder.Property(p => p.Language).HasConversion<string>().HasMaxLength(16);
        builder.Property(p => p.DifficultyPreference).HasConversion<string>().HasMaxLength(16);
        builder.Property(p => p.WorldCoinKeysToday).HasMaxLength(200);
        builder.Property(p => p.DailyQuestSubjects).HasMaxLength(64);

        builder.Ignore(p => p.TotalStars);
        builder.Ignore(p => p.AgeBand);
        builder.Ignore(p => p.KeysEarned);


        builder.HasIndex(p => p.OwnerAccountId);
        builder.HasIndex(p => p.ClassroomId);
        builder.HasOne<Classroom>()
            .WithMany()
            .HasForeignKey(p => p.ClassroomId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.OwnsOne(p => p.Accessibility, a =>
        {
            a.Property(x => x.DyslexiaFriendlyFont).HasColumnName("A11yDyslexiaFont");
            a.Property(x => x.HighContrast).HasColumnName("A11yHighContrast");
            a.Property(x => x.ReduceMotion).HasColumnName("A11yReduceMotion");
            a.Property(x => x.LargeText).HasColumnName("A11yLargeText");
        });
        builder.Navigation(p => p.Accessibility).IsRequired();
        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(p => p.OwnerAccountId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.OwnsMany(p => p.Stations, s =>
        {
            s.ToTable("PlayerStations");
            s.WithOwner().HasForeignKey("PlayerId");
            s.Property<int>("Id");
            s.HasKey("Id");
            s.Property(x => x.ZoneCode).HasMaxLength(32).IsRequired();
            s.HasIndex("PlayerId", nameof(StationProgress.ZoneCode), nameof(StationProgress.StationIndex)).IsUnique();
        });

        builder.OwnsMany(p => p.OwnedAccessories, o =>
        {
            o.ToTable("PlayerAccessories");
            o.WithOwner().HasForeignKey("PlayerId");
            o.Property<int>("Id");
            o.HasKey("Id");
            o.Property(x => x.Code).HasMaxLength(48).IsRequired();
        });

        builder.OwnsMany(p => p.EquippedItems, e =>
        {
            e.ToTable("PlayerEquipment");
            e.WithOwner().HasForeignKey("PlayerId");
            e.Property<int>("Id");
            e.HasKey("Id");
            e.Property(x => x.Slot).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.Code).HasMaxLength(48).IsRequired();
        });

        builder.OwnsMany(p => p.Skills, s =>
        {
            s.ToTable("PlayerSkills");
            s.WithOwner().HasForeignKey("PlayerId");
            s.Property<int>("Id");
            s.HasKey("Id");
            s.Property(x => x.Subject).HasConversion<string>().HasMaxLength(16);
        });

        builder.OwnsMany(p => p.Masteries, m =>
        {
            m.ToTable("PlayerSkillMasteries");
            m.WithOwner().HasForeignKey("PlayerId");
            m.Property<int>("Id");
            m.HasKey("Id");
            m.Property(x => x.SkillCode).HasMaxLength(48).IsRequired();
            m.Property(x => x.Subject).HasConversion<string>().HasMaxLength(16);
            m.HasIndex("PlayerId", nameof(SkillMastery.SkillCode)).IsUnique();
        });

        builder.OwnsMany(p => p.Reviews, r =>
        {
            r.ToTable("PlayerReviewQueue");
            r.WithOwner().HasForeignKey("PlayerId");
            r.Property<int>("Id");
            r.HasKey("Id");
            r.Property(x => x.SkillCode).HasMaxLength(48).IsRequired();
            r.Property(x => x.Subject).HasConversion<string>().HasMaxLength(16);
            r.Property(x => x.Box).HasConversion<int>();
            r.HasIndex("PlayerId", nameof(ReviewItem.DueDate));
        });

        builder.OwnsMany(p => p.Achievements, a =>
        {
            a.ToTable("PlayerAchievements");
            a.WithOwner().HasForeignKey("PlayerId");
            a.Property<int>("Id");
            a.HasKey("Id");
            a.Property(x => x.Code).HasMaxLength(48).IsRequired();
        });

        // Collections are exposed as read-only views over private List<T> fields (_stations, _skills…):
        // EF Core discovers those backing fields by naming convention and uses them for reads and writes.
    }
}
