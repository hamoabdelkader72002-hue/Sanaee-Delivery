using API.Authorization;
using Application.Common.Contracts;
using Asp.Versioning;
using Core.Application.Common.Contracts;
using Core.Application.Common.Models;
using Core.Application.Features.Wallets.Commands.ActivateWallet;
using Core.Application.Features.Wallets.Commands.AdminWalletOperations;
using Core.Application.Features.Wallets.Commands.CreateWallet;
using Core.Application.Features.Wallets.Commands.DeActivateWallet;
using Core.Application.Features.Wallets.Dtos;
using Core.Application.Features.Wallets.Queries.GetAllWalletsForAdmin;
using Core.Application.Features.Wallets.Queries.GetMyWallet;
using Core.Application.Features.Wallets.Queries.GetWalletById;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;

namespace API.Controllers
{
    [ApiVersion("1.0")]
    [ApiController]
    [Route("api/[controller]")]
    public class WalletsController : ControllerBase
    {

        private readonly ISender _mediator;
        private readonly IAuditContext _auditContext;
        private readonly ICurrentUserService _currentUser;

        public WalletsController(ISender mediator, IAuditContext auditContext, ICurrentUserService currentUser)
        {
            _mediator = mediator;
            _auditContext = auditContext;
            _currentUser = currentUser;
        }


        [HttpPost("{id}")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult> CreateWallet(int id)
        {
            var command = new CreateWalletCommand(id);
            var result = await _mediator.Send(command);

            return CreatedAtAction
                (
                    nameof(GetWalletById),
                    new { walletId = result, userId = id },
                    new { WalletId = result, message = UserMessages.WalletCreated }
                );
        }



        // تم إيقاف الإيداع المباشر من واجهة المستخدم.
        // أي إيداع يجب أن يمر عبر دفعة مؤكدة أو عملية إدارية مسجلة في AuditLog.



        // تم إيقاف السحب المباشر من واجهة المستخدم.
        // السحب يحتاج طلبًا ماليًا منفصلًا ومراجعة إدارية ومرجع تحويل.


        [HttpPatch("activate/{id}")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult> ActivateWallet([FromQuery]  int WalletId, int id)
        {

            var command = new ActivateWalletCommand(WalletId, id, CurrentIpAddress(), CurrentUserAgent());

            await _mediator.Send(command);
            return NoContent();
        }


        [HttpPatch("deactivate/{id}")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult> DeActivateWallet([FromQuery] int WalletId, int id)
        {

            var command = new DeActivateWalletCommand(WalletId, id, CurrentIpAddress(), CurrentUserAgent());

            await _mediator.Send(command);
            return NoContent();
        }



        /// <summary>محفظة المستخدم الحالي (للعميل أو المزوّد).</summary>
        [HttpGet("me")]
        [Authorize]
        public async Task<ActionResult<WalletDto>> GetMyWallet()
        {
            var result = await _mediator.Send(new GetMyWalletQuery());
            return Ok(result);
        }


        // المسار القياسي: المحفظة ومعرّف صاحبها في المسار وليس في Query منفصل.
        [HttpGet("{walletId:int}")]
        [Authorize]
        public async Task<ActionResult<WalletDto>> GetWalletById(int walletId)
        {
            int userId = _currentUser.GetRequiredUserId();

            var result = await _mediator.Send(new GetWalletByIdQuery(walletId, userId));
            return Ok(result);
        }


        //// مسار قديم للتوافق: GET /api/Wallets/{userId}?WalletId=...
        //[HttpGet("{id}")]
        //public async Task<ActionResult<WalletDto>> GetWalletByIdLegacy([FromQuery] int WalletId, int id)
        //{
        //    var result = await _mediator.Send(new GetWalletByIdQuery(WalletId, id));
        //    return Ok(result);
        //}



        [HttpGet("Admin")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult<PagedResult<WalletDto>>> GetAllWallets([FromQuery] GetAllWalletsForAdminQuery query)
        {
            var result = await _mediator.Send(query);
            return Ok(result);
        }


        // ---------- عمليات الإدارة على المحافظ ----------

        [HttpPatch("admin/{walletId:int}/activate")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult> ActivateWalletByAdmin(int walletId)
        {
            var adminId = _currentUser.GetRequiredUserId();

            var command = new ChangeWalletStatusCommand(walletId, true, adminId, CurrentIpAddress(), CurrentUserAgent());

            await _mediator.Send(command);
            return NoContent();
        }


        [HttpPatch("admin/{walletId:int}/deactivate")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult> DeactivateWalletByAdmin(int walletId)
        {
            var adminId = _currentUser.GetRequiredUserId();

            var command = new ChangeWalletStatusCommand(walletId, false, adminId, CurrentIpAddress(), CurrentUserAgent());

            await _mediator.Send(command);
            return NoContent();
        }


        /// <summary>إيداع إداري في محفظة أي مستخدم، مع تسجيل حركة في المحفظة.</summary>
        [HttpPost("admin/{walletId:int}/deposit")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult> DepositByAdmin(int walletId, [FromBody] AdminWalletAdjustmentDto dto)
        {
            var adminId = _currentUser.GetRequiredUserId();

            var command = new AdjustWalletBalanceCommand(walletId, dto.Amount, true, adminId, dto.Note);

            var balance = await _mediator.Send(command);
            return Ok(new { walletId, balance });
        }


        /// <summary>خصم إداري من محفظة أي مستخدم، مع تسجيل حركة في المحفظة.</summary>
        [HttpPost("admin/{walletId:int}/withdraw")]
        [Authorize(AuthPolicies.AdminOnly)]
        public async Task<ActionResult> WithdrawByAdmin(int walletId, [FromBody] AdminWalletAdjustmentDto dto)
        {
            var adminId = _currentUser.GetRequiredUserId();

            var command = new AdjustWalletBalanceCommand(walletId, dto.Amount, false, adminId, dto.Note);

            var balance = await _mediator.Send(command);
            return Ok(new { walletId, balance });
        }


        private string CurrentIpAddress() => _auditContext.IpAddress ?? "Unknown";

        private string CurrentUserAgent() => _auditContext.UserAgent ?? "Unknown";
    }
}
