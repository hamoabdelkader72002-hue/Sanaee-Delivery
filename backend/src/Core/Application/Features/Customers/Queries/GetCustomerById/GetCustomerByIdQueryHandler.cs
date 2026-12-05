

using AutoMapper;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Contracts.Security;
using Core.Application.Common.Exceptions;
using Core.Application.Features.Customers.Dtos;
using Core.Application.Features.Providers.Dtos;
using Core.Application.Features.UserPhones.Dto;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Customers.Queries.GetCustomerById
{
    public sealed class GetCustomerByIdQueryHandler(IUnitOfWork unitOfWork, IEncryptionService encryptor) : IRequestHandler<GetCustomerByIdQuery, GetCustomerDto>
    {
        public async Task<GetCustomerDto> Handle(GetCustomerByIdQuery request, CancellationToken cts)
        {
            var customer = await unitOfWork.Repository<User>()
                .GetQueryableAsNoTracking()
                .IgnoreQueryFilters()
                .Include(u => u.Phones)
                .FirstOrDefaultAsync(u => u.UserId == request.UserId && u.Type == UserType.Customer, cts);

            if (customer == null)
                throw new NotFoundException(nameof(User), request.UserId);

            var dto = new GetCustomerDto
            {
                UserId = customer.UserId,
                FirstName = customer.FirstName,
                LastName = customer.LastName,
                Email = customer.Email,

                Phones = customer.Phones
                             .OrderByDescending(p => p.IsDefault)
                             .Select(p => new GetUserPhonesDto
                             {
                                 PhoneId = p.PhoneId,
                                 IsDefault = p.IsDefault,
                                 PhoneNumber = SafeDecrypt(p.EncryptedPhoneNumber),
                             })
                             .ToList(),
                AverageRating = customer.AverageRating,
                TotalReviewCount = customer.TotalReviewCount,
                CreatedAt = customer.CreatedAt,
                UpdatedAt = customer.UpdatedAt,
                IsActive = customer.IsActive,
                IsDeleted = customer.IsDeleted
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
