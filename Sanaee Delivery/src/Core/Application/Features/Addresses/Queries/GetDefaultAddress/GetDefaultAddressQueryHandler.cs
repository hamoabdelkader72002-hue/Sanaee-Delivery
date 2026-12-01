using AutoMapper;
using Core.Application.Features.Addresses.Dtos;
using Core.Application.Common.Contracts.Persistence;
using MediatR;

namespace Core.Application.Features.Addresses.Queries.GetDefaultAddress
{
    public class GetDefaultAddressQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
        : IRequestHandler<GetDefaultAddressQuery, AddressDto?>
    {
        public async Task<AddressDto?> Handle(GetDefaultAddressQuery request, CancellationToken cts)
        {
            var address = await unitOfWork.AddressRepository.GetDefaultAddressAsync(request.UserId, cts);

            // توافق مع بيانات قديمة قد لا تحمل علم الافتراضي: نعيد أول عنوان متاح.
            if (address is null)
            {
                var addresses = await unitOfWork.AddressRepository
                    .GetUserAddressesAsync(request.UserId, cts);

                address = addresses.FirstOrDefault();
            }

            return address is null ? null : mapper.Map<AddressDto>(address);
        }
    }
}
