using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace UniversityManagement.Api.Features.StudyGroups;

public sealed class StudyGroupConfiguration : IEntityTypeConfiguration<StudyGroup>
{
    public void Configure(EntityTypeBuilder<StudyGroup> builder)
    {
        builder.ToTable(t =>
            t.HasCheckConstraint("CK_StudyGroups_Year", "\"Year\" >= 1 AND \"Year\" <= 6"));

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name)
            .HasMaxLength(32)
            .IsRequired();

        builder.HasIndex(x => x.Name)
            .IsUnique();

        builder.Property(x => x.Year)
            .IsRequired();

        builder.Property(x => x.Specialty)
            .HasMaxLength(200)
            .IsRequired();
    }
}