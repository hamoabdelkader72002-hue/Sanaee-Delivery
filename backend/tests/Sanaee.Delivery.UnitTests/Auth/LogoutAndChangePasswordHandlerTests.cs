using Core.Application.Common.Errors;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Settings;
using Core.Application.Features.Auth.Commands.ChangePassword;
using Core.Application.Features.Auth.Commands.Login;
using Core.Application.Features.Auth.Commands.Logout;
using Core.Application.Features.Auth.Commands.RefreshTokens;
using Core.Application.Resources;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Core.Domain.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Sanaee.Delivery.UnitTests.Infrastructure;

namespace Sanaee.Delivery.UnitTests.Auth;

public sealed class LogoutAndChangePasswordHandlerTests
{
    private const string Password = "Passw0rd!";
    private const string NewPassword = "NewPassw0rd!";

    [Fact]
    public async Task Logout_RevokesMatchingToken_AndWritesSingleAuditEntry()
    {
        await using var db = await TestDatabase.CreateAsync();
        var (user, login) = await RefreshTokensCommandHandlerTests.SeedAndLoginAsync(db);
        var tokenService = TestSecurity.TokenService();

        var handler = new LogoutCommandHandler(
            db.UnitOfWork,
            new TestAuditContext { IpAddress = "203.0.113.30", UserAgent = "LogoutTests/1.0" },
            tokenService,
            NullLogger<LogoutCommandHandler>.Instance);

        await handler.Handle(new LogoutCommand(login.RefreshToken), CancellationToken.None);

        db.Context.ChangeTracker.Clear();

        var row = await db.Context.RefreshTokens.SingleAsync(
            t => t.TokenHash == tokenService.HashRefreshToken(login.RefreshToken));
        Assert.NotNull(row.RevokedAt);

        var audit = await db.Context.AuditLogs.SingleAsync(
            a => a.EntityId == user.UserId && a.Action == ActionType.Logout);
        Assert.Equal("203.0.113.30", audit.IpAddress);
        Assert.Equal("LogoutTests/1.0", audit.UserAgent);
        Assert.True(audit.IsSelfAction);

        // تكرار تسجيل الخروج بنفس التوكن لا يغيّر شيئًا ولا يضيف سجلًا جديدًا.
        await handler.Handle(new LogoutCommand(login.RefreshToken), CancellationToken.None);

        db.Context.ChangeTracker.Clear();
        Assert.Equal(1, await db.Context.AuditLogs.CountAsync(
            a => a.EntityId == user.UserId && a.Action == ActionType.Logout));
    }

    [Fact]
    public async Task Logout_WithUnknownToken_IsNoOp()
    {
        await using var db = await TestDatabase.CreateAsync();
        var handler = new LogoutCommandHandler(
            db.UnitOfWork,
            new TestAuditContext(),
            TestSecurity.TokenService(),
            NullLogger<LogoutCommandHandler>.Instance);

        await handler.Handle(new LogoutCommand("1.somestamp.unknown"), CancellationToken.None);

        Assert.Equal(0, await db.Context.AuditLogs.CountAsync());
    }

    [Fact]
    public async Task ChangePassword_WithWrongOldPassword_ReturnsBadRequest()
    {
        await using var db = await TestDatabase.CreateAsync();
        var (user, _) = await RefreshTokensCommandHandlerTests.SeedAndLoginAsync(db);
        var handler = new ChangePasswordCommandHandler(
            db.UnitOfWork,
            TestSecurity.PasswordHasher(),
            new TestAuditContext(),
            NullLogger<ChangePasswordCommandHandler>.Instance);

        var exception = await Assert.ThrowsAsync<BadRequestException>(() =>
            handler.Handle(
                new ChangePasswordCommand(user.UserId, NewPassword, "Wrong-Old-Password!"),
                CancellationToken.None));

        Assert.Equal(ErrorMessages.WrongPassowrd, exception.Message);

        db.Context.ChangeTracker.Clear();
        var saved = await db.Context.Users.SingleAsync(u => u.UserId == user.UserId);
        Assert.False(TestSecurity.PasswordHasher().Verify(NewPassword, saved.HashedPassword));
    }

