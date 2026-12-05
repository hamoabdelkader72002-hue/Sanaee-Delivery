namespace SanaeeAdmin.Models;

// ===== مغلّف الصفحات =====
// معظم نقاط القوائم تُرجع { items, pageNumber, pageSize, totalCount, ... }
public class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
    public bool HasPreviousPage { get; set; }
    public bool HasNextPage { get; set; }
}

// ===== الطلبات =====
public class OrderDto
{
    public int OrderId { get; set; }
    public OrderStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool IsClientReviewed { get; set; }
    public bool IsProviderReviewed { get; set; }
    public int UserId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;      // اسم الفئة
    public int AddressId { get; set; }
    public string Title { get; set; } = string.Empty;      // لقب العنوان
    public string City { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public int? AcceptedOfferId { get; set; }
    public int? ProviderId { get; set; }

    /// <summary>قيمة الاتفاق النهائية بعد اعتماد العرض/التعديلات.</summary>
    public decimal AgreedAmount { get; set; }

    // حقول التفاصيل (تأتي من /api/Orders/{id})
    public DateTime? VisitingTime { get; set; }
    public string? ProblemPhoto { get; set; }
    public string? ProblemDescription { get; set; }
    public string Street { get; set; } = string.Empty;

    public string CustomerName => $"{FirstName} {LastName}".Trim();
    public string AddressText => string.Join("، ", new[] { Title, Region, City }.Where(s => !string.IsNullOrWhiteSpace(s)));
}

// ===== المحادثات =====
public class MessageDto
{
    public string? Content { get; set; }
    public MessageType Type { get; set; }
    public string? AttachmentUrl { get; set; }
    public DateTime SentAt { get; set; }
    public DateTime? ReadAt { get; set; }
    public int? DurationInSeconds { get; set; }
    public bool IsSystemMessage { get; set; }
    public int SenderId { get; set; }
    public int RecipientId { get; set; }
}

// ===== العروض =====
public class OfferDto
{
    public int OfferId { get; set; }
    public DateTime ArrivalTime { get; set; }
    public decimal LaborCost { get; set; }
    public decimal? MaterialCost { get; set; }
    public OfferStatus Status { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public int ProviderId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public int OrderId { get; set; }
    public decimal Total => LaborCost + (MaterialCost ?? 0);
    public string ProviderName => $"{FirstName} {LastName}".Trim();
}

// تفاصيل العرض الكاملة (من /api/Offers/{offerId})
public class OfferDetailsDto
{
    public DateTime ArrivalTime { get; set; }
    public decimal LaborCost { get; set; }
    public decimal? MaterialCost { get; set; }
    public string? Notes { get; set; }
    public OfferStatus Status { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public int ProviderId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public float? AverageRating { get; set; }
    public int? TotalReviewCount { get; set; }

    public int OrderId { get; set; }

    public decimal Total => LaborCost + (MaterialCost ?? 0);
    public string ProviderName => $"{FirstName} {LastName}".Trim();
}

// ===== المزوّدون =====
public class ProviderDto
{
    public int? ProviderId { get; set; }
    public string? NationalNumber { get; set; }
    public bool? IsAvailable { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Name => $"{FirstName} {LastName}".Trim();
}

// تفاصيل المزوّد للإدارة (من /api/Providers/admin/{id})
public class ProviderAdminDto
{
    // بيانات المستخدم
    public int UserId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public float? AverageRating { get; set; }
    public int? TotalReviewCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool IsUserActive { get; set; }

    // بيانات المزوّد
    public int ProviderId { get; set; }
    public string NationalNumber { get; set; } = string.Empty;
    public bool IsProviderAvailable { get; set; }
    public List<ProviderCategoryDto> Categories { get; set; } = new();

    public string Name => $"{FirstName} {LastName}".Trim();
}

public class ProviderCategoryDto
{
    public int ProviderCategoryId { get; set; }
    public int YearsOfExperience { get; set; }
    public int CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? IconUrl { get; set; }
}

// عنصر قائمة المزوّدين (من /api/Providers) — بيانات العرض الأساسية
public class ProviderListItemDto
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public float? AverageRating { get; set; }
    public int? TotalReviewCount { get; set; }
    public bool IsUserActive { get; set; }

    public int ProviderId { get; set; }
    public string NationalNumberLast4 { get; set; } = string.Empty;
    public bool IsProviderAvailable { get; set; }

