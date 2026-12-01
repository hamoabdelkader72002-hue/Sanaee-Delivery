

using AutoMapper;
using AutoMapper.QueryableExtensions;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Extentions;
using Core.Application.Common.Models;
using Core.Application.Features.Categories.Dtos;
using Core.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Categories.Queries.GetAllCategories
{
    public sealed class GetAllCategoriesQueryByAdminHandler(IUnitOfWork unitOfWork, IMapper mapper) : IRequestHandler<GetAllCategoriesByAdminQuery, PagedResult<GetCategoryByAdminDto>>
    {
        public async Task<PagedResult<GetCategoryByAdminDto>> Handle(GetAllCategoriesByAdminQuery request, CancellationToken cts)
        {
            var query = await unitOfWork.Repository<Category>()
                                  .GetQueryableAsNoTracking()
                                  .IgnoreQueryFilters()
                                  .OrderByDescending(c => c.CategoryId)
                                  .ProjectTo<GetCategoryByAdminDto>(mapper.ConfigurationProvider)
                                  .ToPagedListAsync(request.PageNumber, request.PageSize, cts);

            return query;
        }
    }
}
