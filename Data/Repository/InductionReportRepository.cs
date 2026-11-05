
using Dapper;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Reports;

namespace Virtual_Sweing_Unit_Web_Based.Data.Repository
{
    public class InductionReportRepository : IInductionReportRepository
    {
        private readonly SapHanaConnectionFactory _connectionFactory;

        public InductionReportRepository(SapHanaConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        private static string Like(string s) => "%" + s.Trim().ToUpperInvariant() + "%";
        //        public async Task<List<InductionFilterRaw>> GetFilterCombosAsync(string fromDate, string toDate)
        //        {
        //            const string sql = @"
        //SELECT DISTINCT
        //    COALESCE(TRIM(CUST.""NAME1""), '')   AS CustomerName,
        //    COALESCE(TRIM(JC.""VBELN""), '')     AS PoNo,
        //    COALESCE(TRIM(SOD.""BSTKD""), '')    AS Style,
        //    COALESCE(TRIM(SOD.""IHREZ_E""), '')  AS WorkOrder
        //FROM saphanadb.""ZPP_CMT_TARGET"" A
        //INNER JOIN saphanadb.""ZPP_CJCBUNDLES"" B
        //    ON B.""BNDID"" = A.""BNDID""
        //LEFT JOIN (
        //    SELECT TRIM(""CYY"") || '-' || TRIM(""CMM"") || '-' || TRIM(""JOBCARD"") AS ""CJCNO"",
        //           MAX(""VBELN"") AS ""VBELN""
        //    FROM saphanadb.""ZPP_CJCDETAILS""
        //    WHERE TRIM(""CANCEL"") = '' AND TRIM(""STATUS"") IN ('O', 'C')
        //    GROUP BY TRIM(""CYY"") || '-' || TRIM(""CMM"") || '-' || TRIM(""JOBCARD"")
        //) JC ON JC.""CJCNO"" = B.""CJCNO""
        //LEFT JOIN saphanadb.""VBKD"" SOD
        //    ON SOD.""VBELN"" = JC.""VBELN"" AND SOD.""POSNR"" = '000000'
        //LEFT JOIN saphanadb.""VBAK"" SO
        //    ON SO.""VBELN"" = JC.""VBELN""
        //LEFT JOIN saphanadb.""KNA1"" CUST
        //    ON CUST.""KUNNR"" = SO.""KUNNR""
        //WHERE A.""STATUS"" <> 'X'
        //  AND A.""CPUDT"" >= :fromDate
        //  AND A.""CPUDT"" <= :toDate
        //  AND COALESCE(TRIM(A.""CPUTM""), '') NOT IN ('', '0', '000000')";

        //            return (await _connectionFactory.WithConnectionAsync(conn =>
        //                conn.QueryAsync<InductionFilterRaw>(sql, new { fromDate, toDate }))).ToList();
        //        }



        public async Task<List<InductionFilterRaw>> GetFilterCombosAsync(string fromDate, string toDate)
        {
            const string sql = @"
SELECT DISTINCT
    COALESCE(TRIM(C.""LINE_NAME""), '')  AS LineName,
    COALESCE(TRIM(CUST.""NAME1""), '')   AS CustomerName,
    COALESCE(TRIM(JC.""VBELN""), '')     AS PoNo,
    COALESCE(TRIM(SOD.""BSTKD""), '')    AS Style,
    COALESCE(TRIM(SOD.""IHREZ_E""), '')  AS WorkOrder
FROM saphanadb.""ZPP_CMT_TARGET"" A
INNER JOIN saphanadb.""ZPP_CJCBUNDLES"" B
    ON B.""BNDID"" = A.""BNDID""
INNER JOIN saphanadb.""ZPP_VS_LINE"" C
    ON C.""LINE_ID""  = A.""LINE_ID""
   AND C.""FLOOR_ID"" = A.""FLOOR_ID""
LEFT JOIN (
    SELECT TRIM(""CYY"") || '-' || TRIM(""CMM"") || '-' || TRIM(""JOBCARD"") AS ""CJCNO"",
           MAX(""VBELN"") AS ""VBELN""
    FROM saphanadb.""ZPP_CJCDETAILS""
    WHERE TRIM(""CANCEL"") = '' AND TRIM(""STATUS"") IN ('O', 'C')
    GROUP BY TRIM(""CYY"") || '-' || TRIM(""CMM"") || '-' || TRIM(""JOBCARD"")
) JC ON JC.""CJCNO"" = B.""CJCNO""
LEFT JOIN saphanadb.""VBKD"" SOD
    ON SOD.""VBELN"" = JC.""VBELN"" AND SOD.""POSNR"" = '000000'
LEFT JOIN saphanadb.""VBAK"" SO
    ON SO.""VBELN"" = JC.""VBELN""
LEFT JOIN saphanadb.""KNA1"" CUST
    ON CUST.""KUNNR"" = SO.""KUNNR""
WHERE A.""STATUS"" <> 'X'
  AND A.""CPUDT"" >= :fromDate
  AND A.""CPUDT"" <= :toDate
  AND COALESCE(TRIM(A.""CPUTM""), '') NOT IN ('', '0', '000000')";

            return (await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryAsync<InductionFilterRaw>(sql, new { fromDate, toDate }))).ToList();
        }
        //        public async Task<List<InductionReportRaw>> GetInductionReportAsync(InductionReportFilter f)
        //        {
        //            // Bundle must have a real inline (induction-in) scan inside the date range
        //            var conditions = new List<string>
        //            {
        //                @"A.""STATUS"" <> 'X'",
        //                @"A.""CPUDT"" >= :fromDate",
        //                @"A.""CPUDT"" <= :toDate",
        //                @"COALESCE(TRIM(A.""CPUTM""), '') NOT IN ('', '0', '000000')"
        //            };

