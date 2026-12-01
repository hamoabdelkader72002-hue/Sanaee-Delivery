using Core.Application.Features.Wallets.Dtos;
using Core.Application.Common.Models;
using Core.Domain.Enums;
using MediatR;

namespace Core.Application.Features.Wallets.Queries.GetAllWalletsForAdmin
{
    public sealed record GetAllWalletsForAdminQuery(
            int PageNumber = 1,
            int PageSize = 10,
            string? SearchTerm = null,
            bool? IsActive = null,
            UserType? UserType = null,
            DateTime? FromDate = null,
            DateTime? ToDate = null

        ) : IRequest<PagedResult<WalletDto>>;

}
