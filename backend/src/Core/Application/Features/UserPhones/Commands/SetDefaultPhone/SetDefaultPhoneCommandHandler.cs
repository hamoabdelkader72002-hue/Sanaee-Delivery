
using Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.UserPhones.Commands.SetDefaultPhone
{
    public sealed class SetDefaultPhoneCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser) : IRequestHandler<SetDefaultPhoneCommand>
    {
        public async Task Handle(SetDefaultPhoneCommand request, CancellationToken cts)
        {
            int userId = currentUser.GetRequiredUserId();

            var NewPhone = await unitOfWork.Repository<UserPhone>().GetQueryable().FirstOrDefaultAsync(p => p.PhoneId == request.PhoneId && p.UserId == userId, cts);

            if (NewPhone is null)
                throw new NotFoundException(nameof(UserPhone), request.PhoneId);

            var CurrentPhone = await unitOfWork.UserPhoneRepository.GetDefaultAsync(userId, cts);

            if(CurrentPhone is not null && CurrentPhone.PhoneId != NewPhone.PhoneId)
            {
                CurrentPhone.IsDefault = false;
            }

            NewPhone.IsDefault = true;

            await unitOfWork.CompleteAsync(cts);
        }
    }
}
