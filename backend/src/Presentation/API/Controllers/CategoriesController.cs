using Asp.Versioning;
using Core.Application.Common.Models;
using Core.Application.Features.Categories.Commands.DeactivateCategory;
using Core.Application.Features.Categories.Commands.ActivateCategory;
using Core.Application.Features.Categories.Commands.RestoreCategory;
using Core.Application.Features.Categories.Queries.GetAllCategories;
using Core.Application.Features.Categories.Commands.CreateCategory;
using Core.Application.Features.Categories.Commands.DeleteCategory;
using Core.Application.Features.Categories.Commands.UpdateCategory;
using Core.Application.Features.Categories.Queries.GetCategoryById;
using Core.Application.Features.Categories.Dtos;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Core.Application.Features.Categories.Queries.GetCategoryByIdForAdmin;
using Core.Application.Common.Contracts;
using API.Services;
using Microsoft.AspNetCore.Authorization;
using API.Authorization;

namespace API.Controllers
{
    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/[controller]")]
    public class CategoriesController : ControllerBase
    {
        private readonly ISender _mediator;
        private readonly IAuditContext _auditContext;

        public CategoriesController(ISender mediator, IAuditContext auditContext)
        {
            _mediator = mediator;
            _auditContext = auditContext;
        }


        [HttpPost]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult> CreateCategory([FromBody] CreateCategoryCommand command)
        {
            int CategoryId = await _mediator.Send(command);
            return CreatedAtAction
                   (
                        nameof(GetCategoryById),
                        new {id = CategoryId},
                        new {id = CategoryId, message = UserMessages.CategoryCreated}
                   );
        }



        [HttpPut("{id}")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult> UpdateCategory(
            int id,
            [FromBody] CategoryDto dto)
        {
            var command = new UpdateCategoryCommand(id, dto);

            await _mediator.Send(command);
            return NoContent();
        }



        [HttpDelete("{id}")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult> DeleteCategory(int id)
        {
            var command = new DeleteCategoryCommand(id);

            await _mediator.Send(command);
            return NoContent();
        }



        [HttpPatch("{id}")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult> RestoreCategory(int id)
        {
            var command = new RestoreCategoryCommand(id);

            await _mediator.Send(command);
            return NoContent();
        }



        [HttpPatch("activate/{id}")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult> ActivateCategory(int id)
        {
            var command = new ActivateCategoryCommand(id);

            await _mediator.Send(command);
            return NoContent();
        }



        [HttpPatch("deactivate/{id}")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult> DeactivateCategory(int id)
        {
            var command = new DeactivateCategoryCommand(id);

            await _mediator.Send(command);
            return NoContent();
        }



        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<ActionResult<GetCategoryDto>> GetCategoryById(int id)
        {
            var query = new GetCategoryByIdQuery(id);

            var result = await _mediator.Send(query);
            return Ok(result);
        }


        [HttpGet("admin/{id}")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult<GetCategoryByAdminDto>> GetCategoryByIdForAdmin(int id)
        {
            var query = new GetCategoryByIdForAdminQuery(id);

            var result = await _mediator.Send(query);
            return Ok(result);
        }



        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<GetCategoryDto>> GetAllCategories([FromQuery] GetAllCategoriesQuery query)
        {
            var result = await _mediator.Send(query);
            return Ok(result);
        }



        [HttpGet("admin")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult<PagedResult<GetCategoryByAdminDto>>> GetAllCategoriesByAdmin([FromQuery] GetAllCategoriesByAdminQuery query)
        {

            var result = await _mediator.Send(query);
            return Ok(result);
        }
    }
}
