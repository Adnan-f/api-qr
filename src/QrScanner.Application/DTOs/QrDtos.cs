using QrScanner.Domain.Enums;

namespace QrScanner.Application.DTOs;

public record VerifyQrRequest(int Id, string Hash, string? DeviceInfo);

public record GenerateQrRequest(int UserId, int? ExpiresInDays);

public record GenerateQrResponse(
    int Id,
    int OwnerUserId,
    string OwnerUsername,
    string Hash,
    DateTime IssuedAt,
    DateTime ExpiresAt);

public record VerifyQrResponse(
    ScanStatus Status,
    int? QrRecordId,
    string? OwnerUsername,
    DateTime? IssuedAt,
    DateTime? ExpiresAt,
    int? Version,
    string Message);
