using Core.Application.Common.Models;
using Core.Application.Features.Payments.Dtos;
using Core.Domain.Enums;
using MediatR;

namespace Core.Application.Features.Payments.Queries.GetPaymentComplaints
{
    public sealed record GetPaymentComplaintsQuery(
        int PageNumber = 1,
        int PageSize = 20,
        PaymentComplaintStatus? Status = null,
        string? SearchTerm = null) : IRequest<PagedResult<PaymentComplaintDto>>;
}