        //            var p = new DynamicParameters();
        //            p.Add("fromDate", f.FromDate);
        //            p.Add("toDate", f.ToDate);

        //            if (!string.IsNullOrWhiteSpace(f.Customer))
        //            {
        //                conditions.Add(@"UPPER(TRIM(CUST.""NAME1"")) LIKE :customer");
        //                p.Add("customer", Like(f.Customer));
        //            }
        //            if (!string.IsNullOrWhiteSpace(f.Style))
        //            {
        //                conditions.Add(@"UPPER(TRIM(SOD.""BSTKD"")) LIKE :style");
        //                p.Add("style", Like(f.Style));
        //            }
        //            if (!string.IsNullOrWhiteSpace(f.PoNo))
        //            {
        //                conditions.Add(@"UPPER(TRIM(JC.""VBELN"")) LIKE :poNo");
        //                p.Add("poNo", Like(f.PoNo));
        //            }
        //            if (!string.IsNullOrWhiteSpace(f.WorkOrder))
        //            {
        //                conditions.Add(@"UPPER(TRIM(SOD.""IHREZ_E"")) LIKE :workOrder");
        //                p.Add("workOrder", Like(f.WorkOrder));
        //            }

        //            var whereClause = string.Join(" AND ", conditions);

        //            var sql = $@"
        //SELECT
        //    A.""CPUDT""                              AS InDate,
        //    COALESCE(TRIM(CUST.""NAME1""), '')       AS CustomerName,
        //    COALESCE(TRIM(JC.""VBELN""), '')         AS PoNo,
        //    COALESCE(TRIM(SOD.""BSTKD""), '')        AS Style,
        //    COALESCE(TRIM(MK.""MAKTX""), '')         AS GarmentDescription,
        //    COALESCE(TRIM(PCOL.""COLORTEXT""), '')   AS FabricColor,
        //    COALESCE(TRIM(B.""SOSIZE""), '')         AS Size,
        //    SUM(COALESCE(B.""TPCS"", 0) - COALESCE(B.""REJPCS"", 0)) AS InPieces,
        //    SUM(CASE
        //            WHEN COALESCE(TRIM(A.""CLCPUDT""), '') NOT IN ('', '0', '00000000')
        //             AND COALESCE(TRIM(A.""CLCPUTM""), '') NOT IN ('', '0', '000000')
        //            THEN COALESCE(B.""TPCS"", 0) - COALESCE(B.""REJPCS"", 0)
        //            ELSE 0
        //        END) AS OutPieces
        //FROM saphanadb.""ZPP_CMT_TARGET"" A
        //INNER JOIN saphanadb.""ZPP_CJCBUNDLES"" B
        //    ON B.""BNDID"" = A.""BNDID""
        //LEFT JOIN (
        //    SELECT TRIM(""CYY"") || '-' || TRIM(""CMM"") || '-' || TRIM(""JOBCARD"") AS ""CJCNO"",
        //           MAX(""VBELN"")  AS ""VBELN"",
        //           MAX(""PCOLID"") AS ""PCOLID""
        //    FROM saphanadb.""ZPP_CJCDETAILS""
        //    WHERE TRIM(""CANCEL"") = '' AND TRIM(""STATUS"") IN ('O', 'C')
        //    GROUP BY TRIM(""CYY"") || '-' || TRIM(""CMM"") || '-' || TRIM(""JOBCARD"")
        //) JC ON JC.""CJCNO"" = B.""CJCNO""
        //LEFT JOIN saphanadb.""VBKD"" SOD
        //    ON SOD.""VBELN"" = JC.""VBELN"" AND SOD.""POSNR"" = '000000'
        //LEFT JOIN saphanadb.""VBAK"" SO
        //    ON SO.""VBELN"" = JC.""VBELN""
        //LEFT JOIN saphanadb.""KNA1"" CUST
        //    ON CUST.""KUNNR"" = SO.""KUNNR""
        //LEFT JOIN saphanadb.""ZPP_COLORLIST"" PCOL
        //    ON TRIM(PCOL.""COLORID"") = TRIM(JC.""PCOLID"")
        //-- material of the sales order: collapsed to ONE row per order so pieces are never multiplied
        //LEFT JOIN (
        //    SELECT ""MANDT"", ""VBELN"", MAX(""MATNR"") AS ""MATNR""
        //    FROM saphanadb.""VBAP""
        //    GROUP BY ""MANDT"", ""VBELN""
        //) VP ON VP.""VBELN"" = JC.""VBELN""
        //    AND VP.""MANDT"" = SO.""MANDT""
        //LEFT JOIN saphanadb.""MAKT"" MK
        //    ON MK.""MANDT"" = VP.""MANDT""
        //   AND MK.""MATNR"" = VP.""MATNR""
        //   AND MK.""SPRAS"" = 'E'
        //WHERE {whereClause}
        //GROUP BY A.""CPUDT"", CUST.""NAME1"", JC.""VBELN"", SOD.""BSTKD"",
        //         MK.""MAKTX"", PCOL.""COLORTEXT"", B.""SOSIZE""
        //ORDER BY A.""CPUDT"", CUST.""NAME1"", JC.""VBELN"", SOD.""BSTKD"", PCOL.""COLORTEXT""";

