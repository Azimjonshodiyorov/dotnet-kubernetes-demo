using Demo.Domain;
using Microsoft.EntityFrameworkCore;

namespace Demo.Persistence.Contexts;

// EF Core adapter: SQL migrations remain the schema owner in this template.
public sealed class DemoDbContext : DbContext
{
    public DemoDbContext(DbContextOptions<DemoDbContext> options) : base(options)
    {
    }

    public DbSet<School> Schools => Set<School>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var school = modelBuilder.Entity<School>();
        school.ToTable("schools");
        school.HasKey(entity => entity.Id);
        school.Property(entity => entity.Id).HasColumnName("id");
        school.Property(entity => entity.Name).HasColumnName("name");
        school.Property(entity => entity.Region).HasColumnName("region");
    }
}
