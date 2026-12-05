using AutoMapper;
using Core.Application.Features.Customers.Dtos;
using Core.Domain.Entities;


namespace Application.Features.Customers.Profiles
{
    public class UserMappingProfile : Profile
    {
        public UserMappingProfile()
        {

            CreateMap<User, UserDto>()
                .ForMember(dest => dest.PhoneNumberLast4, opt => opt.MapFrom(src =>
                    src.Phones
                        .OrderByDescending(phone => phone.IsDefault)
                        .Select(phone => phone.PhoneNumberLast4)
                        .FirstOrDefault()));

            CreateMap<User, GetCustomerDto>()
                .ForMember(dest => dest.Phones, opt => opt.MapFrom(
                            src => src.Phones.OrderByDescending(phone => phone.IsDefault)));


        }
    }
}
