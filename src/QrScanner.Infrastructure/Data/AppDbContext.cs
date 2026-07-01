using Microsoft.EntityFrameworkCore;
using QrScanner.Application.Interfaces;
using QrScanner.Domain.Entities;
using QrScanner.Domain.Enums;

namespace QrScanner.Infrastructure.Data;

public class AppDbContext : DbContext, IApplicationDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<QrRecord> QrRecords => Set<QrRecord>();
    public DbSet<ScanHistory> ScanHistories => Set<ScanHistory>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
