using Virtual_Sweing_Unit_Web_Based.Models.DTO;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine;
using Virtual_Sweing_Unit_Web_Based.Models.Entities;

namespace Virtual_Sweing_Unit_Web_Based.Data.Repository
{
    internal static class MachineSql
    {
        public const string Table = "ZPP_VS_MACHINES";

        public const string From = @"
            FROM ZPP_VS_MACHINES m
            LEFT JOIN ZPP_VS_MACHTYP t ON t.type_id = m.type_id
            LEFT JOIN ZPP_VS_MACHBRND b ON b.brand_id = m.brand_id
            LEFT JOIN ZPP_VS_LINE l ON l.line_id = m.current_id";

        public const string Select = @"
            SELECT m.machine_id AS MachineId,
                   m.machine_name AS MachineName,
                   m.machine_model AS MachineModel,
                   m.machine_tagno AS MachineTagno,
                   m.machine_category AS MachineCategory,
                   NULLIF(m.type_id, 0) AS TypeId,
                   t.type_name AS TypeName,
                   NULLIF(m.brand_id, 0) AS BrandId,
                   b.brand_name AS BrandName,
                   NULLIF(m.current_id, 0) AS CurrentLineId,
                   l.line_name AS CurrentLineName,
                   m.eby AS CreatedBy,
                   m.eip AS CreatedIp,
                   m.edate AS CreatedDate,
                   m.mby AS ModifiedBy,
                   m.mip AS ModifiedIp,
                   m.mdate AS ModifiedDate " + From;

        public static string NormalizeTag(string tagNo) => tagNo.Replace(" ", "").ToUpperInvariant();

        public static string LikeTerm(string value) =>
            "%" + value.Trim().ToLowerInvariant()
                .Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_") + "%";
    }

    internal sealed class MachineRow
    {
        public int MachineId { get; set; }
        public string? MachineName { get; set; }
        public string? MachineModel { get; set; }
        public string? MachineTagno { get; set; }
        public string? MachineCategory { get; set; }
        public int? TypeId { get; set; }
        public string? TypeName { get; set; }
        public int? BrandId { get; set; }
        public string? BrandName { get; set; }
        public int? CurrentLineId { get; set; }
        public string? CurrentLineName { get; set; }
        public string? CreatedBy { get; set; }
        public string? CreatedIp { get; set; }
        public DateTime? CreatedDate { get; set; }
        public string? ModifiedBy { get; set; }
        public string? ModifiedIp { get; set; }
        public DateTime? ModifiedDate { get; set; }

        public MachineDto ToDto() => new()
        {
            MachineId = MachineId,
            MachineName = MachineName,
            MachineModel = MachineModel,
            MachineTagno = MachineTagno,
            MachineCategory = MachineCategory,
            TypeId = TypeId,
            TypeName = TypeName,
            BrandId = BrandId,
            BrandName = BrandName,
            CurrentLineId = CurrentLineId,
            CurrentLineName = CurrentLineName,
            IsActive = true,
            CreatedBy = CreatedBy,
            CreatedIp = CreatedIp,
            CreatedDate = CreatedDate.GetValueOrDefault(),
            ModifiedBy = ModifiedBy,
            ModifiedIp = ModifiedIp,
            ModifiedDate = ModifiedDate
        };

        public Machine ToEntity() => new()
        {
            MachineId = MachineId,
            MachineName = MachineName,
            MachineModel = MachineModel,
            MachineTagno = MachineTagno,
            MachineCategory = MachineCategory,
            TypeId = TypeId,
            BrandId = BrandId,
            CurrentLineId = CurrentLineId,
            Brand = BrandName is null ? null : new MachineBrand { BrandName = BrandName },
            Type = TypeName is null ? null : new MachineType { TypeName = TypeName }
        };
    }
}