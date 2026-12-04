using EduQuest.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduQuest.Infrastructure.Persistence.Configurations;

internal sealed class ClassroomConfiguration : IEntityTypeConfiguration<Classroom>
{
    public void Configure(EntityTypeBuilder<Classroom> builder)
    {
        builder.ToTable("Classrooms");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Name).HasMaxLength(40).IsRequired();
        builder.Property(c => c.Grade).HasMaxLength(20);
        builder.HasIndex(c => c.OwnerAccountId);
        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(c => c.OwnerAccountId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.OwnsMany(c => c.Assignments, a =>
        {
            a.ToTable("ClassroomAssignments");
            a.WithOwner().HasForeignKey("ClassroomId");
            a.HasKey(x => x.Id);
            a.Property(x => x.Id).ValueGeneratedNever();
            a.Property(x => x.Title).HasMaxLength(80).IsRequired();
            a.Property(x => x.Subject).HasConversion<string>().HasMaxLength(16);
        });
    }
}
