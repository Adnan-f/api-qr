namespace QrScanner.Application.DTOs;

public record HistoryQuery(int Page = 1, int PageSize = 20, string? Status = null, string? Search = null);

public record ScanHistoryDto(
    int Id,
    int RawIdReceived,
    string Status,
    DateTime ScanDate,
    string? DeviceInfo,
    string ScannedByUsername,
    string? OwnerUsername);
