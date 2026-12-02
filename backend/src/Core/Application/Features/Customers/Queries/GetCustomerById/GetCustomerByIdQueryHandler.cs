

using AutoMapper;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Features.Customers.Dtos;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Customers.Queries.GetCustomerById
{
    public sealed class GetCustomerByIdQueryHandler(IUnitOfWork unitOfWork, IMapper mapper) : IRequestHandler<GetCustomerByIdQuery, UserDto>
    {
        public async Task<UserDto> Handle(GetCustomerByIdQuery request, CancellationToken cts)
        {
            var customer = await unitOfWork.Repository<User>()
                .GetQueryableAsNoTracking()
                .IgnoreQueryFilters()
                .Include(u => u.Phones)
                .FirstOrDefaultAsync(u => u.UserId == request.UserId && u.Type == UserType.Customer, cts);

            if (customer == null)
                throw new NotFoundException(nameof(User), request.UserId);

            return mapper.Map<UserDto>(customer);
        }
    }
}
