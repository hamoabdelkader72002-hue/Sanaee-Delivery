using Asp.Versioning;
using API.Contracts;
using Core.Application.Common.Models;
using Core.Application.Features.Orders.Commands.CancelOrderByAdmin;
using Core.Application.Features.Orders.Commands.CancelOrderByCustomer;
using Core.Application.Features.Orders.Commands.CancelOrderByProvider;
using Core.Application.Features.Orders.Commands.CompleteOrder;
using Core.Application.Features.Orders.Commands.CreateOrder;
using Core.Application.Features.Orders.Commands.InProgressOrder;
using Core.Application.Features.Orders.Commands.RequestOrderAmendment;
using Core.Application.Features.Orders.Commands.RespondToOrderAmendment;
using Core.Application.Features.Orders.Dtos;
using Core.Domain.Enums;
using Core.Application.Features.Orders.Queries.GetAllOrdersByCustomer;
using Core.Application.Features.Orders.Queries.GetAllOrdersForAdmin;
using Core.Application.Features.Orders.Queries.GetOrderAmendments;
using Core.Application.Features.Orders.Queries.GetOrderById;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/[controller]")]
    public class OrdersController : ControllerBase
    {
        private readonly ISender _mediator;

        public OrdersController(ISender mediator)
        {
            _mediator = mediator;
        }



        [HttpPost("{UserId}")]
        public async Task<ActionResult> CreateOrder([FromBody] CreateOrderDto dto, int UserId)
        {
            var command = new CreatedOrderCommand(dto, UserId);

            var result = await _mediator.Send(command);
            return CreatedAtAction(nameof(GetOrderById), new {OrderId = result}, new { OrderId = result, message = UserMessages.OrderCreated });
        }



        [HttpGet("{OrderId}")]
        public async Task<ActionResult<GetOrderDto>> GetOrderById(int OrderId)
        {
            var query = new GetOrderByIdQuery(OrderId);

            var result = await _mediator.Send(query);
            return Ok(result);
        }


        [HttpGet("customer/{CustomerId}")]
        public async Task<ActionResult<IReadOnlyList<GetAllOrdersForCustomerDto>>> GetAllOrdersByCustomer(
            int CustomerId,
            [FromQuery] string? searchTerm = null,
            [FromQuery] OrderStatus? status = null,
            [FromQuery] int? categoryId = null,
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null)
        {
            var query = new GetAllOrdersByCustomerQuery(
                CustomerId,
                searchTerm,
                status,
                categoryId,
                fromDate,
                toDate);

            var result = await _mediator.Send(query);
            return Ok(result);
        }



        [HttpPatch("customer-cancel")]
        public async Task<ActionResult> CancelOrderByCustomer([FromBody] CancelOrderByCustomerCommand command)
        {
            await _mediator.Send(command);
            return NoContent();
        }



        [HttpPatch("provider-cancel")]
        public async Task<ActionResult> CancelOrderByProvider([FromBody] CancelOrderByProviderCommand command)
        {
            await _mediator.Send(command);
            return NoContent();
        }



        [HttpPatch("admin-cancel")]
        public async Task<ActionResult> CancelOrderByAdmin([FromBody] CancelOrderByAdminCommand command)
        {

            await _mediator.Send(command);
            return NoContent();
        }



        [HttpPatch("inprogress/{OrderId}")]
        public async Task<ActionResult> InProgressOrder( int OrderId)
        {
            var command = new InProgressOrderCommand(OrderId);


            await _mediator.Send(command);
            return NoContent();
        }



        [HttpPatch("complete/{OrderId}")]
        public async Task<ActionResult> CompleteOrder(int OrderId)
        {
            var command = new CompleteOrderCommand(OrderId);

            await _mediator.Send(command);
            return NoContent();
        }


        [HttpGet("admin")]
        public async Task<ActionResult<PagedResult<GetAllOrdersDto>>> GetAllOrdersForAdminQuery([FromQuery] GetAllOrdersForAdminQuery query)
        {
            var result = await _mediator.Send(query);
            return Ok(result);
        }


        // ===== تعديل اتفاق الطلب =====

        [HttpGet("{orderId}/amendments")]
        public async Task<ActionResult> GetOrderAmendments(int orderId)
        {
            var result = await _mediator.Send(new GetOrderAmendmentsQuery(orderId));
            return Ok(result);
        }


        [HttpPost("{orderId}/amendments")]
        public async Task<ActionResult> RequestAmendment(int orderId, [FromBody] RequestAmendmentRequest request)
        {
            var command = new RequestOrderAmendmentCommand(
                orderId,
                request.LaborCost,
                request.MaterialCost,
                request.Reason,
                request.Photos,
                request.RequestedByUserId,
                request.RequestedByRole);

            var id = await _mediator.Send(command);
            return Created(string.Empty, new { AmendmentId = id });
        }


        [HttpPost("amendments/{amendmentId}/approve")]
        public async Task<ActionResult> ApproveAmendment(int amendmentId, [FromBody] RespondAmendmentRequest request)
        {
            await _mediator.Send(new RespondToOrderAmendmentCommand(
                amendmentId,
                request.ResponderUserId,
                Approve: true,
                request.Note));

            return NoContent();
        }


        [HttpPost("amendments/{amendmentId}/reject")]
        public async Task<ActionResult> RejectAmendment(int amendmentId, [FromBody] RespondAmendmentRequest request)
        {
            await _mediator.Send(new RespondToOrderAmendmentCommand(
                amendmentId,
                request.ResponderUserId,
                Approve: false,
                request.Note));

            return NoContent();
        }
    }
}
