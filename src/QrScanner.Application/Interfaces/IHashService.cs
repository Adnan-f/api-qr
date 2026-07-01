namespace QrScanner.Application.Interfaces;

public interface IHashService
{
    string ComputeSha256(string input);
    bool VerifyHash(string input, string hash);
}
