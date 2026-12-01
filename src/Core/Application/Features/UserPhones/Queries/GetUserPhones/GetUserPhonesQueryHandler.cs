using AutoMapper;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Features.UserPhones.Dto;
using MediatR;

namespace Core.Application.Features.UserPhones.Queries.GetUserPhones
{
    public sealed class GetUserPhonesQueryHandler(IUnitOfWork unitOfWork, IMapper mapper) : IRequestHandler<GetUserPhonesQuery, IReadOnlyList<GetUserPhonesDto>>
    {
        public async Task<IReadOnlyList<GetUserPhonesDto>> Handle(GetUserPhonesQuery request, CancellationToken cts)
        {
            var phones = await unitOfWork.UserPhoneRepository.GetAllByUserIdAsync(request.UserId, cts);

            // عدم وجود أرقام هاتف ليس خطأ؛ نعيد قائمة فارغة بحالة 200.
            return mapper.Map<IReadOnlyList<GetUserPhonesDto>>(phones);
        }
    }
}
