using QrScanner.Application.Common;
using QrScanner.Application.DTOs;

namespace QrScanner.Application.Interfaces;

public interface IDashboardService
{
    Task<DashboardSummaryResponse> GetSummaryAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RecentScanDto>> GetRecentScansAsync(int take, CancellationToken cancellationToken = default);
}

public interface IHistoryService
{
    Task<PagedResult<ScanHistoryDto>> GetHistoryAsync(HistoryQuery query, CancellationToken cancellationToken = default);
}

public interface IUserService
{
    Task<IReadOnlyList<UserDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<UserDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default);
    Task<UserDto?> UpdateAsync(int id, UpdateUserRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
