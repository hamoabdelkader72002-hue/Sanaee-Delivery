using Asp.Versioning;
using System.Text;
using API.Contracts;
using Core.Application.Common.Models;
using Core.Application.Common.Payments;
using Core.Application.Features.Payments.Commands.ConfirmCashPayment;
using Core.Application.Features.Payments.Commands.CreatePayment;
using Core.Application.Features.Payments.Commands.CreatePaymentComplaint;
using Core.Application.Features.Payments.Commands.ResolvePaymentComplaint;
using Core.Application.Features.Payments.Commands.CreateStripePaymentIntent;
using Core.Application.Features.Payments.Commands.HandleExternalPaymentWebhook;
using Core.Application.Features.Payments.Commands.DisputePayment;
using Core.Application.Features.Payments.Commands.MarkPaymentAsFailed;
using Core.Application.Features.Payments.Commands.MarkPaymentAsSuccess;
using Core.Application.Features.Payments.Commands.RefundPayment;
using Core.Application.Features.Payments.Commands.ReissueCashPaymentCode;
using Core.Application.Features.Payments.Commands.ResolvePaymentDispute;
using Core.Application.Features.Payments.Dtos;
using Core.Application.Features.Payments.Queries.GetAllPaymentsByAdmin;
using Core.Application.Features.Payments.Queries.GetCashPaymentCode;
using Core.Application.Features.Payments.Queries.GetFinancialReconciliation;
using Core.Application.Features.Payments.Queries.GetPaymentComplaints;
using Core.Application.Features.Payments.Queries.GetPaymentsByOrder;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using API.Authorization;
using API.Services;
using Application.Common.Contracts;

namespace API.Controllers
{
    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/[controller]")]
    public class PaymentsController : ControllerBase
    {
        private readonly ISender _mediator;
        private readonly IExternalPaymentGateway _paymentGateway;
        private readonly ICurrentUserService _currentUser;

        public PaymentsController(
            ISender mediator,
            IExternalPaymentGateway paymentGateway,
            ICurrentUserService currentUser)
        {
            _mediator = mediator;
            _paymentGateway = paymentGateway;
            _currentUser = currentUser;
        }


        [HttpPost]
        [Authorize]
        public async Task<ActionResult> CreatePayment(
            [FromBody] CreatePaymentRequest request,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey)
        {
            var userId = _currentUser.GetRequiredUserId();

            var command = new CreatePaymentCommand(request.Amount, request.Method, request.Type, userId, request.OrderId);

            // يمكن تمرير المفتاح في الهيدر أو داخل الـ body، والهيدر له الأولوية.
            if (!string.IsNullOrWhiteSpace(idempotencyKey))
                command = command with { IdempotencyKey = idempotencyKey.Trim() };

            int id = await _mediator.Send(command);
            return Created(string.Empty, new { Id = id, Message = UserMessages.PaymentCreated });
        }


        /// <summary>
        /// ينشئ PaymentIntent لدى Stripe ويعيد clientSecret للعميل.
        /// العميل يستخدم clientSecret مع Stripe.js لتأكيد البطاقة،
        /// ولا يصبح الدفع ناجحًا داخليًا إلا بعد Webhook موقّع من Stripe.
        /// </summary>
        [HttpPost("{paymentId}/stripe/intent")]
        [Authorize]
        public async Task<ActionResult<StripePaymentIntentDto>> CreateStripeIntent(int paymentId)
        {
            var actorId = _currentUser.GetRequiredUserId();

            var result = await _mediator.Send(
                new CreateStripePaymentIntentCommand(paymentId, actorId));

            return Ok(result);
        }


        /// <summary>
        /// Webhook خاص بـ Stripe. يجب أن يقرأ الجسم الخام كما هو
        /// لأن التوقيع يُحسب على البايتات الأصلية قبل أي إعادة تسلسل.
        /// </summary>
        [HttpPost("webhook/stripe")]
        [AllowAnonymous]
        public async Task<IActionResult> StripeWebhook()
        {
            using var reader = new StreamReader(Request.Body, Encoding.UTF8);
            var payload = await reader.ReadToEndAsync(HttpContext.RequestAborted);
            var signature = Request.Headers["Stripe-Signature"].ToString();

            var webhookEvent = _paymentGateway.ParseWebhook(payload, signature);

            await _mediator.Send(new HandleExternalPaymentWebhookCommand(webhookEvent));

            return Ok(new { received = true });
        }


