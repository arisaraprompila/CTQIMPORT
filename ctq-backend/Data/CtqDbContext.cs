using CtqApi.Models;
using Microsoft.EntityFrameworkCore;

namespace CtqApi.Data;

public class CtqDbContext : DbContext
{
    public CtqDbContext(DbContextOptions<CtqDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users { get; set; } = null!;
    public DbSet<CtqRisk> CtqRisks { get; set; } = null!;
    public DbSet<CtqRiskLog> CtqRiskLogs { get; set; } = null!;
    public DbSet<UploadHistory> UploadHistories { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // User configuration
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("FL_CTQ_USER");
            entity.HasIndex(e => e.Username).IsUnique();
        });

        // CtqRisk configuration - map to existing table FL_CTQ_Import
        modelBuilder.Entity<CtqRisk>(entity =>
        {
            entity.ToTable("FL_CTQ_Import");
            entity.HasKey(e => e.CtqId);
        });

        // CtqRiskLog configuration - map to existing table FL_CTQ_Import_LOG
        modelBuilder.Entity<CtqRiskLog>(entity =>
        {
            entity.ToTable("FL_CTQ_Import_LOG");
            entity.HasKey(e => e.LogId);
        });

        // UploadHistory configuration
        modelBuilder.Entity<UploadHistory>(entity =>
        {
            entity.ToTable("FL_CTQ_UPLOAD_HISTORY");
        });

        // Seed default admin user (password: admin123)
        modelBuilder.Entity<User>().HasData(new User
        {
            Id = 1,
            Username = "admin",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("admin123"),
            FullName = "Administrator",
            Email = "admin@thongthai.com",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        });
    }
}
