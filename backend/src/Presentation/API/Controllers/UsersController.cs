using API.Authorization;
using Application.Common.Contracts;
using Asp.Versioning;
using Core.Application.Common.Contracts;
using Core.Application.Features.Users.Commands.ActivateUser;
using Core.Application.Features.Users.Commands.DeActivateUser;
using Core.Application.Features.Users.Commands.DeleteUser;
using Core.Application.Features.Users.Commands.RestoreUser;
using Core.Application.Features.Users.Commands.UpdateUser;
using Core.Application.Features.Users.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/[controller]")]
    public class UsersController : ControllerBase
    {
        private readonly ISender _mediator;
        private readonly IAuditContext _auditContext;
        private readonly ICurrentUserService _currentUser;

        public UsersController(ISender mediator, IAuditContext auditContext, ICurrentUserService currentUser)
        {
            _mediator = mediator;
            _auditContext = auditContext;
            _currentUser = currentUser;
        }


        [HttpPut]
        [Authorize]
        public async Task<ActionResult> UpdateUser([FromBody] UpdateUserDto dto)
        {
            int id = _currentUser.GetRequiredUserId();
            var command = new UpdateUserCommand(id, dto);

            await _mediator.Send(command);
            return NoContent();
        }


        [HttpDelete]
        [Authorize]
        public async Task<ActionResult> DeleteUser()
        {
            int id = _currentUser.GetRequiredUserId();

            var command = new DeleteUserCommand(
                id,
                _auditContext.IpAddress ?? "Unknown",
                _auditContext.UserAgent ?? "Unknown");

            await _mediator.Send(command);
            return NoContent();
        }


        [HttpPatch]
        [Authorize]
        public async Task<ActionResult> RestoreUser([FromBody] CheckAcountDto dto)
        {
            int id = _currentUser.GetRequiredUserId();

            var command = new RestoreUserCommand(
                id,
                dto,
                _auditContext.IpAddress ?? "Unknown",
                _auditContext.UserAgent ?? "Unknown");

            await _mediator.Send(command);
            return NoContent();
        }


        [HttpPatch("activate/{targetUserId}")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult> ActivateUser(int targetUserId)
        {
            var command = new ActivateUserCommand(targetUserId, null);

            await _mediator.Send(command);
            return NoContent();
        }


        [HttpPatch("deactivate/{targetUserId}")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult> DeActivateUser(int targetUserId)
        {
            var command = new DeActivateUserCommand(targetUserId, null);

            await _mediator.Send(command);
            return NoContent();
        }
    }
}
