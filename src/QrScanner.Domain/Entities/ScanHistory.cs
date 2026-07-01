using QrScanner.Domain.Enums;

namespace QrScanner.Domain.Entities;

public class ScanHistory
{
    public int Id { get; set; }
    public int? QrRecordId { get; set; }
    public int ScannedByUserId { get; set; }
    public DateTime ScanDate { get; set; }
    public ScanStatus Status { get; set; }
    public string? DeviceInfo { get; set; }
    public int RawIdReceived { get; set; }

    public QrRecord? QrRecord { get; set; }
    public User ScannedByUser { get; set; } = null!;
}
