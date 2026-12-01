using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Services;
using Core.Application.Features.Messages.Dtos;
using Core.Domain.Entities;
using MediatR;

namespace Core.Application.Features.Messages.Commands.CreateText
{
    public sealed class CreateTextCommandHandler(
        IUnitOfWork unitOfWork,
        MessageParticipantService participants) : IRequestHandler<CreateTextCommand, CreatedMessageDto>
    {
        public async Task<CreatedMessageDto> Handle(CreateTextCommand request, CancellationToken cts)
        {
            await participants.EnsureValidParticipantsAsync(
                request.dto.OrderId,
                request.SenderId,
                request.dto.RecipientId,
                cts);

            var MediaMessage = Message.CreateText
                (
                    request.SenderId,
                    request.dto.RecipientId,
                    request.dto.OrderId,
                    request.dto.Content
                );

            await unitOfWork.Repository<Message>().AddAsync(MediaMessage, cts);
            await unitOfWork.CompleteAsync(cts);

            return new CreatedMessageDto(MediaMessage.Id, MediaMessage.MessageKey);
        }
    }
}
