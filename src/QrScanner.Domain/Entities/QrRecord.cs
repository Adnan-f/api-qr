namespace QrScanner.Domain.Entities;

public class QrRecord
{
    public int Id { get; set; }
    public string OwnerUsername { get; set; } = string.Empty;
    public string UsernameHash { get; set; } = string.Empty;
    public DateTime IssuedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public int Version { get; set; } = 1;
    public string? DeviceInfo { get; set; }

    public ICollection<ScanHistory> ScanHistories { get; set; } = new List<ScanHistory>();
}
