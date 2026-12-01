using Core.Domain.Time;
using Core.Domain.Common;
using Core.Domain.Enums;
using Core.Domain.Exceptions;

namespace Core.Domain.Entities
{
    public class Payment
    {
        public int PaymentId { get; private set; }
        public decimal Amount { get; private set; }
        public PaymentMethod Method { get; private set; }
        public PaymentStatus Status { get; private set; }
        public PaymentType Type { get; private set; }
        public string TransactionReference { get; private set; } = string.Empty;
        public DateTime? PaidAt { get; private set; }
        public DateTime CreatedAt { get; private set; } = SystemClock.UtcNow;

        /// <summary>
        /// مفتاح يمنع إنشاء نفس الدفعة أكثر من مرة عند إعادة إرسال الطلب بسبب timeout أو retry.
        /// </summary>
        public string? IdempotencyKey { get; private set; }

        /// <summary>يمنع تأكيد نفس الدفعة مرتين في نفس اللحظة.</summary>
        public byte[] RowVersion { get; private set; } = null!;

        // ===== مراجع بوابة الدفع الخارجية (Stripe) =====
        /// <summary>معرّف PaymentIntent لدى Stripe، ويُستخدم في الـ Webhook والاسترداد.</summary>
        public string? ExternalPaymentId { get; private set; }

        /// <summary>معرّف عملية الاسترداد لدى Stripe.</summary>
        public string? ExternalRefundId { get; private set; }


        // ===== التحصيل النقدي: رمز تحقق يُقدّمه العميل للفني =====
        public string? CashOtpCode { get; private set; }
        public DateTime? CashOtpExpiresAt { get; private set; }
        public int CashOtpAttempts { get; private set; }

        // ===== التسوية المالية (أرباح المزوّد وعمولة المنصة) =====
        public DateTime? SettledAt { get; private set; }

        /// <summary>نسبة العمولة وقت التسوية، محفوظة حتى لا يتأثر الاسترداد بتغيّر السياسة لاحقًا.</summary>
        public decimal? CommissionRate { get; private set; }

        /// <summary>مبلغ عمولة المنصة وقت التسوية.</summary>
        public decimal? CommissionAmount { get; private set; }

        /// <summary>صافي حصة المزوّد وقت التسوية.</summary>
        public decimal? ProviderShareAmount { get; private set; }

        // ===== الاسترداد =====
        public DateTime? RefundedAt { get; private set; }

        // ===== النزاعات =====
        public DateTime? DisputedAt { get; private set; }
        public string? DisputeReason { get; private set; }
        public DateTime? ResolvedAt { get; private set; }
        public string? ResolutionNote { get; private set; }


        public int UserId { get; private set; }
        public User User { get; set; } = null!;


        public int? OrderId { get; private set; }
        public Order? Order { get; set; } = null!;


        protected Payment() { }

        public Payment(
            decimal amount,
            PaymentMethod method,
            PaymentType type,
            int userId,
            int? orderId = null,
            string? idempotencyKey = null)
        {
            amount = Money.Round(amount);

            if (amount <= 0)
                throw new DomainException("قيمة الدفعة يجب أن تكون أكبر من الصفر.");

            if (type == PaymentType.OrderPayment && orderId is null)
                throw new DomainException("دفعة الطلب يجب أن تكون مرتبطة برقم طلب.");

            if (type != PaymentType.OrderPayment && orderId is not null)
                throw new DomainException("هذا النوع من الدفعات لا يجب أن يرتبط برقم طلب.");

            // لا يمكن شحن المحفظة نقداً أو من المحفظة نفسها؛ الشحن يحتاج مصدر دفع خارجي يمكن التحقق منه.
            if (type == PaymentType.WalletTopUp &&
                method is PaymentMethod.Cash or PaymentMethod.Wallet)
                throw new DomainException("شحن المحفظة يتطلب وسيلة دفع خارجية مثل البطاقة أو فوري أو فودافون كاش.");

            Amount = amount;
            Method = method;
            Type = type;
            UserId = userId;
            OrderId = orderId;
            IdempotencyKey = string.IsNullOrWhiteSpace(idempotencyKey)
                ? null
                : idempotencyKey.Trim();
            Status = PaymentStatus.Pending;
        }

