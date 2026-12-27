using MediatR;

namespace Core.Application.Features.Auth.Commands.Logout
{
    public sealed record LogoutCommand(string RefreshToken) : IRequest;
}
