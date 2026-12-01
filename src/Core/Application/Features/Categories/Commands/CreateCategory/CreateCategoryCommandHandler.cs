using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Errors;
using Core.Application.Common.Exceptions;
using Core.Application.Resources;
using Core.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Categories.Commands.CreateCategory
{
    public sealed class CreateCategoryCommandHandler(IUnitOfWork unitOfWork) : IRequestHandler<CreateCategoryCommand, int>
    {
        public async Task<int> Handle(CreateCategoryCommand request, CancellationToken cts)
        {
            var name = request.Name.Trim();
            var normalizedName = name.ToLowerInvariant();

            var nameAlreadyExists = await unitOfWork.Repository<Category>()
                .GetQueryable()
                .AnyAsync(c => c.Name.ToLower() == normalizedName, cts);

            if (nameAlreadyExists)
                throw new ConflictException(
                    ErrorMessages.CategoryNameAlreadyExists,
                    ErrorCodes.CategoryNameAlreadyExists);

            var category = new Category
            {
                Name = name,
                Description = request.Description,
                IconUrl = request.IconUrl,
                IsActive = true,
                ParentCategoryId = request.ParentCategoryId,
                IsDeleted = false
            };

            await unitOfWork.Repository<Category>().AddAsync(category, cts);
            await unitOfWork.CompleteAsync(cts);

            return category.CategoryId;
        }
    }
}
