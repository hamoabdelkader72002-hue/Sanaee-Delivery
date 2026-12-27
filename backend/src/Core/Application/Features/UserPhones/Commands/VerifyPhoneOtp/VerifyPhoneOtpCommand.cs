

using MediatR;

namespace Core.Application.Features.UserPhones.Commands.VerifyPhoneOtp
{
    public sealed record VerifyPhoneOtpCommand(string PhoneNumber, string Code) : IRequest;
    
}
