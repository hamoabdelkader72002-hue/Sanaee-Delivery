using Core.Domain.Enums;

namespace API.Contracts
{
    public sealed record ConfirmCashRequest(string Code);

    public sealed record DisputePaymentRequest(string Reason);

    public sealed record ResolveDisputeRequest(bool Approve, string? Note);

    public sealed record ReissueCashCodeRequest(int UserId);

    public sealed record CreatePaymentComplaintRequest(int UserId, string Reason);

    public sealed record ResolvePaymentComplaintRequest(int AdminId, string? Note);
    public sealed record MarkPaymentAsSuccessRequest(int PaymentId,string TransactionReference);
    public sealed record MarkPaymentAsFailedRequest(int PaymentId);
    public sealed record RefundPaymentRequest(int PaymentId);
    public sealed record CreatePaymentRequest(decimal Amount, PaymentMethod Method, PaymentType Type, int? OrderId);
    public sealed record CreateComplaintRequest(string Reason);
}