        //            return (await _connectionFactory.WithConnectionAsync(conn =>
        //                conn.QueryAsync<InductionReportRaw>(sql, p))).ToList();
        //        }

        //        //Querry before not comparing with the values from efficiency
        //        public async Task<List<InductionReportRaw>> GetInductionReportAsync(InductionReportFilter f)
        //        {
        //            var conditions = new List<string>
        //    {
        //        @"A.""STATUS"" <> 'X'",
        //        @"A.""CPUDT"" >= :fromDate",
        //        @"A.""CPUDT"" <= :toDate",
        //        @"COALESCE(TRIM(A.""CPUTM""), '') NOT IN ('', '0', '000000')"
        //    };

        //            var p = new DynamicParameters();
        //            p.Add("fromDate", f.FromDate);
        //            p.Add("toDate", f.ToDate);

        //            if (!string.IsNullOrWhiteSpace(f.Line))
        //            {
        //                conditions.Add(@"UPPER(TRIM(C.""LINE_NAME"")) = :line");
        //                p.Add("line", f.Line.Trim().ToUpperInvariant());
        //            }
        //            if (!string.IsNullOrWhiteSpace(f.Customer))
        //            {
        //                conditions.Add(@"UPPER(TRIM(CUST.""NAME1"")) = :customer");
        //                p.Add("customer", f.Customer.Trim().ToUpperInvariant());
        //            }
        //            if (!string.IsNullOrWhiteSpace(f.Style))
        //            {
        //                conditions.Add(@"UPPER(TRIM(SOD.""BSTKD"")) = :style");
        //                p.Add("style", f.Style.Trim().ToUpperInvariant());
        //            }
        //            if (!string.IsNullOrWhiteSpace(f.PoNo))
        //            {
        //                conditions.Add(@"UPPER(TRIM(JC.""VBELN"")) = :poNo");
        //                p.Add("poNo", f.PoNo.Trim().ToUpperInvariant());
        //            }
        //            if (!string.IsNullOrWhiteSpace(f.WorkOrder))
        //            {
        //                conditions.Add(@"UPPER(TRIM(SOD.""IHREZ_E"")) = :workOrder");
        //                p.Add("workOrder", f.WorkOrder.Trim().ToUpperInvariant());
        //            }

