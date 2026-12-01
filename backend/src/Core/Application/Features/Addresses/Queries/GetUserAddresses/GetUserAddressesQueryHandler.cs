using AutoMapper;
using Core.Application.Features.Addresses.Dtos;
using Core.Application.Common.Contracts.Persistence;
using MediatR;

namespace Core.Application.Features.Addresses.Queries.GetUserAddresses
{
    public class GetUserAddressesQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
        : IRequestHandler<GetUserAddressesQuery, IReadOnlyList<AddressDto>>
    {
        public async Task<IReadOnlyList<AddressDto>> Handle(GetUserAddressesQuery request, CancellationToken cts)
        {
            var addresses = await unitOfWork.AddressRepository.GetUserAddressesAsync(request.UserId, cts);

            // عدم وجود عناوين ليس خطأ؛ نعيد قائمة فارغة بحالة 200.
            return mapper.Map<IReadOnlyList<AddressDto>>(addresses);
        }
    }
}
