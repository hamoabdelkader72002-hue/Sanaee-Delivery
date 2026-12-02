
using AutoMapper;
using Core.Application.Features.ProviderDocuments.Dtos;
using Core.Domain.Entities;

namespace Core.Application.Features.ProviderDocuments.Profiles
{
    public class ProviderDocumentMappingProfile : Profile
    {
        public ProviderDocumentMappingProfile()
        {
            CreateMap<ProviderDocumentDto, ProviderDocument>();

            CreateMap<ProviderDocument, GetDocumentDto>()
                .ForMember(dest => dest.FirstName, opt => opt.MapFrom(src => src.User!.FirstName))
                .ForMember(dest => dest.LastName, opt => opt.MapFrom(src => src.User!.LastName))
                .ForMember(dest => dest.CategoryName, opt => opt.MapFrom(src =>
                    src.Category != null ? src.Category.Name : null));
        }
    }
}
