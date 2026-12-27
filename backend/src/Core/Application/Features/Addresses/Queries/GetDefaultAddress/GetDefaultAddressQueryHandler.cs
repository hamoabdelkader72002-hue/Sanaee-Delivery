using AutoMapper;
using Core.Application.Features.Addresses.Dtos;
using Core.Application.Common.Contracts.Persistence;
using MediatR;
using Application.Common.Contracts;
using Core.Domain.Enums;
using Core.Application.Common.Exceptions;

namespace Core.Application.Features.Addresses.Queries.GetDefaultAddress
{
    public class GetDefaultAddressQueryHandler(IUnitOfWork unitOfWork, IMapper mapper, ICurrentUserService currentUser)
        : IRequestHandler<GetDefaultAddressQuery, AddressDto?>
    {
        public async Task<AddressDto?> Handle(GetDefaultAddressQuery request, CancellationToken cts)
        {
            var targetUserId = currentUser.IsInRole(nameof(UserType.Admin))
                ? request.UserId
                : currentUser.GetRequiredUserId();

            bool isAdmin = currentUser.IsInRole(nameof(UserType.Admin));

            if(!isAdmin && targetUserId != currentUser.GetRequiredUserId())
            {
                throw new ForbiddenAccessException("لا تملك صلاحية الوصول لهذا العنصر.");
            }

            var address = await unitOfWork.AddressRepository.GetDefaultAddressAsync(targetUserId, cts);

            // توافق مع بيانات قديمة قد لا تحمل علم الافتراضي: نعيد أول عنوان متاح.
            if (address is null)
            {
                var addresses = await unitOfWork.AddressRepository
                    .GetUserAddressesAsync(targetUserId, cts);

                address = addresses.FirstOrDefault();
            }

            return address is null ? null : mapper.Map<AddressDto>(address);
        }
    }
}
