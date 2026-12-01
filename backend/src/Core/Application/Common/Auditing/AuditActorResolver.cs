using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Common.Auditing
{
    public static class AuditActorResolver
    {
        /// <summary>
        /// يحدد الفاعل من القيمة الصريحة أو من سياق الطلب، ويتأكد من وجوده
        /// قبل كتابة AuditLog حتى لا يتحول خطأ FK إلى 500.
        /// عند غياب المصادقة (الوضع الحالي) وعدم إرسال adminId من واجهة قديمة،
        /// يستخدم أول حساب إدارة موجود بدل نسبة الإجراء لمستخدم عادي.
        /// </summary>
        public static async Task<int> ResolveRequiredAsync(
            IUnitOfWork unitOfWork,
            int? requestedActorId,
            IAuditContext? auditContext,
            CancellationToken cts,
            string missingActorMessage)
        {
            var actorId = requestedActorId ?? auditContext?.ActorId;

            if (actorId is null or <= 0)
            {
                actorId = await FindFirstAdminIdAsync(unitOfWork, cts);
            }

            if (actorId is null or <= 0)
                throw new BadRequestException(missingActorMessage);

            var actor = await unitOfWork.Repository<User>().GetByIdAsync(actorId.Value, cts);

            if (actor is null)
                throw new BadRequestException("المستخدم الذي نفّذ الإجراء غير موجود.");

            return actor.UserId;
        }

        /// <summary>أول حساب إدارة موجود، ويُستخدم فقط كاحتياطي في غياب المصادقة.</summary>
        public static Task<int?> FindFirstAdminIdAsync(
            IUnitOfWork unitOfWork,
            CancellationToken cts)
        {
            return unitOfWork.Repository<User>()
                .GetQueryable()
                .Where(u => u.Type == UserType.Admin)
                .OrderBy(u => u.UserId)
                .Select(u => (int?)u.UserId)
                .FirstOrDefaultAsync(cts);
        }
    }
}
