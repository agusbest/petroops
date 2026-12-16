using Microsoft.EntityFrameworkCore;
using PetroOps.Api.Models;

namespace PetroOps.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Field> Fields => Set<Field>();
    public DbSet<Well> Wells => Set<Well>();
    public DbSet<ProductionReport> ProductionReports => Set<ProductionReport>();
    public DbSet<DowntimeEvent> DowntimeEvents => Set<DowntimeEvent>();
    public DbSet<FieldAllocation> FieldAllocations => Set<FieldAllocation>();
    public DbSet<AllocationLine> AllocationLines => Set<AllocationLine>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configuration)
    {
        configuration.Properties<decimal>().HavePrecision(14, 2);

        // Enums as text: readable in SQL and safe when the enum order changes
        configuration.Properties<WellStatus>().HaveConversion<string>().HaveMaxLength(30);
        configuration.Properties<LiftMethod>().HaveConversion<string>().HaveMaxLength(30);
        configuration.Properties<ReportStatus>().HaveConversion<string>().HaveMaxLength(30);
        configuration.Properties<DowntimeCategory>().HaveConversion<string>().HaveMaxLength(30);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.Property(u => u.Username).HasMaxLength(100);
            entity.Property(u => u.FullName).HasMaxLength(150);
            entity.Property(u => u.Role).HasMaxLength(50);
            entity.HasIndex(u => u.Username).IsUnique();
        });

        modelBuilder.Entity<Field>(entity =>
        {
            entity.Property(f => f.Code).HasMaxLength(20);
            entity.Property(f => f.Name).HasMaxLength(150);
            entity.Property(f => f.Location).HasMaxLength(150);
            entity.HasIndex(f => f.Code).IsUnique();
        });

        modelBuilder.Entity<Well>(entity =>
        {
            entity.Property(w => w.Code).HasMaxLength(30);
            entity.HasIndex(w => w.Code).IsUnique();
            entity.HasOne(w => w.Field)
                .WithMany(f => f.Wells)
                .HasForeignKey(w => w.FieldId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ProductionReport>(entity =>
        {
            entity.Property(r => r.Remarks).HasMaxLength(500);
            entity.Property(r => r.RejectionReason).HasMaxLength(500);
            entity.Property(r => r.Version).IsRowVersion();

            // One report per well per day, also when two requests arrive together
            entity.HasIndex(r => new { r.WellId, r.ReportDate }).IsUnique();
            entity.HasIndex(r => new { r.Status, r.ReportDate });

            entity.HasOne(r => r.Well).WithMany()
                .HasForeignKey(r => r.WellId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(r => r.CreatedBy).WithMany()
                .HasForeignKey(r => r.CreatedById).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(r => r.ReviewedBy).WithMany()
                .HasForeignKey(r => r.ReviewedById).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<DowntimeEvent>(entity =>
        {
            entity.Property(d => d.Description).HasMaxLength(300);
            entity.HasOne(d => d.ProductionReport)
                .WithMany(r => r.DowntimeEvents)
                .HasForeignKey(d => d.ProductionReportId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<FieldAllocation>(entity =>
        {
            entity.Property(a => a.AllocationFactor).HasPrecision(18, 6);
            entity.HasIndex(a => new { a.FieldId, a.ProductionDate }).IsUnique();
            entity.HasOne(a => a.Field).WithMany()
                .HasForeignKey(a => a.FieldId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(a => a.CalculatedBy).WithMany()
                .HasForeignKey(a => a.CalculatedById).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AllocationLine>(entity =>
        {
            entity.HasIndex(l => new { l.FieldAllocationId, l.WellId }).IsUnique();
            entity.HasOne(l => l.FieldAllocation)
                .WithMany(a => a.Lines)
                .HasForeignKey(l => l.FieldAllocationId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(l => l.Well).WithMany()
                .HasForeignKey(l => l.WellId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.Property(a => a.EntityName).HasMaxLength(50);
            entity.Property(a => a.EntityKey).HasMaxLength(50);
            entity.Property(a => a.Action).HasMaxLength(50);
            entity.Property(a => a.Details).HasMaxLength(1000);
            entity.HasIndex(a => new { a.EntityName, a.EntityKey });
            entity.HasOne(a => a.User).WithMany()
                .HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
