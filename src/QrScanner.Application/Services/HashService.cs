using System.Security.Cryptography;
using System.Text;
using QrScanner.Application.Interfaces;

namespace QrScanner.Application.Services;

public class HashService : IHashService
{
    public string ComputeSha256(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public bool VerifyHash(string input, string hash)
    {
        var computed = ComputeSha256(input);
        return string.Equals(computed, hash, StringComparison.OrdinalIgnoreCase);
    }
}
