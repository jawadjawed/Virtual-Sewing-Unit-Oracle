using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Virtual_Sweing_Unit_Web_Based.Models.Entities
{
    [Table("VIRTUALSEWING_MACHINE")]
    public class VirtualSewingMachine
    {
        [Key]
        [Column("MACHINE_ID")]
        public int MachineId { get; set; }

        [Column("MACHINE_NAME")]
        [StringLength(50)]
        public string MachineName { get; set; }

        [Column("TYPE_ID")]
        public int? TypeId { get; set; }

        [Column("BRAND_ID")]
        public int? BrandId { get; set; }

        [Column("MACHINE_MODEL")]
        [StringLength(50)]
        public string MachineModel { get; set; }

        [Column("MACHINE_TAGNO")]
        [StringLength(50)]
        public string MachineTagNo { get; set; }

        [Column("MACHINE_CATEGORY")]
        [StringLength(20)]
        public string MachineCategory { get; set; }

        [Column("CURRENT_LINE_ID")]
        [ForeignKey("CurrentLine")]
        public int? CurrentLineId { get; set; }

        // Navigation properties
        public virtual VirtualSewingLine CurrentLine { get; set; }
        public virtual MachineBrand Brand { get; set; }
        public virtual MachineType Type { get; set; }
    }
}
