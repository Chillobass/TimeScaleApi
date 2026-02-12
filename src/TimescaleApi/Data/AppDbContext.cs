using Microsoft.EntityFrameworkCore;
using TimescaleApi.Models;

namespace TimescaleApi.Data;

public class AppDbContext : DbContext
{
    public DbSet<ValueEntity> Values => Set<ValueEntity>();
    public DbSet<ResultEntity> Results => Set<ResultEntity>();

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<ValueEntity>(e =>
        {
            e.ToTable("Values");
            e.HasKey(x => x.Id);

            e.Property(x => x.FileName).IsRequired();
            e.Property(x => x.Date).IsRequired();
            e.Property(x => x.ExecutionTime).IsRequired();
            e.Property(x => x.Value).IsRequired();

            e.HasIndex(x => new { x.FileName, x.Date });
        });

        b.Entity<ResultEntity>(e =>
        {
            e.ToTable("Results");
            e.HasKey(x => x.Id);

            e.Property(x => x.FileName).IsRequired();
            e.HasIndex(x => x.FileName).IsUnique();

            e.HasIndex(x => x.FirstStartTime);
            e.HasIndex(x => x.AvgValue);
            e.HasIndex(x => x.AvgExecutionTime);
        });
    }
}
