using Core.Application.Common.Models;
using Core.Application.Features.Reviews.Dto;
using MediatR;

namespace Core.Application.Features.Reviews.Queries.GetReviewsByRevieweeIdPaged
{
    public sealed record GetReviewsByRevieweeIdPagedQuery(
        int RevieweeId,
        int PageNumber = 1,
        int PageSize = 20) : IRequest<PagedResult<GetReviewsByRevieweeIdDto>>;
}
