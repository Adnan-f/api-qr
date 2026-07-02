using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using QrScanner.Application.DTOs;
using QrScanner.Application.Services;
using QrScanner.Domain.Entities;
using QrScanner.Domain.Enums;
using QrScanner.Infrastructure.Data;

namespace QrScanner.Tests;

public class QrVerificationServiceTests : IDisposable
{
    private readonly AppDbContext _db;
    private readonly QrService _service;
    private readonly HashService _hashService = new();
    private readonly int _agentUserId;

    public QrVerificationServiceTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _db = new AppDbContext(options);

        var agent = new User
        {
            Username = "agent",
            PasswordHash = "hash",
            Role = UserRole.Agent,
            CreatedAt = DateTime.UtcNow
        };
        _db.Users.Add(agent);
        _db.SaveChanges();
        _agentUserId = agent.Id;

        _service = new QrService(_db, _hashService, NullLogger<QrService>.Instance);
    }

    [Fact]
    public async Task VerifyAsync_ReturnsValide_WhenHashMatches()
    {
        var username = "john.doe";
        var hash = _hashService.ComputeSha256(username);
        var record = await SeedQrRecord(username, hash, DateTime.UtcNow.AddDays(1));

        var result = await _service.VerifyAsync(
            new VerifyQrRequest(record.Id, hash, "Pixel 8"),
            _agentUserId);

        result.Status.Should().Be(ScanStatus.Valide);
        result.OwnerUsername.Should().Be(username);
        (await _db.ScanHistories.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task VerifyAsync_ReturnsInvalide_WhenHashDoesNotMatch()
    {
        var record = await SeedQrRecord("john.doe", _hashService.ComputeSha256("john.doe"), DateTime.UtcNow.AddDays(1));

        var result = await _service.VerifyAsync(
            new VerifyQrRequest(record.Id, "deadbeef", null),
            _agentUserId);

        result.Status.Should().Be(ScanStatus.Invalide);
        result.Message.Should().Contain("Hash");
    }

    [Fact]
    public async Task VerifyAsync_ReturnsExpire_WhenQrIsExpired()
    {
        var username = "expired.user";
        var hash = _hashService.ComputeSha256(username);
        var record = await SeedQrRecord(username, hash, DateTime.UtcNow.AddMinutes(-1));

        var result = await _service.VerifyAsync(
            new VerifyQrRequest(record.Id, hash, null),
            _agentUserId);

        result.Status.Should().Be(ScanStatus.Expire);
    }

    [Fact]
    public async Task VerifyAsync_ReturnsInvalide_WhenIdUnknown()
    {
        var result = await _service.VerifyAsync(
            new VerifyQrRequest(9999, "abc123", null),
            _agentUserId);

        result.Status.Should().Be(ScanStatus.Invalide);
        result.QrRecordId.Should().BeNull();
        result.Message.Should().Contain("not found");
    }

    [Fact]
    public void HashService_ComputesDeterministicSha256Hex()
    {
        var hash1 = _hashService.ComputeSha256("testuser");
        var hash2 = _hashService.ComputeSha256("testuser");

        hash1.Should().Be(hash2);
        hash1.Should().HaveLength(64);
        hash1.Should().MatchRegex("^[0-9a-f]+$");
    }

    private async Task<QrRecord> SeedQrRecord(string username, string hash, DateTime expiresAt)
    {
        var owner = new User
        {
            Username = username,
            PasswordHash = "hash",
            Role = UserRole.Agent,
            CreatedAt = DateTime.UtcNow
        };
        _db.Users.Add(owner);
        await _db.SaveChangesAsync();

        var record = new QrRecord
        {
            OwnerUserId = owner.Id,
            OwnerUsername = username,
            UsernameHash = hash,
            IssuedAt = DateTime.UtcNow.AddDays(-1),
            ExpiresAt = expiresAt,
            Version = 1
        };

        _db.QrRecords.Add(record);
        await _db.SaveChangesAsync();
        return record;
    }

    public void Dispose()
    {
        _db.Dispose();
    }
}
