using Core.Application.Common.Exceptions;

namespace Core.Application.Common.Utilities
{
    /// <summary>
    /// توحيد أرقام الهواتف بصيغة E.164. الدولة الافتراضية هي مصر (+20)
    /// عندما يُرسل الرقم بصيغة محلية مثل 01xxxxxxxxx.
    /// </summary>
    public static class PhoneNumberNormalizer
    {
        private const string DefaultCountryCode = "+20";

        public static string Normalize(string? phoneNumber)
        {
            if (string.IsNullOrWhiteSpace(phoneNumber))
                return string.Empty;

            var compact = new string(phoneNumber
                .Where(c => char.IsDigit(c) || c == '+')
                .ToArray());

            if (compact.Length == 0)
                return string.Empty;

            if (compact.StartsWith('+'))
            {
                var digits = new string(compact.Skip(1).Where(char.IsDigit).ToArray());
                return digits.Length == 0 ? string.Empty : $"+{digits}";
            }

            if (compact.StartsWith("00", StringComparison.Ordinal))
            {
                var digits = new string(compact[2..].Where(char.IsDigit).ToArray());
                return digits.Length == 0 ? string.Empty : $"+{digits}";
            }

            if (compact.StartsWith("20", StringComparison.Ordinal) &&
                compact.Length == 12)
                return $"+{compact}";

            if (compact.StartsWith('0') && compact.Length == 11)
                return $"{DefaultCountryCode}{compact[1..]}";

            if (compact.StartsWith('1') && compact.Length == 10)
                return $"{DefaultCountryCode}{compact}";

            return compact;
        }

        public static bool IsValid(string? phoneNumber)
        {
            var normalized = Normalize(phoneNumber);

            return normalized.Length is >= 8 and <= 16 &&
                   normalized.StartsWith('+') &&
                   normalized[1] != '0' &&
                   normalized.Skip(1).All(char.IsDigit);
        }

        public static string NormalizeOrThrow(string? phoneNumber, string? errorMessage = null)
        {
            var normalized = Normalize(phoneNumber);

            if (!IsValid(normalized))
                throw new BadRequestException(
                    errorMessage ?? "رقم الهاتف غير صالح. استخدم صيغة دولية مثل +201012345678.");

            return normalized;
        }
    }
}
