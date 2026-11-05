using System.Drawing;

namespace CMT_Offline_Testing.Models.Entities
{
 
        public class CmtTarget
        {
            public long CmtId { get; set; }
            public string BndId { get; set; }
            public string FloorId { get; set; }
            public string LineId { get; set; }
            public string Status { get; set; } // O=Open, C=Closed/Offline, X=Cancelled
            public string Usnam { get; set; }
            public DateTime CpuDt { get; set; }
            public TimeSpan CpuTm { get; set; }
            public string ClUsnam { get; set; }
            public DateTime? ClCpuDt { get; set; }
            public TimeSpan? ClCpuTm { get; set; }

            // Navigation
            public Floor Floor { get; set; }
            public CmtLine Line { get; set; }
            public CjcBundle Bundle { get; set; }
        }
    }

