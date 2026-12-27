using API.Authorization;
using Application.Common.Contracts;
using Asp.Versioning;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Models;
using Core.Application.Features.Customers.Dtos;
using Core.Application.Features.Customers.Queries.GetAllCustomersForAdmin;
using Core.Application.Features.Customers.Queries.GetCustomerById;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/[controller]")]
    public class CustomersController : ControllerBase
    {
        private readonly ISender _mediator;
        private readonly ICurrentUserService _currentUser;

        public CustomersController(ISender mediator, ICurrentUserService currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }


        [HttpGet("{id}")]
        [Authorize]
        public async Task<ActionResult<GetCustomerDto>> GetCustomerById(int id)
        {
            // التفويض التفصيلي (أدمن / العميل نفسه / مزوّد له طلب مع هذا العميل) داخل الـHandler.
            var query = await _mediator.Send(new GetCustomerByIdQuery(id));
            return Ok(query);
        }


        [HttpGet("admin")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult<PagedResult<UserDto>>> GetAllCustomers([FromQuery] GetAllCustomersForAdminQuery query)
        {
            var result = await _mediator.Send(query);
            return Ok(result);
        }
    }
}