using Microsoft.EntityFrameworkCore;
using QrScanner.Domain.Entities;

namespace QrScanner.Application.Interfaces;

public interface IApplicationDbContext
{
    DbSet<User> Users { get; }
    DbSet<QrRecord> QrRecords { get; }
    DbSet<ScanHistory> ScanHistories { get; }
    DbSet<RefreshToken> RefreshTokens { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
