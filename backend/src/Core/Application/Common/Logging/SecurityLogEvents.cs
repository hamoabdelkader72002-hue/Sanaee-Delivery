using Microsoft.Extensions.Logging;

namespace Core.Application.Common.Logging
{
    public static class SecurityLogEvents
    {
        public static readonly EventId LoginSucceeded = new(1001, nameof(LoginSucceeded));
        public static readonly EventId LoginFailed = new(1002, nameof(LoginFailed));
        public static readonly EventId AccountLocked = new(1003, nameof(AccountLocked));
        public static readonly EventId RefreshTokenReused = new(1004, nameof(RefreshTokenReused));
        public static readonly EventId Logout = new(1005, nameof(Logout));
        public static readonly EventId PasswordChanged = new(1006, nameof(PasswordChanged));
    }
}
