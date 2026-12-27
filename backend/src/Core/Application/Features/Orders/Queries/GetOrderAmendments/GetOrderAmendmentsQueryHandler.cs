using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Features.Orders.Dtos;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Application.Common.Contracts;

namespace Core.Application.Features.Orders.Queries.GetOrderAmendments
{
    public sealed class GetOrderAmendmentsQueryHandler(
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser)
        : IRequestHandler<GetOrderAmendmentsQuery, List<OrderAmendmentDto>>
    {
        public async Task<List<OrderAmendmentDto>> Handle(GetOrderAmendmentsQuery request, CancellationToken cts)
        {
            var order = await unitOfWork.Repository<Order>().GetQueryableAsNoTracking()
                .Where(o => o.Id == request.OrderId)
                .Select(o => new
                {
                    o.UserId,
                    ProviderUserId = o.Offer != null ? (int?)o.Offer.Provider.UserId : null
                })
                .FirstOrDefaultAsync(cts);

            if (order is null)
                throw new NotFoundException(nameof(Order), request.OrderId);

            var userId = currentUser.GetRequiredUserId();
            if (!currentUser.IsInRole(nameof(UserType.Admin)) &&
                order.UserId != userId &&
                order.ProviderUserId != userId)
                throw new NotFoundException(nameof(Order), request.OrderId);

            var amendments = await unitOfWork.Repository<OrderAmendment>().GetQueryableAsNoTracking()
                .AsNoTracking()
                .Where(a => a.OrderId == request.OrderId)
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync(cts);

            var userIds = amendments
                .Select(a => a.RequestedByUserId)
                .Concat(amendments.Where(a => a.RespondedByUserId.HasValue).Select(a => a.RespondedByUserId!.Value))
                .Distinct()
                .ToList();

            var users = await unitOfWork.Repository<User>().GetQueryableAsNoTracking()
                .AsNoTracking()
                .Where(u => userIds.Contains(u.UserId))
                .Select(u => new { u.UserId, u.FirstName, u.LastName })
                .ToDictionaryAsync(u => u.UserId, cts);

            string NameOf(int userId)
                => users.TryGetValue(userId, out var user) ? $"{user.FirstName} {user.LastName}".Trim() : "—";

            return amendments.Select(a => new OrderAmendmentDto
            {
                AmendmentId = a.AmendmentId,
                OrderId = a.OrderId,
                OldAmount = a.OldAmount,
                NewAmount = a.NewAmount,
                LaborCost = a.LaborCost,
                MaterialCost = a.MaterialCost,
                Reason = a.Reason,
                Photos = a.Photos,
                Status = a.Status,
                RequestedByRole = a.RequestedByRole,
                RequestedByUserId = a.RequestedByUserId,
                RequestedByName = NameOf(a.RequestedByUserId),
                CreatedAt = a.CreatedAt,
                RespondedAt = a.RespondedAt,
                RespondedByUserId = a.RespondedByUserId,
                RespondedByName = a.RespondedByUserId.HasValue ? NameOf(a.RespondedByUserId.Value) : null,
                ResponseNote = a.ResponseNote
            }).ToList();
        }
    }
}
