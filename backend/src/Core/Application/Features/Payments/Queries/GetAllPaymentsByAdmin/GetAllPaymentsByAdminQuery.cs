using Core.Application.Common.Models;
using Core.Application.Features.Payments.Dtos;
using Core.Domain.Enums;
using MediatR;

namespace Core.Application.Features.Payments.Queries.GetAllPaymentsByAdmin
{
    public sealed record GetAllPaymentsByAdminQuery
        (
            int PageNumber = 1,
            int PageSize = 10,
            PaymentType? Type = null,
            PaymentStatus? Status = null,
            DateTime? FromDate = null,
            DateTime? ToDate = null
        ) : IRequest<PagedResult<GetPaymentDto>>;
}
