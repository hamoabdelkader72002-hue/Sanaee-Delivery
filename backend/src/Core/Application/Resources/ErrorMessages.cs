using System.Globalization;
using System.Resources;

namespace Core.Application.Resources
{
    /// <summary>
    /// رسائل الخطأ العربية الموحّدة. تُقرأ من ErrorMessages.resx، ويمكن إضافة
    /// ملفات ثقافة لاحقة (مثل ErrorMessages.en.resx) دون تغيير كود الاستخدام.
    /// </summary>
    public static class ErrorMessages
    {
        private static readonly ResourceManager ResourceManager =
            new("Core.Application.Resources.ErrorMessages", typeof(ErrorMessages).Assembly);

        public static string Get(string key)
            => ResourceManager.GetString(key, CultureInfo.CurrentUICulture) ?? key;

        public static string Format(string key, params object?[] args)
            => string.Format(CultureInfo.CurrentCulture, Get(key), args);

        public static string NotFound => Get("Common_NotFound");
        public static string BadRequest => Get("Common_BadRequest");
        public static string Conflict => Get("Common_Conflict");
        public static string Forbidden => Get("Common_Forbidden");
        public static string ValidationFailed => Get("Common_ValidationFailed");
        public static string DomainError => Get("Common_DomainError");
        public static string ExternalServiceUnavailable => Get("Common_ExternalServiceUnavailable");
        public static string DatabaseError => Get("Common_DatabaseError");
        public static string ConcurrencyConflict => Get("Common_ConcurrencyConflict");
        public static string UniqueConstraint => Get("Common_UniqueConstraint");
        public static string InvalidOperation => Get("Common_InvalidOperation");
        public static string InternalServerError => Get("Common_InternalServerError");

        public static string ForbiddenAccountInactive => Get("Forbidden_AccountInactive");
        public static string PhoneAlreadyExists => Get("Conflict_PhoneAlreadyExists");
        public static string EmailAlreadyExists => Get("Conflict_EmailAlreadyExists");
        public static string PhoneOrEmailAlreadyExists => Get("Conflict_PhoneOrEmailAlreadyExists");
        public static string ProviderRegistrationData => Get("Conflict_ProviderRegistrationData");
        public static string CategoryNameAlreadyExists => Get("Conflict_CategoryNameAlreadyExists");

        public static string OrderUserNotFound => Get("Order_UserNotFound");
        public static string OrderCustomerOnly => Get("Order_CustomerOnly");
        public static string OrderCategoryNotFound => Get("Order_CategoryNotFound");
        public static string OrderCategoryInactive => Get("Order_CategoryInactive");
        public static string OrderAddressNotFound => Get("Order_AddressNotFound");
        public static string OrderAddressNotOwned => Get("Order_AddressNotOwned");
        public static string OrderVisitingTimeFuture => Get("Order_VisitingTimeFuture");
        public static string OrderStatusCreatedByCustomer => Get("Order_StatusCreatedByCustomer");
        public static string OrderNoMessagesToRead => Get("Order_NoMessagesToRead");
        public static string OrderNoAcceptedOffer => Get("Order_NoAcceptedOffer");

        public static string WalletAlreadyExists => Get("Wallet_AlreadyExists");
        public static string WalletOperationConflict => Get("Wallet_OperationConflict");

        public static string WrongPassowrd => Get("User_WrongPasswordEntered");

        public static string InvalidCredentials => Get("Auth_InvalidCredentials");
        public static string RefreshTokenInvalid => Get("Auth_RefreshTokenInvalid");
        public static string RefreshTokenExpired => Get("Auth_RefreshTokenExpired");
    }
}
