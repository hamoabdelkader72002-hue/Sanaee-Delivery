using Core.Application.Common.Contracts;
using Core.Application.Common.Errors;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Settings;
using Core.Application.Features.Auth.Commands.Login;
using Core.Application.Features.Auth.Commands.RefreshTokens;
using Core.Application.Features.Auth.Dtos;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Core.Domain.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Sanaee.Delivery.UnitTests.Infrastructure;

namespace Sanaee.Delivery.UnitTests.Auth;

public sealed class RefreshTokensCommandHandlerTests
{
    private const string Password = "Passw0rd!";

    [Fact]
    public async Task ValidToken_RotatesToken_RevokesOldOne_AndWritesAudit()
    {
        await using var db = await TestDatabase.CreateAsync();
        var (user, login) = await SeedAndLoginAsync(db);
        var tokenService = TestSecurity.TokenService();
        var handler = new RefreshTokensCommandHandler(
            db.UnitOfWork,
            tokenService,
            new TestAuditContext { IpAddress = "203.0.113.20", UserAgent = "RefreshTests/1.0" },
            NullLogger<RefreshTokensCommandHandler>.Instance);

        var refreshed = await handler.Handle(
            new RefreshTokensCommand(login.RefreshToken),
            CancellationToken.None);

        Assert.NotEqual(login.RefreshToken, refreshed.RefreshToken);
        Assert.NotEqual(login.AccessToken, refreshed.AccessToken);
        Assert.Equal(user.UserId, refreshed.UserId);
        Assert.False(string.IsNullOrWhiteSpace(refreshed.AccessToken));

        db.Context.ChangeTracker.Clear();

        var oldRow = await db.Context.RefreshTokens.SingleAsync(
            t => t.TokenHash == tokenService.HashRefreshToken(login.RefreshToken));
        var newRow = await db.Context.RefreshTokens.SingleAsync(
            t => t.TokenHash == tokenService.HashRefreshToken(refreshed.RefreshToken));

        Assert.NotNull(oldRow.RevokedAt);
        Assert.Equal(newRow.RefreshTokenId, oldRow.ReplacedByTokenId);
        Assert.Null(newRow.ReplacedByTokenId);
        Assert.Null(newRow.RevokedAt);
        Assert.Equal("RefreshTests/1.0", newRow.Description);
        Assert.Equal(2, await db.Context.RefreshTokens.CountAsync(t => t.UserId == user.UserId));

        var audit = await db.Context.AuditLogs.SingleAsync(
            a => a.EntityId == user.UserId && a.Action == ActionType.TokenRefreshed);
        Assert.Equal("203.0.113.20", audit.IpAddress);
        Assert.True(audit.IsSelfAction);
    }

    [Fact]
    public async Task ReusingRevokedToken_RevokesAllActiveTokens_RotatesSecurityStamp_AndAuditsReuse()
    {
        await using var db = await TestDatabase.CreateAsync();
        var (user, login) = await SeedAndLoginAsync(db);
        var tokenService = TestSecurity.TokenService();
        var handler = new RefreshTokensCommandHandler(
            db.UnitOfWork, tokenService, new TestAuditContext(), NullLogger<RefreshTokensCommandHandler>.Instance);

        var refreshed = await handler.Handle(
            new RefreshTokensCommand(login.RefreshToken),
            CancellationToken.None);

        db.Context.ChangeTracker.Clear();
        var originalStamp = (await db.Context.Users.SingleAsync(u => u.UserId == user.UserId)).SecurityStamp;

        // إعادة استخدام التوكن القديم (المُبطَل بالتدوير) ⇒ كشف إعادة الاستخدام.
        var exception = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            handler.Handle(new RefreshTokensCommand(login.RefreshToken), CancellationToken.None));

        Assert.Equal(ErrorCodes.RefreshTokenReused, exception.Code);

        db.Context.ChangeTracker.Clear();

        var rows = await db.Context.RefreshTokens.Where(t => t.UserId == user.UserId).ToListAsync();
        Assert.Equal(2, rows.Count);
        Assert.All(rows, row => Assert.NotNull(row.RevokedAt));

        var savedUser = await db.Context.Users.SingleAsync(u => u.UserId == user.UserId);
        Assert.NotEqual(originalStamp, savedUser.SecurityStamp);

        Assert.True(await db.Context.AuditLogs.AnyAsync(
            a => a.EntityId == user.UserId && a.Action == ActionType.RefreshTokenReused));

