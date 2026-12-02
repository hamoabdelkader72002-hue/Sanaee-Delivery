using AutoMapper;
using Core.Application.Features.Providers.Dtos;
using Core.Domain.Entities;
using Core.Domain.Enums;


namespace Application.Features.Providers.Profiles
{
    public class ProviderMappingProfile : Profile
    {
        public ProviderMappingProfile()
        {
            CreateMap<Provider, ProviderDto>()
                .ForMember(dest => dest.ProviderId, opt => opt.MapFrom(src => src.ProviderId))
                .ForMember(dest => dest.NationalNumber, opt => opt.MapFrom(src => src.NationalNumber))
                .ForMember(dest => dest.IsAvailable, opt => opt.MapFrom(src => src.IsAvailable))
                .ForMember(dest => dest.FirstName, opt => opt.MapFrom(src => src.User.FirstName))
                .ForMember(dest => dest.LastName, opt => opt.MapFrom(src => src.User.LastName));


            CreateMap<Provider, GetAllProvidersDto>()
            // User Data
            .ForMember(dest => dest.FirstName, opt => opt.MapFrom(src => src.User.FirstName))
            .ForMember(dest => dest.LastName, opt => opt.MapFrom(src => src.User.LastName))
            .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.User.Email))
            .ForMember(dest => dest.PhoneNumber, opt => opt.MapFrom(src =>
                src.User.Phones
                    .OrderByDescending(phone => phone.IsDefault)
                    .Select(phone => phone.PhoneNumber)
                    .FirstOrDefault()))
            .ForMember(dest => dest.CreatedAt, opt => opt.MapFrom(src => src.User.CreatedAt))
            .ForMember(dest => dest.AverageRating, opt => opt.MapFrom(src => src.User.AverageRating))
            .ForMember(dest => dest.TotalReviewCount, opt => opt.MapFrom(src => src.User.TotalReviewCount))
            .ForMember(dest => dest.IsUserActive, opt => opt.MapFrom(src => src.User.IsActive))
            .ForMember(dest => dest.IsUserDeleted, opt => opt.MapFrom(src => src.User.IsDeleted))

            // Provider Data
            .ForMember(dest => dest.ProviderId, opt => opt.MapFrom(src => src.ProviderId))
            .ForMember(dest => dest.NationalNumber, opt => opt.MapFrom(src => src.NationalNumber))
            .ForMember(dest => dest.IsProviderAvailable, opt => opt.MapFrom(src => src.IsAvailable))
            // التوثيق: المستندات الأساسية الثلاثة فقط (بدون تصاريح التصنيفات) وكلها مقبولة.
            .ForMember(dest => dest.Verified, opt => opt.MapFrom(src =>
                src.ProviderDocuments.Count(d => d.CategoryId == null) >= 3 &&
                src.ProviderDocuments.Where(d => d.CategoryId == null).All(d => d.Status == DocumentStatus.Approved)))

            // Category Data
            .ForMember(dest => dest.Categories, opt => opt.MapFrom(src => src.ProviderCategories));


            CreateMap<ProviderCategory, GetAllProviderDtoHelper>()
                .ForMember(dest => dest.CategoryId, opt => opt.MapFrom(src => src.CategoryId))
                .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Category.Name));



            CreateMap<Provider, GetProviderForAdminDto>()
            // User Data
            .ForMember(dest => dest.UserId, opt => opt.MapFrom(src => src.User.UserId))
            .ForMember(dest => dest.FirstName, opt => opt.MapFrom(src => src.User.FirstName))
            .ForMember(dest => dest.LastName, opt => opt.MapFrom(src => src.User.LastName))
            .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.User.Email))
            .ForMember(dest => dest.PhoneNumber, opt => opt.MapFrom(src =>
                src.User.Phones
                    .OrderByDescending(phone => phone.IsDefault)
                    .Select(phone => phone.PhoneNumber)
                    .FirstOrDefault()))
            .ForMember(dest => dest.AverageRating, opt => opt.MapFrom(src => src.User.AverageRating))
            .ForMember(dest => dest.TotalReviewCount, opt => opt.MapFrom(src => src.User.TotalReviewCount))
            .ForMember(dest => dest.CreatedAt, opt => opt.MapFrom(src => src.User.CreatedAt))
            .ForMember(dest => dest.UpdatedAt, opt => opt.MapFrom(src => src.User.UpdatedAt))
            .ForMember(dest => dest.IsUserActive, opt => opt.MapFrom(src => src.User.IsActive))
            .ForMember(dest => dest.IsUserDeleted, opt => opt.MapFrom(src => src.User.IsDeleted))

            // Provider Data
            .ForMember(dest => dest.ProviderId, opt => opt.MapFrom(src => src.ProviderId))
            .ForMember(dest => dest.NationalNumber, opt => opt.MapFrom(src => src.NationalNumber))
            .ForMember(dest => dest.IsProviderAvailable, opt => opt.MapFrom(src => src.IsAvailable))

            // Category Data
            .ForMember(dest => dest.Categories, opt => opt.MapFrom(src => src.ProviderCategories));
        }
    }
}
