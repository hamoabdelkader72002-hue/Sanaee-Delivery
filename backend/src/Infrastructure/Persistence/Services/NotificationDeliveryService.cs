using Core.Domain.Time;
using System.Net;
using System.Net.Mail;
using System.Text;
using System.Text.Json;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Contracts.Security;
using Core.Application.Common.Models;
using Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Persistence.Services
{
    /// <summary>
    /// ينفّذ الإشعار فعليًا عبر القناة المُهيّأة:
    /// Twilio (SMS) أو SMTP (بريد إلكتروني) أو Webhook (بوابة SMS/Push خارجية).
    /// عند تعذّر كل القنوات يُسجّل الرسالة محليًا حتى لا يضيع رمز التحقق.
    /// </summary>
    public class NotificationDeliveryService(
        IUnitOfWork unitOfWork,
        IConfiguration configuration,
        ILogger<NotificationDeliveryService> logger,
        IEncryptionService encryptionService,
        IHostEnvironment? environment = null)
    {
        private static readonly HttpClient HttpClient = new()
        {
            Timeout = TimeSpan.FromSeconds(20)
        };

        /// <summary>
        /// يحاول إرسال الإشعار. القيمة المرجعة false تعني فشلاً قابلاً لإعادة المحاولة،
        /// أما true فتعني نجاح الإرسال أو تسجيله في وضع Log فقط.
        /// </summary>
        public async Task<bool> DeliverAsync(NotificationMessage message, CancellationToken cts)
        {
            User? user;

            try
            {
                user = await unitOfWork.Repository<User>().GetQueryable()
                    .AsNoTracking()
                    .Include(u => u.Phones)
                    .FirstOrDefaultAsync(u => u.UserId == message.UserId, cts);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "تعذّر تحميل بيانات المستخدم {UserId} لإرسال الإشعار.", message.UserId);
                return false;
            }

            if (user is null)
            {
                logger.LogWarning("لا يوجد مستخدم بالمعرّف {UserId} لإرسال الإشعار إليه.", message.UserId);
                return false;
            }

            var phone = user.Phones
                .OrderByDescending(p => p.IsDefault)
                .Select(p => SafeDecrypt(p.EncryptedPhoneNumber))
                .FirstOrDefault(p => !string.IsNullOrWhiteSpace(p));

            var provider = (configuration["Notifications:Provider"] ?? "Log")
                .Trim()
                .ToLowerInvariant();

            var delivered = false;

            switch (provider)
            {
                case "twilio":
                    delivered = await TryTwilioAsync(phone, message, cts);
                    if (!delivered)
                        delivered = await TrySmtpAsync(user, message, cts);
                    break;

                case "smtp":
                    delivered = await TrySmtpAsync(user, message, cts);
                    break;

                case "webhook":
                    delivered = await TryWebhookAsync(user, phone, message, cts);
                    if (!delivered)
                        delivered = await TrySmtpAsync(user, message, cts);
                    break;

                default:
                    provider = "log";
                    break;
            }

            if (delivered)
            {
                logger.LogInformation("تم إرسال الإشعار إلى المستخدم {UserId} عبر {Provider}.",
                    message.UserId, provider);
                return true;
            }

            // في وضع التطوير/الاختبار لا توجد قناة خارجية. نعتبر التسجيل نجاحًا
            // حتى لا يعيد الـ Outbox المحاولة إلى ما لا نهاية، مع طباعة النص
            // (وقد يحتوي رمز التحقق) بحسب الإعداد.
            if (provider == "log")
            {
                var allowLogInProduction =
                    bool.TryParse(
                        configuration["Notifications:AllowLogProviderInProduction"],
                        out var allowLog) && allowLog;

                if (environment?.IsProduction() == true && !allowLogInProduction)
                {
                    logger.LogError(
                        "قناة الإشعارات غير مهيأة في الإنتاج (الوضع Log). تم رفض الإشعار للمستخدم {UserId} بدل اعتباره ناجحًا.",
                        message.UserId);

                    return false;
                }

                var logBody = !bool.TryParse(configuration["Notifications:LogMessageBody"], out var printBody)
                              || printBody;

                if (logBody)
                {
                    logger.LogWarning(
                        "تم تسجيل الإشعار (وضع Log) للمستخدم {UserId}. العنوان: {Title} — النص: {Message}",
                        message.UserId, message.Title, message.Message);
                }
                else
                {
                    logger.LogWarning(
                        "تم تسجيل الإشعار (وضع Log) للمستخدم {UserId}. العنوان: {Title}",
                        message.UserId, message.Title);
                }

                return true;
            }

            logger.LogWarning(
                "فشل إرسال الإشعار (القناة: {Provider}) إلى المستخدم {UserId}. العنوان: {Title}",
                provider, message.UserId, message.Title);

            return false;
        }

        private async Task<bool> TryTwilioAsync(
            string? phone,
            NotificationMessage message,
            CancellationToken cts)
        {
            var sid = configuration["Notifications:Twilio:AccountSid"];
            var token = configuration["Notifications:Twilio:AuthToken"];
            var from = configuration["Notifications:Twilio:FromNumber"];

            if (string.IsNullOrWhiteSpace(sid) ||
                string.IsNullOrWhiteSpace(token) ||
                string.IsNullOrWhiteSpace(from) ||
                string.IsNullOrWhiteSpace(phone))
            {
                logger.LogWarning(
                    "قناة Twilio غير مكتملة الإعداد أو لا يوجد رقم هاتف للمستخدم {UserId}.",
                    message.UserId);
                return false;
            }

            try
            {
                using var request = new HttpRequestMessage(
                    HttpMethod.Post,
                    $"https://api.twilio.com/2010-04-01/Accounts/{Uri.EscapeDataString(sid)}/Messages.json");

                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue(
                    "Basic",
                    Convert.ToBase64String(Encoding.UTF8.GetBytes($"{sid}:{token}")));

                request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["To"] = phone,
                    ["From"] = from,
                    ["Body"] = message.Message
                });

                using var response = await HttpClient.SendAsync(request, cts);
                if (response.IsSuccessStatusCode)
                    return true;

                var body = await response.Content.ReadAsStringAsync(cts);
                logger.LogWarning("فشل إرسال Twilio للمستخدم {UserId}: {Status} {Body}",
                    message.UserId, (int)response.StatusCode, body);
                return false;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "خطأ أثناء إرسال Twilio للمستخدم {UserId}.", message.UserId);
                return false;
            }
        }

        private async Task<bool> TrySmtpAsync(
            User user,
            NotificationMessage message,
            CancellationToken cts)
        {
            var host = configuration["Notifications:Smtp:Host"];
            var fromEmail = configuration["Notifications:Smtp:FromEmail"];

            if (string.IsNullOrWhiteSpace(host) ||
                string.IsNullOrWhiteSpace(fromEmail) ||
                string.IsNullOrWhiteSpace(user.Email))
            {
                logger.LogWarning(
                    "قناة البريد غير مكتملة الإعداد أو لا يوجد بريد للمستخدم {UserId}.",
                    message.UserId);
                return false;
            }

            var port = int.TryParse(configuration["Notifications:Smtp:Port"], out var parsedPort)
                ? parsedPort
                : 587;
            var enableSsl = !bool.TryParse(configuration["Notifications:Smtp:EnableSsl"], out var parsedSsl)
                            || parsedSsl;
            var userName = configuration["Notifications:Smtp:UserName"];
            var password = configuration["Notifications:Smtp:Password"];
            var fromName = configuration["Notifications:Smtp:FromName"] ?? "Sanaee Delivery";

            try
            {
                using var mail = new MailMessage
                {
                    From = new MailAddress(fromEmail, fromName),
                    Subject = message.Title,
                    Body = message.Message,
                    IsBodyHtml = false
                };
                mail.To.Add(user.Email);

                using var client = new SmtpClient(host, port)
                {
                    EnableSsl = enableSsl,
                    DeliveryMethod = SmtpDeliveryMethod.Network,
                    UseDefaultCredentials = string.IsNullOrWhiteSpace(userName)
                };

                if (!string.IsNullOrWhiteSpace(userName))
                    client.Credentials = new NetworkCredential(userName, password);

                await client.SendMailAsync(mail, cts);
                return true;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "فشل إرسال البريد إلى المستخدم {UserId}.", message.UserId);
                return false;
            }
        }

        private async Task<bool> TryWebhookAsync(
            User user,
            string? phone,
            NotificationMessage message,
            CancellationToken cts)
        {
            var url = configuration["Notifications:Webhook:Url"];
            if (string.IsNullOrWhiteSpace(url))
            {
                logger.LogWarning("قناة Webhook غير مُعدّة.");
                return false;
            }

            try
            {
                var payload = new
                {
                    channel = string.IsNullOrWhiteSpace(phone) ? "email" : "sms",
                    to = string.IsNullOrWhiteSpace(phone) ? user.Email : phone,
                    userId = user.UserId,
                    name = $"{user.FirstName} {user.LastName}".Trim(),
                    email = user.Email,
                    phone,
                    title = message.Title,
                    message = message.Message,
                    sentAt = SystemClock.UtcNow
                };

                using var request = new HttpRequestMessage(HttpMethod.Post, url)
                {
                    Content = new StringContent(
                        JsonSerializer.Serialize(payload),
                        Encoding.UTF8,
                        "application/json")
                };

                var apiKey = configuration["Notifications:Webhook:ApiKey"];
                if (!string.IsNullOrWhiteSpace(apiKey))
                {
                    request.Headers.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);
                }

                using var response = await HttpClient.SendAsync(request, cts);
                if (response.IsSuccessStatusCode)
                    return true;

                var body = await response.Content.ReadAsStringAsync(cts);
                logger.LogWarning("فشل Webhook للمستخدم {UserId}: {Status} {Body}",
                    message.UserId, (int)response.StatusCode, body);
                return false;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "خطأ أثناء إرسال Webhook للمستخدم {UserId}.", message.UserId);
                return false;
            }
        }

        private string? SafeDecrypt(string? encrypted)
        {
            if (string.IsNullOrWhiteSpace(encrypted)) return null;

            try { return encryptionService.Decrypt(encrypted); }
            catch { return null; }
        }
    }
}
