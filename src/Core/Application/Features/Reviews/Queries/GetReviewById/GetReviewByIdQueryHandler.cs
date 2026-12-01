using Application.Features.Reviews.Dto;
using AutoMapper;
using AutoMapper.QueryableExtensions;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Reviews.Queries.GetReviewById
{
    public sealed class GetReviewByIdQueryHandler(IUnitOfWork unitOfWork, IMapper mapper) : IRequestHandler<GetReviewByIdQuery, GetReviewByIdDto>
    {
        public async Task<GetReviewByIdDto> Handle(GetReviewByIdQuery request, CancellationToken cts)
        {
            var review = await unitOfWork.Repository<Review>()
                .GetQueryableAsNoTracking()
                .AsNoTracking()
                .Where(r => r.ReviewId == request.ReviewId)
                .ProjectTo<GetReviewByIdDto>(mapper.ConfigurationProvider)
                .FirstOrDefaultAsync(cts);

            if (review is null)
                throw new NotFoundException(nameof(Review), request.ReviewId);

            return review;
        }
    }
}
