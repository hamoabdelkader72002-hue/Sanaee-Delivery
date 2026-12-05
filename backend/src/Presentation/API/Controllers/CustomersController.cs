using Asp.Versioning;
using Core.Application.Features.Customers.Queries.GetAllCustomersForAdmin;
using Core.Application.Features.Customers.Queries.GetCustomerById;
using Core.Application.Features.Customers.Dtos;
using Core.Application.Common.Models;
using Microsoft.AspNetCore.Mvc;
using MediatR;

namespace API.Controllers
{
    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/[controller]")]
    public class CustomersController : ControllerBase
    {
        private readonly ISender _mediator;

        public CustomersController(ISender mediator)
        {
            _mediator = mediator;
        }


        [HttpGet("{id}")]
        public async Task<ActionResult<GetCustomerDto>> GetCustomerById(int id)
        {
            var query = await _mediator.Send(new GetCustomerByIdQuery(id));
            return Ok(query);
        }



        [HttpGet("admin")]
        public async Task<ActionResult<PagedResult<UserDto>>> GetAllCustomers([FromQuery] GetAllCustomersForAdminQuery query)
        {
            var result = await _mediator.Send(query);
            return Ok(result);
        }
    }
}
