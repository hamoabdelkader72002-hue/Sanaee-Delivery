using AutoMapper;
using AutoMapper.QueryableExtensions;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Extentions;
using Core.Application.Common.Models;
using Core.Application.Features.Messages.Dtos;
using Core.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Messages.Queries.GetOrderMessages
{
    public sealed class GetOrderMessagesQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
        : IRequestHandler<GetOrderMessagesQuery, PagedResult<GetMessageDto>>
    {
        private const int DefaultPageSize = 50;
        private const int MaxPageSize = 100;

        public async Task<PagedResult<GetMessageDto>> Handle(
            GetOrderMessagesQuery request,
            CancellationToken cts)
        {
            var pageNumber = request.PageNumber < 1 ? 1 : request.PageNumber;
            var pageSize = request.PageSize is < 1 or > MaxPageSize
                ? DefaultPageSize
                : request.PageSize;

            // الترتيب بـ SentAt ثم Id يضمن أن تكون الصفحات ثابتة
            // حتى لو تساوت رسالتان في نفس الوقت.
            var messages = await unitOfWork.Repository<Message>()
                                           .GetQueryableAsNoTracking()
                                           .AsNoTracking()
                                           .Where(m => m.OrderId == request.OrderId)
                                           .OrderBy(m => m.SentAt)
                                           .ThenBy(m => m.Id)
                                           .ProjectTo<GetMessageDto>(mapper.ConfigurationProvider)
                                           .ToPagedListAsync(pageNumber, pageSize, cts);

            return messages;
        }
    }
}
