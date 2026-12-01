

using Application.Features.CancellationReasons.Dto;
using AutoMapper;
using Core.Application.Features.CancellationReasons.Dto;
using Core.Domain.Entities;

namespace Core.Application.Features.CancellationReasons.Profiles
{
    public class CancelationReasonMappingProfile : Profile
    {
        public CancelationReasonMappingProfile()
        {
            CreateMap<CancelationReason, GetUserCancelationReasonDto>();
            CreateMap<CancelationReason, GetCancelationReasonByIdDto>();
        }
    }
}
