using AutoMapper;
using AutoMapper.QueryableExtensions;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Features.Reviews.Dto;
using Core.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Reviews.Queries.GetReviewsByRevieweeId
{
    public sealed class GetReviewsByRevieweeIdQueryHandler(IUnitOfWork unitOfWork, IMapper mapper) : IRequestHandler<GetReviewsByRevieweeIdQuery, IReadOnlyList<GetReviewsByRevieweeIdDto>>
    {
        public async Task<IReadOnlyList<GetReviewsByRevieweeIdDto>> Handle(GetReviewsByRevieweeIdQuery request, CancellationToken cts)
        {
            var reviewes = await unitOfWork.Repository<Review>()
                                           .GetQueryableAsNoTracking()
                                           .AsNoTracking()
                                           .Where(r => r.RevieweeId == request.RevieweeId)
                                           .ProjectTo<GetReviewsByRevieweeIdDto>(mapper.ConfigurationProvider)
                                           .ToListAsync(cts);

            return reviewes;
        }
    }
}
