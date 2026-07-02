using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using QrScanner.Application.DTOs;
using QrScanner.Application.Interfaces;
using QrScanner.Domain.Entities;
using QrScanner.Domain.Enums;

namespace QrScanner.Application.Services;

public class QrService : IQrService
{
    private readonly IApplicationDbContext _db;
    private readonly IHashService _hashService;
    private readonly ILogger<QrService> _logger;

    public QrService(IApplicationDbContext db, IHashService hashService, ILogger<QrService> logger)
    {
        _db = db;
        _hashService = hashService;
        _logger = logger;
    }

    public async Task<VerifyQrResponse> VerifyAsync(
        VerifyQrRequest request,
        int scannedByUserId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "QR verify request: Id={Id}, Hash={Hash}, DeviceInfo={DeviceInfo}, ScannedByUserId={UserId}",
            request.Id,
            request.Hash,
            request.DeviceInfo,
            scannedByUserId);

        var record = await _db.QrRecords
            .FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken);

        ScanStatus status;
        string message;

        if (record is null)
        {
            status = ScanStatus.Invalide;
            message = "QR record not found.";
        }
        else if (record.ExpiresAt <= DateTime.UtcNow)
        {
            status = ScanStatus.Expire;
            message = "QR code has expired.";
        }
        else if (!_hashService.VerifyHash(record.OwnerUsername, request.Hash))
        {
            status = ScanStatus.Invalide;
            message = "Hash verification failed.";
        }
        else
        {
            status = ScanStatus.Valide;
            message = "QR code is valid.";
        }

        _db.ScanHistories.Add(new ScanHistory
        {
            QrRecordId = record?.Id,
            ScannedByUserId = scannedByUserId,
            ScanDate = DateTime.UtcNow,
            Status = status,
            DeviceInfo = request.DeviceInfo,
            RawIdReceived = request.Id
        });

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "QR verify result: Id={Id}, Status={Status}, Message={Message}",
            request.Id,
            status,
            message);

        return new VerifyQrResponse(
            status,
            record?.Id,
            record?.OwnerUsername,
            record?.IssuedAt,
            record?.ExpiresAt,
            record?.Version,
            message);
    }

    public async Task<GenerateQrResponse> GenerateAsync(
        GenerateQrRequest request,
        CancellationToken cancellationToken = default)
    {
        var owner = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken);

        if (owner is null)
        {
            throw new KeyNotFoundException($"User with id {request.UserId} was not found.");
        }

        var expiresInDays = request.ExpiresInDays ?? 30;
        var issuedAt = DateTime.UtcNow;
        var expiresAt = issuedAt.AddDays(expiresInDays);
        var usernameHash = _hashService.ComputeSha256(owner.Username);

        var record = new QrRecord
        {
            OwnerUserId = owner.Id,
            OwnerUsername = owner.Username,
            UsernameHash = usernameHash,
            IssuedAt = issuedAt,
            ExpiresAt = expiresAt,
            Version = 1
        };

        _db.QrRecords.Add(record);
        await _db.SaveChangesAsync(cancellationToken);

        return new GenerateQrResponse(
            record.Id,
            owner.Id,
            owner.Username,
            usernameHash,
            issuedAt,
            expiresAt);
    }
}
