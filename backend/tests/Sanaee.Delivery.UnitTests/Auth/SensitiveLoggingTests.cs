using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sanaee.Delivery.UnitTests.Contract;

namespace Sanaee.Delivery.UnitTests.Auth;

/// <summary>
/// لا يجب أن تظهر كلمة المرور أو الـ Refresh Tokens (الخام) في أي سجل تطبيق،
/// بما في ذلك سجل MediatR الذي كان يطبع محتوى الطلب بالكامل.
/// </summary>
public sealed class SensitiveLoggingTests
{
    [Fact]
    public async Task LoginAndRefresh_DoNotWritePasswordOrTokensToLogs()
    {
        const string password = "Sup3r-Secret-Pass!";
        var capture = new CapturingLoggerProvider();

        using var factory = new ApiWebApplicationFactory(builder =>
            builder.ConfigureServices(services => services.AddSingleton<ILoggerProvider>(capture)));
        var (_, email) = await AuthHttpTestHelpers.SeedCustomerAsync(factory, password);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new { emailOrPhone = email, password });
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        var refreshToken = await AuthHttpTestHelpers.ReadJsonPropertyAsync(loginResponse, "refreshToken");
        Assert.False(string.IsNullOrWhiteSpace(refreshToken));

        var refreshResponse = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken });
        Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);

        var rotatedRefreshToken = await AuthHttpTestHelpers.ReadJsonPropertyAsync(refreshResponse, "refreshToken");
        Assert.False(string.IsNullOrWhiteSpace(rotatedRefreshToken));

        var logs = capture.Snapshot();
        // نتأكد أن السجلات المُلتقطة فعلًا تحتوي سجل معالجة الأوامر (حتى لا يمر الاختبار بسبب عدم التقاط شيء).
        Assert.Contains(logs, entry => entry.Contains("LoginCommand", StringComparison.Ordinal));

        Assert.DoesNotContain(logs, entry => entry.Contains(password, StringComparison.Ordinal));
        Assert.DoesNotContain(logs, entry => entry.Contains(refreshToken!, StringComparison.Ordinal));
        Assert.DoesNotContain(logs, entry => entry.Contains(rotatedRefreshToken!, StringComparison.Ordinal));
    }

    private sealed class CapturingLoggerProvider : ILoggerProvider
    {
        private readonly ConcurrentQueue<string> _entries = new();

        public string[] Snapshot() => _entries.ToArray();

        public ILogger CreateLogger(string categoryName) => new CapturingLogger(_entries, categoryName);

        public void Dispose()
        {
        }

        private sealed class CapturingLogger(ConcurrentQueue<string> entries, string category) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                if (!IsEnabled(logLevel))
                    return;

                var message = formatter(state, exception);
                var properties = state is IEnumerable<KeyValuePair<string, object?>> pairs
                    ? string.Join(" | ", pairs.Select(pair => $"{pair.Key}={pair.Value}"))
                    : string.Empty;

                entries.Enqueue($"[{category}] {message} :: {properties}");
            }
        }
    }
}
