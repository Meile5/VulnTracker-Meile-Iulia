using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;
using VulnTracker.Infrastructure.Security;
using Xunit;

namespace VulnTracker.Tests.WhiteBox;

[Trait("Technique", "WhiteBox")]
public class FieldEncryptorTests
{
    private static byte[] Key(byte fill = 1) => Enumerable.Repeat(fill, 32).ToArray();

    private static FieldEncryptor Create(string? currentKeyId, params (string Id, byte[] Key)[] keys)
    {
        var settings = new Dictionary<string, string?>();
        if (currentKeyId is not null) settings["Crypto:CurrentKeyId"] = currentKeyId;
        foreach (var (id, key) in keys) settings[$"Crypto:Keys:{id}"] = Convert.ToBase64String(key);

        return new FieldEncryptor(new ConfigurationBuilder().AddInMemoryCollection(settings).Build());
    }

    // constructor: the key loop runs 0, 1 and several times

    [Fact]
    public void Constructor_WithNoKeys_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => Create("1"));
    }

    [Fact]
    public void Constructor_WithOneKey_Works()
    {
        Assert.NotNull(Create("1", ("1", Key())));
    }

    [Fact]
    public void Constructor_WithSeveralKeys_Works()
    {
        Assert.NotNull(Create("2", ("1", Key(1)), ("2", Key(2))));
    }

    [Fact]
    public void Constructor_WithKeyThatIsNot32Bytes_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => Create("1", ("1", new byte[16])));
    }

    [Fact]
    public void Constructor_WithoutCurrentKeyId_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => Create(null, ("1", Key())));
    }

    // decrypt: each way out of the method

    [Fact]
    public void Decrypt_PlainText_PassesThrough()
    {
        var encryptor = Create("1", ("1", Key()));

        Assert.Equal("old row", encryptor.Decrypt("old row", "Finding.Description"));
    }

    [Fact]
    public void EncryptThenDecrypt_ReturnsTheOriginal()
    {
        var encryptor = Create("1", ("1", Key()));

        var stored = encryptor.Encrypt("secret", "Finding.Description");

        Assert.StartsWith("enc:1:", stored);
        Assert.Equal("secret", encryptor.Decrypt(stored, "Finding.Description"));
    }

    [Fact]
    public void Decrypt_WithMalformedValue_Throws()
    {
        var encryptor = Create("1", ("1", Key()));

        Assert.Throws<CryptographicException>(() => encryptor.Decrypt("enc:1", "Finding.Description"));
    }

    [Fact]
    public void Decrypt_WithUnknownKeyId_Throws()
    {
        var stored = Create("1", ("1", Key(1))).Encrypt("secret", "Finding.Description");
        var otherEncryptor = Create("2", ("2", Key(2)));

        Assert.Throws<CryptographicException>(() => otherEncryptor.Decrypt(stored, "Finding.Description"));
    }
}
