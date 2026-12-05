using AutoMapper;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Contracts.Security;
using Core.Application.Features.UserPhones.Dto;
using MediatR;

namespace Core.Application.Features.UserPhones.Queries.GetUserPhones
{
    public sealed class GetUserPhonesQueryHandler(IUnitOfWork unitOfWork, IEncryptionService encryptor) : IRequestHandler<GetUserPhonesQuery, IReadOnlyList<GetUserPhonesDto>>
    {
        public async Task<IReadOnlyList<GetUserPhonesDto>> Handle(GetUserPhonesQuery request, CancellationToken cts)
        {
            var phones = await unitOfWork.UserPhoneRepository.GetAllByUserIdAsync(request.UserId, cts);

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
