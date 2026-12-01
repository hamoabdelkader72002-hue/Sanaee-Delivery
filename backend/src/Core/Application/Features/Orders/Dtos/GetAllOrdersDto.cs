using Core.Domain.Enums;


namespace Core.Application.Features.Orders.Dtos
{
    public class GetAllOrdersDto
    {
        public int OrderId { get; set; }
        public OrderStatus Status { get; private set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public bool IsClientReviewed { get; set; } = false;
        public bool IsProviderReviewed { get; set; } = false;


        public int UserId { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;

        /// <summary>العميل محذوف حذفًا ناعمًا؛ تظهر الطلبات للإدارة مع هذه العلامة.</summary>
        public bool IsUserDeleted { get; set; }


        public int CategoryId { get; set; }
        public string Name { get; set; } = string.Empty;

        /// <summary>التصنيف محذوف حذفًا ناعمًا.</summary>
        public bool IsCategoryDeleted { get; set; }


        public int AddressId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string Region { get; set; } = string.Empty;

        /// <summary>العنوان محذوف حذفًا ناعمًا.</summary>
        public bool IsAddressDeleted { get; set; }


        public int? AcceptedOfferId { get; set; }
        public int? ProviderId { get; set; }

        /// <summary>قيمة الاتفاق النهائية بعد اعتماد العرض/التعديلات.</summary>
        public decimal AgreedAmount { get; set; }
    }
}
