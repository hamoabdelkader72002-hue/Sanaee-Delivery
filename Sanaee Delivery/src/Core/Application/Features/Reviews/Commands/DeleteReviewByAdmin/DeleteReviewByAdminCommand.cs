using MediatR;

namespace Core.Application.Features.Reviews.Commands.DeleteReviewByAdmin
{
    public sealed record DeleteReviewByAdminCommand(int ReviewId) : IRequest;
}
