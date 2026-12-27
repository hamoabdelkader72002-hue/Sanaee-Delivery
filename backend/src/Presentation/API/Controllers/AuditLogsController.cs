using API.Authorization;
using Asp.Versioning;
using Core.Application.Features.AuditLogs.Dtos;
using Core.Application.Features.AuditLogs.Queries.GetAuditLogs;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(AuthPolicies.AdminOnly)]
    public class AuditLogsController : ControllerBase
    {
        private readonly ISender _mediator;

        public AuditLogsController(ISender mediator)
        {
            _mediator = mediator;
        }

        /// <summary>
        /// سجل العمليات الحساسة للطلبات (للأدمن فقط).
        /// GET /api/AuditLogs?pageNumber=1&amp;pageSize=20
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<AuditLogPageDto>> GetAuditLogs(
            [FromQuery] GetAuditLogsQuery query,
            CancellationToken cts)
        {
            var result = await _mediator.Send(query, cts);
            return Ok(result);
        }
    }
}