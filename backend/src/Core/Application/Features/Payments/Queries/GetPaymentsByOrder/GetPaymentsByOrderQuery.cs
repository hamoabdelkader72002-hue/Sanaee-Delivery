using Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Features.Payments.Dtos;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Payments.Queries.GetPaymentsByOrder
{
    public sealed record GetPaymentsByOrderQuery(int OrderId) : IRequest<IReadOnlyList<GetPaymentDto>>;

    public sealed class GetPaymentsByOrderQueryHandler(
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser) : IRequestHandler<GetPaymentsByOrderQuery, IReadOnlyList<GetPaymentDto>>
    {
        public async Task<IReadOnlyList<GetPaymentDto>> Handle(GetPaymentsByOrderQuery request, CancellationToken cts)
        {
            var userId = currentUser.GetRequiredUserId();
            var isAdmin = currentUser.IsInRole(nameof(UserType.Admin));

            var order = await unitOfWork.Repository<Order>()
                .GetQueryableAsNoTracking()
                .Where(o => o.Id == request.OrderId)
                .Select(o => new
                {
                    o.UserId,
                    ProviderUserId = o.Offer != null ? (int?)o.Offer.Provider.UserId : null
                })
                .FirstOrDefaultAsync(cts);

            if (order is null)
                throw new NotFoundException(nameof(Order), request.OrderId);

            if (!isAdmin && order.UserId != userId && order.ProviderUserId != userId)
                throw new NotFoundException(nameof(Order), request.OrderId);

            return await unitOfWork.Repository<Payment>()
                .GetQueryableAsNoTracking()
                .IgnoreQueryFilters()
                .Where(p => p.OrderId == request.OrderId)
                .OrderByDescending(p => p.CreatedAt)
                .ThenByDescending(p => p.PaymentId)
                .Select(c => new GetPaymentDto
                {
                    PaymentId = c.PaymentId,
                    Amount = c.Amount,
                    Method = c.Method,
                    Type = c.Type,
                    Status = c.Status,
                    TransactionReference = c.TransactionReference,
                    PaidAt = c.PaidAt,
                    CreatedAt = c.CreatedAt,
                    UserId = c.UserId,
                    FirstName = c.User.FirstName,
                    LastName = c.User.LastName,
                    OrderId = c.OrderId,
                    CashOtpExpiresAt = c.CashOtpExpiresAt,
                    CashOtpAttempts = c.CashOtpAttempts,
                    ExternalPaymentId = c.ExternalPaymentId,
                    ExternalRefundId = c.ExternalRefundId,
                    SettledAt = c.SettledAt,
                    RefundedAt = c.RefundedAt,
                    DisputedAt = c.DisputedAt,
                    DisputeReason = c.DisputeReason,
                    ResolvedAt = c.ResolvedAt,
                    ResolutionNote = c.ResolutionNote
                })
                .ToListAsync(cts);
        }
    }
}