        //            var whereClause = string.Join(" AND ", conditions);

        //            var sql = $@"
        //SELECT
        //    A.""CPUDT""                              AS InDate,
        //    COALESCE(TRIM(C.""LINE_NAME""), '')      AS LineName,
        //    COALESCE(TRIM(CUST.""NAME1""), '')       AS CustomerName,
        //    COALESCE(TRIM(JC.""VBELN""), '')         AS PoNo,
        //    COALESCE(TRIM(SOD.""BSTKD""), '')        AS Style,
        //    COALESCE(TRIM(MK.""MAKTX""), '')         AS GarmentDescription,
        //    COALESCE(TRIM(PCOL.""COLORTEXT""), '')   AS FabricColor,
        //    COALESCE(TRIM(B.""SOSIZE""), '')         AS Size,
        //    SUM(COALESCE(B.""TPCS"", 0) - COALESCE(B.""REJPCS"", 0)) AS InPieces,
        //    SUM(CASE
        //            WHEN COALESCE(TRIM(A.""CLCPUDT""), '') NOT IN ('', '0', '00000000')
        //             AND COALESCE(TRIM(A.""CLCPUTM""), '') NOT IN ('', '0', '000000')
        //            THEN COALESCE(B.""TPCS"", 0) - COALESCE(B.""REJPCS"", 0)
        //            ELSE 0
        //        END) AS OutPieces
        //FROM saphanadb.""ZPP_CMT_TARGET"" A
        //INNER JOIN saphanadb.""ZPP_CJCBUNDLES"" B
        //    ON B.""BNDID"" = A.""BNDID""
        //INNER JOIN saphanadb.""ZPP_VS_LINE"" C
        //    ON C.""LINE_ID""  = A.""LINE_ID""
        //   AND C.""FLOOR_ID"" = A.""FLOOR_ID""
        //LEFT JOIN (
        //    SELECT TRIM(""CYY"") || '-' || TRIM(""CMM"") || '-' || TRIM(""JOBCARD"") AS ""CJCNO"",
        //           MAX(""VBELN"")  AS ""VBELN"",
        //           MAX(""PCOLID"") AS ""PCOLID""
        //    FROM saphanadb.""ZPP_CJCDETAILS""
        //    WHERE TRIM(""CANCEL"") = '' AND TRIM(""STATUS"") IN ('O', 'C')
        //    GROUP BY TRIM(""CYY"") || '-' || TRIM(""CMM"") || '-' || TRIM(""JOBCARD"")
        //) JC ON JC.""CJCNO"" = B.""CJCNO""
        //LEFT JOIN saphanadb.""VBKD"" SOD
        //    ON SOD.""VBELN"" = JC.""VBELN"" AND SOD.""POSNR"" = '000000'
        //LEFT JOIN saphanadb.""VBAK"" SO
        //    ON SO.""VBELN"" = JC.""VBELN""
        //LEFT JOIN saphanadb.""KNA1"" CUST
        //    ON CUST.""KUNNR"" = SO.""KUNNR""
        //LEFT JOIN saphanadb.""ZPP_COLORLIST"" PCOL
        //    ON TRIM(PCOL.""COLORID"") = TRIM(JC.""PCOLID"")
        //LEFT JOIN (
        //    SELECT ""MANDT"", ""VBELN"", MAX(""MATNR"") AS ""MATNR""
        //    FROM saphanadb.""VBAP""
        //    GROUP BY ""MANDT"", ""VBELN""
        //) VP ON VP.""VBELN"" = JC.""VBELN""
        //    AND VP.""MANDT"" = SO.""MANDT""
        //LEFT JOIN saphanadb.""MAKT"" MK
        //    ON MK.""MANDT"" = VP.""MANDT""
        //   AND MK.""MATNR"" = VP.""MATNR""
        //   AND MK.""SPRAS"" = 'E'
        //WHERE {whereClause}
        //GROUP BY A.""CPUDT"", C.""LINE_NAME"", CUST.""NAME1"", JC.""VBELN"", SOD.""BSTKD"",
        //         MK.""MAKTX"", PCOL.""COLORTEXT"", B.""SOSIZE""
        //ORDER BY A.""CPUDT"", C.""LINE_NAME"", CUST.""NAME1"", JC.""VBELN"", SOD.""BSTKD"", PCOL.""COLORTEXT""";

