using Core.Application.Common.Errors;

namespace Core.Application.Common.Exceptions
{
    /// <summary>يُترجم إلى HTTP 429 مع ProblemDetails وكود ثابت.</summary>
    public class TooManyRequestsException : Exception
    {
        public string Code { get; }

        public TooManyRequestsException(string message, string code = ErrorCodes.RateLimited)
            : base(message)
        {
            Code = code;
        }
    }
}
