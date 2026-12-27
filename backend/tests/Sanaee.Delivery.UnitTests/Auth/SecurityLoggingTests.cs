using Core.Application.Common.Exceptions;
using Core.Application.Common.Logging;
using Core.Application.Common.Settings;
using Core.Application.Features.Auth.Commands.ChangePassword;
using Core.Application.Features.Auth.Commands.Login;
using Core.Application.Features.Auth.Commands.Logout;
using Core.Application.Features.Auth.Commands.RefreshTokens;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Core.Domain.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Sanaee.Delivery.UnitTests.Infrastructure;

namespace Sanaee.Delivery.UnitTests.Auth;

/// <summary>
/// يتحقق من أن معالجات Auth تُصدر EventIds الأمنية (1001..1006) بالمستوى الصحيح
/// دون تسريب كلمات المرور أو البريد أو التوكنات في نص الرسالة.
/// </summary>
public sealed class SecurityLoggingTests
{
    private const string Password = "Passw0rd!";

    [Fact]
    public async Task LoginSucceeded_EmitsEvent1001_WithoutSecrets()
    {
        await using var db = await TestDatabase.CreateAsync();
        var hasher = TestSecurity.PasswordHasher();
        var user = NewUser(hasher.Hash(Password));
        db.Context.Users.Add(user);
        await db.Context.SaveChangesAsync();

        var logger = new RecordingLogger<LoginCommandHandler>();
        var handler = new LoginCommandHandler(
            db.UnitOfWork,
            TestSecurity.BlindIndex(),
            hasher,
            TestSecurity.TokenService(),
            new TestAuditContext { IpAddress = "203.0.113.9" },
            Options.Create(new AuthLockoutSettings()),
            logger);

        var result = await handler.Handle(new LoginCommand(user.Email, Password), CancellationToken.None);

        var entry = Assert.Single(logger.Entries, e => e.EventId == SecurityLogEvents.LoginSucceeded.Id);
        Assert.Equal(LogLevel.Information, entry.Level);
        Assert.Contains(user.UserId.ToString(), entry.Message);
        Assert.DoesNotContain(Password, entry.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(result.RefreshToken, entry.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(user.Email, entry.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task LoginFailed_And_AccountLocked_EmitEvents1002_And_1003_WithoutSecrets()
    {
        await using var db = await TestDatabase.CreateAsync();
        var hasher = TestSecurity.PasswordHasher();
        var user = NewUser(hasher.Hash(Password));
        user.FailedLoginCount = 4; // المحاولة القادمة تصل للحد الافتراضي (5)
        db.Context.Users.Add(user);
        await db.Context.SaveChangesAsync();

        var logger = new RecordingLogger<LoginCommandHandler>();
        var handler = new LoginCommandHandler(
            db.UnitOfWork,
            TestSecurity.BlindIndex(),
            hasher,
            TestSecurity.TokenService(),
            new TestAuditContext { IpAddress = "203.0.113.9" },
            Options.Create(new AuthLockoutSettings()),
            logger);

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            handler.Handle(new LoginCommand(user.Email, "Wrong-Password!"), CancellationToken.None));

        var failed = Assert.Single(logger.Entries, e => e.EventId == SecurityLogEvents.LoginFailed.Id);
        Assert.Equal(LogLevel.Warning, failed.Level);

        var locked = Assert.Single(logger.Entries, e => e.EventId == SecurityLogEvents.AccountLocked.Id);
        Assert.Equal(LogLevel.Warning, locked.Level);

        Assert.All(logger.Entries, entry =>
        {
            Assert.DoesNotContain("Wrong-Password!", entry.Message, StringComparison.Ordinal);
            Assert.DoesNotContain(user.Email, entry.Message, StringComparison.OrdinalIgnoreCase);
        });
    }

    [Fact]
    public async Task RefreshTokenReuse_EmitsEvent1004_WithoutToken()
    {
        await using var db = await TestDatabase.CreateAsync();
        var (_, login) = await RefreshTokensCommandHandlerTests.SeedAndLoginAsync(db);
        var logger = new RecordingLogger<RefreshTokensCommandHandler>();
        var handler = new RefreshTokensCommandHandler(
            db.UnitOfWork,
            TestSecurity.TokenService(),
            new TestAuditContext { IpAddress = "203.0.113.11" },
            logger);

        await handler.Handle(new RefreshTokensCommand(login.RefreshToken), CancellationToken.None);
        db.Context.ChangeTracker.Clear();

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            handler.Handle(new RefreshTokensCommand(login.RefreshToken), CancellationToken.None));

        var entry = Assert.Single(logger.Entries, e => e.EventId == SecurityLogEvents.RefreshTokenReused.Id);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.DoesNotContain(login.RefreshToken, entry.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Logout_And_ChangePassword_EmitEvents1005_And_1006()
    {
        await using var db = await TestDatabase.CreateAsync();
        var (user, login) = await RefreshTokensCommandHandlerTests.SeedAndLoginAsync(db);

        var logoutLogger = new RecordingLogger<LogoutCommandHandler>();
        var logout = new LogoutCommandHandler(
            db.UnitOfWork,
            new TestAuditContext(),
            TestSecurity.TokenService(),
            logoutLogger);

        await logout.Handle(new LogoutCommand(login.RefreshToken), CancellationToken.None);

        var logoutEntry = Assert.Single(logoutLogger.Entries, e => e.EventId == SecurityLogEvents.Logout.Id);
        Assert.Equal(LogLevel.Information, logoutEntry.Level);

        var changeLogger = new RecordingLogger<ChangePasswordCommandHandler>();
        var change = new ChangePasswordCommandHandler(
            db.UnitOfWork,
            TestSecurity.PasswordHasher(),
            new TestAuditContext(),
            changeLogger);

        await change.Handle(
            new ChangePasswordCommand(user.UserId, "NewPassw0rd!", Password),
            CancellationToken.None);

        var changeEntry = Assert.Single(changeLogger.Entries, e => e.EventId == SecurityLogEvents.PasswordChanged.Id);
        Assert.Equal(LogLevel.Information, changeEntry.Level);
        Assert.DoesNotContain("NewPassw0rd!", changeEntry.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(Password, changeEntry.Message, StringComparison.Ordinal);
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

    private sealed class RecordingLogger<T> : ILogger<T>
    {
        public List<(LogLevel Level, int EventId, string Message)> Entries { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
            => Entries.Add((logLevel, eventId.Id, formatter(state, exception)));
    }
}
