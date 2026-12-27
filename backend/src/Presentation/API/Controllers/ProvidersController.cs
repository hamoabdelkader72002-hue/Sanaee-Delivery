using API.Authorization;
using Application.Common.Contracts;
using Asp.Versioning;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Models;
using Core.Application.Features.Providers.Commands.ChangeAvailability;
using Core.Application.Features.Providers.Dtos;
using Core.Application.Features.Providers.Queries.GetAllProviders;
using Core.Application.Features.Providers.Queries.GetProviderById;
using Core.Application.Features.Providers.Queries.GetProviderByIdForAdmin;
using Core.Application.Features.Providers.Queries.GetProviderPublicInfo;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/[controller]")]
    public class ProvidersController : ControllerBase
    {
        private readonly ISender _mediator;
        private readonly ICurrentUserService _currentUser;

        public ProvidersController(ISender mediator, ICurrentUserService currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }


        [HttpPatch("{Id}")]
        [Authorize(AuthPolicies.ProviderOnly)]
        public async Task<ActionResult> ChangeAvailability(int Id)
        {
            // المزوّد يغيّر حالة توفّره هو فقط
            if (_currentUser.ProviderId != Id)
                throw new ForbiddenAccessException("لا تملك صلاحية تعديل حالة مزوّد آخر.");

            var command = new ChangeAvailabilityCommand(Id);
            await _mediator.Send(command);
            return NoContent();
        }


        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<PagedResult<GetAllProvidersDto>>> GetAllProviders([FromQuery] GetAllProvidersQuery query)
        {
            var result = await _mediator.Send(query);
            return Ok(result);
        }


        [HttpGet("{Id}")]
        [AllowAnonymous]
        public async Task<ActionResult<ProviderDto>> GetProviderById(int Id)
        {
            var query = new GetProviderByIdQuery(Id);

            var result = await _mediator.Send(query);
            return Ok(result);
        }


        /// <summary>ملف المزوّد الحالي (صاحب التوكن).</summary>
        [HttpGet("me")]
        [Authorize(AuthPolicies.ProviderOnly)]
        public async Task<ActionResult<GetProviderForAdminDto>> GetMyProviderProfile()
        {
            var providerId = _currentUser.ProviderId
                ?? throw new ForbiddenAccessException("هذا الحساب ليس حساب مزوّد.");

            var result = await _mediator.Send(new GetProviderByIdForAdminQurey(providerId));
            return Ok(result);
        }


        /// <summary>البيانات العامة للمزوّد (بدون الرقم القومي) للعملاء.</summary>
        [HttpGet("{id}/public")]
        [Authorize]
        public async Task<ActionResult<ProviderPublicDto>> GetProviderPublic(int id)
        {
            var result = await _mediator.Send(new GetProviderPublicInfoQuery(id));
            return Ok(result);
        }


        [HttpGet("admin/{id}")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult<GetProviderForAdminDto>> GetProviderByIdForAdmin(int id)
        {
            var query = new GetProviderByIdForAdminQurey(id);

            var result = await _mediator.Send(query);
            return Ok(result);
        }
    }
}