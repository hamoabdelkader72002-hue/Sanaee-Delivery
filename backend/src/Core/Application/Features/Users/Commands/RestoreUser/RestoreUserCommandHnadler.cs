using Core.Domain.Time;
using Core.Application.Common.Auditing;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Core.Application.Resources;
using Core.Application.Common.Contracts.Security;

namespace Core.Application.Features.Users.Commands.RestoreUser
{
    public sealed class RestoreUserCommandHnadler(
        IUnitOfWork unitOfWork,
        IPasswordHasher hasher,
        IAuditContext? auditContext = null) : IRequestHandler<RestoreUserCommand>
    {
        public async Task Handle(RestoreUserCommand request, CancellationToken cts)
        {
            var user = await unitOfWork.Repository<User>()
                                           .GetQueryable()
                                           .IgnoreQueryFilters()
                                           .FirstOrDefaultAsync(c => c.Email == request.dto.Email, cts);

            if (user is null)
                throw new NotFoundException("User", request.dto.Email);

            var isVerified = hasher.Verify(request.dto.Password, user.HashedPassword);

            if (!isVerified)
                throw new BadRequestException(ErrorMessages.WrongPassowrd);

            user.IsDeleted = false;
            user.DeletedAt = null;

            var log = new AuditLog
            {
                EntityName = EntityName.User,
                EntityId = user.UserId,
                Action = ActionType.Restore,
                Reason = "استعادة الحساب بواسطة المستخدم",
                CreatedDate = SystemClock.UtcNow,
                PerformedById = request.UserId,
                IsSelfAction = true,
                IpAddress = request.IpAddress,
                UserAgent = request.UserAgent
            }.WithRequestContext(auditContext);

            await unitOfWork.Repository<AuditLog>().AddAsync(log, cts);

            await unitOfWork.CompleteAsync(cts);
        }
    }
}
