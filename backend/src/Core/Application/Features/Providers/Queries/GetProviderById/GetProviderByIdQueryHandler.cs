

using AutoMapper;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Contracts.Security;
using Core.Application.Common.Exceptions;
using Core.Application.Features.Providers.Dtos;
using Core.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Providers.Queries.GetProviderById
{
    public sealed class GetProviderByIdQueryHandler(IUnitOfWork unitOfWork, IMapper mapper, IEncryptionService encryptor) : IRequestHandler<GetProviderByIdQuery, ProviderDto>
    {
        public async Task<ProviderDto> Handle(GetProviderByIdQuery request, CancellationToken cts)
        {
            // نحمّل User صراحةً لأن ProviderDto العام يعرض الاسم الأول والأخير،
            // وبدون Include ستظهر الحقول فارغة.
            var provider = await unitOfWork.Repository<Provider>()
                .GetQueryableAsNoTracking()
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.ProviderId == request.ProviderId, cts);

            if (provider is null)
                throw new NotFoundException(nameof(Provider), request.ProviderId);

            var result = mapper.Map<ProviderDto>(provider);

            // فك تشفير الرقم القومي وإرجاعه في الـDTO (صف واحد فقط).
            if (!string.IsNullOrWhiteSpace(provider.EncryptedNationalNumber))
                result.NationalNumber = SafeDecrypt(provider.EncryptedNationalNumber);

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