        /// <summary>
        /// يربط الدفعة الداخلية بعملية Stripe. لا يتم الربط إلا وهي Pending،
        /// حتى لا نغيّر مرجع دفعة تم تأكيدها أو استردادها.
        /// </summary>
        public void AttachExternalPayment(string externalPaymentId)
        {
            if (Status != PaymentStatus.Pending)
                throw new DomainException("لا يمكن ربط مرجع بوابة دفع بدفعة غير معلّقة.");

            if (string.IsNullOrWhiteSpace(externalPaymentId))
                throw new DomainException("مرجع بوابة الدفع مطلوب.");

            var normalized = externalPaymentId.Trim();

            if (ExternalPaymentId is not null &&
                !string.Equals(ExternalPaymentId, normalized, StringComparison.Ordinal))
                throw new DomainException("هذه الدفعة مرتبطة بمرجع بوابة دفع مختلف.");

            ExternalPaymentId = normalized;
        }

        public void MarkAsSuccess(string transactionReference)
        {
            if (Status == PaymentStatus.Success) return;

            if (Status == PaymentStatus.Refunded)
                throw new DomainException("لا يمكن تأكيد عملية تم استردادها مسبقاً.");

            if (string.IsNullOrWhiteSpace(transactionReference))
                throw new DomainException("رقم مرجع عملية الدفع مطلوب لتأكيد الدفع.");

            Status = PaymentStatus.Success;
            TransactionReference = transactionReference.Trim();
            PaidAt = SystemClock.UtcNow;
            ClearCashOtp();
        }

        public void MarkAsFailed()
        {
            if (Status == PaymentStatus.Success || Status == PaymentStatus.Refunded)
                throw new DomainException("لا يمكن تعليم عملية ناجحة أو مستردة كعملية فاشلة.");

            if (Status == PaymentStatus.Failed)
                return;

            Status = PaymentStatus.Failed;
            ClearCashOtp();
        }

        /// <summary>إنشاء رمز تحقق لتحصيل نقدي بانتظار تأكيد العميل.</summary>
        public void IssueCashConfirmationCode(string code, DateTime expiresAtUtc)
        {
            EnsureCashCollectable();

            CashOtpCode = code;
            CashOtpExpiresAt = expiresAtUtc;
            CashOtpAttempts = 0;
        }

        /// <summary>إعادة إصدار الرمز عند انتهاء صلاحيته أو فقدانه.</summary>
        public void ReissueCashConfirmationCode(string code, DateTime expiresAtUtc)
        {
            EnsureCashCollectable();

            CashOtpCode = code;
            CashOtpExpiresAt = expiresAtUtc;
            CashOtpAttempts = 0;
        }

        /// <summary>
        /// تأكيد التحصيل النقدي بالرمز الذي يحمله العميل.
        /// يزيد عدد المحاولات عند الرمز الخاطئ (ويُحفظ العدد من قبل الـ Handler).
        /// </summary>
        public void ConfirmCashPayment(string code, DateTime nowUtc)
        {
            EnsureCashCollectable();

            if (string.IsNullOrWhiteSpace(CashOtpCode) || CashOtpExpiresAt is null)
                throw new DomainException("لم يُصدر رمز تحقق لهذه العملية بعد. يرجى إعادة الإرسال.");

            if (nowUtc > CashOtpExpiresAt.Value)
                throw new DomainException("انتهت صلاحية رمز التحقق. اطلب من العميل إعادة الإرسال.");

            if (CashOtpAttempts >= PlatformPolicy.CashOtpMaxAttempts)
                throw new DomainException("تم تجاوز الحد الأقصى لمحاولات إدخال الرمز. أعد إرسال الرمز للعميل.");

            if (!string.Equals(CashOtpCode, code?.Trim(), StringComparison.Ordinal))
            {
                CashOtpAttempts++;
                var remaining = PlatformPolicy.CashOtpMaxAttempts - CashOtpAttempts;
                throw new DomainException($"رمز التحقق غير صحيح. المحاولات المتبقية: {Math.Max(remaining, 0)}.");
            }

            MarkAsSuccess($"CASH-ORDER-{OrderId}-P{PaymentId}");
        }

