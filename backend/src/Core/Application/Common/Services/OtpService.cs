using Core.Domain.Time;
using System.Globalization;
using System.Security.Cryptography;
using Core.Application.Common.Contracts;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Models;
using Core.Application.Common.Utilities;
using Microsoft.Extensions.Caching.Memory;

namespace Core.Application.Common.Services
{
    /// <summary>
    /// إدارة رموز OTP: إنشاء آمن، إرسال فعلي، وتخزين مؤقت مرتبط بالهاتف والغرض.
    /// لا نخزّن الرمز ولا نرجع نجاحًا إلا بعد نجاح إرسال الـ SMS.
    /// </summary>
    public sealed class OtpService(ISmsSender smsSender, IMemoryCache cache) : IOtpService
    {
        private const int ExpiryMinutes = 10;
        private const int MaxVerificationAttempts = 5;

        // حماية من إغراق رقم معيّن بالرسائل (SMS bombing) وتكاليف الإرسال:
        // مهلة 60 ثانية بين كل إرسالين لنفس الرقم، وبحد أقصى 5 رموز خلال الساعة.
        private const int CooldownSeconds = 60;
        private const int MaxSendsPerHour = 5;
        private static readonly TimeSpan SendCooldown = TimeSpan.FromSeconds(CooldownSeconds);
        private static readonly TimeSpan HourlyWindow = TimeSpan.FromHours(1);

        public async Task SendAsync(
            string phoneNumber,
            OtpPurpose purpose,
            CancellationToken cts)
        {
            var normalizedPhone = NormalizePhone(phoneNumber);

            if (!PhoneNumberNormalizer.IsValid(normalizedPhone))
                throw new BadRequestException("رقم الهاتف مطلوب لإرسال رمز التحقق.");

            EnsureSendAllowed(normalizedPhone);

            var code = RandomNumberGenerator
                .GetInt32(100000, 1000000)
                .ToString(CultureInfo.InvariantCulture);

            var message =
                $"رمز التحقق الخاص بك في صناعي ديليفري هو {code}. " +
                $"صالح لمدة {ExpiryMinutes} دقائق. لا تشاركه مع أي شخص.";

            var sendResult = await smsSender.SendAsync(normalizedPhone, message, cts);

            if (!sendResult.IsSuccess)
            {
                throw new ExternalServiceException(
                    "تعذّر إرسال رمز التحقق عبر SMS. حاول مرة أخرى بعد قليل.");
            }

            var now = SystemClock.UtcNow;
            var challenge = new OtpChallenge(
                Code: code,
                Purpose: purpose,
                PhoneNumber: normalizedPhone,
                ExpiresAtUtc: now.AddMinutes(ExpiryMinutes),
                Attempts: 0);

            // لا يتم الحفظ إلا بعد نجاح الإرسال، حتى لا ينتج رمز صالح لم يصل للمستخدم.
            cache.Set(BuildKey(normalizedPhone, purpose), challenge, challenge.ExpiresAtUtc);

            // بعد نجاح الإرسال فقط: تفعيل مهلة إعادة الإرسال وتسجيل الإرسال في عدّاد الساعة.
            cache.Set(CooldownKey(normalizedPhone), true, SendCooldown);
            RegisterHourlySend(normalizedPhone, now);
        }

        private void EnsureSendAllowed(string normalizedPhone)
        {
            if (cache.TryGetValue(CooldownKey(normalizedPhone), out _))
            {
                throw new TooManyRequestsException(
                    "تم إرسال رمز حديثًا. انتظر دقيقة قبل طلب رمز جديد.");
            }

            var now = SystemClock.UtcNow;
            var sends = cache.Get<Queue<DateTime>>(QuotaKey(normalizedPhone));
            if (sends is null)
                return;

            lock (sends)
            {
                Prune(sends, now);
                if (sends.Count >= MaxSendsPerHour)
                {
                    throw new TooManyRequestsException(
                        "تم تجاوز الحد الأقصى لعدد رموز التحقق لهذا الرقم خلال ساعة. حاول لاحقًا.");
                }
            }
        }

        private void RegisterHourlySend(string normalizedPhone, DateTime now)
        {
            var quotaKey = QuotaKey(normalizedPhone);
            var sends = cache.Get<Queue<DateTime>>(quotaKey) ?? new Queue<DateTime>();

            lock (sends)
            {
                Prune(sends, now);
                sends.Enqueue(now);
            }

            cache.Set(quotaKey, sends, HourlyWindow);
        }

        private static void Prune(Queue<DateTime> sends, DateTime now)
        {
            while (sends.Count > 0 && now - sends.Peek() >= HourlyWindow)
                sends.Dequeue();
        }

        private static string CooldownKey(string phoneNumber) => $"OTP:cooldown:{phoneNumber}";
        private static string QuotaKey(string phoneNumber) => $"OTP:quota:{phoneNumber}";

        public void Verify(
            string phoneNumber,
            string code,
            OtpPurpose purpose)
        {
            var normalizedPhone = NormalizePhone(phoneNumber);
            var key = BuildKey(normalizedPhone, purpose);

            if (!cache.TryGetValue(key, out OtpChallenge? challenge) || challenge is null)
                throw new BadRequestException("رمز التحقق غير صالح أو انتهت صلاحيته.");

            if (challenge.ExpiresAtUtc <= SystemClock.UtcNow)
            {
                cache.Remove(key);
                throw new BadRequestException("انتهت صلاحية رمز التحقق. اطلب رمزًا جديدًا.");
            }

            if (!string.Equals(challenge.PhoneNumber, normalizedPhone, StringComparison.Ordinal) ||
                challenge.Purpose != purpose)
            {
                throw new BadRequestException("رمز التحقق غير صالح لهذا الطلب.");
            }

            if (!string.Equals(challenge.Code, code?.Trim(), StringComparison.Ordinal))
            {
                var attempts = challenge.Attempts + 1;

                if (attempts >= MaxVerificationAttempts)
                {
                    cache.Remove(key);
                    throw new BadRequestException(
                        "تم تجاوز الحد الأقصى لمحاولات التحقق. اطلب رمزًا جديدًا.");
                }

                cache.Set(
                    key,
                    challenge with { Attempts = attempts },
                    challenge.ExpiresAtUtc);

                throw new BadRequestException("رمز التحقق غير صحيح.");
            }
        }

        public void Consume(
            string phoneNumber,
            OtpPurpose purpose)
            => cache.Remove(BuildKey(NormalizePhone(phoneNumber), purpose));

        private static string BuildKey(string phoneNumber, OtpPurpose purpose)
            => $"OTP:{(int)purpose}:{phoneNumber}";

        private static string NormalizePhone(string? phoneNumber)
            => PhoneNumberNormalizer.Normalize(phoneNumber);

        private sealed record OtpChallenge(
            string Code,
            OtpPurpose Purpose,
            string PhoneNumber,
            DateTime ExpiresAtUtc,
            int Attempts);
    }
}
