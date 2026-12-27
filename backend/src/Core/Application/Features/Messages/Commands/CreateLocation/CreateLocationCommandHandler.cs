using Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Services;
using Core.Application.Features.Messages.Dtos;
using Core.Domain.Entities;
using MediatR;

namespace Core.Application.Features.Messages.Commands.CreateLocation
{
    public sealed class CreateLocationCommandHandler(
        IUnitOfWork unitOfWork,
        MessageParticipantService participants,
        ICurrentUserService currentUser
    ) : IRequestHandler<CreateLocationCommand, CreatedMessageDto>
    {
        public async Task<CreatedMessageDto> Handle(CreateLocationCommand request, CancellationToken cts)
        {
            var senderId = currentUser.GetRequiredUserId();

            if (senderId != request.SenderId)
                throw new ForbiddenAccessException("لا تملك صلاحية اجراء هذه العملية");

            await participants.EnsureValidParticipantsAsync(
                request.dto.OrderId,
                senderId,
                request.dto.RecipientId,
                cts);

            var locationMessage = Message.CreateLocation
                (
                    senderId,
                    request.dto.RecipientId,
                    request.dto.OrderId,
                    request.dto.Latitude,
                    request.dto.Longitude
                );

            await unitOfWork.Repository<Message>().AddAsync(locationMessage, cts);
            await unitOfWork.CompleteAsync(cts);

            return new CreatedMessageDto(locationMessage.Id, locationMessage.MessageKey);
        }
    }
}
