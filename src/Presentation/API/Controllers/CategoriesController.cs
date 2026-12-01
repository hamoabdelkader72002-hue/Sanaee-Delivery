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

namespace API.Controllers
{
    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/[controller]")]
    public class CategoriesController : ControllerBase
    {
        private readonly ISender _mediator;

        public CategoriesController(ISender mediator)
        {
            _mediator = mediator;
        }


        [HttpPost]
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
        public async Task<ActionResult> UpdateCategory(
            int id,
            [FromBody] CategoryDto dto,
            [FromQuery] int? adminId = null)
        {
            var command = new UpdateCategoryCommand(id, dto, adminId);

            await _mediator.Send(command);
            return NoContent();
        }



        [HttpDelete("{id}")]
        public async Task<ActionResult> DeleteCategory(
            int id,
            [FromQuery] int? adminId = null)
        {
            var command = new DeleteCategoryCommand(id, adminId);

            await _mediator.Send(command);
            return NoContent();
        }



        [HttpPatch("{id}")]
        public async Task<ActionResult> RestoreCategory(
            int id,
            [FromQuery] int? adminId = null)
        {
            var command = new RestoreCategoryCommand(id, adminId);

            await _mediator.Send(command);
            return NoContent();
        }



        [HttpPatch("activate/{id}")]
        public async Task<ActionResult> ActivateCategory(
            int id,
            [FromQuery] int? adminId = null)
        {
            var command = new ActivateCategoryCommand(id, adminId);

            await _mediator.Send(command);
            return NoContent();
        }



        [HttpPatch("deactivate/{id}")]
        public async Task<ActionResult> DeactivateCategory(
            int id,
            [FromQuery] int? adminId = null)
        {
            var command = new DeactivateCategoryCommand(id, adminId);

            await _mediator.Send(command);
            return NoContent();
        }



        [HttpGet("{id}")]
        public async Task<ActionResult<GetCategoryDto>> GetCategoryById(int id)
        {
            var query = new GetCategoryByIdQuery(id);

            var result = await _mediator.Send(query);
            return Ok(result);
        }


        [HttpGet("admin/{id}")]
        public async Task<ActionResult<GetCategoryByAdminDto>> GetCategoryByIdForAdmin(int id)
        {
            var query = new GetCategoryByIdForAdminQuery(id);

            var result = await _mediator.Send(query);
            return Ok(result);
        }



        [HttpGet]
        public async Task<ActionResult<GetCategoryDto>> GetAllCategories([FromQuery] GetAllCategoriesQuery query)
        {
            var result = await _mediator.Send(query);
            return Ok(result);
        }



        [HttpGet("admin")]
        public async Task<ActionResult<PagedResult<GetCategoryByAdminDto>>> GetAllCategoriesByAdmin([FromQuery] GetAllCategoriesByAdminQuery query)
        {

            var result = await _mediator.Send(query);
            return Ok(result);
        }
    }
}
