using Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Services;
using Core.Application.Features.Messages.Dtos;
using Core.Domain.Entities;
using MediatR;

namespace Core.Application.Features.Messages.Commands.CreateVoiceNote
{
    public sealed class CreateVoiceNoteCommandHandler(
        IUnitOfWork unitOfWork,
        MessageParticipantService participants,
        ICurrentUserService currentUser
    ) : IRequestHandler<CreateVoiceNoteCommand, CreatedMessageDto>
    {
        public async Task<CreatedMessageDto> Handle(CreateVoiceNoteCommand request, CancellationToken cts)
        {
            var senderId = currentUser.GetRequiredUserId();

            if (senderId != request.SenderId)
                throw new ForbiddenAccessException("لا تمتلك الصلاحية لاجراء هذه العملية");
            await participants.EnsureValidParticipantsAsync(
                request.dto.OrderId,
                senderId,
                request.dto.RecipientId,
                cts);

            var voiceNoteMessage = Message.CreateVoiceNote
                (
                    senderId,
                    request.dto.RecipientId,
                    request.dto.OrderId,
                    request.dto.AttachmentUrl,
                    request.dto.DurationInSeconds
                );

            await unitOfWork.Repository<Message>().AddAsync(voiceNoteMessage, cts);
            await unitOfWork.CompleteAsync(cts);

            return new CreatedMessageDto(voiceNoteMessage.Id, voiceNoteMessage.MessageKey);
        }
    }
}
