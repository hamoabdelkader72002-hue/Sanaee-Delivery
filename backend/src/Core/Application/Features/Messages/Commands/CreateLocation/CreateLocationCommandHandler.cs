using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Services;
using Core.Application.Features.Messages.Dtos;
using Core.Domain.Entities;
using MediatR;

namespace Core.Application.Features.Messages.Commands.CreateLocation
{
    public sealed class CreateLocationCommandHandler(
        IUnitOfWork unitOfWork,
        MessageParticipantService participants) : IRequestHandler<CreateLocationCommand, CreatedMessageDto>
    {
        public async Task<CreatedMessageDto> Handle(CreateLocationCommand request, CancellationToken cts)
        {
            await participants.EnsureValidParticipantsAsync(
                request.dto.OrderId,
                request.SenderId,
                request.dto.RecipientId,
                cts);

            var locationMessage = Message.CreateLocation
                (
                    request.SenderId,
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
