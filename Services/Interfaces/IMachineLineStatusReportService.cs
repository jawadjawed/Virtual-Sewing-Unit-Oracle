using Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine;

namespace Virtual_Sweing_Unit_Web_Based.Services.Interfaces
{
    public interface IMachineLineStatusReportService
    {
        byte[] GeneratePdf(List<MachineLineStatusDto> machines,string lineName,string status);
    }
}