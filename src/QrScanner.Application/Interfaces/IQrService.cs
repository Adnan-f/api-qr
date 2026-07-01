using QrScanner.Application.DTOs;

namespace QrScanner.Application.Interfaces;

public interface IQrService
{
    Task<VerifyQrResponse> VerifyAsync(VerifyQrRequest request, int scannedByUserId, CancellationToken cancellationToken = default);
    Task<GenerateQrResponse> GenerateAsync(GenerateQrRequest request, CancellationToken cancellationToken = default);
}
