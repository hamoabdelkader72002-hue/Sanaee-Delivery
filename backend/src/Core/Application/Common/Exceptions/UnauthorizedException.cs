using Core.Application.Common.Errors;

namespace Core.Application.Common.Exceptions
{
    public class UnauthorizedException : Exception
    {
        public string Code { get; }
        public UnauthorizedException(string message, string code = ErrorCodes.InvalidCredentials)
            : base(message)
        {
            Code = code;
        }
    }
}
