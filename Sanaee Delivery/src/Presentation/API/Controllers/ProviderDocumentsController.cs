using Asp.Versioning;
using Core.Application.Features.ProviderDocuments.Commands.ChangeDocumentStatus;
using Core.Application.Features.ProviderDocuments.Commands.CreateDocument;
using Core.Application.Features.ProviderDocuments.Commands.ReUploadDocument;
using Core.Application.Features.ProviderDocuments.Dtos;
using Core.Application.Features.ProviderDocuments.Queries.GetAllProviderDocuments;
using Core.Application.Features.ProviderDocuments.Queries.GetDocumentById;
using Core.Application.Features.ProviderDocuments.Queries.GetNotApprovedDocuments;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/[controller]")]
    public class ProviderDocumentsController : ControllerBase
    {
        private readonly ISender _mediator;

        public ProviderDocumentsController(ISender mediator)
        {
            _mediator = mediator;
        }


        [HttpPost("{id}")]
        public async Task<ActionResult> CreateDocument([FromBody] ProviderDocumentDto dto, int id)
        {
            var command = new CreateDocumentCommand(dto, id);

            var result = await _mediator.Send(command);
            return CreatedAtAction(
                nameof(GetDocumentById),
                new { id = result },
                new { id = result, message = UserMessages.ProviderDocumentSent });
        }



        /// <summary>
        /// إعادة رفع مستند مرفوض/مطلوب إعادة رفعه/منتهي، أو تحديث رابط مستند
        /// قيد المراجعة. الحالة تعود إلى Pending وتُشتق حالة الطلب تلقائيًا.
        /// </summary>
        [HttpPut("{providerId:int}/reupload/{documentId:int}")]
        public async Task<ActionResult> ReUploadDocument(
            int providerId,
            int documentId,
            [FromBody] ReUploadDocumentDto dto)
        {
            var command = new ReUploadDocumentCommand(
                DocumentId: documentId,
                ProviderId: providerId,
                DocumentUrl: dto.DocumentUrl);

            var result = await _mediator.Send(command);
            return Ok(new { id = result, message = "Document re-uploaded successfully" });
        }


        [HttpPatch]
        public async Task<ActionResult> ChangeDocumentStatus([FromBody] ChangeDocumentStatusCommand command)
        {
            await _mediator.Send(command);
            return NoContent();
        }


        // return Document By it's id for admin to show and check it
        [HttpGet("{id}")]
        public async Task<ActionResult<GetDocumentDto>> GetDocumentById(int id)
        {
            var query = new GetDocumentByIdQuery(id);

            var result = await _mediator.Send(query);
            return Ok(result);
        }


        // المسار الصحيح approved، مع إبقاء appoved القديم لأن واجهة الإدارة تستخدمه.
        [HttpGet("approved/{ProviderId}")]
        [HttpGet("appoved/{ProviderId}")]
        public async Task<ActionResult<IReadOnlyList<GetDocumentDto>>> GetAllProviderDocuments(int ProviderId)
        {
            var query = new GetAllProviderDocumentsQuery(ProviderId);

            var result = await _mediator.Send(query);
            return Ok(result);
        }


        [HttpGet("notapproved/{ProviderId}")]
        public async Task<ActionResult<IReadOnlyList<GetDocumentDto>>> GetNotApprovedDocuments(int ProviderId)
        {
            var query = new GetNotApprovedDocumentsQuery(ProviderId);

            var result = await _mediator.Send(query);
            return Ok(result);
        }
    }
}
