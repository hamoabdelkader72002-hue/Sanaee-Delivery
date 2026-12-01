using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Extentions;
using Core.Application.Common.Models;
using Core.Application.Features.Reviews.Dto;
using Core.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Reviews.Queries.GetAllReviewsForAdmin
{
    public sealed class GetAllReviewsForAdminQueryHandler(IUnitOfWork unitOfWork)
        : IRequestHandler<GetAllReviewsForAdminQuery, PagedResult<AdminReviewDto>>
    {
        public async Task<PagedResult<AdminReviewDto>> Handle(
            GetAllReviewsForAdminQuery request,
            CancellationToken cts)
        {
            var query = unitOfWork.Repository<Review>()
                .GetQueryableAsNoTracking()
                .IgnoreQueryFilters()
                .AsNoTracking();

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var search = request.SearchTerm.Trim();
                query = query.Where(r =>
                    (r.Comment != null && r.Comment.Contains(search)) ||
                    r.Reviewer.FirstName.Contains(search) ||
                    r.Reviewer.LastName.Contains(search) ||
                    r.Reviewer.Email.Contains(search) ||
                    r.Reviewee.FirstName.Contains(search) ||
                    r.Reviewee.LastName.Contains(search) ||
                    r.Reviewee.Email.Contains(search));
            }

            if (request.Rating is >= 1 and <= 5)
                query = query.Where(r => r.Rating == request.Rating);

            var result = await query
                .OrderByDescending(r => r.CreatedAt)
                .ThenByDescending(r => r.ReviewId)
                .Select(r => new AdminReviewDto
                {
                    ReviewId = r.ReviewId,
                    Rating = r.Rating,
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt,
                    UpdatedAt = r.UpdatedAt,
                    IsEdited = r.IsEdited,
                    IsDeleted = r.IsDeleted,
                    DeletedAt = r.DeletedAt,

                    ReviewerId = r.ReviewerId,
                    ReviewerFirstName = r.Reviewer.FirstName,
                    ReviewerLastName = r.Reviewer.LastName,
                    ReviewerEmail = r.Reviewer.Email,
                    ReviewerType = r.Reviewer.Type,

                    RevieweeId = r.RevieweeId,
                    RevieweeFirstName = r.Reviewee.FirstName,
                    RevieweeLastName = r.Reviewee.LastName,
                    RevieweeEmail = r.Reviewee.Email,
                    RevieweeType = r.Reviewee.Type,

                    OrderId = r.OrderId,
                    OrderStatus = r.Order.Status,
                    OrderAgreedAmount = r.Order.AgreedAmount,

                    CustomerId = r.Order.UserId,
                    CustomerFirstName = r.Order.User.FirstName,
                    CustomerLastName = r.Order.User.LastName,

                    ProviderId = r.Order.Offer != null ? r.Order.Offer.ProviderId : null,
                    ProviderUserId = r.Order.Offer != null ? r.Order.Offer.Provider.UserId : null,
                    ProviderFirstName = r.Order.Offer != null ? r.Order.Offer.Provider.User.FirstName : null,
                    ProviderLastName = r.Order.Offer != null ? r.Order.Offer.Provider.User.LastName : null,

                    IsClientReviewed = r.Order.IsClientReviewed,
                    IsProviderReviewed = r.Order.IsProviderReviewed,

                    Direction = r.ReviewerId == r.Order.UserId
                        ? "CustomerToProvider"
                        : r.Order.Offer != null && r.ReviewerId == r.Order.Offer.Provider.UserId
                            ? "ProviderToCustomer"
                            : "Unknown"
                })
                .ToPagedListAsync(request.PageNumber, request.PageSize, cts);

            return result;
        }
    }
}
