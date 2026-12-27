using Asp.Versioning;
using Core.Application.Features.UserPhones.Commands.DeleteUserPhone;
using Core.Application.Features.UserPhones.Commands.SendPhoneOtp;
using Core.Application.Features.UserPhones.Commands.SetDefaultPhone;
using Core.Application.Features.UserPhones.Commands.VerifyPhoneOtp;
using Core.Application.Features.UserPhones.Dto;
using Core.Application.Features.UserPhones.Queries.GetDefaultPhone;
using Core.Application.Features.UserPhones.Queries.GetUserPhones;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace API.Controllers
{

    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/[controller]")]
    public class UserPhonesController : ControllerBase
    {
        private readonly ISender _mediator;
        public UserPhonesController(ISender mediator)
        {
            _mediator = mediator;
        }


        [AllowAnonymous]
        [HttpPost("send-otp")]
        [EnableRateLimiting("otp-ip")]
        public async Task<IActionResult> SendPhoneOtp([FromBody] SendphoneOtpCommand command)
        {
            var result = await _mediator.Send(command);
            return Ok(new { message = result });
        }


        [HttpPost("verify-otp")]
        [EnableRateLimiting("otp-ip")]
        
        public async Task<IActionResult> VerifyPhoneOtp([FromBody] VerifyOtpDto dto)
        {
            //var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var command = new VerifyPhoneOtpCommand(dto.PhoneNumber, dto.Code);

            await _mediator.Send(command);
            return Created
                (
                    string.Empty,
                    new { message = UserMessages.PhoneUpdated }
                );
        }


        [HttpDelete]
        [Authorize]
        public async Task<IActionResult> DeleteUserPhone([FromQuery] int PhoneId)
        {
            var command = new DeleteUserPhoneCommand(PhoneId);

            await _mediator.Send(command);
            return NoContent();
        }


        [HttpGet("{id}")]
        [Authorize]
        public async Task<ActionResult<IReadOnlyList<GetUserPhonesDto>>> GetUserPhones(int id)
        {
            var query = new GetUserPhonesQuery(id);

            var result = await _mediator.Send(query);
            return Ok(result);
        }



        [HttpGet("default/{id}")]
        [Authorize]
        public async Task<ActionResult<GetUserPhonesDto?>> GetDefaultPhone(int id)
        {
            var query = new GetDefaultPhoneQuery(id);

            var result = await _mediator.Send(query);

            // JsonResult صريح حتى يبقى الرد 200 مع body = null،
            // بدل أن يحوّله formatter الـ MVC الافتراضي إلى 204.
            return new JsonResult(result) { StatusCode = StatusCodes.Status200OK };
        }


        [HttpPatch("set-default")]
        [Authorize]
        public async Task<ActionResult<IReadOnlyList<GetUserPhonesDto>>> SetDefaultPhone([FromQuery] int PhoneId)
        {
            var command = new SetDefaultPhoneCommand(PhoneId);

            await _mediator.Send(command);
            return NoContent();
        }
    }
}
