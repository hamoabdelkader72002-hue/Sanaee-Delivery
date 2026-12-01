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
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/[controller]")]
    public class MessagesController : ControllerBase
    {
        private readonly ISender _mediator;

        public MessagesController(ISender mediator)
        {
            _mediator = mediator;
        }



        [HttpGet("{id}")]
        public async Task<ActionResult<GetMessageDto>> GetMessageById(int id)
        {
            var query = new GetMessageByIdQuery(id);

            var result = await _mediator.Send(query);
            return Ok(result);
        }


        [HttpGet]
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
        public async Task<ActionResult> CreateLocation([FromBody] CreateLocationCommand command)
        {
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
        public async Task<ActionResult> CreateMedia([FromBody] CreateMediaCommand command)
        {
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
        public async Task<ActionResult> CreateText([FromBody] CreateTextCommand command)
        {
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
        public async Task<ActionResult> CreateVoiceNote([FromBody] CreateVoiceNoteCommand command)
        {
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
        public async Task<ActionResult> MarkAsRead([FromBody] MarkAsReadCommand command)
        {
            await _mediator.Send(command);
            return NoContent();
        }
    }
}
