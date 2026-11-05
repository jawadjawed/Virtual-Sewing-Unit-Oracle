namespace Virtual_Sweing_Unit_Web_Based.Models
{
    public class ZppCmtTarget
    {
       
            public long CmtId { get; set; }
            public long BndId { get; set; }
            public string RngId { get; set; }
            public string FloorId { get; set; }
            public string LineId { get; set; }
            public string Status { get; set; } = "O"; // O=Open, X=Deleted, C=Completed
            public string Usnam { get; set; }
            public DateTime Cpudt { get; set; }
            public DateTime Cputm { get; set; }
        }

        public class ZppCjcBundles
        {
            public long BndId { get; set; }
            public string CjcNo { get; set; }
            public string SoSize { get; set; }
            public string RngId { get; set; }
            public int Tpcs { get; set; }
            public int RejPcs { get; set; }
        }

        public class ZppCjcDetails
        {
            public string CjcNo { get; set; }
            public string Pmatn { get; set; }
            public string Vbeln { get; set; }
            public string SoColId { get; set; }
        }

        public class ZppCjcRanges
        {
            public string RngId { get; set; }
            public string RefNo { get; set; }
            public string CjcNo { get; set; }
        }

        public class ZppFloor
        {
            public string Werks { get; set; }
            public string FloorId { get; set; }
            public string FloorName { get; set; }
        }

        public class ZppCmtLine
        {
            public string Werks { get; set; }
            public string FloorId { get; set; }
            public string LineId { get; set; }
            public string LineName { get; set; }
        }

        public class ZppCmtEmps
        {
            public string FloorId { get; set; }
            public string LineId { get; set; }
        }

        public class ZppObSheet
        {
            public string Vbeln { get; set; }
            public string Pmatn { get; set; }
            public decimal ObdDtime { get; set; }
        }

        public class ZppColorList
        {
            public string ColorId { get; set; }
            public string ColorText { get; set; }
        }

        // SAP Standard Table Mappings
        public class Vbak
        {
            public string Vbeln { get; set; }
            public string Kunr { get; set; }
        }

        public class Vbkd
        {
            public string Vbeln { get; set; }
            public string Posnr { get; set; }
            public string Bstkd { get; set; }
            public string IhrezE { get; set; }
        }

        public class Kna1
        {
            public string Kunr { get; set; }
            public string Name1 { get; set; }
            public string Name4 { get; set; }
        }

        public class Makt
        {
            public string Matnr { get; set; }
            public string Maktx { get; set; }
        }

    }



    