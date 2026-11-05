using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Virtual_Sweing_Unit_Web_Based.Models.Entities
{
    public class VirtualSewingLine
    {
        

        [Key]
        public int LineId { get; set; }

       
        [StringLength(10)]
        public string LineName { get; set; }

        // Navigation property
        public virtual ICollection<Machine> Machines { get; set; }


    }
}

