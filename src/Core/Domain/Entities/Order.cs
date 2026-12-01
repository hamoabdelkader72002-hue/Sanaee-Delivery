using Core.Domain.Time;
using Core.Domain.Enums;
using Core.Domain.Common;
using Domain.Events;
using Core.Domain.Exceptions;
using Core.Domain.Events;


namespace Core.Domain.Entities
{
    public class Order : BaseEntity
    {
        
        public DateTime? VisitingTime { get; set; }
        public string? ProblemPhoto { get; set; }
        public string ProblemDescription { get; set; } = string.Empty;
        public OrderStatus Status { get;  set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public bool IsClientReviewed { get; set; } = false;
        public bool IsProviderReviewed { get; set; } = false;

        /// <summary>
        /// يمنع تعديل نفس الطلب من عمليتين متزامنتين (مثل قبول عرضين في نفس اللحظة).
        /// </summary>
        public byte[] RowVersion { get; private set; } = null!;

        /// <summary>قيمة الاتفاق النهائية للطلب (أجرة + مواد) بعد اعتماد العرض وتعديلاته.</summary>
        public decimal AgreedAmount { get; private set; }

        public int UserId { get; set; }
        public User User { get; set; } = null!;


        public int CategoryId { get; set; }
        public Category Category { get; set; } = null!;


        public int AddressId { get; set; }
        public Address Address { get; set; } = null!;


        public int? AcceptedOfferId { get; set; }
        public Offer? Offer { get; set; }


        public ICollection<Message> Messages { get; set; } = new List<Message>();
        public ICollection<Offer> Offers { get; set; } = new List<Offer>();
        public ICollection<Payment> Payments { get; set; } = new List<Payment>();




        public void AcceptOffer(int offerId, decimal agreedAmount)
        {
            if (Status != OrderStatus.Pending)
                throw new DomainException("لا يمكن قبول عرض لهذا الطلب في حالته الحالية.");

            agreedAmount = Money.Round(agreedAmount);
            if (agreedAmount <= 0)
                throw new DomainException("قيمة الاتفاق يجب أن تكون أكبر من صفر.");

            AcceptedOfferId = offerId;
            AgreedAmount = agreedAmount;
            Status = OrderStatus.OfferAccepted;
            UpdatedAt = SystemClock.UtcNow;
        }

        /// <summary>تطبيق تعديل اتفاق تمت الموافقة عليه من الطرفين.</summary>
        public void ApplyAmendment(decimal newAmount)
        {
            if (Status is OrderStatus.Completed or OrderStatus.Cancelled)
                throw new DomainException("لا يمكن تعديل اتفاق طلب مكتمل أو ملغى.");

            newAmount = Money.Round(newAmount);
            if (newAmount <= 0)
                throw new DomainException("قيمة الاتفاق الجديدة يجب أن تكون أكبر من صفر.");

            AgreedAmount = newAmount;
            UpdatedAt = SystemClock.UtcNow;
        }

        public void StartWork()
        {
            if (Status != OrderStatus.OfferAccepted)
                throw new DomainException("يجب قبول عرض لهذا الطلب أولًا.");

            Status = OrderStatus.InProgress;
            UpdatedAt = SystemClock.UtcNow;
        }

        public void Complete()
        {
            if (Status != OrderStatus.InProgress)
                throw new DomainException("يجب بدء العمل على هذا الطلب أولًا.");

            Status = OrderStatus.Completed;
            UpdatedAt = SystemClock.UtcNow;
        }





        // Cancellation by customer
        public void CancelByCustomer(int ReasonId)
        {
            if (Status == OrderStatus.Cancelled)
                throw new DomainException("الطلب ملغى بالفعل.");

            if (Status == OrderStatus.Completed)
                throw new DomainException("لا يمكن إلغاء طلب مكتمل.");

            if (Status == OrderStatus.InProgress)
                throw new DomainException("لا يمكن إلغاء طلب بدأ العمل عليه من العميل.");

            Status = OrderStatus.Cancelled;
            UpdatedAt = SystemClock.UtcNow;

            // Add event to notify the provider
            AddDomainEvent(new OrderCancelledByCustomerEvent(this.Id, this.UserId, this.Offer?.ProviderId, ReasonId));
        }



        // Cancellation by provider
        public void CancelByProvider(int ReasonId)
        {
            if (Status == OrderStatus.Cancelled)
                throw new DomainException("الطلب ملغى بالفعل.");

            if (Status != OrderStatus.OfferAccepted && Status != OrderStatus.InProgress)
                throw new DomainException("لا يمكن إلغاء الطلب في حالته الحالية.");

            Status = OrderStatus.Cancelled;
            UpdatedAt = SystemClock.UtcNow;


            // Add event to reopen other offers
            AddDomainEvent(new OrderCancelledByProviderEvent(this.Id, this.UserId, this.Offer!.ProviderId, ReasonId));
        }



        // Cancellation by provider
        public void CancelByAdmin(
            int ReasonId,
            bool IssueRefund,
            int? AdminId = null,
            string? IpAddress = null,
            string? UserAgent = null)
        {
            // 1. التحقق من قواعد الحماية الأساسية (Domain Invariants)
            if (Status == OrderStatus.Cancelled)
                throw new DomainException("الطلب ملغى بالفعل.");

            // إذا كان الطلب مكتملًا وبدأت عمليات مالية، قد يُمنع الإلغاء المباشر دون تسوية
            if (Status == OrderStatus.Completed && !IssueRefund)
                throw new DomainException("يجب تحديد سياسة الاسترداد قبل إلغاء طلب مكتمل.");

            Status = OrderStatus.Cancelled;
            UpdatedAt = SystemClock.UtcNow;


            // Add event to reopen other offers
            AddDomainEvent(new OrderCancelledByAdminEvent(
                this.Id,
                this.UserId,
                this.Offer?.ProviderId,
                ReasonId,
                IssueRefund,
                AdminId,
                IpAddress,
                UserAgent));
        }

    }
}
