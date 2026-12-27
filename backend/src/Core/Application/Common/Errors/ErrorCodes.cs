namespace Core.Application.Common.Errors
{
    /// <summary>
    /// أكواد أخطاء ثابتة للعميل. لا تتغيّر بتغيّر صياغة الرسالة أو لغتها.
    /// </summary>
    public static class ErrorCodes
    {
        public const string BadRequest = "BAD_REQUEST";
        public const string ValidationFailed = "VALIDATION_FAILED";
        public const string NotFound = "NOT_FOUND";
        public const string Conflict = "CONFLICT";
        public const string Forbidden = "FORBIDDEN";
        public const string AccountInactive = "AUTH_ACCOUNT_INACTIVE";

        public const string DomainError = "DOMAIN_ERROR";
        public const string ExternalServiceUnavailable = "EXTERNAL_SERVICE_UNAVAILABLE";
        public const string InternalServerError = "INTERNAL_SERVER_ERROR";
        public const string DatabaseError = "DATABASE_ERROR";
        public const string ConcurrencyConflict = "CONCURRENCY_CONFLICT";
        public const string UniqueConstraint = "UNIQUE_CONSTRAINT";
        public const string InvalidOperation = "INVALID_OPERATION";
        public const string Unhandled = "UNHANDLED_ERROR";

        public const string PhoneAlreadyExists = "AUTH_PHONE_ALREADY_EXISTS";
        public const string EmailAlreadyExists = "AUTH_EMAIL_ALREADY_EXISTS";
        public const string PhoneOrEmailAlreadyExists = "AUTH_PHONE_OR_EMAIL_ALREADY_EXISTS";
        public const string ProviderRegistrationDataConflict = "AUTH_PROVIDER_REGISTRATION_CONFLICT";

        public const string CategoryNameAlreadyExists = "CATEGORY_NAME_ALREADY_EXISTS";

        public const string OrderUserNotFound = "ORDER_USER_NOT_FOUND";
        public const string OrderCustomerOnly = "ORDER_CUSTOMER_ONLY";
        public const string OrderCategoryNotFound = "ORDER_CATEGORY_NOT_FOUND";
        public const string OrderCategoryInactive = "ORDER_CATEGORY_INACTIVE";
        public const string OrderAddressNotFound = "ORDER_ADDRESS_NOT_FOUND";
        public const string OrderAddressNotOwned = "ORDER_ADDRESS_NOT_OWNED";
        public const string OrderVisitingTimeInvalid = "ORDER_VISITING_TIME_INVALID";

        public const string WalletAlreadyExists = "WALLET_ALREADY_EXISTS";
        public const string WalletOperationConflict = "WALLET_OPERATION_CONFLICT";

        public const string InvalidCredentials = "AUTH_INVALID_CREDENTIALS";
        public const string RefreshTokenInvalid = "AUTH_REFRESH_TOKEN_INVALID";
        public const string RefreshTokenExpired = "AUTH_REFRESH_TOKEN_EXPIRED";
        public const string RefreshTokenReused = "AUTH_REFRESH_TOKEN_REUSED";

        public const string RateLimited = "RATE_LIMITED";
    }
}
