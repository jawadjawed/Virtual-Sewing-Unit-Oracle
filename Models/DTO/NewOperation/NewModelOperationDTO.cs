using System.ComponentModel.DataAnnotations;

namespace Virtual_Sweing_Unit_Web_Based.Models.DTO.NewOperation
{
    public class NewModelOperationDto
    {
        public string MdlOpId { get; set; } = string.Empty;
        public string MdlMstrId { get; set; } = string.Empty;
        public string? ModelCode { get; set; }
        public string? ModelName { get; set; }
        public string OpMId { get; set; } = string.Empty;
        public string OpName { get; set; } = string.Empty;
        public string? MachineType { get; set; }
        public int SeqOrdr { get; set; }
        public decimal OpSam { get; set; }
        public decimal OpRate { get; set; }
        public decimal OpOperatorReq { get; set; }
        public bool IsActive { get; set; }
        public DateTime? CreatedDate { get; set; }
        public string? Username { get; set; }
        public string? MachineTypeName { get; set; }
    }

    public class NewCreateModelOperationDto
    {
        [Required]
        public string MdlMstrId { get; set; } = string.Empty;

        [Required]
        public string OpMId { get; set; } = string.Empty;

        /// <summary>Optional — when null the next sequence number is assigned automatically.</summary>
        public int? SeqOrdr { get; set; }

        /// <summary>Optional overrides — when null the operation master defaults are copied.</summary>
        public decimal? OpSam { get; set; }
        public decimal? OpRate { get; set; }
        public decimal? OpOperatorReq { get; set; }
    }

    public class NewUpdateModelOperationDto
    {
        [Range(1, int.MaxValue)]
        public int SeqOrdr { get; set; }

        [Range(0, 9999999999.99)]
        public decimal OpSam { get; set; }

        [Range(0, 9999999999.99)]
        public decimal OpRate { get; set; }

        [Range(0, 9999999999.99)]
        public decimal OpOperatorReq { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
