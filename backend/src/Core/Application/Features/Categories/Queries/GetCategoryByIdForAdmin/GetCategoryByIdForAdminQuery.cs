using Core.Application.Features.Categories.Dtos;
using MediatR;

namespace Core.Application.Features.Categories.Queries.GetCategoryByIdForAdmin
{
    public sealed record GetCategoryByIdForAdminQuery(int CategoryId) : IRequest<GetCategoryByAdminDto>;
}
