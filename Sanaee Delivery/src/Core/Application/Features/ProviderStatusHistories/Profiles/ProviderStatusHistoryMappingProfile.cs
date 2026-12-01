

using AutoMapper;
using Core.Application.Features.ProviderStatusHistories.Dto;
using Core.Domain.Entities;

namespace Core.Application.Features.ProviderStatusHistories.Profiles
{
    public class ProviderStatusHistoryMappingProfile : Profile
    {
        public ProviderStatusHistoryMappingProfile()
        {
            CreateMap<ProviderStatusHistory, GetProviderStatusHistoriesDto>()
                .ForMember(dest => dest.FirstName, opt => opt.MapFrom(src => src.Admin.FirstName))
                .ForMember(dest => dest.LastName, opt => opt.MapFrom(src => src.Admin.LastName));
        }
    }
}
