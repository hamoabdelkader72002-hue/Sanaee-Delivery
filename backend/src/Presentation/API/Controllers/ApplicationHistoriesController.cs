using API.Authorization;
using Asp.Versioning;
using Core.Application.Features.ApplicationHistories.Dtos;
using Core.Application.Features.ApplicationHistories.Queries.GetProviderApplicationHistories;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/[controller]")]
    public class ApplicationHistoriesController : ControllerBase
    {
        private readonly ISender _mediator;

        public ApplicationHistoriesController(ISender mediator)
        {
            _mediator = mediator;
        }


        // سجلات حالة طلب الانضمام تُنشأ فقط من ProviderApplicationWorkflowService
        // بعد تغيير المستندات؛ لا يوجد endpoint لإنشاء حالة يدوية.
        [HttpGet("{ProviderId}")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult<GetApplicationHistoriesDto>> GetProviderApplicationHistories(int ProviderId)
        {
            var query = new GetProviderApplicationHistoriesQuery(ProviderId);

            var histories = await _mediator.Send(query);
            return Ok(histories);
        }
    }
}
