using AutoMapper;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Contracts.Security;
using Core.Application.Features.UserPhones.Dto;
using MediatR;

namespace Core.Application.Features.UserPhones.Queries.GetDefaultPhone
{
    public sealed class GetDefaultPhoneQueryHandler(IUnitOfWork unitOfWork, IMapper mapper, IEncryptionService encryptor) : IRequestHandler<GetDefaultPhoneQuery, GetUserPhonesDto?>
    {
        public async Task<GetUserPhonesDto?> Handle(GetDefaultPhoneQuery request, CancellationToken cts)
        {
            var phone = await unitOfWork.UserPhoneRepository.GetDefaultAsync(request.UserId, cts);

            // توافق مع بيانات قديمة قد لا تحمل علم الافتراضي: نعيد أول رقم متاح.
            if (phone is null)
            {
                var phones = await unitOfWork.UserPhoneRepository
                    .GetAllByUserIdAsync(request.UserId, cts);

                phone = phones.FirstOrDefault();
            }

            var result = mapper.Map<GetUserPhonesDto>(phone);

            if(phone is not null)
                result.PhoneNumber = SafeDecrypt(phone.EncryptedPhoneNumber);

            // لا يوجد رقم هاتف: 200 مع null أفضل من 404 مربك للعميل.
            return phone is null ? null : result;
        }


        private string? SafeDecrypt(string? encrypted)
        {
            if (string.IsNullOrWhiteSpace(encrypted)) return null;

            try { return encryptor.Decrypt(encrypted); }
            catch { return null; }   // لا تُسقط الطلب بسبب قيمة تالفة
        }
    }
}
