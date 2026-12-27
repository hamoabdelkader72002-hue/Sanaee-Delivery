using Core.Application.Features.Auth.Dtos;
using MediatR;

namespace Core.Application.Features.Auth.Commands.RefreshTokens
{
    public sealed record RefreshTokensCommand(string RefreshToken)
        : IRequest<AuthResultDto>;
}
