using Core.Application.Common.Errors;
using Core.Application.Resources;

namespace Core.Application.Common.Exceptions
{
    public class ForbiddenAccessException : Exception
    {
        public string Code { get; }

        public ForbiddenAccessException()
            : base(ErrorMessages.ForbiddenAccountInactive)
        {
            Code = ErrorCodes.AccountInactive;
        }

        public ForbiddenAccessException(string message)
            : base(message)
        {
            Code = ErrorCodes.Forbidden;
        }
    }
}
