using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Models;
using Core.Application.Features.Payments.Dtos;
using Core.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Payments.Queries.GetPaymentComplaints
{
    public sealed class GetPaymentComplaintsQueryHandler(IUnitOfWork unitOfWork)
        : IRequestHandler<GetPaymentComplaintsQuery, PagedResult<PaymentComplaintDto>>
    {
        public async Task<PagedResult<PaymentComplaintDto>> Handle(
            GetPaymentComplaintsQuery request,
            CancellationToken cts)
        {
            var pageNumber = request.PageNumber <= 0 ? 1 : request.PageNumber;
            var pageSize = Math.Clamp(request.PageSize, 1, 100);

            var query = unitOfWork.Repository<PaymentComplaint>()
                .GetQueryableAsNoTracking()
                .Include(c => c.Payment)
                .Include(c => c.User)
                .Include(c => c.ResolvedByUser)
                .AsQueryable();

            if (request.Status is not null)
                query = query.Where(c => c.Status == request.Status);

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var search = request.SearchTerm.Trim();
                query = query.Where(c =>
                    c.Reason.Contains(search) ||
                    c.User.FirstName.Contains(search) ||
                    c.User.LastName.Contains(search));
            }

            var totalCount = await query.CountAsync(cts);

            var items = await query
                .OrderByDescending(c => c.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(c => new PaymentComplaintDto
                {
                    ComplaintId = c.ComplaintId,
                    PaymentId = c.PaymentId,
                    OrderId = c.Payment.OrderId,
                    PaymentAmount = c.Payment.Amount,
                    UserId = c.UserId,
                    UserName = (c.User.FirstName + " " + c.User.LastName).Trim(),
                    Reason = c.Reason,
                    Status = c.Status,
                    CreatedAt = c.CreatedAt,
                    ResolvedAt = c.ResolvedAt,
                    ResolvedByUserId = c.ResolvedByUserId,
                    ResolvedByName = c.ResolvedByUser == null
                        ? null
                        : (c.ResolvedByUser.FirstName + " " + c.ResolvedByUser.LastName).Trim(),
                    ResolutionNote = c.ResolutionNote
                })
                .ToListAsync(cts);

            return new PagedResult<PaymentComplaintDto>(
                items,
                totalCount,
                pageNumber,
                pageSize);
        }
    }
}