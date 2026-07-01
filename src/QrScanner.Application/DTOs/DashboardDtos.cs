namespace QrScanner.Application.DTOs;

public record DashboardSummaryResponse(
    int TotalScans,
    int ValidScans,
    int InvalidScans,
    int ExpiredScans);

public record RecentScanDto(
    int Id,
    int RawIdReceived,
    string Status,
    DateTime ScanDate,
    string? DeviceInfo,
    string ScannedByUsername,
    string? OwnerUsername);
