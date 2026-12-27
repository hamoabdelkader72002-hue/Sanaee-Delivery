using Application.Common.Contracts;
using AutoMapper;
using AutoMapper.QueryableExtensions;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Features.Categories.Dtos;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Categories.Queries.GetCategoryByIdForAdmin
{
    public sealed class GetCategoryByIdForAdminQueryHandler(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ICurrentUserService currentUser
        ) : IRequestHandler<GetCategoryByIdForAdminQuery, GetCategoryByAdminDto>
    {
        public async Task<GetCategoryByAdminDto> Handle(GetCategoryByIdForAdminQuery request, CancellationToken cts)
        {
            var currentUserId = currentUser.GetRequiredUserId();

            if (!currentUser.IsInRole(nameof(UserType.Admin)))
                throw new ForbiddenAccessException("لا تملك صلاحية الوصول إلى هذه العملية.");

            var category = await unitOfWork.Repository<Category>()
                                            .GetQueryableAsNoTracking()
                                            .IgnoreQueryFilters()
                                            .ProjectTo<GetCategoryByAdminDto>(mapper.ConfigurationProvider)
                                            .FirstOrDefaultAsync(c => c.CategoryId == request.CategoryId, cts);

            if (category is null)
                throw new NotFoundException(nameof(Category), request.CategoryId);

            return category;
        }
    }
}
