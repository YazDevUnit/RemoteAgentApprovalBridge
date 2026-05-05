using Bridge.Infrastructure.Services;
using FluentAssertions;

namespace Bridge.Application.Tests;

public class ApiKeyServiceTests
{
    private readonly ApiKeyService _service = new();

    [Fact]
    public void GenerateApiKey_ShouldReturnValidKey()
    {
        var (rawKey, hash, prefix) = _service.GenerateApiKey();

        rawKey.Should().StartWith("raab_");
        hash.Should().NotBeNullOrWhiteSpace();
        prefix.Should().StartWith("raab_");
        prefix.Length.Should().Be(13); // "raab_" + 8 chars
    }

    [Fact]
    public void GenerateApiKey_ShouldProduceUniqueKeys()
    {
        var (key1, _, _) = _service.GenerateApiKey();
        var (key2, _, _) = _service.GenerateApiKey();

        key1.Should().NotBe(key2);
    }

    [Fact]
    public void HashApiKey_ShouldBeConsistent()
    {
        var key = "raab_test123456";
        var hash1 = _service.HashApiKey(key);
        var hash2 = _service.HashApiKey(key);

        hash1.Should().Be(hash2);
    }

    [Fact]
    public void HashApiKey_DifferentKeys_ShouldProduceDifferentHashes()
    {
        var hash1 = _service.HashApiKey("raab_key1");
        var hash2 = _service.HashApiKey("raab_key2");

        hash1.Should().NotBe(hash2);
    }

    [Fact]
    public void GenerateApiKey_HashShouldMatchRawKey()
    {
        var (rawKey, hash, _) = _service.GenerateApiKey();
        var recomputed = _service.HashApiKey(rawKey);

        recomputed.Should().Be(hash);
    }
}