        // التوكن الجديد أُبطل أيضًا ضمن إبطال كل الجلسات، فأي محاولة به تُرفض.
        db.Context.ChangeTracker.Clear();
        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            handler.Handle(new RefreshTokensCommand(refreshed.RefreshToken), CancellationToken.None));
    }

    [Fact]
    public async Task ExpiredToken_ReturnsRefreshTokenExpiredCode()
    {
        await using var db = await TestDatabase.CreateAsync();
        var (user, login) = await SeedAndLoginAsync(db);
        var tokenService = TestSecurity.TokenService();

        var hash = tokenService.HashRefreshToken(login.RefreshToken);
        var row = await db.Context.RefreshTokens.SingleAsync(t => t.TokenHash == hash);
        row.ExpiredAt = SystemClock.UtcNow.AddMinutes(-1);
        await db.Context.SaveChangesAsync();
        db.Context.ChangeTracker.Clear();

        var handler = new RefreshTokensCommandHandler(
            db.UnitOfWork, tokenService, new TestAuditContext(), NullLogger<RefreshTokensCommandHandler>.Instance);

        var exception = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            handler.Handle(new RefreshTokensCommand(login.RefreshToken), CancellationToken.None));

        Assert.Equal(ErrorCodes.RefreshTokenExpired, exception.Code);
        Assert.Equal(user.UserId, row.UserId);
    }

    [Theory]
    [InlineData("not-a-token")]
    [InlineData("1.somestamp.randomvalue")]
    [InlineData("999.somestamp.randomvalue")]
    public async Task MalformedOrUnknownToken_ReturnsRefreshTokenInvalidCode(string token)
    {
        await using var db = await TestDatabase.CreateAsync();
        var handler = new RefreshTokensCommandHandler(
            db.UnitOfWork,
            TestSecurity.TokenService(),
            new TestAuditContext(),
            NullLogger<RefreshTokensCommandHandler>.Instance);

        var exception = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            handler.Handle(new RefreshTokensCommand(token), CancellationToken.None));

        Assert.Equal(ErrorCodes.RefreshTokenInvalid, exception.Code);
    }

    [Fact]
    public async Task ChangedSecurityStamp_InvalidatesExistingRefreshToken()
    {
        await using var db = await TestDatabase.CreateAsync();
        var (user, login) = await SeedAndLoginAsync(db);
        var tokenService = TestSecurity.TokenService();

        var tracked = await db.Context.Users.SingleAsync(u => u.UserId == user.UserId);
        tracked.SecurityStamp = Guid.NewGuid().ToString("N");
        await db.Context.SaveChangesAsync();
        db.Context.ChangeTracker.Clear();

        var handler = new RefreshTokensCommandHandler(
            db.UnitOfWork, tokenService, new TestAuditContext(), NullLogger<RefreshTokensCommandHandler>.Instance);

        var exception = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            handler.Handle(new RefreshTokensCommand(login.RefreshToken), CancellationToken.None));

        Assert.Equal(ErrorCodes.RefreshTokenInvalid, exception.Code);
    }

    [Fact]
    public async Task InactiveUser_CannotRefreshToken()
    {
        await using var db = await TestDatabase.CreateAsync();
        var (user, login) = await SeedAndLoginAsync(db);
        var tokenService = TestSecurity.TokenService();

        var tracked = await db.Context.Users.SingleAsync(u => u.UserId == user.UserId);
        tracked.IsActive = false;
        await db.Context.SaveChangesAsync();
        db.Context.ChangeTracker.Clear();

        var handler = new RefreshTokensCommandHandler(
            db.UnitOfWork, tokenService, new TestAuditContext(), NullLogger<RefreshTokensCommandHandler>.Instance);

        var exception = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            handler.Handle(new RefreshTokensCommand(login.RefreshToken), CancellationToken.None));

        Assert.Equal(ErrorCodes.RefreshTokenInvalid, exception.Code);
    }

    [Fact]
    public async Task TokenStoredForAnotherUserThanPayload_IsRejected()
    {
        await using var db = await TestDatabase.CreateAsync();
        var (user, _) = await SeedAndLoginAsync(db);
        var tokenService = TestSecurity.TokenService();

        var other = NewUser();
        db.Context.Users.Add(other);
        await db.Context.SaveChangesAsync();

        // توكن يحمل معرّف مستخدم آخر، لكن صفّه مخزَّن باسم المستخدم الأول.
        var forgedPlain = $"{other.UserId}.{other.SecurityStamp}.{Guid.NewGuid():N}";
        var now = SystemClock.UtcNow;
        db.Context.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.UserId,
            TokenHash = tokenService.HashRefreshToken(forgedPlain),
            CreatedAt = now,
            ExpiredAt = now.AddDays(1)
        });
        await db.Context.SaveChangesAsync();
        db.Context.ChangeTracker.Clear();

        var handler = new RefreshTokensCommandHandler(
            db.UnitOfWork, tokenService, new TestAuditContext(), NullLogger<RefreshTokensCommandHandler>.Instance);

        var exception = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            handler.Handle(new RefreshTokensCommand(forgedPlain), CancellationToken.None));

        Assert.Equal(ErrorCodes.RefreshTokenInvalid, exception.Code);
    }

    internal static async Task<(User User, AuthResultDto Login)> SeedAndLoginAsync(TestDatabase db)
    {
        var hasher = TestSecurity.PasswordHasher();
        var user = NewUser();
        user.HashedPassword = hasher.Hash(Password);
        db.Context.Users.Add(user);
        await db.Context.SaveChangesAsync();

        var loginHandler = new LoginCommandHandler(
            db.UnitOfWork,
            TestSecurity.BlindIndex(),
            hasher,
            TestSecurity.TokenService(),
            new TestAuditContext(),
            Options.Create(new AuthLockoutSettings()),
            NullLogger<LoginCommandHandler>.Instance);

        var login = await loginHandler.Handle(new LoginCommand(user.Email, Password), CancellationToken.None);
        db.Context.ChangeTracker.Clear();

        return (user, login);
    }

    private static User NewUser() => new()
    {
        FirstName = "Test",
        LastName = "Customer",
        Email = $"user-{Guid.NewGuid():N}@example.com",
        HashedPassword = "not-used",
        Type = UserType.Customer,
        IsActive = true,
        CreatedAt = SystemClock.UtcNow
    };
}
