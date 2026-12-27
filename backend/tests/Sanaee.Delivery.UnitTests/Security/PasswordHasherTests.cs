using System.Security.Cryptography;
using Infrastructure.Persistence.Security;

namespace Sanaee.Delivery.UnitTests.Security;

public sealed class PasswordHasherTests
{
    private const string Password = "Passw0rd!";

    [Fact]
    public void Hash_ProducesCurrentFormat_WithStrongIterationCount()
    {
        var hasher = new PasswordHasher();

        var hash = hasher.Hash(Password);

        Assert.StartsWith("pbkdf2-sha256$600000$", hash);
        Assert.True(hasher.Verify(Password, hash));
        Assert.False(hasher.Verify("Wrong-Password!", hash));
        Assert.False(hasher.NeedsRehash(hash));
    }

    [Fact]
    public void Hash_UsesRandomSalt_EachTime()
    {
        var hasher = new PasswordHasher();

        var first = hasher.Hash(Password);
        var second = hasher.Hash(Password);

        Assert.NotEqual(first, second);
        Assert.True(hasher.Verify(Password, first));
        Assert.True(hasher.Verify(Password, second));
    }

    [Fact]
    public void Verify_AcceptsLegacyFormat_AndNeedsRehashIsTrue()
    {
        var hasher = new PasswordHasher();
        var legacyHash = CreateLegacyHash(Password);

        Assert.True(hasher.Verify(Password, legacyHash));
        Assert.False(hasher.Verify("Wrong-Password!", legacyHash));
        Assert.True(hasher.NeedsRehash(legacyHash));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("zz-zz")]
    [InlineData("pbkdf2-sha256$notanumber$AA==$AA==")]
    [InlineData("pbkdf2-sha256$600000$zz$zz")]
    [InlineData("pbkdf2-sha256$0$0011223344556677$00112233445566778899AABBCCDDEEFF")]
    public void Verify_RejectsMalformedOrTamperedHashes(string malformedHash)
    {
        var hasher = new PasswordHasher();

        Assert.False(hasher.Verify(Password, malformedHash));
    }

    [Fact]
    public void NeedsRehash_IsTrue_ForLegacyOldIterationsOrEmpty()
    {
        var hasher = new PasswordHasher();

        Assert.True(hasher.NeedsRehash(string.Empty));
        Assert.True(hasher.NeedsRehash(CreateLegacyHash(Password)));
        Assert.True(hasher.NeedsRehash(
            "pbkdf2-sha256$10000$0011223344556677$00112233445566778899AABBCCDDEEFF"));
    }

    [Fact]
    public void Verify_RejectsTamperedHashOrSalt()
    {
        var hasher = new PasswordHasher();
        var hash = hasher.Hash(Password);
        var parts = hash.Split('$');

        var tamperedHash = string.Join('$', parts[0], parts[1], parts[2], new string('0', parts[3].Length));
        var tamperedSalt = string.Join('$', parts[0], parts[1], new string('0', parts[2].Length), parts[3]);

        Assert.False(hasher.Verify(Password, tamperedHash));
        Assert.False(hasher.Verify(Password, tamperedSalt));
    }

    [Fact]
    public void VerifyDummy_CompletesWithoutThrowing()
    {
        var hasher = new PasswordHasher();

        hasher.VerifyDummy(Password);
        hasher.VerifyDummy(string.Empty);
    }

    private static string CreateLegacyHash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            password, salt, 10_000, HashAlgorithmName.SHA256, 32);

        return $"{Convert.ToHexString(hash)}-{Convert.ToHexString(salt)}";
    }
}
