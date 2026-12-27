using Application.Common.Contracts;
using Asp.Versioning;
using Core.Application.Features.Auth.Commands.ChangePassword;
using Core.Application.Features.Auth.Commands.Login;
using Core.Application.Features.Auth.Commands.Logout;
using Core.Application.Features.Auth.Commands.RefreshTokens;
using Core.Application.Features.Auth.Dtos;
using Core.Application.Features.Customers.Commands.CreateCustomer;
using Core.Application.Features.Providers.Commands.CreateProvider;
using Core.Application.Resources;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace API.Controllers
{
    /// <summary>
    /// مسارات التسجيل الذاتي (عميل / مزوّد).
    /// تُعيد استخدام أوامر الإنشاء الموجودة كما هي بلا أي منطق مكرر.
    /// </summary>
    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly ISender _mediator;
        private readonly ICurrentUserService _currentUser;
        public AuthController(ISender mediator, ICurrentUserService currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }


        [AllowAnonymous]
        [HttpPost("register/customer")]
        [EnableRateLimiting("auth-ip")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult> RegisterCustomer([FromBody] CreateCustomerCommand command)
        {
            var userId = await _mediator.Send(command);

            return CreatedAtAction(
                "GetCustomerById",
                "Customers",
                new { id = userId },
                new { id = userId, message = UserMessages.CustomerCreated });
        }


        [AllowAnonymous]
        [HttpPost("register/provider")]
        [EnableRateLimiting("auth-ip")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult> RegisterProvider([FromBody] CreateProviderCommand command)
        {
            var providerId = await _mediator.Send(command);

            return CreatedAtAction(
                "GetProviderById",
                "Providers",
                new { Id = providerId },
                new { id = providerId, message = UserMessages.ProviderCreated });
        }


        [AllowAnonymous]
        [HttpPost("login")]
        [EnableRateLimiting("auth-ip")]
        [ProducesResponseType(typeof(AuthResultDto), StatusCodes.Status200OK)]
        public async Task<ActionResult<AuthResultDto>> Login([FromBody] LoginCommand command)
        {
            var result = await _mediator.Send(command);

            return Ok(result);
        }


        [AllowAnonymous]
        [HttpPost("refresh")]
        [EnableRateLimiting("auth-ip")]
        [ProducesResponseType(typeof(AuthResultDto), StatusCodes.Status200OK)]
        public async Task<ActionResult<AuthResultDto>> Refresh([FromBody] RefreshTokensCommand command)
        {
            var result = await _mediator.Send(command);

            return Ok(result);
        }

        [HttpPost("change-password")]
        [Authorize]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
        {
            int userId = _currentUser.GetRequiredUserId();  // من الـ Claims لا من العميل
            await _mediator.Send(new ChangePasswordCommand(userId, request.NewPassword, request.OldPassword));
            return NoContent();
        }


        [Authorize]
        [HttpPost("logout")]
        public async Task<IActionResult> Logout([FromBody] LogoutCommand command)
        {
            await _mediator.Send(command);

            return NoContent();
        }
    }

    public sealed record ChangePasswordRequest(string OldPassword, string NewPassword);
}
