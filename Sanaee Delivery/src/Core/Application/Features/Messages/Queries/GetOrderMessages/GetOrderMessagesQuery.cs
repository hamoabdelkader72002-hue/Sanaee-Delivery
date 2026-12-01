using Core.Application.Common.Models;
using Core.Application.Features.Messages.Dtos;
using MediatR;

namespace Core.Application.Features.Messages.Queries.GetOrderMessages
{
    public sealed record GetOrderMessagesQuery(
        int OrderId,
        int PageNumber = 1,
        int PageSize = 50) : IRequest<PagedResult<GetMessageDto>>;
}
