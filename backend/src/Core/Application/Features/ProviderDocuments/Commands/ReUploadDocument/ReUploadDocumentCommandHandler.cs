using Core.Domain.Time;
using Core.Application.Common.Auditing;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Services;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Application.Common.Contracts;

namespace Core.Application.Features.ProviderDocuments.Commands.ReUploadDocument
{
    public sealed class ReUploadDocumentCommandHandler(
        IUnitOfWork unitOfWork,
        ProviderApplicationWorkflowService applicationWorkflow,
        ICurrentUserService currentUser,
        IAuditContext? auditContext = null) : IRequestHandler<ReUploadDocumentCommand, int>
    {
        public async Task<int> Handle(ReUploadDocumentCommand request, CancellationToken cts)
        {
            var provider = await unitOfWork.Repository<Provider>()
                                    .GetQueryable()
                                    .FirstOrDefaultAsync(p => p.UserId == currentUser.GetRequiredUserId(), cts)
                                    ?? throw new ForbiddenAccessException("هذا الحساب ليس مزوّدًا.");

            var document = await unitOfWork.Repository<ProviderDocument>()
                .GetQueryable()
                .Include(d => d.Provider)
                    .ThenInclude(p => p.ProviderDocuments)
                .FirstOrDefaultAsync(
                    d => d.DocumentId == request.DocumentId &&
                         d.ProviderId == provider.ProviderId,
                    cts);

            if (document is null)
                throw new NotFoundException(nameof(ProviderDocument), request.DocumentId);

            var previousStatus = document.Status;

            document.ReUpload(request.DocumentUrl);

            var actorId = request.ActorId is > 0
                ? request.ActorId.Value
                : document.Provider.UserId;

            document.ChangedBy = actorId;

            var log = new AuditLog
            {
                EntityName = EntityName.ProviderDocument,
                EntityId = document.DocumentId,
                Action = ActionType.Update,
                Reason = $"إعادة رفع المستند من {previousStatus} إلى Pending بواسطة المزوّد.",
                PerformedById = actorId,
                IsSelfAction = true,
                CreatedDate = SystemClock.UtcNow
            }.WithRequestContext(auditContext);

            await unitOfWork.Repository<AuditLog>().AddAsync(log, cts);

            // الحالة لا تُكتب يدويًا: تُشتق من حالة المستندات بعد إعادة الرفع.
            await applicationWorkflow.SyncStatusAsync(
                document.Provider,
                actorId,
                cts);

            await unitOfWork.CompleteAsync(cts);

            return document.DocumentId;
        }
    }
}
