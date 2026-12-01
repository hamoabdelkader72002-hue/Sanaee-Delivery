

using Core.Application.Common.Models;
using MediatR;
using Core.Application.Features.Providers.Dtos;

namespace Core.Application.Features.Providers.Queries.GetAllProviders
{
    /// <summary>
    /// قائمة المزوّدين للإدارة مع البحث والفلاتر والترقيم.
    /// البحث يغطي الاسم الأول/الأخير، البريد، الهاتف، والرقم القومي.
    /// </summary>
    public sealed record GetAllProvidersQuery(

            int PageNumber = 1,
            int PageSize = 10,
            string? SearchTerm = null,
            int? CategoryId = null,
            bool? IsActive = null,
            DateTime? FromDate = null,
            DateTime? ToDate = null

        ) : IRequest<PagedResult<GetAllProvidersDto>>;

}
