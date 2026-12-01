using Core.Application.Features.Payments.Dtos;
using MediatR;

namespace Core.Application.Features.Payments.Queries.GetFinancialReconciliation
{
    public sealed record GetFinancialReconciliationQuery(
        DateTime? FromDate = null,
        DateTime? ToDate = null) : IRequest<FinancialReconciliationDto>;
}
