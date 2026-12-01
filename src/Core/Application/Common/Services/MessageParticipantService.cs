using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Common.Services
{
    /// <summary>
    /// يتحقق من أن طرفي الرسالة هما العميل والفني المقبول في الطلب.
    /// يمنع حفظ رسائل مرتبطة بمستخدمين ليسوا أطرافًا في الطلب.
    /// </summary>
    public class MessageParticipantService(IUnitOfWork unitOfWork)
    {
        public async Task EnsureValidParticipantsAsync(
            int orderId,
            int senderId,
            int recipientId,
            CancellationToken cts)
        {
            var order = await unitOfWork.Repository<Order>()
                .GetQueryable()
                .AsNoTracking()
                .Where(o => o.Id == orderId)
                .Select(o => new
                {
                    o.UserId,
                    ProviderUserId = o.Offer != null
                        ? (int?)o.Offer.Provider.UserId
                        : null
                })
                .FirstOrDefaultAsync(cts);

            if (order is null)
                throw new NotFoundException("الطلب غير موجود.");

            if (order.ProviderUserId is null)
                throw new BadRequestException("لا يمكن تبادل الرسائل قبل قبول عرض الفني.");

            var customerUserId = order.UserId;
            var providerUserId = order.ProviderUserId.Value;

            var isCustomerToProvider =
                senderId == customerUserId && recipientId == providerUserId;

            var isProviderToCustomer =
                senderId == providerUserId && recipientId == customerUserId;

            if (!isCustomerToProvider && !isProviderToCustomer)
                throw new BadRequestException("المرسل أو المستلم ليس طرفًا في هذا الطلب.");
        }
    }
}
