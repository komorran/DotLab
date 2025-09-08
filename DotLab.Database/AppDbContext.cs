using DotLab.Database.Models;
using DotLab.Database.Models.Releases;
using Microsoft.EntityFrameworkCore;
using Version = DotLab.Database.Models.Version;

namespace DotLab.Database;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Release> Releases => Set<Release>();
    public DbSet<ReleaseTask> ReleaseTasks => Set<ReleaseTask>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Version> Versions => Set<Version>();
    public DbSet<ProjectWorkflow> Workflows => Set<ProjectWorkflow>();
    
    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<Release>(e =>
        {
            e.ToTable("release", "dotlab");
            e.HasKey(x => x.Id);
            
            e.HasIndex(x => x.VersionId);

            e.Property(x => x.Id)
                .ValueGeneratedOnAdd()
                .IsRequired();
            e.Property(x => x.Created)
                .HasDefaultValueSql("now()");
            e.Property(x => x.ReleaseThreadId).HasMaxLength(64);
            e.Property(x => x.ReleaseBranchName).HasMaxLength(64);
            e.Property(x => x.Status)
                .HasConversion<string>()
                .HasMaxLength(64)
                .IsRequired();
            e.Property(x => x.CurrentStep)
                .HasConversion<string>()
                .HasMaxLength(64)
                .IsRequired();
            e.Property(x => x.VersionId).IsRequired();
            
            e.HasOne(x => x.Version)
                .WithMany(x => x.Releases)
                .HasForeignKey(x => x.VersionId)
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired();

            e.HasMany(x => x.Tasks)
                .WithOne(x => x.Release)
                .HasForeignKey(x => x.ReleaseId)
                .OnDelete(DeleteBehavior.Cascade);
            
            e.HasOne(x => x.NotificationsState)
                .WithOne(x => x.Release)
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired();
        });

        builder.Entity<Project>(e =>
        {
            e.ToTable("project", "dotlab");
            e.HasKey(x => x.Id);
            
            e.Property(x => x.Name)
                .HasMaxLength(64)
                .IsRequired();
            e.Property(x => x.JiraComponentName)
                .HasMaxLength(64)
                .IsRequired();
            e.Property(x => x.NotificationsChannelId)
                .HasMaxLength(64)
                .IsRequired();
            e.Property(x => x.GitProjectUrl)
                .HasMaxLength(256)
                .IsRequired();
            e.Property(x => x.GitlabRepositoryId).IsRequired();
            e.Property(x => x.JiraProjectId).IsRequired();
            
            e.HasMany<Version>(x => x.Versions)
                .WithOne(x => x.Project)
                .HasForeignKey(x => x.ProjectId)
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired();
            
            e.HasOne(x => x.Workflow)
                .WithOne(x => x.Project)
                .HasForeignKey<ProjectWorkflow>(x => x.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Version>(e =>
        {
            e.ToTable("version", "dotlab");
            e.HasKey(x => x.Id);
            
            e.HasIndex(x => new { x.ProjectId, x.Name }).IsUnique();
            
            e.Property(x => x.Name)
                .HasMaxLength(64)
                .IsRequired();
            e.Property(x => x.Name)
                .HasMaxLength(64);
            e.Property(x => x.ProjectId).IsRequired();
            
            e.HasOne(x => x.Project)
                .WithMany(x => x.Versions)
                .HasForeignKey(x => x.ProjectId)
                .OnDelete(DeleteBehavior.NoAction)
                .IsRequired();
        });
        
        builder.Entity<ProjectWorkflow>(e =>
        {
            e.ToTable("project_workflow", "dotlab");
            e.HasKey(x => x.Id);
            
            e.HasIndex(x => x.ProjectId).IsUnique();
            
            e.Property(x => x.ReadyToReleaseStatusName)
                .HasMaxLength(64)
                .IsRequired();
            e.Property(x => x.ReadyToReleaseTransitionId)
                .HasMaxLength(64)
                .IsRequired();
            e.Property(x => x.FinalStatusName)
                .HasMaxLength(64)
                .IsRequired();
            e.Property(x => x.FinalTransitionId)
                .HasMaxLength(64)
                .IsRequired();
            e.Property(x => x.ProjectId).IsRequired();
            
            e.HasOne(x => x.Project)
                .WithOne(x => x.Workflow)
                .HasForeignKey<ProjectWorkflow>(x => x.ProjectId)
                .OnDelete(DeleteBehavior.NoAction)
                .IsRequired();
        });

        builder.Entity<ReleaseTask>(e =>
        {
            e.ToTable("release_task", "dotlab");
            e.HasKey(x => x.Id);

            e.Property(x => x.Id)
                .ValueGeneratedOnAdd();
            e.Property(x => x.ReleaseId).IsRequired();
            e.Property(x => x.Key)
                .HasMaxLength(32)
                .IsRequired();
            
            e.HasOne(x => x.Release)
                .WithMany(x => x.Tasks)
                .HasForeignKey(x => x.ReleaseId)
                .OnDelete(DeleteBehavior.NoAction)
                .IsRequired();
        });

        builder.Entity<ReleaseNotificationsState>(e =>
        {
            e.ToTable("release_notifications_state", "dotlab");
            e.HasKey(x => x.Id);
            
            e.Property(x => x.Id)
                .ValueGeneratedOnAdd();
            e.Property(x => x.ReleaseId).IsRequired();
            
            e.HasOne(x => x.Release)
                .WithOne(x => x.NotificationsState)
                .HasForeignKey<ReleaseNotificationsState>(x => x.ReleaseId)
                .OnDelete(DeleteBehavior.NoAction)
                .IsRequired();
        });
    }
    
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        EnsureNotificationsStateForNewReleases();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        EnsureNotificationsStateForNewReleases();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void EnsureNotificationsStateForNewReleases()
    {
        foreach (var entry in ChangeTracker.Entries<Release>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.NotificationsState = new ReleaseNotificationsState
                {
                    DeadlineReachedNotificationSent = false,
                    DeadlineComingNotificationSent = false
                };
            }
        }
    }
}