using System.ComponentModel.DataAnnotations;

namespace SanaeeCustomer.Models;

public enum OrderStatus
{
    Pending = 1,
    OfferAccepted = 2,
    InProgress = 3,
    Completed = 4,
    Cancelled = 5
}

public enum OfferStatus
{
    Pending = 1,
    Accepted = 2,
    Rejected = 3,
    Expired = 4,
    Cancelled = 5
}

public enum PaymentMethod
{
    Cash = 1,
    CreditCard = 2,
    Wallet = 3,
    Fawry = 4,
    VodafoneCash = 5
}

public enum PaymentStatus
{
    Pending = 1,
    Success = 2,
    Failed = 3,
    Refunded = 4,
    Disputed = 5
}

public enum MessageType
{
    Text = 1,
    Image = 2,
    VoiceNote = 3,
    Location = 4,
    Document = 5,
    Video = 6
}

public enum TransactionType
{
    Deposit = 1,
    Withdrawal = 2,
    OrderPayment = 3,
    OrderEarning = 4,
    PlatformCommission = 5,
    Refund = 6,
    AdminAdjustment = 7,
    ProviderPenalty = 8,
    OrderEarningReversal = 9,
    PlatformCommissionReversal = 10,
    TopUpReversal = 11,
    CashCollectedByProvider = 12
}

public enum AmendmentStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3
}

public enum AmendmentRequesterRole
{
    Customer = 1,
    Provider = 2,
    Admin = 3
}

public class CustomerProfile
{
    public int UserId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public float? AverageRating { get; set; }
    public int? TotalReviewCount { get; set; }
    public DateTime CreatedAt { get; set; }

    public string FullName => $"{FirstName} {LastName}".Trim();
}

public class CustomerSummary
{
    public int UserId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsDeleted { get; set; }
    public string FullName => $"{FirstName} {LastName}".Trim();
}

public class CategoryItem
{
    public int CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? IconUrl { get; set; }
    public bool IsActive { get; set; }
    public int? ParentCategoryId { get; set; }
}

public class AddressItem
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

    public string Display => string.Join(" - ", new[] { Title, Street, Region, City }.Where(x => !string.IsNullOrWhiteSpace(x)));
}

public class CustomerOrder
{
    public int OrderId { get; set; }
    public string? ProblemDescription { get; set; }
    public OrderStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int UserId { get; set; }
    public int CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int? AcceptedOfferId { get; set; }
    public int? ProviderId { get; set; }
}

public class CustomerOrderDetails
{
    public int OrderId { get; set; }
    public DateTime? VisitingTime { get; set; }
    public string? ProblemPhoto { get; set; }
    public string? ProblemDescription { get; set; }
    public OrderStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool IsClientReviewed { get; set; }
    public bool IsProviderReviewed { get; set; }
    public int UserId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int AddressId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public string Street { get; set; } = string.Empty;
    public int? AcceptedOfferId { get; set; }
    public int? ProviderId { get; set; }
    public decimal AgreedAmount { get; set; }

    public string AddressText => string.Join(" - ", new[] { Title, Street, Region, City }.Where(x => !string.IsNullOrWhiteSpace(x)));
}

public class OfferItem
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

    public string ProviderName => $"{FirstName} {LastName}".Trim();
    public decimal Total => LaborCost + (MaterialCost ?? 0m);
}

public class CancelReason
{
    public int ReasonId { get; set; }
    public string Text { get; set; } = string.Empty;
    public int ApplicableTo { get; set; }
    public bool IsActive { get; set; }
}

public class CreateOrderRequest
{
    [Required] public int CategoryId { get; set; }
    [Required] public int AddressId { get; set; }
    [Required, StringLength(1000, MinimumLength = 10)] public string ProblemDescription { get; set; } = string.Empty;
    public string? ProblemPhoto { get; set; }
    public DateTime? VisitingTime { get; set; } = DateTime.Today.AddDays(1).AddHours(10);
}

public class CreateAddressRequest
{
    [Required] public string Title { get; set; } = string.Empty;
    [Required] public string City { get; set; } = string.Empty;
    [Required] public string Region { get; set; } = string.Empty;
    [Required] public string Street { get; set; } = string.Empty;
    public string? BuildingNumber { get; set; }
    public string? ApartmentNumber { get; set; }
    public string? Notes { get; set; }
    public bool IsDefault { get; set; }
    public int UserId { get; set; }
}

public class WalletInfo
{
    public int WalletId { get; set; }
    public int UserId { get; set; }
    public decimal Balance { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int TransactionCount { get; set; }
}

public class WalletTransaction
{
    public int TransactionId { get; set; }
    public decimal Amount { get; set; }
    public TransactionType Type { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public int WalletId { get; set; }
    public int? OrderId { get; set; }
}

public class CreatePaymentRequest
{
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    public string Type { get; set; } = "OrderPayment";
    public int UserId { get; set; }
    public int? OrderId { get; set; }
    public string? IdempotencyKey { get; set; }
}

public class PaymentCreateResult
{
    public int Id { get; set; }
    public string? Message { get; set; }
}

public class CashPaymentCode
{
    public int PaymentId { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}

public class PaymentInfo
{
    public int PaymentId { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    public PaymentStatus Status { get; set; }
    public string Type { get; set; } = string.Empty;
    public int? OrderId { get; set; }
    public int UserId { get; set; }
    public DateTime? PaidAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? TransactionReference { get; set; }
}

public class OrderAmendmentInfo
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
}

public class MessageItem
{
    public int MessageId { get; set; }
    public int OrderId { get; set; }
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

public class ProviderAdminInfo
{
    public int UserId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public List<UserPhoneInfo> Phones { get; set; } = new();
    public float? AverageRating { get; set; }
    public int? TotalReviewCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsUserActive { get; set; }
    public bool IsUserDeleted { get; set; }
    public int ProviderId { get; set; }
    public string NationalNumber { get; set; } = string.Empty;
    public bool IsProviderAvailable { get; set; }
    public List<ProviderCategorySummary> Categories { get; set; } = new();

    public string FullName => $"{FirstName} {LastName}".Trim();

    public string? PrimaryPhone => Phones
        .OrderByDescending(p => p.IsDefault)
        .Select(p => p.PhoneNumber)
        .FirstOrDefault(p => !string.IsNullOrWhiteSpace(p));
}

public class UserPhoneInfo
{
    public int PhoneId { get; set; }
    public string? PhoneNumber { get; set; }
    public bool IsDefault { get; set; }
}

public class ProviderCategorySummary
{
    public int ProviderCategoryId { get; set; }
    public int YearsOfExperience { get; set; }
    public int CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? IconUrl { get; set; }
}

public class CreateReviewRequest
{
    public int ReviewerId { get; set; }
    public CreateReviewDto Dto { get; set; } = new();
}

public class CreateReviewDto
{
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public int RevieweeId { get; set; }
    public int OrderId { get; set; }
}
