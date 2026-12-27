using AutoMapper;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Contracts.Security;
using Core.Application.Common.Exceptions;
using Core.Application.Features.Providers.Dtos;
using Core.Application.Features.UserPhones.Dto;
using Core.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Providers.Queries.GetProviderPublicInfo
{
    public sealed record GetProviderPublicInfoQuery(int ProviderId) : IRequest<ProviderPublicDto>;

    public sealed class GetProviderPublicInfoQueryHandler(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IEncryptionService encryptor) : IRequestHandler<GetProviderPublicInfoQuery, ProviderPublicDto>
    {
        public async Task<ProviderPublicDto> Handle(GetProviderPublicInfoQuery request, CancellationToken cts)
        {
            var provider = await unitOfWork.Repository<Provider>()
                .GetQueryableAsNoTrackingSplitQuery()
                .Include(p => p.User)
                    .ThenInclude(u => u.Phones)
                .Include(p => p.ProviderCategories)
                    .ThenInclude(pc => pc.Category)
                .FirstOrDefaultAsync(p => p.ProviderId == request.ProviderId, cts)
                ?? throw new NotFoundException(nameof(Provider), request.ProviderId);

            return new ProviderPublicDto
            {
                ProviderId = provider.ProviderId,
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
                        PhoneNumber = SafeDecrypt(p.EncryptedPhoneNumber)
                    })
                    .ToList(),
                AverageRating = provider.User.AverageRating,
                TotalReviewCount = provider.User.TotalReviewCount,
                CreatedAt = provider.User.CreatedAt,
                IsProviderAvailable = provider.IsAvailable,
                Categories = mapper.Map<IReadOnlyList<CategoryDtoHelper>>(provider.ProviderCategories)
            };
        }

        private string? SafeDecrypt(string? encrypted)
        {
            if (string.IsNullOrWhiteSpace(encrypted)) return null;

            try { return encryptor.Decrypt(encrypted); }
            catch { return null; }
        }
    }
}