        //            return (await _connectionFactory.WithConnectionAsync(conn =>
        //                conn.QueryAsync<InductionReportRaw>(sql, p))).ToList();
        //        }

        public async Task<List<InductionReportRaw>> GetInductionReportAsync(InductionReportFilter f)
        {
            // BASE pre-filter: scanned in OR scanned out inside the range (distinct parameter names per use)
            var conditions = new List<string>
    {
        @"A.""STATUS"" <> 'X'",
        @"( (A.""CPUDT""   >= :bInFrom  AND A.""CPUDT""   <= :bInTo)
         OR (A.""CLCPUDT"" >= :bOutFrom AND A.""CLCPUDT"" <= :bOutTo) )"
    };

            var p = new DynamicParameters();
            p.Add("bInFrom", f.FromDate);
            p.Add("bInTo", f.ToDate);
            p.Add("bOutFrom", f.FromDate);
            p.Add("bOutTo", f.ToDate);
            p.Add("inFrom", f.FromDate);
            p.Add("inTo", f.ToDate);
            p.Add("outFrom", f.FromDate);
            p.Add("outTo", f.ToDate);

            if (!string.IsNullOrWhiteSpace(f.Line))
            {
                conditions.Add(@"UPPER(TRIM(C.""LINE_NAME"")) = :line");
                p.Add("line", f.Line.Trim().ToUpperInvariant());
            }
            if (!string.IsNullOrWhiteSpace(f.Customer))
            {
                conditions.Add(@"UPPER(TRIM(CUST.""NAME1"")) = :customer");
                p.Add("customer", f.Customer.Trim().ToUpperInvariant());
            }
            if (!string.IsNullOrWhiteSpace(f.Style))
            {
                conditions.Add(@"UPPER(TRIM(SOD.""BSTKD"")) = :style");
                p.Add("style", f.Style.Trim().ToUpperInvariant());
            }
            if (!string.IsNullOrWhiteSpace(f.PoNo))
            {
                conditions.Add(@"UPPER(TRIM(JC.""VBELN"")) = :poNo");
                p.Add("poNo", f.PoNo.Trim().ToUpperInvariant());
            }
            if (!string.IsNullOrWhiteSpace(f.WorkOrder))
            {
                conditions.Add(@"UPPER(TRIM(SOD.""IHREZ_E"")) = :workOrder");
                p.Add("workOrder", f.WorkOrder.Trim().ToUpperInvariant());
            }

            var whereClause = string.Join(" AND ", conditions);