    /// <summary>الرقم القومي مقنّعًا للعرض في القائمة (بدون فك تشفير).</summary>
    public string MaskedNationalNumber =>
        string.IsNullOrEmpty(NationalNumberLast4) ? "—" : $"********{NationalNumberLast4}";

    /// <summary>موثّق = 3 مستندات على الأقل وكلها مقبولة (يحسبها الـ API).</summary>
    public bool Verified { get; set; }

    public List<ProviderCategoryDto> Categories { get; set; } = new();

    public string FullName => $"{FirstName} {LastName}".Trim();

    public string Name => $"{FirstName} {LastName}".Trim();
}

// سجل تغيّر حالة المزوّد (من /api/ProviderStatusHistories/{providerId})
public class ProviderStatusHistoryDto
{
    public int HistoryId { get; set; }
    public ProviderStatus Status { get; set; }
    public string? Notes { get; set; }
    public DateTime ChangedAt { get; set; }
    public int ChangedBy { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public int ProviderId { get; set; }

    public string AdminName => $"{FirstName} {LastName}".Trim();
}

// سجل مراجعة طلب انضمام المزوّد (من /api/ApplicationHistories/{providerId})
public class ApplicationHistoryDto
{
    public int HistoryId { get; set; }
    public ApplicationStatus Status { get; set; }
    public string? Notes { get; set; }
    public DateTime ChangedAt { get; set; }
    public int ChangedBy { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public int ProviderId { get; set; }

    public string AdminName => $"{FirstName} {LastName}".Trim();
}

// ملخّص مستندات المزوّد لحساب «التوثيق» في قائمة المزوّدين
public record ProviderDocumentsSummary(
    List<ProviderDocumentDto> Approved, bool ApprovedOk,
    List<ProviderDocumentDto> NotApproved, bool NotApprovedOk)
{
    /// <summary>نجحت قراءة القائمتين (لم تفشل أي قراءة).</summary>
    public bool Ok => ApprovedOk && NotApprovedOk;

    /// <summary>إجمالي مستندات المزوّد = المقبولة + غير المقبولة.</summary>
    public int Total => Approved.Count + NotApproved.Count;

    /// <summary>نفس قاعدة Provider.IsVerified في الخلفية: 3 مستندات على الأقل وكلها مقبولة.</summary>
    public bool IsVerified => Ok && Total >= 3 && NotApproved.Count == 0;
}

// مستندات المزوّد (من /api/ProviderDocuments?id={providerId})
public class ProviderDocumentDto
{
    public int DocumentId { get; set; }
    public DocumentType Type { get; set; }
    public DocumentStatus Status { get; set; }
    public string? DocumentUrl { get; set; }
    public int ProviderId { get; set; }

    // التصنيف المرتبط بتصريح العمل، أو null للمستندات الأساسية
    public int? CategoryId { get; set; }
    public string? CategoryName { get; set; }

    // من راجع/غيّر حالة المستند
    public int ChangedBy { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;

    public string AdminName => $"{FirstName} {LastName}".Trim();
}

// ===== العملاء / المستخدمون =====
public class UserDto
{
    public int UserId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public float? AverageRating { get; set; }
    public int? TotalReviewCount { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public bool IsActive { get; set; }
    public string Name => $"{FirstName} {LastName}".Trim();
}

// ===== الفئات =====
public class CategoryDto
{
    public int CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? IconUrl { get; set; }
    public bool IsActive { get; set; }
    public int? ParentCategoryId { get; set; }
    public string? ParentCategoryName { get; set; }

