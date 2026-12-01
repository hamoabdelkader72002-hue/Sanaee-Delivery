using Application.Features.Reviews.Dto;
using AutoMapper;
using Core.Application.Features.Reviews.Dto;
using Core.Domain.Entities;

namespace Core.Application.Features.Reviews.Profiles
{
    public class ReviewMappingProfile : Profile
    {
        public ReviewMappingProfile()
        {
            CreateMap<Review, GetReviewByIdDto>()
                .ForMember(dest => dest.ReviewerFirstName, opt => opt.MapFrom(src => src.Reviewer.FirstName))
                .ForMember(dest => dest.ReviewerLastName, opt => opt.MapFrom(src => src.Reviewer.LastName))
                .ForMember(dest => dest.ReviewerEmail, opt => opt.MapFrom(src => src.Reviewer.Email))
                .ForMember(dest => dest.ReviewerType, opt => opt.MapFrom(src => src.Reviewer.Type));

            CreateMap<Review, GetReviewsByRevieweeIdDto>()
                .ForMember(dest => dest.ReviewerId, opt => opt.MapFrom(src => src.ReviewerId))
                .ForMember(dest => dest.FirstName, opt => opt.MapFrom(src => src.Reviewer.FirstName))
                .ForMember(dest => dest.LastName, opt => opt.MapFrom(src => src.Reviewer.LastName))
                .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.Reviewer.Email));
        }
    }
}
