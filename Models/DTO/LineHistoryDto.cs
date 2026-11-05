namespace Virtual_Sweing_Unit_Web_Based.Models.DTO
{
    public class LineHistoryDto
    {
        public record LineHistoryEntryDto(
       string? MachineTagno,
       string? MachineName,
       string? OperationName,
       DateTime? AssignedDt,
       DateTime? ReleasedDt,
       double? DurationMinutes,
       string? Duration,
       bool IsCurrent
   );



        public record LineHistoryDayDto(
        DateTime? Date,
        List<LineHistoryEntryDto> Entries
    );

        public record LineHistoryGroupDto(
            int? LineId,
            string? LineName,
            List<LineHistoryDayDto> Days
        );


    }
}
