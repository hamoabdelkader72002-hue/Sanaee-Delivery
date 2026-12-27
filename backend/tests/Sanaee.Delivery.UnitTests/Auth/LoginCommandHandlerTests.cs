using System.IdentityModel.Tokens.Jwt;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Security;
using Core.Application.Common.Errors;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Settings;
using Core.Application.Common.Utilities;
using Core.Application.Features.Auth.Commands.Login;
using Core.Application.Resources;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Core.Domain.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Sanaee.Delivery.UnitTests.Infrastructure;

namespace Sanaee.Delivery.UnitTests.Auth;

public sealed class LoginCommandHandlerTests
{
    private const string Password = "Passw0rd!";

    [Fact]
    public async Task ValidCredentials_ReturnTokens_ResetLockoutState_AndAuditLogin()
    {
        await using var db = await TestDatabase.CreateAsync();
        var hasher = TestSecurity.PasswordHasher();
        var user = NewUser(hasher.Hash(Password));
        user.FailedLoginCount = 3;
        user.LockoutEnd = SystemClock.UtcNow.AddMinutes(-5);
        db.Context.Users.Add(user);
        await db.Context.SaveChangesAsync();

        var auditContext = new TestAuditContext
        {
            IpAddress = "203.0.113.10",
            UserAgent = "AuthTests/1.0"
        };
        var tokenService = TestSecurity.TokenService();
        var handler = CreateHandler(db, auditContext, tokenService: tokenService);

        var before = SystemClock.UtcNow;
        var result = await handler.Handle(
            new LoginCommand(user.Email.ToUpperInvariant(), Password),
            CancellationToken.None);
        var after = SystemClock.UtcNow;

        Assert.Equal(user.UserId, result.UserId);
        Assert.Equal(UserType.Customer, result.UserType);
        Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(result.RefreshToken));
        Assert.InRange(result.AccessTokenExpiresAtUtc, before.AddMinutes(14), after.AddMinutes(16));
        Assert.InRange(result.RefreshTokenExpiresAtUtc, before.AddDays(13), after.AddDays(15));

        var accessJwt = new JwtSecurityTokenHandler().ReadJwtToken(result.AccessToken);
        Assert.Equal("k2", accessJwt.Header.Kid);
        Assert.Equal(user.UserId.ToString(), accessJwt.Claims.Single(c => c.Type == "sub").Value);
        Assert.Equal("Customer", accessJwt.Claims.Single(c => c.Type == "role").Value);

        db.Context.ChangeTracker.Clear();

        var savedUser = await db.Context.Users.SingleAsync(u => u.UserId == user.UserId);
        Assert.NotNull(savedUser.LastLoginAt);
        Assert.Equal(0, savedUser.FailedLoginCount);
        Assert.Null(savedUser.LockoutEnd);

        var refreshRow = await db.Context.RefreshTokens.SingleAsync(t => t.UserId == user.UserId);
        Assert.Equal(refreshRow.RefreshTokenId.ToString("N"), accessJwt.Claims.Single(c => c.Type == "sid").Value);
        Assert.Equal(user.SecurityStamp, accessJwt.Claims.Single(c => c.Type == "stamp").Value);
        Assert.Equal(tokenService.HashRefreshToken(result.RefreshToken), refreshRow.TokenHash);
        Assert.Null(refreshRow.RevokedAt);
        Assert.Equal("AuthTests/1.0", refreshRow.Description);
        // النص الخام للـ Refresh Token لا يُخزَّن أبدًا.
        Assert.DoesNotContain(result.RefreshToken, refreshRow.TokenHash);

