using Core.Application.Common.Errors;

namespace Core.Application.Common.Exceptions
{
    public class BadRequestException : Exception
    {
        public string Code { get; }

        public BadRequestException(string message, string code = ErrorCodes.BadRequest)
            : base(message)
        {
            Code = code;
        }

        public BadRequestException(
            string message,
            Exception innerException,
            string code = ErrorCodes.BadRequest)
            : base(message, innerException)
        {
            Code = code;
        }
    }
}
