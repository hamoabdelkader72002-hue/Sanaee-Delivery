using Core.Application.Common.Errors;
using Core.Application.Resources;

namespace Core.Application.Common.Exceptions
{
    public class NotFoundException : Exception
    {
        public string Code { get; } = ErrorCodes.NotFound;

        public NotFoundException()
            : base(ErrorMessages.NotFound)
        {
        }

        public NotFoundException(string message)
            : base(message)
        {
        }

        public NotFoundException(string name, object key)
            : base(ErrorMessages.NotFound)
        {
        }
    }
}