        /// <summary>اعتراض العميل على التحصيل النقدي قبل تأكيده.</summary>
        public void Dispute(string reason)
        {
            if (Method != PaymentMethod.Cash || Type != PaymentType.OrderPayment)
                throw new DomainException("الاعتراض متاح فقط على عمليات التحصيل النقدي للطلبات.");

            if (Status != PaymentStatus.Pending)
                throw new DomainException("لا يمكن الاعتراض إلا على عملية بانتظار التحصيل.");

            if (string.IsNullOrWhiteSpace(reason))
                throw new DomainException("يجب توضيح سبب الاعتراض.");

            Status = PaymentStatus.Disputed;
            DisputeReason = reason.Trim();
            DisputedAt = SystemClock.UtcNow;
            ClearCashOtp();
        }

        /// <summary>حسم النزاع من قبل الإدارة: اعتماد الدفع أو رفضه.</summary>
        public void ResolveDispute(bool approve, string? note, string transactionReference)
        {
            if (Status != PaymentStatus.Disputed)
                throw new DomainException("هذه العملية ليست في حالة نزاع.");

            if (approve)
            {
                MarkAsSuccess(transactionReference);
            }
            else
            {
                Status = PaymentStatus.Failed;
                ClearCashOtp();
            }

            ResolvedAt = SystemClock.UtcNow;
            ResolutionNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        }

        /// <summary>
        /// تسجيل أن أرباح المزوّد وعمولة المنصة تمت تسويتها لهذه الدفعة،
        /// مع حفظ لقطة (Snapshot) من النسبة والمبالغ لاستخدامها عند الاسترداد.
        /// </summary>
        public void MarkSettled(
            decimal? commissionRate = null,
            decimal? commissionAmount = null,
            decimal? providerShareAmount = null)
        {
            if (Status != PaymentStatus.Success)
                throw new DomainException("لا يمكن تسوية دفعة غير ناجحة.");

            SettledAt ??= SystemClock.UtcNow;

            if (commissionRate is not null)
                CommissionRate = decimal.Round(
                    commissionRate.Value,
                    6,
                    MidpointRounding.AwayFromZero);

            if (commissionAmount is not null)
                CommissionAmount = Money.Round(commissionAmount.Value);

            if (providerShareAmount is not null)
                ProviderShareAmount = Money.Round(providerShareAmount.Value);
        }

        public void Refund(string? externalRefundId = null)
        {
            if (Status != PaymentStatus.Success)
                throw new DomainException("لا يمكن استرداد عملية غير ناجحة.");

            Status = PaymentStatus.Refunded;
            RefundedAt = SystemClock.UtcNow;

            if (!string.IsNullOrWhiteSpace(externalRefundId))
                ExternalRefundId = externalRefundId.Trim();
        }

        private void EnsureCashCollectable()
        {
            if (Method != PaymentMethod.Cash || Type != PaymentType.OrderPayment || OrderId is null)
                throw new DomainException("هذه العملية ليست تحصيلاً نقدياً لطلب.");

            if (Status != PaymentStatus.Pending)
                throw new DomainException("لا يمكن تنفيذ العملية لأن الدفعة ليست بانتظار التحصيل.");
        }

        private void ClearCashOtp()
        {
            CashOtpCode = null;
            CashOtpExpiresAt = null;
        }
    }
}