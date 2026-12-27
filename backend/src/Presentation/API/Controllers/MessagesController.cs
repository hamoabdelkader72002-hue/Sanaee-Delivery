using API.Authorization;
using Application.Common.Contracts;
using Asp.Versioning;
using Core.Application.Common.Models;
using Core.Application.Features.Messages.Commands.CreateLocation;
using Core.Application.Features.Messages.Commands.CreateMedia;
using Core.Application.Features.Messages.Commands.CreateText;
using Core.Application.Features.Messages.Commands.CreateVoiceNote;
using Core.Application.Features.Messages.Commands.MarkAsRead;
using Core.Application.Features.Messages.Dtos;
using Core.Application.Features.Messages.Queries.GetMessageById;
using Core.Application.Features.Messages.Queries.GetOrderMessages;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/[controller]")]
    public class MessagesController : ControllerBase
    {
        private readonly ISender _mediator;
        private readonly ICurrentUserService _currentUser;

        public MessagesController(ISender mediator, ICurrentUserService currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }



        [HttpGet("{id}")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult<GetMessageDto>> GetMessageById(int id)
        {
            var query = new GetMessageByIdQuery(id);

            var result = await _mediator.Send(query);
            return Ok(result);
        }


        [HttpGet]
        [Authorize]
        public async Task<ActionResult<PagedResult<GetMessageDto>>> GetOrderMessages(
            [FromQuery] int OrderId,
            [FromQuery] int PageNumber = 1,
            [FromQuery] int PageSize = 50)
        {
            var query = new GetOrderMessagesQuery(OrderId, PageNumber, PageSize);

            var result = await _mediator.Send(query);
            return Ok(result);
        }


        [HttpPost("location")]
        [Authorize]
        public async Task<ActionResult> CreateLocation([FromBody] CreateLocationDto dto)
        {
            var senderId = _currentUser.GetRequiredUserId();

            var command = new CreateLocationCommand(senderId, dto);

            var result = await _mediator.Send(command);

            return CreatedAtAction(
                nameof(GetMessageById),
                new { id = result.Id },
                new
                {
                    id = result.Id,
                    messageKey = result.MessageKey,
                    message = UserMessages.MessageCreated
                });
        }


        [HttpPost("media")]
        [Authorize]
        public async Task<ActionResult> CreateMedia([FromBody] CreateMediaDto dto)
        {
            var senderId = _currentUser.GetRequiredUserId();

            var command = new CreateMediaCommand(senderId, dto);

            var result = await _mediator.Send(command);
            return CreatedAtAction(
                nameof(GetMessageById),
                new { id = result.Id },
                new
                {
                    id = result.Id,
                    messageKey = result.MessageKey,
                    message = UserMessages.MessageCreated
                });
        }


        [HttpPost("text")]
        [Authorize]
        public async Task<ActionResult> CreateText([FromBody] CreateTextDto dto)
        {
            var senderId = _currentUser.GetRequiredUserId();

            var command = new CreateTextCommand(senderId, dto);

            var result = await _mediator.Send(command);
            return CreatedAtAction(
                nameof(GetMessageById),
                new { id = result.Id },
                new
                {
                    id = result.Id,
                    messageKey = result.MessageKey,
                    message = UserMessages.MessageCreated
                });
        }


        [HttpPost("voice")]
        [Authorize]
        public async Task<ActionResult> CreateVoiceNote([FromBody] CreateVoiceNoteDto dto)
        {
            var senderId = _currentUser.GetRequiredUserId();

            var command = new CreateVoiceNoteCommand(senderId, dto);

            var result = await _mediator.Send(command);
            return CreatedAtAction(
                nameof(GetMessageById),
                new { id = result.Id },
                new
                {
                    id = result.Id,
                    messageKey = result.MessageKey,
                    message = UserMessages.MessageCreated
                });
        }



        [HttpPatch]
        [Authorize]
        public async Task<ActionResult> MarkAsRead([FromBody] int orderId)
        {
            var senderId = _currentUser.GetRequiredUserId();

            var command = new MarkAsReadCommand(senderId, orderId);

            await _mediator.Send(command);
            return NoContent();
        }
    }
}
