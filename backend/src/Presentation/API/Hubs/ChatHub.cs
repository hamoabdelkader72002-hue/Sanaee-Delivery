using System.Security.Claims;
using Core.Application.Common.Contracts.Persistence;
using Core.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace API.Hubs
{
    /// <summary>
    /// Hub المحادثات. كل عميل ينضم لمجموعة الطلب Order_{id}
    /// فقط إذا كان طرفًا في الطلب (العميل صاحبه أو المزوّد المقبول).
    /// </summary>
    [Authorize]
    public class ChatHub(IUnitOfWork unitOfWork) : Hub
    {
        private int CurrentUserId
        {
            get
            {
                var raw = Context.User?.FindFirst("sub")?.Value
                       ?? Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                return int.TryParse(raw, out var id) && id > 0
                    ? id
                    : throw new HubException("غير مصرّح.");
            }
        }

        private const string OrderGroupPrefix = "Order_";

        public static string OrderGroupName(int orderId) => $"{OrderGroupPrefix}{orderId}";

        /// <summary>
        /// ينضم المستخدم الحالي لمجموعة الطلب بعد التأكد من أنه طرف فيه.
        /// </summary>
        public async Task JoinOrderGroup(int orderId)
        {
            await EnsureOrderParticipantAsync(orderId, CurrentUserId);

            await Groups.AddToGroupAsync(
                Context.ConnectionId,
                OrderGroupName(orderId));
        }

        public Task JoinOrder(int orderId)
            => JoinOrderGroup(orderId);

        public Task LeaveOrderGroup(int orderId)
            => Groups.RemoveFromGroupAsync(
                Context.ConnectionId,
                OrderGroupName(orderId));

        public Task LeaveOrder(int orderId)
            => LeaveOrderGroup(orderId);

        private async Task EnsureOrderParticipantAsync(int orderId, int userId)
        {
            var orderParticipants = await unitOfWork.Repository<Order>()
                .GetQueryable()
                .Where(order => order.Id == orderId)
                .Select(order => new
                {
                    order.UserId,
                    ProviderUserId = order.Offer != null
                        ? (int?)order.Offer.Provider.UserId
                        : null
                })
                .FirstOrDefaultAsync();

            if (orderParticipants is null)
                throw new HubException("الطلب غير موجود.");

            var isCustomer = orderParticipants.UserId == userId;
            var isProvider = orderParticipants.ProviderUserId == userId;

            if (!isCustomer && !isProvider)
                throw new HubException("لا تملك صلاحية الانضمام إلى محادثة هذا الطلب.");
        }
    }
}