using Asp.Versioning;
using API.Contracts;
using API.Authorization;
using Application.Common.Contracts;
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
using Core.Application.Features.Orders.Queries.GetProviderOrders;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace API.Controllers
{
    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/[controller]")]
    public class OrdersController : ControllerBase
    {
        private readonly ISender _mediator;
        private readonly ICurrentUserService _currentUser;

        public OrdersController(ISender mediator, ICurrentUserService currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }


        [HttpPost]
        [Authorize(AuthPolicies.CustomerOnly)]
        public async Task<ActionResult> CreateOrder([FromBody] CreateOrderDto dto)
        {
            var userId = _currentUser.GetRequiredUserId();

            var command = new CreatedOrderCommand(dto, userId);

            var result = await _mediator.Send(command);
            return CreatedAtAction(nameof(GetOrderById), new { OrderId = result }, new { OrderId = result, message = UserMessages.OrderCreated });
        }


        /// <summary>طلبات المزوّد: المتاحة (Pending) + الطلبات التي فاز بعرضها.</summary>
        [HttpGet("provider")]
        [Authorize(AuthPolicies.ProviderOnly)]
        public async Task<ActionResult<PagedResult<GetAllOrdersDto>>> GetProviderOrders(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 100)
        {
            var result = await _mediator.Send(new GetProviderOrdersQuery(pageNumber, pageSize));
            return Ok(result);
        }


        [HttpGet("{OrderId}")]
        [Authorize]
        public async Task<ActionResult<GetOrderDto>> GetOrderById(int OrderId)
        {
            var query = new GetOrderByIdQuery(OrderId);

            var result = await _mediator.Send(query);
            return Ok(result);
        }


        [HttpGet("customer/{CustomerId}")]
        [Authorize]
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
        [Authorize(AuthPolicies.CustomerOnly)]
        public async Task<ActionResult> CancelOrderByCustomer([FromBody] CancelOrderByCustomerCommand command)
        {
            await _mediator.Send(command);
            return NoContent();
        }


        [HttpPatch("provider-cancel")]
        [Authorize(AuthPolicies.ProviderOnly)]
        public async Task<ActionResult> CancelOrderByProvider([FromBody] CancelOrderByProviderCommand command)
        {
            await _mediator.Send(command);
            return NoContent();
        }


        [HttpPatch("admin-cancel")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult> CancelOrderByAdmin([FromBody] CancelOrderByAdminCommand command)
        {
            await _mediator.Send(command);
            return NoContent();
        }


        [HttpPatch("inprogress/{OrderId}")]
        [Authorize(AuthPolicies.ProviderOnly)]
        public async Task<ActionResult> InProgressOrder(int OrderId)
        {
            var command = new InProgressOrderCommand(OrderId);

            await _mediator.Send(command);
            return NoContent();
        }


        [HttpPatch("complete/{OrderId}")]
        [Authorize(AuthPolicies.ProviderOnly)]
        public async Task<ActionResult> CompleteOrder(int OrderId)
        {
            var command = new CompleteOrderCommand(OrderId);

            await _mediator.Send(command);
            return NoContent();
        }


        [HttpGet("admin")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult<PagedResult<GetAllOrdersDto>>> GetAllOrdersForAdminQuery([FromQuery] GetAllOrdersForAdminQuery query)
        {
            var result = await _mediator.Send(query);
            return Ok(result);
        }


        // ===== التعديلات على الطلب =====

        [HttpGet("{orderId}/amendments")]
        [Authorize]
        public async Task<ActionResult> GetOrderAmendments(int orderId)
        {
            var result = await _mediator.Send(new GetOrderAmendmentsQuery(orderId));
            return Ok(result);
        }


        [HttpPost("{orderId}/amendments")]
        [Authorize]
        public async Task<ActionResult> RequestAmendment(int orderId, [FromBody] RequestAmendmentRequest request)
        {
            var command = new RequestOrderAmendmentCommand(
                orderId,
                request.LaborCost,
                request.MaterialCost,
                request.Reason,
                request.Photos,
                request.RequestedByRole);

            var id = await _mediator.Send(command);
            return Created(string.Empty, new { AmendmentId = id });
        }


        [HttpPost("amendments/{amendmentId}/approve")]
        [Authorize]
        public async Task<ActionResult> ApproveAmendment(int amendmentId, [FromBody] RespondAmendmentRequest request)
        {
            await _mediator.Send(new RespondToOrderAmendmentCommand(
                amendmentId,
                Approve: true,
                request.Note));

            return NoContent();
        }


        [HttpPost("amendments/{amendmentId}/reject")]
        [Authorize]
        public async Task<ActionResult> RejectAmendment(int amendmentId, [FromBody] RespondAmendmentRequest request)
        {
            await _mediator.Send(new RespondToOrderAmendmentCommand(
                amendmentId,
                Approve: false,
                request.Note));

            return NoContent();
        }
    }
}