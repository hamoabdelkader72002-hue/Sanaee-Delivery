using System.Globalization;
using System.Resources;

namespace Core.Application.Resources
{
    /// <summary>
    /// النصوص الظاهرة للمستخدم غير المتعلقة بالأخطاء: رسائل النجاح والإشعارات.
    /// تُقرأ من UserMessages.resx، ويمكن إضافة ملفات ثقافة لاحقة دون تغيير كود الاستخدام.
    /// </summary>
    public static class UserMessages
    {
        private static readonly ResourceManager ResourceManager =
            new("Core.Application.Resources.UserMessages", typeof(UserMessages).Assembly);

        public static string Get(string key)
            => ResourceManager.GetString(key, CultureInfo.CurrentUICulture) ?? key;

        public static string Format(string key, params object?[] args)
            => string.Format(CultureInfo.CurrentCulture, Get(key), args);

        public static string CategoryCreated => Get("Success_CategoryCreated");
        public static string CancelationReasonCreated => Get("Success_CancelationReasonCreated");
        public static string AddressCreated => Get("Success_AddressCreated");
        public static string OfferCreated => Get("Success_OfferCreated");
        public static string MessageCreated => Get("Success_MessageCreated");
        public static string CustomerCreated => Get("Success_CustomerCreated");
        public static string ProviderCreated => Get("Success_ProviderCreated");
        public static string ReviewCreated => Get("Success_ReviewCreated");
        public static string ProviderStatusHistoryCreated => Get("Success_ProviderStatusHistoryCreated");
        public static string ProviderDocumentSent => Get("Success_ProviderDocumentSent");
        public static string WalletTransactionCreated => Get("Success_WalletTransactionCreated");
        public static string PaymentCreated => Get("Success_PaymentCreated");
        public static string OrderCreated => Get("Success_OrderCreated");
        public static string PhoneUpdated => Get("Success_PhoneUpdated");
        public static string ProviderCategoryCreated => Get("Success_ProviderCategoryCreated");
        public static string WalletCreated => Get("Success_WalletCreated");

        public static string NewMessageTitle => Get("Notification_NewMessageTitle");
        public static string VoiceNoteMessage => Get("Notification_VoiceNoteMessage");
        public static string OfferCreatedTitle => Get("Notification_OfferCreatedTitle");
        public static string OfferAcceptedTitle => Get("Notification_OfferAcceptedTitle");
        public static string OrderCancelledTitle => Get("Notification_OrderCancelledTitle");
        public static string ProviderCancellationTitle => Get("Notification_ProviderCancellationTitle");
        public static string InternalWalletReference => Get("Payment_InternalWalletReference");
        public static string InternalWalletSubscriptionReference => Get("Payment_InternalWalletSubscriptionReference");

        public static string OfferCreatedMessage(int orderId)
            => Format("Notification_OfferCreatedMessage", orderId);

        public static string OfferAcceptedMessage(int offerId)
            => Format("Notification_OfferAcceptedMessage", offerId);

        public static string OrderCancelledByAdminMessage(int orderId)
            => Format("Notification_OrderCancelledByAdminMessage", orderId);

        public static string OrderCancelledByCustomerMessage(int orderId)
            => Format("Notification_OrderCancelledByCustomerMessage", orderId);

        public static string ProviderCancellationMessage(int orderId)
            => Format("Notification_ProviderCancellationMessage", orderId);
    }
}
