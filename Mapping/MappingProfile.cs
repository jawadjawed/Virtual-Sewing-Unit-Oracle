// Mappings/MappingProfile.cs
using AutoMapper;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Model;
using Virtual_Sweing_Unit_Web_Based.Models.Entities;

namespace Virtual_Sweing_Unit_Web_Based.Mappings
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            // Model mappings
            CreateMap<Model, ModelDto>()
                .ForMember(dest => dest.Status, opt => opt.MapFrom(src => src.IsActive ? "Active" : "Inactive"))
                .ForMember(dest => dest.Duration, opt => opt.MapFrom(src =>
                    src.EndDate.HasValue
                        ? $"{(src.EndDate.Value - src.StartDate).TotalDays:F0} days"
                        : $"{(DateTime.Now - src.StartDate).TotalDays:F0} days (ongoing)"));

            CreateMap<CreateModelDto, Model>();
            CreateMap<UpdateModelDto, Model>();
        }
    }
}