    [Fact]
    public async Task ChangePassword_RotatesStamp_RevokesAllTokens_AndWritesAudit()
    {
        await using var db = await TestDatabase.CreateAsync();
        var hasher = TestSecurity.PasswordHasher();
        var user = new User
        {
            FirstName = "Test",
            LastName = "Customer",
            Email = $"user-{Guid.NewGuid():N}@example.com",
            HashedPassword = hasher.Hash(Password),
            Type = UserType.Customer,
            IsActive = true,
            CreatedAt = SystemClock.UtcNow
        };
        db.Context.Users.Add(user);
        await db.Context.SaveChangesAsync();

        // جلستان نشطتان قبل تغيير كلمة المرور.
        var loginHandler = new LoginCommandHandler(
            db.UnitOfWork,
            TestSecurity.BlindIndex(),
            hasher,
            TestSecurity.TokenService(),
            new TestAuditContext(),
            Options.Create(new AuthLockoutSettings()),
            NullLogger<LoginCommandHandler>.Instance);
        await loginHandler.Handle(new LoginCommand(user.Email, Password), CancellationToken.None);
        await loginHandler.Handle(new LoginCommand(user.Email, Password), CancellationToken.None);
        db.Context.ChangeTracker.Clear();

        var before = await db.Context.Users.AsNoTracking().SingleAsync(u => u.UserId == user.UserId);
        var originalStamp = before.SecurityStamp;
        var originalHash = before.HashedPassword;

        var handler = new ChangePasswordCommandHandler(
            db.UnitOfWork,
            hasher,
            new TestAuditContext { IpAddress = "203.0.113.40", UserAgent = "ChangePasswordTests/1.0" },
            NullLogger<ChangePasswordCommandHandler>.Instance);

        await handler.Handle(
            new ChangePasswordCommand(user.UserId, NewPassword, Password),
            CancellationToken.None);

        db.Context.ChangeTracker.Clear();

        var saved = await db.Context.Users.SingleAsync(u => u.UserId == user.UserId);
        Assert.NotEqual(originalStamp, saved.SecurityStamp);
        Assert.NotEqual(originalHash, saved.HashedPassword);
        Assert.True(hasher.Verify(NewPassword, saved.HashedPassword));
        Assert.False(hasher.Verify(Password, saved.HashedPassword));

        var tokens = await db.Context.RefreshTokens.Where(t => t.UserId == user.UserId).ToListAsync();
        Assert.Equal(2, tokens.Count);
        Assert.All(tokens, token => Assert.NotNull(token.RevokedAt));

        var audit = await db.Context.AuditLogs.SingleAsync(
            a => a.EntityId == user.UserId && a.Action == ActionType.PasswordChanged);
        Assert.Equal("203.0.113.40", audit.IpAddress);
        Assert.Equal("ChangePasswordTests/1.0", audit.UserAgent);
        Assert.True(audit.IsSelfAction);
    }

    [Fact]
    public async Task ChangePassword_WithUnknownUser_ReturnsNotFound()
    {
        await using var db = await TestDatabase.CreateAsync();
        var handler = new ChangePasswordCommandHandler(
            db.UnitOfWork,
            TestSecurity.PasswordHasher(),
            new TestAuditContext(),
            NullLogger<ChangePasswordCommandHandler>.Instance);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(
                new ChangePasswordCommand(987654, NewPassword, Password),
                CancellationToken.None));
    }

    [Fact]
    public async Task RefreshToken_AfterPasswordChange_IsRejected()
    {
        await using var db = await TestDatabase.CreateAsync();
        var (user, login) = await RefreshTokensCommandHandlerTests.SeedAndLoginAsync(db);
        var hasher = TestSecurity.PasswordHasher();

        await new ChangePasswordCommandHandler(
                db.UnitOfWork,
                hasher,
                new TestAuditContext(),
                NullLogger<ChangePasswordCommandHandler>.Instance)
            .Handle(new ChangePasswordCommand(user.UserId, NewPassword, Password), CancellationToken.None);
        db.Context.ChangeTracker.Clear();

        var refreshHandler = new RefreshTokensCommandHandler(
            db.UnitOfWork,
            TestSecurity.TokenService(),
            new TestAuditContext(),
            NullLogger<RefreshTokensCommandHandler>.Instance);

        var exception = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            refreshHandler.Handle(new RefreshTokensCommand(login.RefreshToken), CancellationToken.None));

        // التوكن أُبطل ضمن تغيير كلمة المرور؛ إعادة تقديمه تُعامل كإعادة استخدام.
        Assert.Equal(ErrorCodes.RefreshTokenReused, exception.Code);
    }
}
