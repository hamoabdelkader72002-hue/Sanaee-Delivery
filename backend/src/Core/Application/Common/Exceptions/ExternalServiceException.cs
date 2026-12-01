using Core.Application.Common.Errors;
using Core.Application.Resources;

namespace Core.Application.Common.Exceptions
{
    /// <summary>
    /// فشل في خدمة خارجية (بوابة دفع، مزوّد SMS...). لا يكشف تفاصيل المزوّد للعميل.
    /// </summary>
    public class ExternalServiceException : Exception
    {
        public string Code { get; } = ErrorCodes.ExternalServiceUnavailable;

        public ExternalServiceException(string message)
            : base(message)
        {
        }

        public ExternalServiceException(string message, Exception innerException)
            : base(message, innerException)
        {
        }

        public ExternalServiceException()
            : base(ErrorMessages.ExternalServiceUnavailable)
        {
        }
    }
}
