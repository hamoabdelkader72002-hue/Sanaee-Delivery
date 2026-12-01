using Asp.Versioning;
using Application.Features.Reviews.Dto;
using Core.Application.Common.Models;
using Core.Application.Features.Reviews.Commands.CreateReview;
using Core.Application.Features.Reviews.Commands.DeleteReviewByAdmin;
using Core.Application.Features.Reviews.Commands.RestoreReviewByAdmin;
using Core.Application.Features.Reviews.Commands.UpdateReview;
using Core.Application.Features.Reviews.Dto;
using Core.Application.Features.Reviews.Queries.GetAllReviewsForAdmin;
using Core.Application.Features.Reviews.Queries.GetReviewById;
using Core.Application.Features.Reviews.Queries.GetReviewsByRevieweeId;
using Core.Application.Features.Reviews.Queries.GetReviewsByRevieweeIdPaged;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/[controller]")]
    [Route("api/Reviewes")]
    public class ReviewsController : ControllerBase
    {
        private readonly ISender _mediator;

        public ReviewsController(ISender mediator)
        {
            _mediator = mediator;
        }



        [HttpGet("{id:int}")]
        public async Task<ActionResult<GetReviewByIdDto>> GetReviewById(int id)
        {
            var query = new GetReviewByIdQuery(id);

            var result = await _mediator.Send(query);
            return Ok(result);
        }


        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<GetReviewsByRevieweeIdDto>>> GetReviewsByRevieweeId(int RevieweeId)
        {
            var query = new GetReviewsByRevieweeIdQuery(RevieweeId);

            var result = await _mediator.Send(query);
            return Ok(result);
        }


        [HttpGet("admin")]
        public async Task<ActionResult<PagedResult<AdminReviewDto>>> GetAllReviewsForAdmin(
            [FromQuery] GetAllReviewsForAdminQuery query)
        {
            var result = await _mediator.Send(query);
            return Ok(result);
        }


        [HttpGet("reviewee/{revieweeId:int}")]
        public async Task<ActionResult<PagedResult<GetReviewsByRevieweeIdDto>>> GetReviewsByRevieweeIdPaged(
            int revieweeId,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 20)
        {
            var result = await _mediator.Send(
                new GetReviewsByRevieweeIdPagedQuery(revieweeId, pageNumber, pageSize));

            return Ok(result);
        }



        [HttpPost]
        public async Task<ActionResult> CreateReview([FromBody] CreateReviewCommand command)
        {
            var result = await _mediator.Send(command);
            return CreatedAtAction(nameof(GetReviewById), new {id = result}, new {id = result, message = UserMessages.ReviewCreated});
        }


        [HttpPut]
        public async Task<ActionResult> UpdateReview([FromBody] UpdateReviewCommand command)
        {
            await _mediator.Send(command);
            return NoContent();
        }



        [HttpDelete("{id:int}")]
        public async Task<ActionResult> DeleteReviewByAdmin(int id)
        {
            var command = new DeleteReviewByAdminCommand(id);

            await _mediator.Send(command);
            return NoContent();
        }


        [HttpPatch("{id:int}/restore")]
        public async Task<ActionResult> RestoreReviewByAdmin(int id)
        {
            await _mediator.Send(new RestoreReviewByAdminCommand(id));
            return NoContent();
        }
    }
}
