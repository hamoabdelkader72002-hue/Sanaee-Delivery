

using Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Services;
using Core.Application.Common.Utilities;
using Core.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.ProviderDocuments.Commands.CreateDocument
{
    public sealed class CreateDocumentCommandHandler(
        IUnitOfWork unitOfWork,
        ProviderApplicationWorkflowService applicationWorkflow,
        ICurrentUserService currentUser) : IRequestHandler<CreateDocumentCommand, int>
    {
        public async Task<int> Handle(CreateDocumentCommand request, CancellationToken cts)
        {
            var document = await unitOfWork.Repository<ProviderDocument>()
                            .GetQueryable()
                            .AsNoTracking()
                            .FirstOrDefaultAsync(d =>
                                d.ProviderId == request.ProviderId &&
                                d.Type == request.dto.Type &&
                                d.CategoryId == request.dto.CategoryId, cts);

            if (document is not null)
            {
                throw new ConflictException(
                    "يوجد مستند من هذا النوع بالفعل. إذا كان مرفوضًا أو مطلوبًا لإعادة الرفع فاستخدم واجهة إعادة الرفع.");
            }

            var provider = await unitOfWork.Repository<Provider>()
                            .GetQueryable()
                            .Include(p => p.ProviderDocuments)
                            .FirstOrDefaultAsync(p => p.ProviderId == request.ProviderId, cts)
                            ?? throw new NotFoundException(nameof(Provider), request.ProviderId);

            if (provider.UserId != currentUser.GetRequiredUserId())
                throw new ForbiddenAccessException("لا تملك صلاحية إضافة مستند لمزوّد آخر.");

            if (request.dto.CategoryId is int categoryId)
            {
                var categoryExists = await unitOfWork.Repository<Category>()
                    .GetQueryable()
                    .AnyAsync(c => c.CategoryId == categoryId, cts);

                if (!categoryExists)
                    throw new NotFoundException(nameof(Category), categoryId);
            }

            var newDocument = ProviderDocument.Create(
                request.dto.Type,
                request.dto.DocumentUrl,
                request.ProviderId,
                request.dto.CategoryId);

            provider.ProviderDocuments.Add(newDocument);

            // إضافة مستند ناقص قد تنقل الطلب من «مطلوب إجراء» إلى «قيد المراجعة».
            await applicationWorkflow.SyncStatusAsync(provider, provider.UserId, cts);

            try
            {
                await unitOfWork.CompleteAsync(cts);
            }
            catch (DbUpdateException ex) when (ex.IsUniqueConstraintViolation())
            {
                throw new ConflictException(
                    "يوجد مستند من هذا النوع بالفعل لهذا المزوّد. أعد المحاولة أو استخدم واجهة إعادة الرفع.");
            }

            return newDocument.DocumentId;
        }
    }
}