            var sql = $@"
WITH BASE AS (
    SELECT
        A.""CPUDT""    AS ""IN_DT"",
        A.""CPUTM""    AS ""IN_TM"",
        A.""CLCPUDT""  AS ""OUT_DT"",
        A.""CLCPUTM""  AS ""OUT_TM"",
        COALESCE(TRIM(C.""LINE_NAME""), '')     AS ""LINE_NAME"",
        COALESCE(TRIM(CUST.""NAME1""), '')      AS ""CUSTOMER"",
        COALESCE(TRIM(JC.""VBELN""), '')        AS ""PO_NO"",
        COALESCE(TRIM(SOD.""BSTKD""), '')       AS ""STYLE_NO"",
        COALESCE(TRIM(MK.""MAKTX""), '')        AS ""DESCR"",
        COALESCE(TRIM(PCOL.""COLORTEXT""), '')  AS ""COLOR"",
        COALESCE(TRIM(B.""SOSIZE""), '')        AS ""SZ"",
        COALESCE(B.""TPCS"", 0) - COALESCE(B.""REJPCS"", 0) AS ""PCS""
    FROM saphanadb.""ZPP_CMT_TARGET"" A
    INNER JOIN saphanadb.""ZPP_CJCBUNDLES"" B
        ON B.""BNDID"" = A.""BNDID""
    INNER JOIN saphanadb.""ZPP_VS_LINE"" C
        ON C.""LINE_ID""  = A.""LINE_ID""
       AND C.""FLOOR_ID"" = A.""FLOOR_ID""
    LEFT JOIN (
        SELECT TRIM(""CYY"") || '-' || TRIM(""CMM"") || '-' || TRIM(""JOBCARD"") AS ""CJCNO"",
               MAX(""VBELN"")  AS ""VBELN"",
               MAX(""PCOLID"") AS ""PCOLID""
        FROM saphanadb.""ZPP_CJCDETAILS""
        WHERE TRIM(""CANCEL"") = '' AND TRIM(""STATUS"") IN ('O', 'C')
        GROUP BY TRIM(""CYY"") || '-' || TRIM(""CMM"") || '-' || TRIM(""JOBCARD"")
    ) JC ON JC.""CJCNO"" = B.""CJCNO""
    LEFT JOIN saphanadb.""VBKD"" SOD
        ON SOD.""VBELN"" = JC.""VBELN"" AND SOD.""POSNR"" = '000000'
    LEFT JOIN saphanadb.""VBAK"" SO
        ON SO.""VBELN"" = JC.""VBELN""
    LEFT JOIN saphanadb.""KNA1"" CUST
        ON CUST.""KUNNR"" = SO.""KUNNR""
    -- colour list collapsed to one row per colour id so it can never multiply pieces
    LEFT JOIN (
        SELECT TRIM(""COLORID"") AS ""COLORID"", MAX(""COLORTEXT"") AS ""COLORTEXT""
        FROM saphanadb.""ZPP_COLORLIST""
        GROUP BY TRIM(""COLORID"")
    ) PCOL ON PCOL.""COLORID"" = TRIM(JC.""PCOLID"")
    LEFT JOIN (
        SELECT ""MANDT"", ""VBELN"", MAX(""MATNR"") AS ""MATNR""
        FROM saphanadb.""VBAP""
        GROUP BY ""MANDT"", ""VBELN""
    ) VP ON VP.""VBELN"" = JC.""VBELN""
        AND VP.""MANDT"" = SO.""MANDT""
    LEFT JOIN saphanadb.""MAKT"" MK
        ON MK.""MANDT"" = VP.""MANDT""
       AND MK.""MATNR"" = VP.""MATNR""
       AND MK.""SPRAS"" = 'E'
    WHERE {whereClause}
)
SELECT
    E.""EVT_DT""    AS InDate,
    E.""LINE_NAME"" AS LineName,
    E.""CUSTOMER""  AS CustomerName,
    E.""PO_NO""     AS PoNo,
    E.""STYLE_NO""  AS Style,
    E.""DESCR""     AS GarmentDescription,
    E.""COLOR""     AS FabricColor,
    E.""SZ""        AS Size,
    SUM(E.""IN_PCS"")  AS InPieces,
    SUM(E.""OUT_PCS"") AS OutPieces
FROM (
    -- Induction IN: dated by the inline scan
    SELECT ""IN_DT"" AS ""EVT_DT"", ""LINE_NAME"", ""CUSTOMER"", ""PO_NO"", ""STYLE_NO"", ""DESCR"", ""COLOR"", ""SZ"",
           ""PCS"" AS ""IN_PCS"", 0 AS ""OUT_PCS""
    FROM BASE
    WHERE ""IN_DT"" >= :inFrom AND ""IN_DT"" <= :inTo
      AND COALESCE(TRIM(""IN_TM""), '') NOT IN ('', '0', '000000')

    UNION ALL

    -- Induction OUT: dated by the offline scan (same rule as the Efficiency page Total Offline)
    SELECT ""OUT_DT"" AS ""EVT_DT"", ""LINE_NAME"", ""CUSTOMER"", ""PO_NO"", ""STYLE_NO"", ""DESCR"", ""COLOR"", ""SZ"",
           0 AS ""IN_PCS"", ""PCS"" AS ""OUT_PCS""
    FROM BASE
    WHERE ""OUT_DT"" >= :outFrom AND ""OUT_DT"" <= :outTo
      AND COALESCE(TRIM(""OUT_TM""), '') NOT IN ('', '0', '000000')
) E
GROUP BY E.""EVT_DT"", E.""LINE_NAME"", E.""CUSTOMER"", E.""PO_NO"", E.""STYLE_NO"",
         E.""DESCR"", E.""COLOR"", E.""SZ""
ORDER BY E.""EVT_DT"", E.""LINE_NAME"", E.""CUSTOMER"", E.""PO_NO"", E.""STYLE_NO"", E.""COLOR""";

            return (await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryAsync<InductionReportRaw>(sql, p))).ToList();
        }
    }
}