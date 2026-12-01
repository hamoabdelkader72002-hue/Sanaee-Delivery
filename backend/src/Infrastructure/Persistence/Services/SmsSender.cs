using Core.Domain.Time;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Core.Application.Common.Contracts;
using Core.Application.Common.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Persistence.Services
{
    /// <summary>
    /// إرسال SMS فعلي عبر Twilio أو Webhook. تُعاد المحاولة عند فشل الشبكة
    /// أو رد المزوّد، ولا يُرجع نجاح إلا بعد رد ناجح.
    /// </summary>
    public sealed class SmsSender(
        IConfiguration configuration,
        ILogger<SmsSender> logger) : ISmsSender
    {
        private const int MaxAttempts = 3;
        private static readonly TimeSpan HttpClientTimeout = TimeSpan.FromSeconds(20);

        private static readonly HttpClient HttpClient = new()
        {
            Timeout = HttpClientTimeout
        };

        public async Task<SmsSendResult> SendAsync(
            string phoneNumber,
            string message,
            CancellationToken cts)
        {
            var provider = (configuration["Notifications:Provider"] ?? "Log")
                .Trim()
                .ToLowerInvariant();

            return provider switch
            {
                "twilio" => await SendTwilioWithRetryAsync(phoneNumber, message, cts),
                "webhook" => await SendWebhookWithRetryAsync(phoneNumber, message, cts),
                "log" when IsLoggingFallbackAllowed() => LogToConsole(phoneNumber, message),
                _ => new SmsSendResult(
                    false,
                    $"مزوّد SMS غير مهيأ بشكل صحيح (Notifications:Provider = {provider}).")
            };
        }

        private async Task<SmsSendResult> SendTwilioWithRetryAsync(
            string phoneNumber,
            string message,
            CancellationToken cts)
        {
            var sid = configuration["Notifications:Twilio:AccountSid"];
            var token = configuration["Notifications:Twilio:AuthToken"];
            var from = configuration["Notifications:Twilio:FromNumber"];

            if (string.IsNullOrWhiteSpace(sid) ||
                string.IsNullOrWhiteSpace(token) ||
                string.IsNullOrWhiteSpace(from))
            {
                return new SmsSendResult(false, "إعدادات Twilio غير مكتملة.");
            }

            var to = EnsureE164(phoneNumber);

            for (var attempt = 1; attempt <= MaxAttempts; attempt++)
            {
                try
                {
                    using var request = new HttpRequestMessage(
                        HttpMethod.Post,
                        $"https://api.twilio.com/2010-04-01/Accounts/{Uri.EscapeDataString(sid)}/Messages.json");

                    request.Headers.Authorization = new AuthenticationHeaderValue(
                        "Basic",
                        Convert.ToBase64String(Encoding.UTF8.GetBytes($"{sid}:{token}")));

                    request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
                    {
                        ["To"] = to,
                        ["From"] = from,
                        ["Body"] = message
                    });

                    using var response = await HttpClient.SendAsync(request, cts);

                    if (response.IsSuccessStatusCode)
                        return new SmsSendResult(true);

                    var body = await response.Content.ReadAsStringAsync(cts);

                    logger.LogWarning(
                        "فشل إرسال SMS عبر Twilio (محاولة {Attempt}/{MaxAttempts}) للرقم {Phone}: {Status} {Body}",
                        attempt,
                        MaxAttempts,
                        MaskPhone(phoneNumber),
                        (int)response.StatusCode,
                        Truncate(body, 300));
                }
                catch (OperationCanceledException) when (cts.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    logger.LogWarning(
                        ex,
                        "خطأ شبكة أثناء إرسال SMS عبر Twilio (محاولة {Attempt}/{MaxAttempts}) للرقم {Phone}.",
                        attempt,
                        MaxAttempts,
                        MaskPhone(phoneNumber));
                }

                if (attempt < MaxAttempts)
                    await Task.Delay(TimeSpan.FromMilliseconds(300 * attempt), cts);
            }

            return new SmsSendResult(false, "فشل إرسال SMS عبر Twilio بعد عدة محاولات.");
        }

        private async Task<SmsSendResult> SendWebhookWithRetryAsync(
            string phoneNumber,
            string message,
            CancellationToken cts)
        {
            var url = configuration["Notifications:Webhook:Url"];

            if (string.IsNullOrWhiteSpace(url))
                return new SmsSendResult(false, "إعدادات Webhook الخاصة بـ SMS غير مكتملة.");

            var apiKey = configuration["Notifications:Webhook:ApiKey"];

            for (var attempt = 1; attempt <= MaxAttempts; attempt++)
            {
                try
                {
                    var payload = new
                    {
                        channel = "sms",
                        to = EnsureE164(phoneNumber),
                        title = "رمز تحقق",
                        message,
                        sentAt = SystemClock.UtcNow
                    };

                    using var request = new HttpRequestMessage(HttpMethod.Post, url)
                    {
                        Content = new StringContent(
                            JsonSerializer.Serialize(payload),
                            Encoding.UTF8,
                            "application/json")
                    };

                    if (!string.IsNullOrWhiteSpace(apiKey))
                        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

                    using var response = await HttpClient.SendAsync(request, cts);

                    if (response.IsSuccessStatusCode)
                        return new SmsSendResult(true);

                    var body = await response.Content.ReadAsStringAsync(cts);

                    logger.LogWarning(
                        "فشل إرسال SMS عبر Webhook (محاولة {Attempt}/{MaxAttempts}) للرقم {Phone}: {Status} {Body}",
                        attempt,
                        MaxAttempts,
                        MaskPhone(phoneNumber),
                        (int)response.StatusCode,
                        Truncate(body, 300));
                }
                catch (OperationCanceledException) when (cts.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    logger.LogWarning(
                        ex,
                        "خطأ شبكة أثناء إرسال SMS عبر Webhook (محاولة {Attempt}/{MaxAttempts}) للرقم {Phone}.",
                        attempt,
                        MaxAttempts,
                        MaskPhone(phoneNumber));
                }

                if (attempt < MaxAttempts)
                    await Task.Delay(TimeSpan.FromMilliseconds(300 * attempt), cts);
            }

            return new SmsSendResult(false, "فشل إرسال SMS عبر Webhook بعد عدة محاولات.");
        }

        private SmsSendResult LogToConsole(string phoneNumber, string message)
        {
            // وضع تطوير صريح فقط. لا يعمل إلا إذا تم تفعيله من الإعدادات.
            logger.LogWarning(
                "وضع تسجيل OTP للتطوير مفعّل. لم يتم إرسال SMS فعليًا إلى {Phone}. النص: {Message}",
                MaskPhone(phoneNumber),
                message);

            return new SmsSendResult(true);
        }

        private bool IsLoggingFallbackAllowed()
            => bool.TryParse(
                   configuration["Notifications:Otp:AllowLoggingFallback"],
                   out var allowed) &&
               allowed;

        private static string EnsureE164(string phoneNumber)
        {
            var trimmed = phoneNumber.Trim();
            return trimmed.StartsWith('+') ? trimmed : $"+{trimmed}";
        }

        private static string MaskPhone(string phoneNumber)
        {
            var trimmed = phoneNumber.Trim();
            return trimmed.Length <= 4
                ? "****"
                : $"{new string('*', trimmed.Length - 4)}{trimmed[^4..]}";
        }

        private static string Truncate(string value, int maxLength)
            => value.Length <= maxLength
                ? value
                : value[..maxLength];
    }
}
