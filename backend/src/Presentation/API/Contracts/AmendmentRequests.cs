using Core.Domain.Enums;

namespace API.Contracts
{
    public sealed record RequestAmendmentRequest(
        decimal LaborCost,
        decimal? MaterialCost,
        string Reason,
        string? Photos,
        AmendmentRequesterRole RequestedByRole);

    public sealed record RespondAmendmentRequest(
        string? Note);
}
