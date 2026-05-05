namespace Bridge.Application.Interfaces;

public interface IApiKeyService
{
    (string rawKey, string hash, string prefix) GenerateApiKey();
    string HashApiKey(string rawKey);
}
