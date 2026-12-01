using Asp.Versioning;
using Core.Application.Common.Contracts;
using Core.Application.Features.Users.Commands.DeleteUser;
using Core.Application.Features.Users.Commands.RestoreUser;
using Core.Application.Features.Users.Commands.UpdateUser;
using Core.Application.Features.Users.Dtos;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Core.Application.Features.Users.Commands.DeActivateUser;
using Core.Application.Features.Users.Commands.ActivateUser;

namespace API.Controllers
{
    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/[controller]")]
    public class UsersController : ControllerBase
    {
        private readonly ISender _mediator;
        private readonly IAuditContext _auditContext;

        public UsersController(ISender mediator, IAuditContext auditContext)
        {
            _mediator = mediator;
            _auditContext = auditContext;
        }


        [HttpPut("{id}")]
        public async Task<ActionResult> UpdateUser(int id, [FromBody] UpdateUserDto dto)
        {
            var command = new UpdateUserCommand(id, dto);

            await _mediator.Send(command);
            return NoContent();
        }


        [HttpDelete("{id}")]
        public async Task<ActionResult> DeleteUser(int id)
        {
            var command = new DeleteUserCommand(
                id,
                _auditContext.IpAddress ?? "Unknown",
                _auditContext.UserAgent ?? "Unknown");

            await _mediator.Send(command);
            return NoContent();
        }


        [HttpPatch("{id}")]
        public async Task<ActionResult> RestoreUser([FromBody] CheckAcountDto dto, int id)
        {
            var command = new RestoreUserCommand(
                id,
                dto,
                _auditContext.IpAddress ?? "Unknown",
                _auditContext.UserAgent ?? "Unknown");

            await _mediator.Send(command);
            return NoContent();
        }


        [HttpPatch("activate")]
        public async Task<ActionResult> ActivateUser(
            [FromQuery] int UserId,
            [FromQuery] int? adminId = null)
        {
            var command = new ActivateUserCommand(UserId, adminId);

            await _mediator.Send(command);
            return NoContent();
        }


        [HttpPatch("deactivate")]
        public async Task<ActionResult> DeActivateUser(
            [FromQuery] int UserId,
            [FromQuery] int? adminId = null)
        {
            var command = new DeActivateUserCommand(UserId, adminId);

            await _mediator.Send(command);
            return NoContent();
        }
    }
}
