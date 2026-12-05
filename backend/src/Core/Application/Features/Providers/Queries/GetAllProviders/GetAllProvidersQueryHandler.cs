

using Core.Application.Common.Contracts.Persistence;
using Core.Application.Features.Providers.Dtos;
using Core.Application.Common.Extentions;
using Core.Application.Common.Models;
using Microsoft.EntityFrameworkCore;
using Core.Domain.Entities;
using MediatR;
using AutoMapper.QueryableExtensions;
using AutoMapper;
using Core.Application.Common.Contracts.Security;

namespace Core.Application.Features.Providers.Queries.GetAllProviders
{
    public class GetAllProvidersQueryHandler(IUnitOfWork unitOfWork, IMapper mapper, IBlindIndexService blindIndexer) : IRequestHandler<GetAllProvidersQuery, PagedResult<GetAllProvidersDto>>
    {

        public async Task<PagedResult<GetAllProvidersDto>> Handle(GetAllProvidersQuery request, CancellationToken cts)
        {
            // شاشة الإدارة يجب أن ترى المزوّد حتى لو كان حساب المستخدم محذوفًا حذفًا ناعمًا.
            var query = unitOfWork.Repository<Provider>()
                .GetQueryableAsNoTracking()
                .IgnoreQueryFilters();

            // 1. البحث: الاسم أو الهاتف أو البريد أو الرقم القومي.
            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var search = request.SearchTerm.Trim();
                var searchHash = blindIndexer.Compute(search);

                query = query.Where(provider =>
                    provider.User.FirstName.Contains(search) ||
                    provider.User.LastName.Contains(search) ||
                    (provider.User.FirstName + " " + provider.User.LastName).Contains(search) ||
                    provider.User.Email.Contains(search) ||
                    provider.User.Phones.Any(phone =>
                        phone.PhoneNumberHash == searchHash ||
                        phone.PhoneNumberLast4.Contains(search)) ||
                    provider.NationalNumberHash == searchHash ||
                    provider.NationalNumberLast4.Contains(search));
            }

            // 2. فلتر التصنيف.
            if (request.CategoryId.HasValue)
            {
                query = query.Where(provider =>
                    provider.ProviderCategories.Any(category =>
                        category.CategoryId == request.CategoryId.Value));
            }

            // 3. فلتر حالة الحساب (نشط / موقوف).
            if (request.IsActive.HasValue)
            {
                query = query.Where(provider =>
                    provider.User.IsActive == request.IsActive.Value);
            }

            // 4. فلتر تاريخ إنشاء الحساب. ToDate يُضمّن اليوم كاملًا.
            if (request.FromDate.HasValue)
            {
                query = query.Where(provider =>
                    provider.User.CreatedAt >= request.FromDate.Value);
            }

            if (request.ToDate.HasValue)
            {
                var exclusiveEnd = request.ToDate.Value.Date.AddDays(1);
                query = query.Where(provider =>
                    provider.User.CreatedAt < exclusiveEnd);
            }

            var pagedResult = await query
                .OrderByDescending(c => c.ProviderId)
                .ProjectTo<GetAllProvidersDto>(mapper.ConfigurationProvider)
                .ToPagedListAsync(request.PageNumber, request.PageSize, cts);

            return pagedResult;
        }
    }
}
