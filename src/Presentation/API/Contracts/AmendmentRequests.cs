using Core.Domain.Enums;

namespace API.Contracts
{
    public sealed record RequestAmendmentRequest(
        decimal LaborCost,
        decimal? MaterialCost,
        string Reason,
        string? Photos,
        int RequestedByUserId,
        AmendmentRequesterRole RequestedByRole);

    public sealed record RespondAmendmentRequest(
        int ResponderUserId,
        string? Note);
}
