using Core.Domain.Time;
using Core.Domain.Exceptions;
using Core.Domain.Enums;
using Core.Domain.Common;
using Domain.Events;
using Core.Domain.Events;

namespace Core.Domain.Entities
{
    public class Offer : BaseEntity
    {
        public DateTime ArrivalTime { get; set; }
        public decimal LaborCost { get; set; }
        public decimal? MaterialCost { get; set; }
        public string? Notes { get; set; }
        public OfferStatus Status { get; set; }

        /// <summary>
        /// تاريخ انتهاء صلاحية العرض. يصبح Null بعد قبول العرض
        /// ليبقى الاتفاق مفتوحًا بين الفني والعميل.
        /// </summary>
        public DateTime? ExpiresAt { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }


        public int ProviderId { get; set; }
        public Provider Provider { get; set; } = null!;


        public int OrderId { get; set; }
        public Order Order { get; set; } = null!;


        // =============================
        // (Domain Behaviors / Methods)
        // =============================

        // 1. (Factory Method)
        public static Offer Create(Order order, int providerId, decimal laborCost, decimal? materialCost, string? notes, DateTime arrivalTime)
        {
            if (laborCost <= 0)
                throw new DomainException("قيمة المصنعية يجب أن تكون أكبر من صفر.");

            if (materialCost is < 0)
                throw new DomainException("تكلفة المواد لا يمكن أن تكون سالبة.");

            var now = SystemClock.UtcNow;

            // لا يجوز تقديم عرض بموعد وصول ماضٍ حتى لو تم تجاوز الـ Validator.
            if (arrivalTime <= now)
                throw new DomainException("وقت الوصول يجب أن يكون في المستقبل.");

            var offer = new Offer
            {
                OrderId = order.Id,
                ProviderId = providerId,
                LaborCost = Money.Round(laborCost),
                MaterialCost = materialCost is null ? null : Money.Round(materialCost.Value),
                Notes = notes,
                Status = OfferStatus.Pending,
                CreatedAt = now,
                ExpiresAt = now.AddDays(2),
                ArrivalTime = arrivalTime
            };

            // يمكنك إطلاق حدث لتبليغ العميل بوجود عرض جديد
            offer.AddDomainEvent(new OfferCreatedEvent(order.Id, order.UserId, providerId));

            return offer;
        }

        // 2. قبول العرض
        public void Accept()
        {
            if (Status != OfferStatus.Pending)
                throw new DomainException("لا يمكن قبول إلا العروض المعلّقة.");

            var now = SystemClock.UtcNow;

            if (ExpiresAt is not null && ExpiresAt <= now)
                throw new DomainException("انتهت صلاحية العرض.");

            // لا معنى لقبول عرض انتهى الموعد المقترح للوصول فيه.
            if (ArrivalTime <= now)
                throw new DomainException("انتهى موعد الوصول المقترح في العرض.");

            Status = OfferStatus.Accepted;
            // بعد قبول العرض يصبح الموعد مفتوحًا بين الفني والعميل.
            ExpiresAt = null;
            UpdatedAt = now;

            // إطلاق حدث لتنبيه الفني أنه تم قبول عرضه
             AddDomainEvent(new OfferAcceptedEvent(this.Id, this.OrderId, this.Order.UserId, this.ProviderId));
        }

        // 3. رفض العرض
        public void Reject()
        {
            if (Status != OfferStatus.Pending)
                throw new DomainException("لا يمكن رفض إلا العروض المعلّقة.");

            Status = OfferStatus.Rejected;
            UpdatedAt = SystemClock.UtcNow;
        }

        // 4. إلغاء العرض بواسطة الفني (سحب العرض)
        public void Cancel()
        {
            if (Status == OfferStatus.Accepted)
                throw new DomainException("لا يمكن سحب عرض مقبول. يجب إلغاء الطلب بدلًا من ذلك.");

            Status = OfferStatus.Cancelled;
            UpdatedAt = SystemClock.UtcNow;
        }

        /// <summary>تحديث حالة العرض المنتهي حتى يسمح النظام بتقديم عرض جديد.</summary>
        public void MarkAsExpired()
        {
            if (Status != OfferStatus.Pending || ExpiresAt is null || ExpiresAt > SystemClock.UtcNow)
                return;

            Status = OfferStatus.Expired;
            UpdatedAt = SystemClock.UtcNow;
        }
    }
}
