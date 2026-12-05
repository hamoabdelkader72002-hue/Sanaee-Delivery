using Core.Application.Common.Contracts.Security;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Resources;
using Core.Domain.Entities;
using MediatR;

namespace Core.Application.Features.Auth.Commands.ChangePassword
{
    public sealed class ChangePasswordCommandHandler(IUnitOfWork unitOfWork, IPasswordHasher hasher) : IRequestHandler<ChangePasswordCommand>
    {
        public async Task Handle(ChangePasswordCommand request, CancellationToken cts)
        {
            var user = await unitOfWork.Repository<User>().GetByIdAsync(request.UserId, cts);

            if(user is null)
            {
                throw new NotFoundException(nameof(User), request.UserId);
            }

            bool verified = hasher.Verify(request.OldPassword, user.HashedPassword);

            if (!verified)
                throw new BadRequestException(ErrorMessages.WrongPassowrd);

            user.HashedPassword = hasher.Hash(request.NewPassword);

            unitOfWork.Repository<User>().Update(user);
            await unitOfWork.CompleteAsync(cts);
        }
    }
}
