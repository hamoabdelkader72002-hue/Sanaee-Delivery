using SanaeeUI.Client.Models;

namespace SanaeeUI.Client.Services;

public enum DataMode
{
    Demo,
    Live
}

// Single façade the UI depends on. Two implementations exist:
//  - DemoDataService : in-memory dataset (works with no backend running)
//  - SanaeeApiClient : real HTTP calls against the Sanaee-Delivery API
public interface ISanaeeDataService
{
    DataMode Mode { get; }
    string? LastError { get; }

    Task<DashboardStats> GetDashboardStatsAsync();

    Task<IReadOnlyList<OrderListItem>> GetOrdersAsync();
    Task<OrderListItem?> GetOrderAsync(int id);
    Task<IReadOnlyList<OfferListItem>> GetOffersAsync();
    Task<IReadOnlyList<ProviderListItem>> GetProvidersAsync();
    Task<IReadOnlyList<CustomerListItem>> GetCustomersAsync();
    Task<IReadOnlyList<CategoryListItem>> GetCategoriesAsync();
    Task<IReadOnlyList<CancelReasonListItem>> GetCancelReasonsAsync();
    Task<IReadOnlyList<ProviderDocumentListItem>> GetDocumentsAsync();
    Task<IReadOnlyList<WalletListItem>> GetWalletsAsync();
    Task<IReadOnlyList<WalletTransactionListItem>> GetTransactionsAsync();
    Task<IReadOnlyList<PaymentListItem>> GetPaymentsAsync();
    Task<IReadOnlyList<ReviewListItem>> GetReviewsAsync();
    Task<IReadOnlyList<AddressListItem>> GetAddressesAsync();
    Task<IReadOnlyList<MessageListItem>> GetMessagesAsync();
    Task<IReadOnlyList<PhoneListItem>> GetPhonesAsync();
    Task<IReadOnlyList<ProviderCategoryListItem>> GetProviderCategoriesAsync();
    Task<IReadOnlyList<ApplicationHistoryListItem>> GetApplicationHistoriesAsync();
    Task<IReadOnlyList<ProviderStatusHistoryListItem>> GetProviderStatusHistoriesAsync();
    Task<IReadOnlyList<OrderStatusHistoryListItem>> GetOrderStatusHistoriesAsync();
    Task<IReadOnlyList<AuditLogListItem>> GetAuditLogsAsync();

    Task<CreateOrderRequest?> CreateOrderAsync(CreateOrderRequest request);
    Task<CreateOfferRequest?> CreateOfferAsync(CreateOfferRequest request);

    Task AcceptOfferAsync(int offerId);
    Task RejectOfferAsync(int offerId);
    Task CancelOfferAsync(int offerId, string reason);
    Task CancelOrderAsync(int orderId, int reasonId, string? notes, UserType actor);

    Task<CashPaymentCode?> GetCashCodeAsync(int paymentId, int userId);
    Task<CashPaymentCode?> ReissueCashCodeAsync(int paymentId, int userId);
    Task<bool> ConfirmCashAsync(int paymentId, string code);
    Task<bool> DisputePaymentAsync(int paymentId, int userId, string? reason);
    Task<bool> ResolvePaymentDisputeAsync(int paymentId, bool approve, string? note);
    Task<FinancialReconciliation?> GetReconciliationAsync(DateTime? fromDate = null, DateTime? toDate = null);
    Task<IReadOnlyList<OrderAmendmentListItem>> GetOrderAmendmentsAsync(int orderId);
    Task<bool> RequestOrderAmendmentAsync(int orderId, decimal laborCost, decimal? materialCost, string reason, string? photos, int requestedByUserId, AmendmentRequesterRole role);
    Task<bool> RespondOrderAmendmentAsync(int amendmentId, int responderUserId, bool approve, string? note);

    Task<bool> MarkPaymentSuccessAsync(int paymentId, string transactionReference);
    Task<bool> MarkPaymentFailedAsync(int paymentId);
    Task<bool> RefundPaymentAsync(int paymentId);
    Task StartOrderAsync(int orderId);
    Task CompleteOrderAsync(int orderId);
    Task ApproveDocumentAsync(int documentId);
    Task RejectDocumentAsync(int documentId, string reason);
    Task SetProviderAvailabilityAsync(int providerId, bool available);
}
