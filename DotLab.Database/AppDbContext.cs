using DotLab.Database.Models;
using DotLab.Database.Models.Releases;
using Microsoft.EntityFrameworkCore;
using Version = DotLab.Database.Models.Version;

namespace DotLab.Database;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Release> Releases => Set<Release>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Version> Versions => Set<Version>();
    
    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<Release>(e =>
        {
            e.ToTable("release", "dotlab");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Id);
            e.Property(x => x.Created)
                .HasDefaultValueSql("now()");
            e.Property(x => x.ReleaseThreadId).HasMaxLength(64);
        });

        builder.Entity<Project>(e =>
        {
            e.ToTable("project", "dotlab");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(64).IsRequired();
            e.Property(x => x.JiraComponentName).HasMaxLength(64).IsRequired();
            e.Property(x => x.NotificationsChannelId).HasMaxLength(64).IsRequired();
        });

        builder.Entity<Version>(e =>
        {
            e.ToTable("version", "dotlab");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Id);
            e.HasIndex(e => e.Name).IsUnique();
            e.Property(x => x.Name).HasMaxLength(64).IsRequired();
        });
    }
}