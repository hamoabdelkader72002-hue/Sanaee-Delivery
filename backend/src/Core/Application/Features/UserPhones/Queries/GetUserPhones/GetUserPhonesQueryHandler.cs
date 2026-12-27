using Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Contracts.Security;
using Core.Application.Common.Exceptions;
using Core.Application.Features.UserPhones.Dto;
using Core.Domain.Enums;
using MediatR;

namespace Core.Application.Features.UserPhones.Queries.GetUserPhones
{
    public sealed class GetUserPhonesQueryHandler(
        IUnitOfWork unitOfWork,
        IEncryptionService encryptor,
        ICurrentUserService currentUser
    ) : IRequestHandler<GetUserPhonesQuery, IReadOnlyList<GetUserPhonesDto>>
    {
        public async Task<IReadOnlyList<GetUserPhonesDto>> Handle(GetUserPhonesQuery request, CancellationToken cts)
        {
            var targetUserId = currentUser.IsInRole(nameof(UserType.Admin))
                ? request.UserId
                : currentUser.GetRequiredUserId();

            bool isAdmin = currentUser.IsInRole(nameof(UserType.Admin));

            if (!isAdmin && targetUserId != currentUser.GetRequiredUserId())
                throw new ForbiddenAccessException("لا تمتلك صلاحية الوصول لهذاالعنصر.");

            var phones = await unitOfWork.UserPhoneRepository.GetAllByUserIdAsync(targetUserId, cts);

            // عدم وجود أرقام هاتف ليس خطأ؛ نعيد قائمة فارغة بحالة 200.
            var result = phones
                    .OrderByDescending(p => p.IsDefault)
                    .Select(p => new GetUserPhonesDto
                    {
                        PhoneId = p.PhoneId,
                        IsDefault = p.IsDefault,
                        PhoneNumber = SafeDecrypt(p.EncryptedPhoneNumber),
                    })
                    .ToList();


            return result;
        }


        private string? SafeDecrypt(string? encrypted)
        {
            if (string.IsNullOrWhiteSpace(encrypted)) return null;

            try { return encryptor.Decrypt(encrypted); }
            catch { return null; }   // لا تُسقط الطلب بسبب قيمة تالفة
        }
    }
}
