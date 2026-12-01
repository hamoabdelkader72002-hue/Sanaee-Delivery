using Core.Application.Features.Providers.Dtos;
using MediatR;

namespace Core.Application.Features.Providers.Queries.GetProviderByIdForAdmin
{
    public sealed record GetProviderByIdForAdminQurey(int ProviderId) : 
        IRequest<GetProviderForAdminDto>;
}
