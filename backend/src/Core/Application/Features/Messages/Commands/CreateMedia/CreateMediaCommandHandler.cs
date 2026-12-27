using Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Services;
using Core.Application.Features.Messages.Dtos;
using Core.Domain.Entities;
using MediatR;

namespace Core.Application.Features.Messages.Commands.CreateMedia
{
    public sealed class CreateMediaCommandHandler(
        IUnitOfWork unitOfWork,
        MessageParticipantService participants,
        ICurrentUserService currentUser
    ) : IRequestHandler<CreateMediaCommand, CreatedMessageDto>
    {
        public async Task<CreatedMessageDto> Handle(CreateMediaCommand request, CancellationToken cts)
        {
            var senderId = currentUser.GetRequiredUserId();

            if (senderId != request.SenderId)
                throw new ForbiddenAccessException("لا تمتلك الصلاحية لاجراء هذه العملية");

            await participants.EnsureValidParticipantsAsync(
                request.dto.OrderId,
                senderId,
                request.dto.RecipientId,
                cts);

            var MediaMessage = Message.CreateMedia
                (
                    senderId,
                    request.dto.RecipientId,
                    request.dto.OrderId,
                    request.dto.Type,
                    request.dto.AttachmentUrl,
                    request.dto.Content
                );

            await unitOfWork.Repository<Message>().AddAsync(MediaMessage, cts);
            await unitOfWork.CompleteAsync(cts);

            return new CreatedMessageDto(MediaMessage.Id, MediaMessage.MessageKey);
        }
    }
}
