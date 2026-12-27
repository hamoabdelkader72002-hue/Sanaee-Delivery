using Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Common.Services
{
    public class OwnershipGuard
    {
        /// <summary>يرمي 404 إذا لم يكن المستخدم مالكًا ولا أدمن.</summary>
        public static void EnsureOwner(
            ICurrentUserService currentUser,
            int ownerUserId,
            string entityName,
            int entityId
        )
        {
            if (currentUser.IsInRole(nameof(UserType.Admin)))
                return;

            if (currentUser.GetRequiredUserId() != ownerUserId)
                throw new NotFoundException(entityName, entityId);
        }

        /// <summary>يرمي 403 عند نقص الدور.</summary>
        public static void EnsureRole(ICurrentUserService currentUser, UserType role)
        {
            if (!currentUser.IsInRole(role.ToString()))
                throw new ForbiddenAccessException("لا تملك الصلاحية لتنفيذ هذه العملية.");
        }

        /// <summary>يُرجع ProviderId للمستخدم الحالي (من الـClaim أو من قاعدة البيانات).</summary>
        public static async Task<int> ResolveProviderIdAsync(
            IUnitOfWork unitOfWork,
            ICurrentUserService currentUser,
            CancellationToken cts)
        {
            if (currentUser.ProviderId is int providerId)
                return providerId;

            var resolved = await unitOfWork.Repository<Provider>()
                .GetQueryable()
                .Where(p => p.UserId == currentUser.GetRequiredUserId())
                .Select(p => (int?)p.ProviderId)
                .FirstOrDefaultAsync(cts);

            return resolved ?? throw new ForbiddenAccessException("هذا الحساب ليس حساب مزوّد.");
        }
    }
}