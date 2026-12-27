using Asp.Versioning;
using Core.Application.Features.ProviderStatusHistories.Commands.CreateProviderStatusHistory;
using Core.Application.Features.ProviderStatusHistories.Queries.GetProviderStatusHistories;
using Core.Application.Features.ProviderStatusHistories.Dto;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Application.Common.Contracts;
using Microsoft.AspNetCore.Authorization;
using API.Authorization;

namespace API.Controllers
{
    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/[controller]")]
    public class ProviderStatusHistories : ControllerBase
    {
        private readonly ISender _mediator;
        private readonly ICurrentUserService _currentUser;
        public ProviderStatusHistories(ISender mediator, ICurrentUserService currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }


        // Auditing the changes in Provider Stauts by Admin
        [HttpPost]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult> CreateProviderStatusHistory(ProviderStatusHistoryDto dto)
        {
            var adminId = _currentUser.GetRequiredUserId();

            var command = new CreateProviderStatusHistoryCommand(dto, adminId);

            int historyId = await _mediator.Send(command);
            return Created(string.Empty, new { Id = historyId, Message = UserMessages.ProviderStatusHistoryCreated });
        }


        // Get all Status Histories for a Provider to show it to Admin
        [HttpGet("{ProviderId}")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult<IReadOnlyList<GetProviderStatusHistoriesDto>>> GetProviderStatusHistories(int ProviderId)
        {
            var query = new GetProviderStatusHistoriesQuery(ProviderId);

            var histories = await _mediator.Send(query);
            return Ok(histories);
        }
    }
}
