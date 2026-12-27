using API.Authorization;
using Asp.Versioning;
using Application.Features.CancellationReasons.Commands.CreateCancelationReason;
using Application.Features.CancellationReasons.Dto;
using Core.Application.Features.CancellationReasons.Commands.ActivateCancelationReason;
using Core.Application.Features.CancellationReasons.Commands.DeactivateCacelationReason;
using Core.Application.Features.CancellationReasons.Commands.UpdateCancelationReason;
using Core.Application.Features.CancellationReasons.Dto;
using Core.Application.Features.CancellationReasons.Queries.GetAdminCancelationReasons;
using Core.Application.Features.CancellationReasons.Queries.GetAllCancelationReasonByAdmin;
using Core.Application.Features.CancellationReasons.Queries.GetCancelationReasonById;
using Core.Application.Features.CancellationReasons.Queries.GetCustomerCancelationReasons;
using Core.Application.Features.CancellationReasons.Queries.GetProviderCancelationReasons;
using Core.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/[controller]")]
    [Route("api/CancellationReasons")]
    public class CancelationReasonController : ControllerBase
    {
        private readonly ISender _mediator;

        public CancelationReasonController(ISender mediator)
        {
            _mediator = mediator;
        }


        [HttpGet("{ReasonId}")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult<GetCancelationReasonByIdDto>> GetCancelationReasonById(int ReasonId)
        {
            var query = new GetCancelationReasonByIdQuery(ReasonId);

            var result = await _mediator.Send(query);
            return Ok(result);
        }


        [HttpGet]
        [Authorize]
        public async Task<ActionResult<IReadOnlyList<CancelationReason>>> GetAllCancelationReasonByAdmin()
        {
            var query = new GetAllCancelationReasonByAdminQuery();

            var result = await _mediator.Send(query);
            return Ok(result);
        }


        [HttpGet("customer-reasons")]
        [Authorize]
        public async Task<ActionResult<IReadOnlyList<GetUserCancelationReasonDto>>> GetCustomerCancelationReasons()
        {
            var query = new GetCustomerCancelationReasonsQuery();

            var result = await _mediator.Send(query);
            return Ok(result);
        }


        [HttpGet("provider-reasons")]
        [Authorize]
        public async Task<ActionResult<IReadOnlyList<GetUserCancelationReasonDto>>> GetProviderCancelationReasons()
        {
            var query = new GetProviderCancelationReasonQuery();

            var result = await _mediator.Send(query);
            return Ok(result);
        }


        [HttpGet("Admin-reasons")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult<IReadOnlyList<GetUserCancelationReasonDto>>> GetAdminCancelationReasons()
        {
            var query = new GetAdminCancelationReasonsQuery();

            var result = await _mediator.Send(query);
            return Ok(result);
        }


        [HttpPost]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult> CreateCancelationReason([FromBody] CreateCancelationReasonCommand command)
        {
            var result = await _mediator.Send(command);
            return CreatedAtAction(nameof(GetCancelationReasonById), new { ReasonId = result }, new { id = result, message = UserMessages.CancelationReasonCreated });
        }


        [HttpPut]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult> UpdateCancelationReason([FromBody] UpdateCancelationReasonCommand command)
        {
            await _mediator.Send(command);
            return NoContent();
        }


        [HttpPatch("Activate/{ReasonId}")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult> ActivateCancelationReason(int ReasonId)
        {
            var command = new ActivateCancelationReasonCommand(ReasonId);

            await _mediator.Send(command);
            return NoContent();
        }


        [HttpPatch("Deactivate/{ReasonId}")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult> DeactivateCancelationReason(int ReasonId)
        {
            var command = new DeactivateCancelationReasonCommand(ReasonId);

            await _mediator.Send(command);
            return NoContent();
        }
    }
}