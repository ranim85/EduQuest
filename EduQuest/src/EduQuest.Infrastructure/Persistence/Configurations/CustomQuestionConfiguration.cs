using System.Text.Json;
using EduQuest.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations;

internal sealed class CustomQuestionConfiguration : IEntityTypeConfiguration<CustomQuestion>
{
    public void Configure(EntityTypeBuilder<CustomQuestion> builder)
    {
        builder.ToTable("CustomQuestions");
        builder.HasKey(q => q.Id);
        builder.Property(q => q.Subject).HasConversion<string>().HasMaxLength(16);
        builder.Property(q => q.Language).HasConversion<string>().HasMaxLength(16);
        builder.Property(q => q.SkillCode).HasMaxLength(48);
        builder.Property(q => q.Prompt).HasMaxLength(300).IsRequired();
        builder.Property(q => q.Visual).HasMaxLength(120);
        builder.Property(q => q.CorrectAnswer).HasMaxLength(80).IsRequired();
        builder.Property(q => q.Explanation).HasMaxLength(300);
        builder.HasIndex(q => new { q.Subject, q.Language, q.IsActive });

        var comparer = new ValueComparer<IReadOnlyList<string>>(
            (a, b) => a != null && b != null && a.SequenceEqual(b),
            v => v.Aggregate(0, (hash, s) => HashCode.Combine(hash, s.GetHashCode())),
            v => (IReadOnlyList<string>)v.ToList());

        builder.Property(q => q.Distractors)
            .HasConversion(
                v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                v => (IReadOnlyList<string>)(JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions?)null) ?? new List<string>()))
            .HasMaxLength(400)
            .Metadata.SetValueComparer(comparer);
    }
}
