using Core.Domain.Time;
using Core.Application.Common.Auditing;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Services;
using Core.Application.Common.Utilities;
using Core.Application.Resources;
using Core.Domain.Common;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Payments.Commands.CreatePayment
{
    public sealed class CreatePaymentCommandHandler(
        IUnitOfWork unitOfWork,
        OrderSettlementService settlementService,
        INotificationService notificationService,
        IAuditContext? auditContext = null) : IRequestHandler<CreatePaymentCommand, int>
    {
        public async Task<int> Handle(CreatePaymentCommand request, CancellationToken cts)
        {
            var idempotencyKey = NormalizeIdempotencyKey(request.IdempotencyKey);

            // إعادة الطلب بنفس المفتاح تُرجع نفس الدفعة ولا تنشئ دفعة جديدة.
            if (idempotencyKey is not null)
            {
                var existing = await FindByIdempotencyKeyAsync(request.UserId, idempotencyKey, cts);

                if (existing is not null)
                    return existing.PaymentId;
            }

            await EnsureUserExistsAsync(request.UserId, cts);
            EnsureSupportedCombination(request);

            var amount = request.Type == PaymentType.OrderPayment
                ? await ResolveAgreedAmountAsync(request, cts)
                : request.Amount;

            amount = Money.Round(amount);

            if (request.Type == PaymentType.WalletTopUp)
                await EnsureWalletExistsAsync(request.UserId, cts);

            var payment = new Payment(
                amount,
                request.Method,
                request.Type,
                request.UserId,
                request.OrderId,
                idempotencyKey);

            try
            {
                await unitOfWork.ExecuteInTransactionAsync(async ct =>
                {
                    await unitOfWork.Repository<Payment>().AddAsync(payment, ct);

                    if (request.Type == PaymentType.OrderPayment)
                    {
                        if (request.Method == PaymentMethod.Wallet)
                        {
                            // الدفع من المحفظة تحقق داخلي فوري: نخصم الرصيد ثم نعتبر الدفعة ناجحة.
                            await DebitWalletAsync(
                                request.UserId,
                                amount,
                                TransactionType.OrderPayment,
                                $"دفع قيمة الطلب #{request.OrderId} من المحفظة",
                                request.OrderId,
                                ct);

                            payment.MarkAsSuccess(UserMessages.InternalWalletReference);
                            await settlementService.SettleAsync(payment, ct);
                        }
                        else if (request.Method == PaymentMethod.Cash)
                        {
                            // الدفع النقدي يبقى معلقًا حتى يؤكد الفني رمز العميل.
                            payment.IssueCashConfirmationCode(
                                CashOtpGenerator.Generate(),
                                SystemClock.UtcNow.AddHours(PlatformPolicy.CashOtpLifetimeHours));
                        }

                        // الدفع الإلكتروني (بطاقة/فوري/فودافون كاش) يبقى Pending
                        // حتى تصل نتيجة مؤكدة من بوابة الدفع أو من الإدارة.
                    }
                    else if (request.Type == PaymentType.SubscriptionFee &&
                             request.Method == PaymentMethod.Wallet)
                    {
                        await DebitWalletAsync(
                            request.UserId,
                            amount,
                            TransactionType.Withdrawal,
                            "دفع رسوم اشتراك من المحفظة",
                            orderId: null,
                            ct);

                        payment.MarkAsSuccess(UserMessages.InternalWalletSubscriptionReference);
                    }

                    // شحن المحفظة لا يُضاف إلى الرصيد هنا؛ يبقى Pending حتى التأكيد.
                    // الحفظ الأول يمنح الدفعة معرّفها، ثم يُسجّل التدقيق بنفس المعاملة.
                    await unitOfWork.CompleteAsync(ct);
                    await AddPaymentCreatedAuditLogAsync(payment, ct);
                    await unitOfWork.CompleteAsync(ct);
                }, cts);
            }
            catch (DbUpdateConcurrencyException)
            {
                // محفظة أو دفعة عُدّلت من عملية متزامنة. نعيد مفتاح الـ idempotency
                // إن وُجد حتى لا يرى العميل فشلاً بعد نجاح العملية الأولى.
                if (idempotencyKey is not null)
                {
                    var existing = await FindByIdempotencyKeyAsync(request.UserId, idempotencyKey, cts);

                    if (existing is not null)
                        return existing.PaymentId;
                }

                throw new ConflictException(
                    "تعارضت عملية الدفع مع عملية أخرى متزامنة. أعد المحاولة.");
            }
            catch (DbUpdateException)
            {
                // قد يكون الطلبان وصلا في نفس اللحظة بنفس المفتاح، أو خالفا
                // الفهرس الفريد المفلتر للدفعة المفتوحة على نفس الطلب.
                if (idempotencyKey is not null)
                {
                    var existing = await FindByIdempotencyKeyAsync(request.UserId, idempotencyKey, cts);

                    if (existing is not null)
                        return existing.PaymentId;
                }

                throw new ConflictException(
                    "تعارضت عملية الدفع مع عملية أخرى على نفس الطلب أو المفتاح. أعد المحاولة.");
            }

            // إرسال رمز التحقق بعد حفظ الدفعة.
            if (request.Method == PaymentMethod.Cash && request.Type == PaymentType.OrderPayment)
            {
                await SendCashCodeAsync(payment, notificationService, isReissue: false);
            }

            return payment.PaymentId;
        }

        internal static Task SendCashCodeAsync(
            Payment payment,
            INotificationService notificationService,
            bool isReissue)
        {
            var expiresAt = payment.CashOtpExpiresAt?.ToString("yyyy/MM/dd HH:mm") ?? "—";
            var title = isReissue
                ? "رمز تأكيد جديد للتحصيل النقدي"
                : "رمز تأكيد التحصيل النقدي";

            var message =
                $"الطلب #{payment.OrderId}\n" +
                $"رمز التحقق: {payment.CashOtpCode}\n" +
                $"صالح حتى: {expiresAt} (UTC)\n" +
                "لا تشارك الرمز إلا مع مزوّد الخدمة عند إتمام العمل.";

            return notificationService.SendPushAsync(payment.UserId, title, message);
        }

        /// <summary>
        /// قيمة الدفع لا تؤخذ من العميل، بل من اتفاق الطلب المعتمد.
        /// </summary>
        private async Task<decimal> ResolveAgreedAmountAsync(CreatePaymentCommand request, CancellationToken cts)
        {
            if (request.OrderId is null)
                throw new BadRequestException("رقم الطلب مطلوب لعمليات دفع الطلبات.");

            var order = await unitOfWork.Repository<Order>().GetQueryable()
                .FirstOrDefaultAsync(o => o.Id == request.OrderId.Value, cts)
                ?? throw new NotFoundException(nameof(Order), request.OrderId.Value);

            if (order.UserId != request.UserId)
                throw new ForbiddenAccessException("لا يمكن دفع طلب لا يخص هذا العميل.");

            if (order.Status == OrderStatus.Cancelled)
                throw new BadRequestException("لا يمكن تسجيل دفعة لطلب ملغى.");

            // طلب تم استرداد دفعته لا يُعاد دفعه تلقائيًا؛ يمنع الدفع المزدوج
            // بعد استرداد يدوي دون إغلاق الطلب.
            var hasRefundedPayment = await unitOfWork.Repository<Payment>().GetQueryable()
                .AnyAsync(p => p.OrderId == order.Id &&
                               p.Type == PaymentType.OrderPayment &&
                               p.Status == PaymentStatus.Refunded, cts);

            if (hasRefundedPayment)
                throw new BadRequestException(
                    "تم استرداد دفعة هذا الطلب مسبقًا. لا يمكن إنشاء دفعة جديدة إلا بعد إعادة فتح الطلب إداريًا.",
                    "ORDER_PAYMENT_REFUNDED");

            if (order.AgreedAmount <= 0)
                throw new BadRequestException("لم يتم اعتماد اتفاق على هذا الطلب بعد. يجب قبول عرض أولاً.");

            var hasOpenPayment = await unitOfWork.Repository<Payment>().GetQueryable()
                .AnyAsync(p => p.OrderId == order.Id &&
                               p.Type == PaymentType.OrderPayment &&
                               (p.Status == PaymentStatus.Pending
                                || p.Status == PaymentStatus.Success
                                || p.Status == PaymentStatus.Disputed), cts);

            if (hasOpenPayment)
                throw new BadRequestException("يوجد سداد مسجل أو قيد التحصيل لهذا الطلب.");

            return order.AgreedAmount;
        }

        private async Task EnsureUserExistsAsync(int userId, CancellationToken cts)
        {
            var user = await unitOfWork.Repository<User>().GetByIdAsync(userId, cts);

            if (user is null)
                throw new NotFoundException(nameof(User), userId);
        }

        private static void EnsureSupportedCombination(CreatePaymentCommand request)
        {
            // الدفع النقدي معطّل مؤقتًا (سيُعاد تفعيله لاحقًا). الاكتفاء بالدفع من المحفظة.
            if (request.Type == PaymentType.OrderPayment &&
                request.Method == PaymentMethod.Cash)
            {
                throw new BadRequestException(
                    "الدفع النقدي غير متاح حاليًا. يرجى الدفع من المحفظة.",
                    "CASH_PAYMENT_DISABLED");
            }

            if (request.Type == PaymentType.WalletTopUp &&
                request.Method is PaymentMethod.Cash or PaymentMethod.Wallet)
            {
                throw new BadRequestException(
                    "شحن المحفظة يتطلب وسيلة دفع خارجية مثل البطاقة أو فوري أو فودافون كاش.");
            }

            if (request.Type == PaymentType.SubscriptionFee && request.Method == PaymentMethod.Cash)
                throw new BadRequestException("رسوم الاشتراك لا تُدفع نقدًا. اختر وسيلة دفع إلكترونية.");

            // لا يوجد حاليًا كيان/خدمة اشتراك يفعّل entitlement بعد الدفع.
            // نمنع التحصيل بدل أخذ مال دون تقديم الخدمة.
            if (request.Type == PaymentType.SubscriptionFee)
                throw new BadRequestException(
                    "رسوم الاشتراك غير متاحة حاليًا. سيتم تفعيلها بعد ربط نظام الاشتراكات.",
                    "SUBSCRIPTION_NOT_AVAILABLE");
        }

        private async Task EnsureWalletExistsAsync(int userId, CancellationToken cts)
        {
            _ = await GetWalletAsync(userId, cts);
        }

        private async Task<Wallet> GetWalletAsync(int userId, CancellationToken cts)
        {
            return await unitOfWork.Repository<Wallet>().GetQueryable()
                       .IgnoreQueryFilters()
                       .FirstOrDefaultAsync(w => w.UserId == userId, cts)
                   ?? throw new NotFoundException("لم يتم العثور على محفظة لهذا المستخدم.");
        }

        private async Task DebitWalletAsync(
            int userId,
            decimal amount,
            TransactionType transactionType,
            string description,
            int? orderId,
            CancellationToken cts)
        {
            var wallet = await GetWalletAsync(userId, cts);

            try
            {
                wallet.Withdraw(amount);
            }
            catch (InvalidOperationException ex)
            {
                throw new BadRequestException($"تعذّر الدفع من المحفظة: {ex.Message}");
            }

            await unitOfWork.Repository<WalletTransaction>().AddAsync(
                new WalletTransaction(
                    amount,
                    transactionType,
                    description,
                    wallet.WalletId,
                    orderId),
                cts);
        }

        private Task<Payment?> FindByIdempotencyKeyAsync(
            int userId,
            string idempotencyKey,
            CancellationToken cts)
        {
            return unitOfWork.Repository<Payment>()
                .GetQueryable()
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    p => p.UserId == userId && p.IdempotencyKey == idempotencyKey,
                    cts);
        }

        private async Task AddPaymentCreatedAuditLogAsync(Payment payment, CancellationToken cts)
        {
            var log = new AuditLog
            {
                EntityName = EntityName.Payment,
                EntityId = payment.PaymentId,
                Action = ActionType.PaymentCreated,
                Reason = $"إنشاء دفعة {payment.Method} من نوع {payment.Type}" +
                         (payment.OrderId is null ? string.Empty : $" للطلب #{payment.OrderId}"),
                PerformedById = payment.UserId,
                IsSelfAction = true,
                CreatedDate = SystemClock.UtcNow
            }.WithRequestContext(auditContext);

            await unitOfWork.Repository<AuditLog>().AddAsync(log, cts);
        }

        private static string? NormalizeIdempotencyKey(string? key)
            => string.IsNullOrWhiteSpace(key) ? null : key.Trim();
    }
}
