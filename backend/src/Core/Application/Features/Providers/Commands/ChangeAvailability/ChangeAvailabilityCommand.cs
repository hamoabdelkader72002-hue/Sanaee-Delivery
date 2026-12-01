

using MediatR;

namespace Core.Application.Features.Providers.Commands.ChangeAvailability
{
    public sealed record ChangeAvailabilityCommand(int ProviderId) : IRequest;

}
