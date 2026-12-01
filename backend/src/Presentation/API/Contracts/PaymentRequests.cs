namespace API.Contracts
{
    public sealed record ConfirmCashRequest(string Code);

    public sealed record DisputePaymentRequest(int UserId, string Reason);

    public sealed record ResolveDisputeRequest(int AdminId, bool Approve, string? Note);

    public sealed record ReissueCashCodeRequest(int UserId);

    public sealed record CreatePaymentComplaintRequest(int UserId, string Reason);

    public sealed record ResolvePaymentComplaintRequest(int AdminId, string? Note);
}