        [HttpPatch("success")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult> MarkPaymentAsSuccess([FromBody] MarkPaymentAsSuccessRequest request)
        {
            var adminId = _currentUser.GetRequiredUserId();

            var command = new MarkPaymentAsSuccessCommand(
                request.PaymentId,
                request.TransactionReference,
                adminId);

            await _mediator.Send(command);
            return NoContent();
        }


        [HttpPatch("failed")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult> MarkPaymentAsFailed([FromBody] MarkPaymentAsFailedRequest request)
        {
            var adminId = _currentUser.GetRequiredUserId();

            var command = new MarkPaymentAsFailedCommand(request.PaymentId, adminId);

            await _mediator.Send(command);
            return NoContent();
        }


        [HttpPatch("refund")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult> RefundPayment([FromBody] RefundPaymentRequest request)
        {
            var adminId = _currentUser.GetRequiredUserId();

            var command = new RefundPaymentCommand(request.PaymentId, adminId);

            await _mediator.Send(command);
            return NoContent();
        }


        [HttpGet("admin")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult<PagedResult<GetPaymentDto>>> GetAllPaymentsByAdmin(
            [FromQuery] GetAllPaymentsByAdminQuery command)
        {
            var result = await _mediator.Send(command);
            return Ok(result);
        }


        /// <summary>
        /// تقرير مطابقة مالية: المدفوعات والحركات وأرصدة المحافظ،
        /// بما فيها أرصدة المزوّدين السالبة الناتجة عن الاسترداد.
        /// </summary>
        [HttpGet("admin/reconciliation")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult<FinancialReconciliationDto>> GetFinancialReconciliation(
            [FromQuery] GetFinancialReconciliationQuery query)
        {
            var result = await _mediator.Send(query);
            return Ok(result);
        }


        // ===== التحصيل النقدي =====

        /// <summary>العميل يعرض رمز تأكيد التحصيل للفني (المسار مؤقت لحين ربط بوابة الرسائل).</summary>
        // ===== الشكاوى الإدارية على الدفع النقدي بعد التحصيل =====

        /// <summary>
        /// شكوى إدارية على دفعة نقدية ناجحة. لا تُغيّر حالة الدفع ولا تُحرّك أي رصيد.
        /// </summary>
        [HttpPost("{paymentId}/complaints")]
        [Authorize]
        public async Task<ActionResult> CreateComplaint(
            int paymentId,
            [FromBody] CreateComplaintRequest request)
        {
            var id = await _mediator.Send(new CreatePaymentComplaintCommand(
                paymentId,
                _currentUser.GetRequiredUserId(),
                request.Reason));

            return Created(string.Empty, new { Id = id });
        }

        [HttpGet("admin/complaints")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult<PagedResult<PaymentComplaintDto>>> GetComplaints(
            [FromQuery] GetPaymentComplaintsQuery query)
        {
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpPost("admin/complaints/{complaintId}/resolve")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult> ResolveComplaint(
            int complaintId,
            [FromBody] string? note)
        {
            await _mediator.Send(new ResolvePaymentComplaintCommand(
                complaintId,
                _currentUser.GetRequiredUserId(),
                note));

            return NoContent();
        }

        // ===== الدفع النقدي =====

        [HttpGet("{paymentId}/cash-code")]
        public async Task<ActionResult> GetCashCode(int paymentId)
        {
            var userId = _currentUser.GetRequiredUserId();

            var result = await _mediator.Send(new GetCashPaymentCodeQuery(paymentId, userId));
            return Ok(result);
        }


        [HttpPost("{paymentId}/cash-code/reissue")]
        public async Task<ActionResult> ReissueCashCode(int paymentId)
        {
            var userId = _currentUser.GetRequiredUserId();

            var result = await _mediator.Send(new ReissueCashPaymentCodeCommand(paymentId, userId));
            return Ok(result);
        }


        /// <summary>الفني يؤكد استلام النقد بإدخال الرمز.</summary>
        [HttpPost("{paymentId}/confirm-cash")]
        public async Task<ActionResult> ConfirmCash(int paymentId, [FromBody] ConfirmCashRequest request)
        {
            await _mediator.Send(new ConfirmCashPaymentCommand(paymentId, request.Code));
            return NoContent();
        }


        /// <summary>المدفوعات الخاصة بطلب معيّن (للعميل صاحب الطلب أو المزوّد المقبول أو الأدمن).</summary>
        [HttpGet("order/{orderId:int}")]
        [Authorize]
        public async Task<ActionResult<IReadOnlyList<GetPaymentDto>>> GetPaymentsByOrder(int orderId)
        {
            var result = await _mediator.Send(new GetPaymentsByOrderQuery(orderId));
            return Ok(result);
        }


        /// <summary>العميل يعترض على التحصيل قبل تأكيده.</summary>
        [HttpPost("{paymentId}/dispute")]
        [Authorize]
        public async Task<ActionResult> DisputePayment(int paymentId, [FromBody] DisputePaymentRequest request)
        {
            var userId = _currentUser.GetRequiredUserId();

            await _mediator.Send(new DisputePaymentCommand(paymentId, userId, request.Reason));
            return NoContent();
        }


        /// <summary>حسم النزاع من لوحة التحكم.</summary>
        [HttpPost("admin/{paymentId}/resolve-dispute")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult> ResolveDispute(int paymentId, [FromBody] ResolveDisputeRequest request)
        {
            await _mediator.Send(new ResolvePaymentDisputeCommand(
                paymentId,
                _currentUser.GetRequiredUserId(),
                request.Approve,
                request.Note));

            return NoContent();
        }
    }
}
