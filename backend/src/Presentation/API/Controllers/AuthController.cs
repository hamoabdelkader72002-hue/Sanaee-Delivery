using Asp.Versioning;
using Core.Application.Features.Customers.Commands.CreateCustomer;
using Core.Application.Features.Providers.Commands.CreateProvider;
using Core.Application.Resources;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    /// <summary>
    /// مسارات التسجيل الذاتي (عميل / مزوّد).
    /// تُعيد استخدام أوامر الإنشاء الموجودة كما هي بلا أي منطق مكرر.
    /// </summary>
    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/auth")]
    [AllowAnonymous]
    public class AuthController : ControllerBase
    {
        private readonly ISender _mediator;

        public AuthController(ISender mediator)
        {
            _mediator = mediator;
        }


        [HttpPost("register/customer")]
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


        [HttpPost("register/provider")]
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
    }
}
