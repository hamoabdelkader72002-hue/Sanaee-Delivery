
using Core.Application.Features.Providers.Dtos;
using MediatR;

namespace Core.Application.Features.Providers.Queries.GetProviderById
{
    public sealed record GetProviderByIdQuery(int ProviderId) : IRequest<ProviderDto>;
    
}
