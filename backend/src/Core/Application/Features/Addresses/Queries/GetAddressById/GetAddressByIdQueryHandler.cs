using AutoMapper;
using Core.Application.Features.Addresses.Dtos;
using Core.Application.Common.Contracts.Persistence;
using MediatR;
using Core.Application.Common.Exceptions;
using Core.Domain.Entities;
using Application.Common.Contracts;

namespace Core.Application.Features.Addresses.Queries.GetAddressById
{
    public class GetAddressByIdQueryHandler(IUnitOfWork unitOfWork, IMapper mapper, ICurrentUserService currentUser) :
        IRequestHandler<GetAddressByIdQuery, AddressDto>
    {
        public async Task<AddressDto> Handle(GetAddressByIdQuery request, CancellationToken cts)
        {

            var address = await unitOfWork.AddressRepository.GetByIdAsync(request.AddressId, cts);

            if (address == null || address.UserId != currentUser.GetRequiredUserId()) 
                throw new NotFoundException(nameof(Address), request.AddressId);

            return mapper.Map<AddressDto>(address);
        }
    }
}
