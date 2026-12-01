using MediatR;

namespace Core.Application.Features.Reviews.Commands.RestoreReviewByAdmin
{
    /// <summary>
    /// استعادة تقييم محذوف حذفًا ناعمًا حتى يعود للظهور في التطبيق.
    /// </summary>
    public sealed record RestoreReviewByAdminCommand(int ReviewId) : IRequest;
}
