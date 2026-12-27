using Application.Common.Contracts;
using AutoMapper;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Features.Addresses.Dtos;
using Core.Domain.Enums;
using MediatR;

namespace Core.Application.Features.Addresses.Queries.GetUserAddresses
{
    public class GetUserAddressesQueryHandler(IUnitOfWork unitOfWork, IMapper mapper, ICurrentUserService currentUser)
        : IRequestHandler<GetUserAddressesQuery, IReadOnlyList<AddressDto>>
    {
        public async Task<IReadOnlyList<AddressDto>> Handle(GetUserAddressesQuery request, CancellationToken cts)
        {
            var targetUserId = currentUser.IsInRole(nameof(UserType.Admin))
                ? request.UserId
                : currentUser.GetRequiredUserId();

            bool isAdmin = currentUser.IsInRole(nameof(UserType.Admin));

            if (!isAdmin && targetUserId != currentUser.GetRequiredUserId())
            {
                throw new ForbiddenAccessException("لا تملك صلاحية الوصول لهذا العنصر.");
            }

            var addresses = await unitOfWork.AddressRepository.GetUserAddressesAsync(targetUserId, cts);

            // عدم وجود عناوين ليس خطأ؛ نعيد قائمة فارغة بحالة 200.
            return mapper.Map<IReadOnlyList<AddressDto>>(addresses);
        }
    }
}
