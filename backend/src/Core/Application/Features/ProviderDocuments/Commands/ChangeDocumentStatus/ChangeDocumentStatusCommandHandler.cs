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

namespace Core.Application.Features.ProviderDocuments.Commands.ChangeDocumentStatus
{

    // Handler to change document status by admin
    public sealed class ChangeDocumentStatusCommandHandler(
        IUnitOfWork unitOfWork,
        ProviderApplicationWorkflowService applicationWorkflow,
        IAuditContext? auditContext = null) : IRequestHandler<ChangeDocumentStatusCommand>
    {
        public async Task Handle(ChangeDocumentStatusCommand request, CancellationToken cts)
        {
            var document = await unitOfWork.Repository<ProviderDocument>()
                                            .GetQueryable()
                                            .Include(d => d.Provider)
                                                .ThenInclude(p => p.ProviderDocuments)
                                            .FirstOrDefaultAsync(d => d.DocumentId == request.dto.DocumentId, cts);


            if (document is null)
                throw new NotFoundException(nameof(ProviderDocument), request.dto.DocumentId);

            // تغيير حالة المستند إجراء إداري، ولا يجوز نسبته للمزوّد عند غياب AdminId.
            var actorId = await AuditActorResolver.ResolveRequiredAsync(
                unitOfWork,
                request.AdminId,
                auditContext,
                cts,
                "معرّف الإدارة (AdminId) مطلوب لتغيير حالة مستند المزوّد.");

            var previousStatus = document.Status;

            if (request.dto.status == DocumentStatus.Approved) document.Accept();
            else if (request.dto.status == DocumentStatus.Rejected) document.Reject();
            else if (request.dto.status == DocumentStatus.Expired) document.MarkAsExpired();
            else if (request.dto.status == DocumentStatus.ReUploadRequired) document.ReUploadRequired();

            document.ChangedBy = actorId;

            var log = new AuditLog
            {
                EntityName = EntityName.ProviderDocument,
                EntityId = document.DocumentId,
                Action = ActionType.DocumentStatusChanged,
                Reason = $"تغيير حالة المستند من {previousStatus} إلى {request.dto.status}",
                PerformedById = actorId,
                IsSelfAction = false,
                CreatedDate = SystemClock.UtcNow
            }.WithRequestContext(auditContext);

            await unitOfWork.Repository<AuditLog>().AddAsync(log, cts);

            // حالة طلب الانضمام تتبع مستندات المزوّد، لا تُترك حالة قديمة مثل «مقبول» بلا توثيق.
            await applicationWorkflow.SyncStatusAsync(document.Provider, actorId, cts);

            await unitOfWork.CompleteAsync(cts);
        }
    }
}
