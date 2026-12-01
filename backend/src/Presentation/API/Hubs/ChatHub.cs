using Core.Application.Common.Contracts.Persistence;
using Core.Domain.Entities;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace API.Hubs
{
    /// <summary>
    /// Hub المحادثات. كل طلب له مجموعة مستقلة باسم Order_{id}
    /// حتى يصل بث الرسالة إلى طرفي المحادثة فقط.
    /// </summary>
    public class ChatHub(IUnitOfWork unitOfWork) : Hub
    {
        private const string OrderGroupPrefix = "Order_";

        public static string OrderGroupName(int orderId) => $"{OrderGroupPrefix}{orderId}";

        /// <summary>
        /// ينضم اتصال العميل إلى مجموعة الطلب بعد التحقق من أنه أحد طرفي الطلب.
        /// ملاحظة: ربط userId بهوية الدخول الفعلية يأتي مع تفعيل المصادقة.
        /// </summary>
        public async Task JoinOrderGroup(int orderId, int userId)
        {
            await EnsureOrderParticipantAsync(orderId, userId);

            await Groups.AddToGroupAsync(
                Context.ConnectionId,
                OrderGroupName(orderId));
        }

        /// <summary>
        /// اسم مختصر متوافق مع العملاء التي تستخدم JoinOrder.
        /// </summary>
        public Task JoinOrder(int orderId, int userId)
            => JoinOrderGroup(orderId, userId);

        public Task LeaveOrderGroup(int orderId)
            => Groups.RemoveFromGroupAsync(
                Context.ConnectionId,
                OrderGroupName(orderId));

        /// <summary>
        /// اسم مختصر متوافق مع العملاء التي تستخدم LeaveOrder.
        /// SignalR يزيل الاتصال من كل المجموعات تلقائيًا عند قطع الاتصال.
        /// </summary>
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
                throw new HubException("لا يمكنك الانضمام إلى محادثة طلب لا تخصك.");
        }
    }
}