    // يصلان فقط من نقطة الإدارة /api/Categories/admin
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
}

// ===== المحافظ =====
public class WalletDto
{
    public int WalletId { get; set; }
    public decimal Balance { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool IsActive { get; set; }

    public int UserId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int TransactionCount { get; set; }

    public string OwnerName => $"{FirstName} {LastName}".Trim();
}

public class WalletTransactionDto
{
    public int TransactionId { get; set; }
    public decimal Amount { get; set; }
    public TransactionType Type { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public int WalletId { get; set; }
    public int? OrderId { get; set; }
}

/// <summary>نتيجة نافذة تعديل رصيد المحفظة (إيداع/خصم).</summary>
public sealed record WalletAdjustmentInput(decimal Amount, string? Note);

// ===== المدفوعات =====
public class PaymentDto
{
    public int PaymentId { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    public PaymentStatus Status { get; set; }
    public PaymentType Type { get; set; }
    public string? TransactionReference { get; set; }
    public DateTime? PaidAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public int UserId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public int? OrderId { get; set; }
    public string User => $"{FirstName} {LastName}".Trim();

    // ===== التحصيل النقدي =====
    public DateTime? CashOtpExpiresAt { get; set; }
    public int CashOtpAttempts { get; set; }

    // ===== التسوية المالية =====
    public DateTime? SettledAt { get; set; }

    // ===== الاسترداد =====
    public DateTime? RefundedAt { get; set; }
    public string? ExternalPaymentId { get; set; }
    public string? ExternalRefundId { get; set; }

    // ===== النزاعات =====
    public DateTime? DisputedAt { get; set; }
    public string? DisputeReason { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public string? ResolutionNote { get; set; }

    public bool IsOrderPayment => Type == PaymentType.OrderPayment;
    public bool IsCashOrderPayment => Method == PaymentMethod.Cash && Type == PaymentType.OrderPayment;
    public bool HasPendingCashCode => IsCashOrderPayment && Status == PaymentStatus.Pending;

    /// <summary>عمولة المنصة (10%) — تُحسب فقط لدفعات الطلبات.</summary>
    public decimal Commission => IsOrderPayment
        ? Math.Round(Amount * 0.10m, 2, MidpointRounding.AwayFromZero)
        : 0m;

    /// <summary>صافي مستحق المزوّد بعد العمولة.</summary>
    public decimal ProviderShare => IsOrderPayment ? Amount - Commission : 0m;
}

// ===== تعديلات اتفاق الطلب =====
public class OrderAmendmentDto
{
    public int AmendmentId { get; set; }
    public int OrderId { get; set; }
    public decimal OldAmount { get; set; }
    public decimal NewAmount { get; set; }
    public decimal LaborCost { get; set; }
    public decimal? MaterialCost { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? Photos { get; set; }
    public AmendmentStatus Status { get; set; }
    public AmendmentRequesterRole RequestedByRole { get; set; }
    public int RequestedByUserId { get; set; }
    public string RequestedByName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? RespondedAt { get; set; }
    public int? RespondedByUserId { get; set; }
    public string? RespondedByName { get; set; }
    public string? ResponseNote { get; set; }

    public decimal Difference => NewAmount - OldAmount;
}

// ===== الهواتف =====
public class CashPaymentCodeDto
{
    public int PaymentId { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}

public class FinancialReconciliationDto
{
    public DateTime GeneratedAt { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }

    public int TotalPayments { get; set; }
    public decimal TotalPaymentAmount { get; set; }
    public int PendingPayments { get; set; }
    public decimal PendingPaymentAmount { get; set; }
    public int SuccessfulPayments { get; set; }
    public decimal SuccessfulPaymentAmount { get; set; }
    public int FailedPayments { get; set; }
    public decimal FailedPaymentAmount { get; set; }
    public int RefundedPayments { get; set; }
    public decimal RefundedPaymentAmount { get; set; }
    public int DisputedPayments { get; set; }
    public decimal DisputedPaymentAmount { get; set; }
    public int UnsettledSuccessfulPayments { get; set; }
    public decimal UnsettledSuccessfulAmount { get; set; }

    public decimal WalletDeposits { get; set; }
    public decimal WalletWithdrawals { get; set; }
    public decimal WalletRefunds { get; set; }
    public decimal WalletOrderPayments { get; set; }
    public decimal GrossProviderEarnings { get; set; }
    public decimal ProviderEarningsReversed { get; set; }
    public decimal CashCollectedByProvider { get; set; }
    public decimal PlatformCommission { get; set; }
    public decimal PlatformCommissionReversed { get; set; }
    public decimal NetProviderEarnings { get; set; }
    public decimal AdminAdjustments { get; set; }
    public decimal ProviderPenalties { get; set; }

    public int TotalWallets { get; set; }
    public decimal TotalWalletBalance { get; set; }
    public int NegativeProviderWallets { get; set; }
    public decimal NegativeProviderBalance { get; set; }
    public string NegativeBalancePolicy { get; set; } = string.Empty;
}

public class UserPhoneDto
{
    public int PhoneId { get; set; }
    public string? PhoneNumber { get; set; }
}

// ===== العناوين =====
public class AddressDto
{
    public int AddressId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public string Street { get; set; } = string.Empty;
    public string? BuildingNumber { get; set; }
    public string? ApartmentNumber { get; set; }
    public string? Notes { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public bool IsDefault { get; set; }
    public int UserId { get; set; }

    public string FullText => string.Join("، ", new[] { Title, Street, Region, City }
        .Where(s => !string.IsNullOrWhiteSpace(s)));
}

// ===== أسباب الإلغاء =====
public class CancelationReasonDto
{
    public int ReasonId { get; set; }
    public string Text { get; set; } = string.Empty;
    public UserType ApplicableTo { get; set; }
    public bool IsActive { get; set; }
}

// ===== التقييمات =====
public class AdminReviewDto
{
    public int ReviewId { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool IsEdited { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    public int ReviewerId { get; set; }
    public string ReviewerFirstName { get; set; } = string.Empty;
    public string ReviewerLastName { get; set; } = string.Empty;
    public string ReviewerEmail { get; set; } = string.Empty;
    public UserType ReviewerType { get; set; }

    public int RevieweeId { get; set; }
    public string RevieweeFirstName { get; set; } = string.Empty;
    public string RevieweeLastName { get; set; } = string.Empty;
    public string RevieweeEmail { get; set; } = string.Empty;
    public UserType RevieweeType { get; set; }

    public int OrderId { get; set; }
    public OrderStatus OrderStatus { get; set; }
    public decimal OrderAgreedAmount { get; set; }

    public int CustomerId { get; set; }
    public string CustomerFirstName { get; set; } = string.Empty;
    public string CustomerLastName { get; set; } = string.Empty;

    public int? ProviderId { get; set; }
    public int? ProviderUserId { get; set; }
    public string? ProviderFirstName { get; set; }
    public string? ProviderLastName { get; set; }

    public bool IsClientReviewed { get; set; }
    public bool IsProviderReviewed { get; set; }

    public string Direction { get; set; } = "Unknown";

    public string ReviewerName => $"{ReviewerFirstName} {ReviewerLastName}".Trim();
    public string RevieweeName => $"{RevieweeFirstName} {RevieweeLastName}".Trim();
    public string CustomerName => $"{CustomerFirstName} {CustomerLastName}".Trim();
    public string ProviderName => $"{ProviderFirstName} {ProviderLastName}".Trim();
    public bool IsLowRating => Rating <= 2;
}

// ===== سجل التدقيق =====
public class AuditLogDto
{
    public int LogId { get; set; }
    public string EntityName { get; set; } = string.Empty;
    public int EntityId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; }

    public int PerformedById { get; set; }
    public string? PerformedByFirstName { get; set; }
    public string? PerformedByLastName { get; set; }
    public string? PerformedByEmail { get; set; }
    public UserType? PerformedByType { get; set; }
    public bool PerformedByIsActive { get; set; }
    public bool PerformedByIsDeleted { get; set; }

    public bool IsSelfAction { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }

    public string PerformedByName
    {
        get
        {
            var name = $"{PerformedByFirstName} {PerformedByLastName}".Trim();
            return string.IsNullOrWhiteSpace(name) ? $"مستخدم #{PerformedById}" : name;
        }
    }
}

public class AuditLogSummaryDto
{
    public int TotalCount { get; set; }
    public int AdminActions { get; set; }
    public int SelfActions { get; set; }
    public int Last24Hours { get; set; }
    public int DistinctEntities { get; set; }
}

public class AuditLogPageDto
{
    public IReadOnlyList<AuditLogDto> Items { get; set; } = Array.Empty<AuditLogDto>();
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
    public bool HasPreviousPage { get; set; }
    public bool HasNextPage { get; set; }
    public AuditLogSummaryDto Summary { get; set; } = new();
}

// ===== بيانات لوحة المعلومات (تُحسب في العميل) =====
public class DashboardData
{
    public int TotalOrders { get; set; }
    public int OpenOrders { get; set; }
    public int InProgressOrders { get; set; }
    public int CompletedOrders { get; set; }
    public int CancelledOrders { get; set; }
    public int TotalProviders { get; set; }
    public int OnlineProviders { get; set; }
    public int TotalCustomers { get; set; }
    public decimal WalletLiability { get; set; }
    public decimal CollectedPayments { get; set; }
    public double AverageRating { get; set; }

    public Dictionary<OrderStatus, int> OrdersByStatus { get; set; } = new();
    public List<(string Category, int Count)> OrdersByCategory { get; set; } = new();
    public List<OrderDto> RecentOrders { get; set; } = new();
}

public class PaymentComplaintDto
{
    public int ComplaintId { get; set; }
    public int PaymentId { get; set; }
    public int? OrderId { get; set; }
    public decimal PaymentAmount { get; set; }
    public int UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public PaymentComplaintStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public int? ResolvedByUserId { get; set; }
    public string? ResolvedByName { get; set; }
    public string? ResolutionNote { get; set; }
}

