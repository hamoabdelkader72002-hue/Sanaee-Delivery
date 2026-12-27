

using Application.Common.Contracts;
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
    public sealed class GetCustomerByIdQueryHandler(IUnitOfWork unitOfWork, IEncryptionService encryptor, ICurrentUserService currentUser) : IRequestHandler<GetCustomerByIdQuery, GetCustomerDto>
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

            var userId = currentUser.GetRequiredUserId();
            var isAdmin = currentUser.IsInRole(nameof(UserType.Admin));

            if (!isAdmin && userId != request.UserId)
            {
                if (!currentUser.IsInRole(nameof(UserType.Provider)))
                    throw new ForbiddenAccessException("لا تملك صلاحية الوصول إلى هذا الملف.");

                // المزوّد يرى بيانات العميل فقط إذا كان مرتبطًا به عبر طلب (عرض مقبول).
                var hasSharedOrder = await unitOfWork.Repository<Order>()
                    .GetQueryable()
                    .AnyAsync(o => o.UserId == request.UserId &&
                                   o.Offer != null &&
                                   o.Offer.Provider.UserId == userId, cts);

                if (!hasSharedOrder)
                    throw new NotFoundException(nameof(User), request.UserId);
            }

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
