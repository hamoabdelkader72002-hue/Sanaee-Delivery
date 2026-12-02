using Core.Domain.Time;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Errors;
using Core.Application.Common.Exceptions;
using Core.Application.Resources;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Orders.Commands.CreateOrder
{
    public sealed class CreatedOrderCommandHandler(IUnitOfWork unitOfWork)
        : IRequestHandler<CreatedOrderCommand, int>
    {
        public async Task<int> Handle(CreatedOrderCommand request, CancellationToken cts)
        {
            await EnsureUserCanCreateOrderAsync(request.UserId, cts);

            // لا يُسمح بإنشاء طلب والرصيد صفر أو سالب.
            var wallet = await unitOfWork.Repository<Wallet>().GetQueryable()
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(w => w.UserId == request.UserId, cts);

            if (wallet is null || wallet.Balance <= 0m)
                throw new BadRequestException(
                    "يجب أن يكون رصيد محفظتك أكبر من صفر لإنشاء طلب جديد.",
                    "WALLET_BALANCE_REQUIRED");

            await EnsureCategoryIsActiveAsync(request.dto.CategoryId, cts);
            await EnsureAddressBelongsToUserAsync(request.dto.AddressId, request.UserId, cts);

            if (request.dto.VisitingTime is DateTime visitingTime &&
                visitingTime <= SystemClock.UtcNow)
            {
                throw new BadRequestException(
                    ErrorMessages.OrderVisitingTimeFuture,
                    ErrorCodes.OrderVisitingTimeInvalid);
            }

            var now = SystemClock.UtcNow;

            var order = new Order()
            {
                Status = OrderStatus.Pending,
                VisitingTime = request.dto.VisitingTime,
                ProblemPhoto = request.dto.ProblemPhoto,
                ProblemDescription = (request.dto.ProblemDescription ?? string.Empty).Trim(),
                CategoryId = request.dto.CategoryId,
                AddressId = request.dto.AddressId,
                UserId = request.UserId,
                CreatedAt = now,
                IsClientReviewed = false,
                IsProviderReviewed = false
            };

            await unitOfWork.Repository<Order>().AddAsync(order, cts);

            var orderStatusHistory = new OrderStatusHistory
            {
                Status = order.Status,
                Notes = ErrorMessages.OrderStatusCreatedByCustomer,
                CreatedAt = now,
                UserId = request.UserId,
                PerformedByType = UserType.Customer,
                Order = order
            };

            await unitOfWork.Repository<OrderStatusHistory>().AddAsync(orderStatusHistory, cts);

            await unitOfWork.CompleteAsync(cts);

            return order.Id;
        }

        private async Task EnsureUserCanCreateOrderAsync(int userId, CancellationToken cts)
        {
            var user = await unitOfWork.Repository<User>()
                .GetQueryable()
                .FirstOrDefaultAsync(u => u.UserId == userId, cts);

            if (user is null)
                throw new BadRequestException(
                    ErrorMessages.OrderUserNotFound,
                    ErrorCodes.OrderUserNotFound);

            if (user.Type != UserType.Customer)
                throw new BadRequestException(
                    ErrorMessages.OrderCustomerOnly,
                    ErrorCodes.OrderCustomerOnly);
        }

        private async Task EnsureCategoryIsActiveAsync(int categoryId, CancellationToken cts)
        {
            var category = await unitOfWork.Repository<Category>()
                .GetQueryable()
                .FirstOrDefaultAsync(c => c.CategoryId == categoryId, cts);

            if (category is null)
                throw new BadRequestException(
                    ErrorMessages.OrderCategoryNotFound,
                    ErrorCodes.OrderCategoryNotFound);

            if (!category.IsActive)
                throw new BadRequestException(
                    ErrorMessages.OrderCategoryInactive,
                    ErrorCodes.OrderCategoryInactive);
        }

        private async Task EnsureAddressBelongsToUserAsync(
            int addressId,
            int userId,
            CancellationToken cts)
        {
            var address = await unitOfWork.Repository<Address>()
                .GetQueryable()
                .FirstOrDefaultAsync(a => a.AddressId == addressId, cts);

            if (address is null)
                throw new BadRequestException(
                    ErrorMessages.OrderAddressNotFound,
                    ErrorCodes.OrderAddressNotFound);

            if (address.UserId != userId)
                throw new BadRequestException(
                    ErrorMessages.OrderAddressNotOwned,
                    ErrorCodes.OrderAddressNotOwned);
        }
    }
}
