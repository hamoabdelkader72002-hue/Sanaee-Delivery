using Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.ProviderCategories.Commands.ChangeYearsOfExperience
{
    public sealed class ChangeYearsOfExperienceCommandHandler(
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser) : IRequestHandler<ChangeYearsOfExperienceCommand>
    {
        public async Task Handle(ChangeYearsOfExperienceCommand request, CancellationToken cts)
        {
            var providerCategory = await unitOfWork.Repository<ProviderCategory>()
                .GetQueryable()
                .Include(pc => pc.Provider)
                .FirstOrDefaultAsync(pc => pc.ProviderCategoryId == request.ProviderCategoryId, cts);

            if (providerCategory is null)
                throw new NotFoundException(nameof(ProviderCategory), request.ProviderCategoryId);

            if (!currentUser.IsInRole(nameof(UserType.Admin)) &&
                providerCategory.Provider.UserId != currentUser.GetRequiredUserId())
                throw new NotFoundException(nameof(ProviderCategory), request.ProviderCategoryId);

            providerCategory.YearsOfExperience = request.YearsOfExperience;

            await unitOfWork.CompleteAsync(cts);
        }
    }
}