        var audit = await db.Context.AuditLogs.SingleAsync(
            a => a.EntityId == user.UserId && a.Action == ActionType.LoginSucceeded);
        Assert.Equal("203.0.113.10", audit.IpAddress);
        Assert.Equal("AuthTests/1.0", audit.UserAgent);
        Assert.Equal(user.UserId, audit.PerformedById);
        Assert.True(audit.IsSelfAction);
    }

    [Fact]
    public async Task WrongPassword_IncrementsFailedCount_AndWritesLoginFailedAudit()
    {
        await using var db = await TestDatabase.CreateAsync();
        var hasher = TestSecurity.PasswordHasher();
        var user = NewUser(hasher.Hash(Password));
        db.Context.Users.Add(user);
        await db.Context.SaveChangesAsync();

        var handler = CreateHandler(db, new TestAuditContext
        {
            IpAddress = "198.51.100.7",
            UserAgent = "AuthTests/1.0"
        });

        var exception = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            handler.Handle(new LoginCommand(user.Email, "Wrong-Password!"), CancellationToken.None));

        Assert.Equal(ErrorCodes.InvalidCredentials, exception.Code);
        Assert.Equal(ErrorMessages.InvalidCredentials, exception.Message);

        db.Context.ChangeTracker.Clear();

        var saved = await db.Context.Users.SingleAsync(u => u.UserId == user.UserId);
        Assert.Equal(1, saved.FailedLoginCount);
        Assert.Null(saved.LockoutEnd);
        Assert.Null(saved.LastLoginAt);
        Assert.Equal(0, await db.Context.RefreshTokens.CountAsync());

        var audit = await db.Context.AuditLogs.SingleAsync(a => a.EntityId == user.UserId);
        Assert.Equal(ActionType.LoginFailed, audit.Action);
        Assert.Equal("198.51.100.7", audit.IpAddress);
        Assert.True(audit.IsSelfAction);
        Assert.False(await db.Context.AuditLogs.AnyAsync(a => a.Action == ActionType.AccountLocked));
    }

    [Fact]
    public async Task ReachingThreshold_LocksAccount_ResetsCounter_AndAuditsAccountLocked()
    {
        await using var db = await TestDatabase.CreateAsync();
        var hasher = TestSecurity.PasswordHasher();
        var user = NewUser(hasher.Hash(Password));
        user.FailedLoginCount = 2; // محاولتان سابقتان
        db.Context.Users.Add(user);
        await db.Context.SaveChangesAsync();

        var settings = new AuthLockoutSettings { MaxFailedAttempts = 3, LockoutMinutes = 10 };
        var handler = CreateHandler(db, settings: settings);

        var before = SystemClock.UtcNow;
        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            handler.Handle(new LoginCommand(user.Email, "Wrong-Password!"), CancellationToken.None));
        var after = SystemClock.UtcNow;

        db.Context.ChangeTracker.Clear();

        var saved = await db.Context.Users.SingleAsync(u => u.UserId == user.UserId);
        Assert.Equal(0, saved.FailedLoginCount);
        Assert.NotNull(saved.LockoutEnd);
        Assert.InRange(
            saved.LockoutEnd!.Value,
            before.AddMinutes(10).AddSeconds(-2),
            after.AddMinutes(10).AddSeconds(2));

        var actions = await db.Context.AuditLogs
            .Where(a => a.EntityId == user.UserId)
            .Select(a => a.Action)
            .ToListAsync();

        Assert.Contains(ActionType.LoginFailed, actions);
        Assert.Contains(ActionType.AccountLocked, actions);
    }

    [Fact]
    public async Task LockedAccount_RejectsCorrectPassword_WithoutExtendingLockoutOrAuditing()
    {
        await using var db = await TestDatabase.CreateAsync();
        var hasher = TestSecurity.PasswordHasher();
        var user = NewUser(hasher.Hash(Password));
        var lockoutEnd = SystemClock.UtcNow.AddMinutes(5);
        user.LockoutEnd = lockoutEnd;
        db.Context.Users.Add(user);
        await db.Context.SaveChangesAsync();

        var handler = CreateHandler(db);

        var exception = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            handler.Handle(new LoginCommand(user.Email, Password), CancellationToken.None));

        // رسالة عامة: لا نكشف أن الحساب مقفل.
        Assert.Equal(ErrorCodes.InvalidCredentials, exception.Code);
        Assert.Equal(ErrorMessages.InvalidCredentials, exception.Message);

        db.Context.ChangeTracker.Clear();

        var saved = await db.Context.Users.SingleAsync(u => u.UserId == user.UserId);
        Assert.NotNull(saved.LockoutEnd);
        Assert.True(Math.Abs((saved.LockoutEnd!.Value - lockoutEnd).TotalMilliseconds) < 1);
        Assert.Equal(0, saved.FailedLoginCount);
        Assert.Equal(0, await db.Context.RefreshTokens.CountAsync());
        Assert.Equal(0, await db.Context.AuditLogs.CountAsync(a => a.EntityId == user.UserId));
    }

    [Fact]
    public async Task AfterLockoutExpires_CorrectPassword_Succeeds_AndClearsLockoutState()
    {
        await using var db = await TestDatabase.CreateAsync();
        var hasher = TestSecurity.PasswordHasher();
        var user = NewUser(hasher.Hash(Password));
        user.LockoutEnd = SystemClock.UtcNow.AddMinutes(-1);
        user.FailedLoginCount = 0;
        db.Context.Users.Add(user);
        await db.Context.SaveChangesAsync();

        var handler = CreateHandler(db);

        var result = await handler.Handle(new LoginCommand(user.Email, Password), CancellationToken.None);

        Assert.Equal(user.UserId, result.UserId);

        db.Context.ChangeTracker.Clear();
        var saved = await db.Context.Users.SingleAsync(u => u.UserId == user.UserId);
        Assert.Null(saved.LockoutEnd);
        Assert.Equal(0, saved.FailedLoginCount);
        Assert.NotNull(saved.LastLoginAt);
    }

    [Fact]
    public async Task AfterLockoutExpires_WrongPassword_StartsCounterFromOne_AndDoesNotRelock()
    {
        await using var db = await TestDatabase.CreateAsync();
        var hasher = TestSecurity.PasswordHasher();
        var user = NewUser(hasher.Hash(Password));
        var oldLockoutEnd = SystemClock.UtcNow.AddMinutes(-1);
        user.LockoutEnd = oldLockoutEnd;
        user.FailedLoginCount = 0;
        db.Context.Users.Add(user);
        await db.Context.SaveChangesAsync();

        var settings = new AuthLockoutSettings { MaxFailedAttempts = 3, LockoutMinutes = 10 };
        var handler = CreateHandler(db, settings: settings);

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            handler.Handle(new LoginCommand(user.Email, "Wrong-Password!"), CancellationToken.None));

        db.Context.ChangeTracker.Clear();
        var saved = await db.Context.Users.SingleAsync(u => u.UserId == user.UserId);
        Assert.Equal(1, saved.FailedLoginCount);
        Assert.NotNull(saved.LockoutEnd);
        Assert.True(saved.LockoutEnd!.Value < SystemClock.UtcNow);
        Assert.False(await db.Context.AuditLogs.AnyAsync(a => a.Action == ActionType.AccountLocked));
    }

    [Fact]
    public async Task InactiveUser_WithCorrectPassword_IsForbidden_AndNoTokensAreIssued()
    {
        await using var db = await TestDatabase.CreateAsync();
        var hasher = TestSecurity.PasswordHasher();
        var user = NewUser(hasher.Hash(Password));
        user.IsActive = false;
        db.Context.Users.Add(user);
        await db.Context.SaveChangesAsync();

        var handler = CreateHandler(db);

        var exception = await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            handler.Handle(new LoginCommand(user.Email, Password), CancellationToken.None));

        Assert.Equal(ErrorCodes.AccountInactive, exception.Code);
        Assert.Equal(0, await db.Context.RefreshTokens.CountAsync());
        Assert.False(await db.Context.AuditLogs.AnyAsync(a => a.Action == ActionType.LoginSucceeded));
    }

    [Fact]
    public async Task PhoneLogin_FindsUserThroughBlindIndex()
    {
        await using var db = await TestDatabase.CreateAsync();
        var hasher = TestSecurity.PasswordHasher();
        var user = NewUser(hasher.Hash(Password));
        db.Context.Users.Add(user);
        await db.Context.SaveChangesAsync();

        var normalized = PhoneNumberNormalizer.NormalizeOrThrow("01012345678");
        Assert.Equal("+201012345678", normalized);

        db.Context.UserPhones.Add(new UserPhone
        {
            UserId = user.UserId,
            EncryptedPhoneNumber = TestSecurity.Encryption().Encrypt(normalized),
            PhoneNumberHash = TestSecurity.BlindIndex().Compute(normalized),
            PhoneNumberLast4 = "5678",
            IsDefault = true
        });
        await db.Context.SaveChangesAsync();

        var handler = CreateHandler(db);

        var result = await handler.Handle(
            new LoginCommand("01012345678", Password),
            CancellationToken.None);

        Assert.Equal(user.UserId, result.UserId);
    }

    [Fact]
    public async Task LegacyPasswordHash_IsUpgradedAfterSuccessfulLogin()
    {
        await using var db = await TestDatabase.CreateAsync();
        var legacyHash = CreateLegacyHash(Password);
        var user = NewUser(legacyHash);
        db.Context.Users.Add(user);
        await db.Context.SaveChangesAsync();

        var hasher = TestSecurity.PasswordHasher();
        Assert.True(hasher.NeedsRehash(legacyHash));

        var handler = CreateHandler(db);
        var result = await handler.Handle(new LoginCommand(user.Email, Password), CancellationToken.None);

        Assert.Equal(user.UserId, result.UserId);

        db.Context.ChangeTracker.Clear();
        var saved = await db.Context.Users.SingleAsync(u => u.UserId == user.UserId);

        Assert.StartsWith("pbkdf2-sha256$600000$", saved.HashedPassword);
        Assert.NotEqual(legacyHash, saved.HashedPassword);
        Assert.False(hasher.NeedsRehash(saved.HashedPassword));
        Assert.True(hasher.Verify(Password, saved.HashedPassword));
    }

    [Fact]
    public async Task UnknownAccount_ReturnsInvalidCredentials_WithoutWritingAudit()
    {
        await using var db = await TestDatabase.CreateAsync();
        var handler = CreateHandler(db);

        var exception = await Assert.ThrowsAsync<UnauthorizedException>(async () =>
            await handler.Handle(new LoginCommand("nobody@example.com", Password), CancellationToken.None));

        Assert.Equal(ErrorCodes.InvalidCredentials, exception.Code);
        Assert.Equal(0, await db.Context.AuditLogs.CountAsync());
        Assert.Equal(0, await db.Context.RefreshTokens.CountAsync());
    }

    private static LoginCommandHandler CreateHandler(
        TestDatabase db,
        IAuditContext? auditContext = null,
        AuthLockoutSettings? settings = null,
        ITokenService? tokenService = null)
        => new(
            db.UnitOfWork,
            TestSecurity.BlindIndex(),
            TestSecurity.PasswordHasher(),
            tokenService ?? TestSecurity.TokenService(),
            auditContext ?? new TestAuditContext(),
            Options.Create(settings ?? new AuthLockoutSettings()),
            NullLogger<LoginCommandHandler>.Instance);

    private static string CreateLegacyHash(string password)
    {
        var salt = System.Security.Cryptography.RandomNumberGenerator.GetBytes(16);
        var hash = System.Security.Cryptography.Rfc2898DeriveBytes.Pbkdf2(
            password, salt, 10_000, System.Security.Cryptography.HashAlgorithmName.SHA256, 32);

        return $"{Convert.ToHexString(hash)}-{Convert.ToHexString(salt)}";
    }

    private static User NewUser(string hashedPassword) => new()
    {
        FirstName = "Test",
        LastName = "Customer",
        Email = $"user-{Guid.NewGuid():N}@example.com",
        HashedPassword = hashedPassword,
        Type = UserType.Customer,
        IsActive = true,
        CreatedAt = SystemClock.UtcNow
    };
}
