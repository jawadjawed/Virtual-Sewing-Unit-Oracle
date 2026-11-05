namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.Line
{
    public class AssignMachineDto
    {

        public int LineId { get; set; }
        public int MachineId { get; set; }
       
    }
   

    public class UnassignMachineDto
    {
        public int MachineId { get; set; }
    }
}
