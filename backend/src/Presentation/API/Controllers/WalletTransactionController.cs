using API.Authorization;
using Asp.Versioning;
using Core.Application.Common.Models;
using Core.Domain.Enums;
using Core.Application.Features.WalletTransactions.Commands.CreateWalletTransaction;
using Core.Application.Features.WalletTransactions.Dtos;
using Core.Application.Features.WalletTransactions.Queries.GetAllTransactionsByWalletId;
using Core.Application.Features.WalletTransactions.Queries.GetAllWalletTransactionsByAdmin;
using Core.Application.Features.WalletTransactions.Queries.GetTransactionById;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/[controller]")]
    [Route("api/WalletTransactions")]
    public class WalletTransactionController : ControllerBase
    {
        private readonly ISender _mediator;

        public WalletTransactionController(ISender mediator)
        {
            _mediator = mediator;
        }


        [HttpPost]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult> CreateWalletTransaction([FromBody] CreateWalletTransactionCommand command)
        {
            var id = await _mediator.Send(command);
            return Created(string.Empty, new { Id = id, Message = UserMessages.WalletTransactionCreated });
        }


        [HttpGet("admin")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult<PagedResult<GetWalletTransactionDto>>> GetAllWalletTransactionsByAdmin([FromQuery] GetAllWalletTransactionsByAdminQuery command)
        {
            var result = await _mediator.Send(command);
            return Ok(result);
        }


        [HttpGet("wallet/{id}")]
        [Authorize]
        public async Task<ActionResult<IReadOnlyList<GetWalletTransactionDto>>> GetAllTransactionsByWalletId(
            int id,
            [FromQuery] TransactionType? type = null,
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null)
        {
            var query = new GetAllTransactionsByWalletIdQuery(id, type, fromDate, toDate);

            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpGet("{id}")]
        [Authorize]
        public async Task<ActionResult<GetWalletTransactionDto>> GetTransactionById(int id)
        {
            var command = new GetTransactionByIdQuery(id);
            var result = await _mediator.Send(command);
            return Ok(result);
        }
    }
}