using Core.Application.Features.Auth.Dtos;
using MediatR;

namespace Core.Application.Features.Auth.Commands.Login
{
    public sealed record LoginCommand(string EmailOrPhone, string Password)
        : IRequest<AuthResultDto>;
}
