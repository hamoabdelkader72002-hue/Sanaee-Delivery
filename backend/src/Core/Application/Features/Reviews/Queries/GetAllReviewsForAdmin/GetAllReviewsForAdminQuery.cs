using Core.Application.Common.Models;
using Core.Application.Features.Reviews.Dto;
using MediatR;

namespace Core.Application.Features.Reviews.Queries.GetAllReviewsForAdmin
{
    /// <summary>
    /// قائمة كل التقييمات للوحة الإدارة، بما فيها المحذوفة (حذف ناعم).
    /// </summary>
    public sealed record GetAllReviewsForAdminQuery(
        int PageNumber = 1,
        int PageSize = 10,
        string? SearchTerm = null,
        int? Rating = null
    ) : IRequest<PagedResult<AdminReviewDto>>;
}
