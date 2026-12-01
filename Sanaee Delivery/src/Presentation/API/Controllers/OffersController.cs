using Asp.Versioning;
using Core.Application.Features.Offers.Commands.AcceptOffer;
using Core.Application.Features.Offers.Commands.CancelOffer;
using Core.Application.Features.Offers.Commands.CreateOffer;
using Core.Application.Features.Offers.Commands.RejectOffer;
using Core.Application.Features.Offers.Dtos;
using Core.Application.Features.Offers.Queries.GetAcceptedOffer;
using Core.Application.Features.Offers.Queries.GetAllOffersForOrder;
using Core.Application.Features.Offers.Queries.GetOfferById;
using Core.Application.Features.Orders.Queries.GetOrderById;
using Core.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/[controller]")]
    public class OffersController : ControllerBase
    {
        private readonly ISender _mediator;

        public OffersController(ISender mediator)
        {
            _mediator = mediator;
        }


        [HttpGet("accepted")]
        public async Task<ActionResult<GetOfferDto>> GetAcceptedOffer([FromQuery] int OrderId)
        {
            var query = new GetAcceptedOfferQuery(OrderId);

            var result = await _mediator.Send(query);
            return Ok(result);
        }


        [HttpGet("{OfferId}")]
        public async Task<ActionResult<GetOfferDto>> GetOfferById(int OfferId)
        {
            var query = new GetOfferByIdQuery(OfferId);

            var result = await _mediator.Send(query);
            return Ok(result);
        }


        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<GetAllOffersForOrderDto>>> GetAllOffersForOrder([FromQuery] int OrderId)
        {
            var query = new GetAllOffersForOrderQuery(OrderId);

            var result = await _mediator.Send(query);
            return Ok(result);
        }



        [HttpPost]
        public async Task<ActionResult> CreateOffer([FromBody] CreateOfferCommand command)
        {
            var result = await _mediator.Send(command);
            return CreatedAtAction(nameof(GetOfferById), new { OfferId = result }, new { id = result, message = UserMessages.OfferCreated });
        }



        [HttpPatch("reject/{OfferId}")]
        public async Task<ActionResult<IReadOnlyList<GetAllOffersForOrderDto>>> RejectOffer(int OfferId)
        {
            var command = new RejectOfferCommand(OfferId);

            await _mediator.Send(command);
            return NoContent();
        }



        [HttpPatch("cancel/{OfferId}")]
        public async Task<ActionResult<IReadOnlyList<GetAllOffersForOrderDto>>> CancelOffer(int OfferId)
        {
            var command = new CancelOfferCommand(OfferId);

            await _mediator.Send(command);
            return NoContent();
        }



        [HttpPatch("accept/{OfferId}")]
        public async Task<ActionResult<IReadOnlyList<GetAllOffersForOrderDto>>> AcceptOffer(int OfferId)
        {
            var command = new AcceptOfferCommand(OfferId);

            await _mediator.Send(command);
            return NoContent();
        }
    }
}
