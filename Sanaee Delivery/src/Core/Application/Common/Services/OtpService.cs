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

        public async Task SendAsync(
            string phoneNumber,
            OtpPurpose purpose,
            CancellationToken cts)
        {
            var normalizedPhone = NormalizePhone(phoneNumber);

            if (!PhoneNumberNormalizer.IsValid(normalizedPhone))
                throw new BadRequestException("رقم الهاتف مطلوب لإرسال رمز التحقق.");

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

            var challenge = new OtpChallenge(
                Code: code,
                Purpose: purpose,
                PhoneNumber: normalizedPhone,
                ExpiresAtUtc: SystemClock.UtcNow.AddMinutes(ExpiryMinutes),
                Attempts: 0);

            // لا يتم الحفظ إلا بعد نجاح الإرسال، حتى لا ينتج رمز صالح لم يصل للمستخدم.
            cache.Set(BuildKey(normalizedPhone, purpose), challenge, challenge.ExpiresAtUtc);
        }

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
