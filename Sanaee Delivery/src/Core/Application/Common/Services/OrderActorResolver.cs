using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Domain.Entities;
using Core.Domain.Enums;

namespace Core.Application.Common.Services
{
    /// <summary>
    /// يحدد الفاعل الحقيقي لعمليات الطلب. صاحب الطلب ليس بالضرورة من نفّذ
    /// الانتقال؛ فبدء العمل وإتمامه وإلغاء المزوّد أفعال يقوم بها المزوّد.
    /// </summary>
    public static class OrderActorResolver
    {
        public static async Task<(int ActorId, UserType ActorRole)> ResolveProviderAsync(
            IUnitOfWork unitOfWork,
            Order order,
            CancellationToken cts)
        {
            if (order.AcceptedOfferId is not int offerId)
                throw new BadRequestException("لا يوجد عرض مقبول على هذا الطلب، لذلك لا يمكن تحديد المزوّد.");

            if (order.Offer is null || order.Offer.Id != offerId)
                order.Offer = await unitOfWork.Repository<Offer>().GetByIdAsync(offerId, cts);

            if (order.Offer is null)
                throw new BadRequestException("العرض المقبول على هذا الطلب غير موجود.");

            var provider = await unitOfWork.Repository<Provider>()
                .GetByIdAsync(order.Offer.ProviderId, cts);

            if (provider is null)
                throw new BadRequestException("المزوّد صاحب العرض المقبول غير موجود.");

            return (provider.UserId, UserType.Provider);
        }

        public static (int ActorId, UserType ActorRole) PickActor(
            int? requestedActorId,
            UserType? requestedActorRole,
            int fallbackActorId,
            UserType fallbackActorRole)
        {
            if (requestedActorRole is not null && requestedActorRole != fallbackActorRole)
            {
                throw new BadRequestException(
                    $"دور الفاعل لا يطابق نوع العملية. الدور المتوقع: {fallbackActorRole}.");
            }

            return (
                requestedActorId is > 0 ? requestedActorId.Value : fallbackActorId,
                fallbackActorRole);
        }
    }
}
