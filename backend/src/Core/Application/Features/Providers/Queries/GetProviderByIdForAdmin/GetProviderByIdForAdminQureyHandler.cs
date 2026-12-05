using AutoMapper;
using AutoMapper.QueryableExtensions;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Contracts.Security;
using Core.Application.Common.Exceptions;
using Core.Application.Features.Providers.Dtos;
using Core.Application.Features.UserPhones.Dto;
using Core.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Providers.Queries.GetProviderByIdForAdmin
{
    public sealed class GetProviderByIdForAdminQureyHandler(IUnitOfWork unitOfWork, IMapper mapper, IEncryptionService encryptor) :
        IRequestHandler<GetProviderByIdForAdminQurey, GetProviderForAdminDto>
    {
        public async Task<GetProviderForAdminDto> Handle(GetProviderByIdForAdminQurey request, CancellationToken cts)
        {
            var provider = await unitOfWork.Repository<Provider>()
                                           .GetQueryableAsNoTracking()
                                           .Include(p => p.User)
                                                .ThenInclude(u => u.Phones)
                                           .Include(p => p.ProviderCategories)
                                                .ThenInclude(pc => pc.Category)
                                           .Include(p => p.ProviderDocuments)
                                           .IgnoreQueryFilters()
                                           .FirstOrDefaultAsync(p => p.ProviderId == request.ProviderId ,cts);

            if (provider is null)
                throw new NotFoundException(nameof(Provider), request.ProviderId);


            // mapping يدوي حتي نستطيع ان نقوم بفك التشفير
            var dto = new GetProviderForAdminDto
            {
                UserId = provider.UserId,
                FirstName = provider.User.FirstName,
                LastName = provider.User.LastName,
                Email = provider.User.Email,

                Phones = provider.User.Phones
                             .OrderByDescending(p => p.IsDefault)
                             .Select(p => new GetUserPhonesDto
                             {
                                 PhoneId = p.PhoneId,
                                 IsDefault = p.IsDefault,
                                 PhoneNumber = SafeDecrypt(p.EncryptedPhoneNumber),
                             })
                             .ToList(),
                AverageRating = provider.User.AverageRating,
                TotalReviewCount = provider.User.TotalReviewCount,
                CreatedAt = provider.User.CreatedAt,
                UpdatedAt = provider.User.UpdatedAt,
                IsUserActive = provider.User.IsActive,
                IsUserDeleted = provider.User.IsDeleted,
                ProviderId = provider.ProviderId,
                NationalNumber = SafeDecrypt(provider.EncryptedNationalNumber)!,
                IsProviderAvailable  = provider.IsAvailable,
                Categories = mapper.Map<IReadOnlyList<CategoryDtoHelper>>(provider.ProviderCategories)
            };
            
            return dto;
        }
        private string? SafeDecrypt(string? encrypted)
            {
                if (string.IsNullOrWhiteSpace(encrypted)) return null;

                try { return encryptor.Decrypt(encrypted); }
                catch { return null; }   // لا تُسقط الطلب بسبب قيمة تالفة
            }
    }
}
