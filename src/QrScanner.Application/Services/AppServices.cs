using Microsoft.EntityFrameworkCore;
using QrScanner.Application.Common;
using QrScanner.Application.DTOs;
using QrScanner.Application.Interfaces;
using QrScanner.Domain.Entities;
using QrScanner.Domain.Enums;

namespace QrScanner.Application.Services;

public class DashboardService : IDashboardService
{
    private readonly IApplicationDbContext _db;

    public DashboardService(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<DashboardSummaryResponse> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var scans = await _db.ScanHistories.AsNoTracking().ToListAsync(cancellationToken);

        return new DashboardSummaryResponse(
            scans.Count,
            scans.Count(s => s.Status == ScanStatus.Valide),
            scans.Count(s => s.Status == ScanStatus.Invalide),
            scans.Count(s => s.Status == ScanStatus.Expire));
    }

    public async Task<IReadOnlyList<RecentScanDto>> GetRecentScansAsync(
        int take,
        CancellationToken cancellationToken = default)
    {
        var scans = await _db.ScanHistories
            .AsNoTracking()
            .Include(s => s.ScannedByUser)
            .Include(s => s.QrRecord)
            .OrderByDescending(s => s.ScanDate)
            .Take(take)
            .ToListAsync(cancellationToken);

        return scans.Select(MapToRecentDto).ToList();
    }

    private static RecentScanDto MapToRecentDto(ScanHistory scan) =>
        new(
            scan.Id,
            scan.RawIdReceived,
            scan.Status.ToString(),
            scan.ScanDate,
            scan.DeviceInfo,
            scan.ScannedByUser.Username,
            scan.QrRecord?.OwnerUsername);
}

public class HistoryService : IHistoryService
{
    private readonly IApplicationDbContext _db;

    public HistoryService(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<ScanHistoryDto>> GetHistoryAsync(
        HistoryQuery query,
        CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize is < 1 or > 100 ? 20 : query.PageSize;

        var q = _db.ScanHistories
            .AsNoTracking()
            .Include(s => s.ScannedByUser)
            .Include(s => s.QrRecord)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Status) &&
            Enum.TryParse<ScanStatus>(query.Status, true, out var statusFilter))
        {
            q = q.Where(s => s.Status == statusFilter);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            q = q.Where(s =>
                s.ScannedByUser.Username.ToLower().Contains(search) ||
                (s.QrRecord != null && s.QrRecord.OwnerUsername.ToLower().Contains(search)) ||
                s.RawIdReceived.ToString().Contains(search));
        }

        var totalCount = await q.CountAsync(cancellationToken);

        var items = await q
            .OrderByDescending(s => s.ScanDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(s => new ScanHistoryDto(
                s.Id,
                s.RawIdReceived,
                s.Status.ToString(),
                s.ScanDate,
                s.DeviceInfo,
                s.ScannedByUser.Username,
                s.QrRecord != null ? s.QrRecord.OwnerUsername : null))
            .ToListAsync(cancellationToken);

        return new PagedResult<ScanHistoryDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }
}

public class UserService : IUserService
{
    private readonly IApplicationDbContext _db;

    public UserService(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<UserDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _db.Users
            .AsNoTracking()
            .OrderBy(u => u.Username)
            .Select(u => new UserDto(
                u.Id,
                u.Username,
                u.Role,
                u.CreatedAt,
                u.QrRecords.Count))
            .ToListAsync(cancellationToken);
    }

    public async Task<UserDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var user = await _db.Users
            .AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => new UserDto(
                u.Id,
                u.Username,
                u.Role,
                u.CreatedAt,
                u.QrRecords.Count))
            .FirstOrDefaultAsync(cancellationToken);

        return user;
    }

    public async Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        if (await _db.Users.AnyAsync(u => u.Username == request.Username, cancellationToken))
        {
            throw new InvalidOperationException($"Username '{request.Username}' already exists.");
        }

        var user = new User
        {
            Username = request.Username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = request.Role,
            CreatedAt = DateTime.UtcNow
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync(cancellationToken);

        return new UserDto(user.Id, user.Username, user.Role, user.CreatedAt, 0);
    }

    public async Task<UserDto?> UpdateAsync(int id, UpdateUserRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        if (user is null)
        {
            return null;
        }

        if (request.Role.HasValue)
        {
            user.Role = request.Role.Value;
        }

        if (!string.IsNullOrWhiteSpace(request.Password))
        {
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        if (user is null)
        {
            return false;
        }

        _db.Users.Remove(user);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
