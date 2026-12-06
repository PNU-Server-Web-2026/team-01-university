using Microsoft.EntityFrameworkCore;
using UniversityManagement.Api.Features.Students;

namespace UniversityManagement.Api.Data;

/// <summary>
/// Контекст бази даних застосунку.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    // Сутності (DbSet<T>) додаються в задачах, наприклад:
    // public DbSet<Hotel> Hotels => Set<Hotel>();
    public DbSet<Student> Students => Set<Student>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Підхоплює всі класи IEntityTypeConfiguration<T> з цієї збірки.
        // Конфігурацію сутності тримайте поруч із фічею: Features/<Name>/<Entity>Configuration.cs
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
