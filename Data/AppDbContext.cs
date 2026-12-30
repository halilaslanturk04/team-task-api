using Microsoft.EntityFrameworkCore;
using TeamTaskApi.Models;

namespace TeamTaskApi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users { get; set; }
    public DbSet<TeamTask> Tasks { get; set; }
    public DbSet<Subtask> Subtasks { get; set; }
    public DbSet<StatusHistory> StatusHistories { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<TeamTask>().HasIndex(t => new { t.AssigneeId, t.Status });
        modelBuilder.Entity<StatusHistory>().HasIndex(h => new { h.NewStatus, h.ChangedAt, h.TeamTaskId });
        modelBuilder.Entity<User>().HasData(
            new User { Id = 1, Name = "Ayşe", Role = "Admin" },
            new User { Id = 2, Name = "Mehmet", Role = "Member" },
            new User { Id = 3, Name = "Zeynep", Role = "Member" },
            new User { Id = 4, Name = "Can", Role = "Member" }
        );
    }
}
