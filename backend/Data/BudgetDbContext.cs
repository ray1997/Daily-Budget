using DailyBudget.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace DailyBudget.Api.Data;

public sealed class BudgetDbContext(DbContextOptions<BudgetDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> AppUsers => Set<AppUser>();
    public DbSet<BudgetCycle> BudgetCycles => Set<BudgetCycle>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<HolidayOverride> HolidayOverrides => Set<HolidayOverride>();

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Vendor> Vendors => Set<Vendor>();
    public DbSet<Barcode> Barcodes => Set<Barcode>();
    public DbSet<PriceInfo> PriceInfos => Set<PriceInfo>();
    public DbSet<Sign> Signs => Set<Sign>();
    public DbSet<Verification> Verifications => Set<Verification>();
    public DbSet<ReprintRequest> ReprintRequests => Set<ReprintRequest>();
    public DbSet<RepairRequest> RepairRequests => Set<RepairRequest>();
    public DbSet<ImportAudit> ImportAudits => Set<ImportAudit>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>().HasIndex(u => u.Email).IsUnique();
        modelBuilder.Entity<BudgetCycle>().HasIndex(c => new { c.UserId, c.IsActive });
        modelBuilder.Entity<Transaction>().HasIndex(t => new { t.UserId, t.TransactionDate });
        modelBuilder.Entity<HolidayOverride>().HasIndex(h => new { h.UserId, h.Date }).IsUnique();

        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(p => p.Sku);
            entity.Property(p => p.Sku).HasMaxLength(64);
            entity.Property(p => p.Name).HasMaxLength(512);
            entity.HasOne(p => p.Vendor).WithMany(v => v.Products).HasForeignKey(p => p.VendorId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Vendor>(entity =>
        {
            entity.HasKey(v => v.VendorId);
            entity.Property(v => v.VendorId).HasMaxLength(64);
            entity.Property(v => v.VendorName).HasMaxLength(256);
        });

        modelBuilder.Entity<Barcode>(entity =>
        {
            entity.HasKey(b => b.Id);
            entity.Property(b => b.BarcodeValue).HasMaxLength(128);
            entity.HasIndex(b => b.BarcodeValue).IsUnique();
            entity.HasIndex(b => new { b.Sku, b.IsPrimary });
            entity.HasOne(b => b.Product).WithMany(p => p.Barcodes).HasForeignKey(b => b.Sku).OnDelete(DeleteBehavior.Cascade);
            entity.Property(b => b.BarcodeType).HasConversion<string>();
        });

        modelBuilder.Entity<PriceInfo>(entity =>
        {
            entity.HasKey(p => p.Sku);
            entity.Property(p => p.CurrentPrice).HasPrecision(12, 2);
            entity.HasOne(p => p.Product).WithOne(p => p.PriceInfo).HasForeignKey<PriceInfo>(p => p.Sku).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Sign>(entity =>
        {
            entity.HasKey(s => s.Id);
            entity.HasIndex(s => new { s.Location, s.Sku }).IsUnique();
            entity.HasIndex(s => s.Location);
            entity.Property(s => s.SignType).HasConversion<string>();
            entity.HasOne(s => s.Product).WithMany(p => p.Signs).HasForeignKey(s => s.Sku).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Verification>(entity =>
        {
            entity.HasKey(v => v.Id);
            entity.HasIndex(v => new { v.Location, v.Sku, v.DateTime });
            entity.Property(v => v.Status).HasConversion<string>();
        });

        modelBuilder.Entity<ReprintRequest>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.Property(r => r.SignType).HasConversion<string>();
            entity.Property(r => r.Status).HasConversion<string>();
            entity.HasIndex(r => new { r.Status, r.SignType });
        });

        modelBuilder.Entity<RepairRequest>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.Property(r => r.SignType).HasConversion<string>();
            entity.Property(r => r.Status).HasConversion<string>();
            entity.HasIndex(r => r.Status);
        });

        modelBuilder.Entity<ImportAudit>(entity =>
        {
            entity.HasKey(i => i.ImportType);
        });
    }
}
