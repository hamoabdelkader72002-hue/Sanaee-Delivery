using AutoMapper;
using AutoMapper.QueryableExtensions;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Extentions;
using Core.Application.Common.Models;
using Core.Application.Features.Reviews.Dto;
using Core.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Reviews.Queries.GetReviewsByRevieweeIdPaged
{
    public sealed class GetReviewsByRevieweeIdPagedQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
        : IRequestHandler<GetReviewsByRevieweeIdPagedQuery, PagedResult<GetReviewsByRevieweeIdDto>>
    {
        public Task<PagedResult<GetReviewsByRevieweeIdDto>> Handle(
            GetReviewsByRevieweeIdPagedQuery request,
            CancellationToken cts)
        {
            var query = unitOfWork.Repository<Review>()
                .GetQueryableAsNoTracking()
                .AsNoTracking()
                .Where(r => r.RevieweeId == request.RevieweeId)
                .OrderByDescending(r => r.CreatedAt)
                .ThenByDescending(r => r.ReviewId)
                .ProjectTo<GetReviewsByRevieweeIdDto>(mapper.ConfigurationProvider);

            return query.ToPagedListAsync(request.PageNumber, request.PageSize, cts);
        }
    }
}
