// Services/Mapping/LineProfile.cs
using AutoMapper;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Line;

using Virtual_Sweing_Unit_Web_Based.Models.Entities;

namespace Virtual_Sweing_Unit_Web_Based.Services.Mapping
{
    public class LineProfile : Profile
    {
        public LineProfile()
        {
            // Entity → Summary DTO (used inside grids)
            CreateMap<Line, LineDto>()
                .ForMember(d => d.MachineCount, o => o.MapFrom(s => s.Machines == null ? 0 : s.Machines.Count))
                .ForMember(d => d.AssignedMachines, o => o.MapFrom(s => s.Machines ?? new List<Machine>()));

            // Machine entity → MachineSummaryDto
            CreateMap<Machine, MachineSummaryDto>()
                .ForMember(d => d.MachineTagNo, o => o.MapFrom(s => s.MachineTagno))
                .ForMember(d => d.BrandName, o => o.MapFrom(s => s.Brand != null ? s.Brand.BrandName : string.Empty))
                .ForMember(d => d.TypeName, o => o.MapFrom(s => s.Type != null ? s.Type.TypeName : string.Empty));

            // Machine → AvailableMachineDto
            CreateMap<Machine, Models.DTO.Machine.AvailableMachineDto>()
                .ForMember(d => d.MachineTagNo, o => o.MapFrom(s => s.MachineTagno ?? string.Empty))
                .ForMember(d => d.BrandName, o => o.MapFrom(s => s.Brand != null ? s.Brand.BrandName : string.Empty))
                .ForMember(d => d.TypeName, o => o.MapFrom(s => s.Type != null ? s.Type.TypeName : string.Empty));
        }
    }
}