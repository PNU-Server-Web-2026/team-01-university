using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace UniversityManagement.Api.Features.Students;

public sealed class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.ToTable(t =>
            t.HasCheckConstraint(
                "CK_Students_RecordBookNumber",
                "\"RecordBookNumber\" ~ '^[0-9]{8}$'"));

        builder.HasKey(x => x.Id);

        builder.Property(x => x.FirstName)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.LastName)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.Email)
            .HasMaxLength(255)
            .IsRequired();

        builder.HasIndex(x => x.Email)
            .IsUnique();

        builder.Property(x => x.RecordBookNumber)
            .HasMaxLength(8)
            .IsRequired();

        builder.HasIndex(x => x.RecordBookNumber)
            .IsUnique();

        builder.Property(x => x.BirthDate)
            .IsRequired();
    }
}