using System.Security.Cryptography;
using System.Text;
using Bridge.Application.Interfaces;
using Bridge.Domain.Constants;

namespace Bridge.Infrastructure.Services;

public class ApiKeyService : IApiKeyService
{
    public (string rawKey, string hash, string prefix) GenerateApiKey()
    {
        var keyBytes = RandomNumberGenerator.GetBytes(AppConstants.ApiKeyLength);
        var rawKey = AppConstants.ApiKeyPrefix + Convert.ToBase64String(keyBytes)
            .Replace("+", "-").Replace("/", "_").TrimEnd('=');

        var hash = HashApiKey(rawKey);
        var prefix = rawKey[..(AppConstants.ApiKeyPrefix.Length + 8)];

        return (rawKey, hash, prefix);
    }

    public string HashApiKey(string rawKey)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawKey));
        return Convert.ToBase64String(bytes);
    }
}
