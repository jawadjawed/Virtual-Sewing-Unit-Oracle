using Dapper;
using System.Globalization;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Reports;

namespace Virtual_Sweing_Unit_Web_Based.Data.Repository
{
    public class InductionReportRepository(IApplicationDbContext db) : IInductionReportRepository
    {
        private readonly IApplicationDbContext _db = db;

        // STYLES and CUT_BUNDLE_MST are grouped so the joins can't multiply pieces
        private const string BaseSelect = @"
SELECT DD.ST_INLINE_DATED                         AS IN_DT,
       DD.ST_OFFLINE_DATED                        AS OUT_DT,
       TRIM(L.LINE_NAME)                          AS LINE_NAME,
       CRM_VALIDATIONS.customerid(WM.CUSTOMERID)  AS CUSTOMER,
       TO_CHAR(LM.CUSTPO)                         AS PO_NO,
       TO_CHAR(LM.STYLECODE)                      AS STYLE_NO,
       S.NAME                                     AS DESCR,
       CRM_VALIDATIONS.colorid(LM.COLOUR)         AS COLOR,
       TO_CHAR(CRM_VALIDATIONS.sizeid(DD.SIZEID)) AS SZ,
       TO_CHAR(LM.WO)                             AS WORK_ORDER,
       NVL(DD.GQUANTITY, 0)                       AS PCS
  FROM INDUCTION_MST M
  JOIN INDUCTION_DTL1 DI ON DI.INDUCTION_NO = M.INDUCTION_NO
  JOIN INDUCTION_DTL2 DD ON DD.INDUCTION_NO    = DI.INDUCTION_NO
                        AND DD.INDUCTION_ROWID = DI.INDUCTION_ROWID
  JOIN ZPP_VS_LINE L     ON L.LINE_ID = DI.LINE_CODE
                        AND L.WERKS   = '" + SapHanaDataAccess.Werks + @"'
  LEFT JOIN (SELECT CUT_NO, MAX(MARKER_NO) AS MARKER_NO
               FROM CUT_BUNDLE_MST GROUP BY CUT_NO) BM ON BM.CUT_NO = DD.CUT_NO
  LEFT JOIN LOT_PLAN_MST LM ON LM.TRNO = BM.MARKER_NO
  LEFT JOIN WOMST WM        ON WM.WO# = LM.WO
  LEFT JOIN (SELECT STYLECODE, MAX(NAME) AS NAME
               FROM STYLES GROUP BY STYLECODE) S ON S.STYLECODE = LM.STYLECODE
 WHERE M.LOCKED_FLAG = 'Y'
   AND NVL(DD.STATUS, '-') <> 'X'";

        private static DateTime ParseDay(string date) =>
            DateTime.ParseExact(date, "yyyyMMdd", CultureInfo.InvariantCulture);

        //        public async Task<List<InductionFilterRaw>> GetFilterCombosAsync(string fromDate, string toDate)
        //        {
        //            var sql = $@"
        //SELECT DISTINCT
        //       B.LINE_NAME  AS LineName,
        //       B.CUSTOMER   AS CustomerName,
        //       B.PO_NO      AS PoNo,
        //       B.STYLE_NO   AS Style,
        //       B.WORK_ORDER AS WorkOrder
        //  FROM ({BaseSelect}
        //           AND DD.ST_INLINE_DATED >= :fromDate
        //           AND DD.ST_INLINE_DATED <  :toDate) B";

        //            var rows = (await _db.QueryAsync<InductionFilterRaw>(sql, new
        //            {
        //                fromDate = ParseDay(fromDate),
        //                toDate = ParseDay(toDate).AddDays(1)
        //            })).ToList();

        //            // Oracle returns NULL for empty strings
        //            foreach (var r in rows)
        //            {
        //                r.LineName ??= "";
        //                r.CustomerName ??= "";
        //                r.PoNo ??= "";
        //                r.Style ??= "";
        //                r.WorkOrder ??= "";
        //            }
        //            return rows;
        //        }

        public async Task<List<InductionFilterRaw>> GetFilterCombosAsync(
            string fromDate, string toDate)
        {
            var sql = $@"
SELECT DISTINCT
       B.LINE_NAME  AS LineName,
       B.CUSTOMER   AS CustomerName,
       B.PO_NO      AS PoNo,
       B.STYLE_NO   AS Style,
       B.WORK_ORDER AS WorkOrder,
       B.COLOR      AS FabricColor
  FROM ({BaseSelect}
           AND DD.ST_INLINE_DATED >= :fromDate
           AND DD.ST_INLINE_DATED <  :toDate) B";

            var rows = (await _db.QueryAsync<InductionFilterRaw>(sql, new
            {
                fromDate = ParseDay(fromDate),
                toDate = ParseDay(toDate).AddDays(1)
            })).ToList();

            foreach (var r in rows)
            {
                r.LineName ??= "";
                r.CustomerName ??= "";
                r.PoNo ??= "";
                r.Style ??= "";
                r.WorkOrder ??= "";
                r.FabricColor ??= "";
            }

            return rows;
        }

        //        public async Task<List<InductionReportRaw>> GetInductionReportAsync(InductionReportFilter f)
        //        {
        //            var from = ParseDay(f.FromDate);
        //            var to = ParseDay(f.ToDate).AddDays(1);

        //            // Add parameters in the order they appear in the SQL
        //            var p = new DynamicParameters();
        //            p.Add("p_base_in_from", from);
        //            p.Add("p_base_in_to", to);
        //            p.Add("p_base_out_from", from);
        //            p.Add("p_base_out_to", to);
        //            p.Add("p_in_from", from);
        //            p.Add("p_in_to", to);
        //            p.Add("p_out_from", from);
        //            p.Add("p_out_to", to);

        //            var conditions = new List<string> { "1 = 1" };

        //            void AddFilter(string column, string name, string? value)
        //            {
        //                if (string.IsNullOrWhiteSpace(value)) return;
        //                conditions.Add($"UPPER(TRIM(E.{column})) = :{name}");
        //                p.Add(name, value.Trim().ToUpperInvariant());
        //            }

        //            AddFilter("LINE_NAME", "p_line", f.Line);
        //            AddFilter("CUSTOMER", "p_customer", f.Customer);
        //            AddFilter("STYLE_NO", "p_style", f.Style);
        //            AddFilter("PO_NO", "p_po_no", f.PoNo);
        //            AddFilter("WORK_ORDER", "p_work_order", f.WorkOrder);

        //            var sql = $@"
        //WITH BASE AS ({BaseSelect}
        //   AND ( (DD.ST_INLINE_DATED  >= :p_base_in_from  AND DD.ST_INLINE_DATED  < :p_base_in_to)
        //      OR (DD.ST_OFFLINE_DATED >= :p_base_out_from AND DD.ST_OFFLINE_DATED < :p_base_out_to) )
        //)
        //SELECT E.EVT_DT       AS InDate,
        //       E.LINE_NAME    AS LineName,
        //       E.CUSTOMER     AS CustomerName,
        //       E.PO_NO        AS PoNo,
        //       E.STYLE_NO     AS Style,
        //       E.DESCR        AS GarmentDescription,
        //       E.COLOR        AS FabricColor,
        //       E.SZ           AS ""Size"",
        //       SUM(E.IN_PCS)  AS InPieces,
        //       SUM(E.OUT_PCS) AS OutPieces
        //  FROM (
        //        SELECT TO_CHAR(IN_DT, 'YYYYMMDD') AS EVT_DT, LINE_NAME, CUSTOMER, PO_NO, STYLE_NO,
        //               DESCR, COLOR, SZ, WORK_ORDER, PCS AS IN_PCS, 0 AS OUT_PCS
        //          FROM BASE
        //         WHERE IN_DT >= :p_in_from AND IN_DT < :p_in_to
        //        UNION ALL
        //        SELECT TO_CHAR(OUT_DT, 'YYYYMMDD'), LINE_NAME, CUSTOMER, PO_NO, STYLE_NO,
        //               DESCR, COLOR, SZ, WORK_ORDER, 0, PCS
        //          FROM BASE
        //         WHERE OUT_DT >= :p_out_from AND OUT_DT < :p_out_to
        //       ) E
        // WHERE {string.Join(" AND ", conditions)}
        // GROUP BY E.EVT_DT, E.LINE_NAME, E.CUSTOMER, E.PO_NO, E.STYLE_NO, E.DESCR, E.COLOR, E.SZ
        // ORDER BY E.EVT_DT, E.LINE_NAME, E.CUSTOMER, E.PO_NO, E.STYLE_NO, E.COLOR";

        //            var rows = (await _db.QueryAsync<InductionReportRaw>(sql, p)).ToList();

        //            foreach (var r in rows)
        //            {
        //                r.LineName ??= "";
        //                r.CustomerName ??= "";
        //                r.PoNo ??= "";
        //                r.Style ??= "";
        //                r.GarmentDescription ??= "";
        //                r.FabricColor ??= "";
        //                r.Size ??= "";
        //            }
        //            return rows;
        //        }


        public async Task<List<InductionReportRaw>> GetInductionReportAsync(
            InductionReportFilter f)
        {
            var from = ParseDay(f.FromDate);
            var to = ParseDay(f.ToDate).AddDays(1);

            var p = new DynamicParameters();

            p.Add("p_base_in_from", from);
            p.Add("p_base_in_to", to);
            p.Add("p_base_out_from", from);
            p.Add("p_base_out_to", to);
            p.Add("p_in_from", from);
            p.Add("p_in_to", to);
            p.Add("p_out_from", from);
            p.Add("p_out_to", to);

            var conditions = new List<string> { "1 = 1" };

            void AddInFilter(string column, List<string>? values, string prefix)
            {
                var selectedValues = values?
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Select(x => x.Trim().ToUpperInvariant())
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList() ?? new List<string>();

                if (selectedValues.Count == 0)
                    return;

                var parameterNames = new List<string>();

                for (int i = 0; i < selectedValues.Count; i++)
                {
                    var parameterName = $"{prefix}{i}";
                    parameterNames.Add($":{parameterName}");
                    p.Add(parameterName, selectedValues[i]);
                }

                conditions.Add(
                    $"UPPER(TRIM(E.{column})) IN ({string.Join(", ", parameterNames)})");
            }

            AddInFilter("LINE_NAME", f.Line, "line");
            AddInFilter("CUSTOMER", f.Customer, "customer");
            AddInFilter("STYLE_NO", f.Style, "style");
            AddInFilter("PO_NO", f.PoNo, "po");
            AddInFilter("WORK_ORDER", f.WorkOrder, "workOrder");
            AddInFilter("COLOR", f.FabricColor, "fabricColor");

            var sql = $@"
WITH BASE AS ({BaseSelect}
   AND ( (DD.ST_INLINE_DATED  >= :p_base_in_from  AND DD.ST_INLINE_DATED  < :p_base_in_to)
      OR (DD.ST_OFFLINE_DATED >= :p_base_out_from AND DD.ST_OFFLINE_DATED < :p_base_out_to) )
)
SELECT E.EVT_DT       AS InDate,
       E.LINE_NAME    AS LineName,
       E.CUSTOMER     AS CustomerName,
       E.PO_NO        AS PoNo,
       E.STYLE_NO     AS Style,
       E.DESCR        AS GarmentDescription,
       E.COLOR        AS FabricColor,
       E.SZ           AS ""Size"",
       SUM(E.IN_PCS)  AS InPieces,
       SUM(E.OUT_PCS) AS OutPieces
  FROM (
        SELECT TO_CHAR(IN_DT, 'YYYYMMDD') AS EVT_DT,
               LINE_NAME, CUSTOMER, PO_NO, STYLE_NO,
               DESCR, COLOR, SZ, WORK_ORDER,
               PCS AS IN_PCS, 0 AS OUT_PCS
          FROM BASE
         WHERE IN_DT >= :p_in_from AND IN_DT < :p_in_to

        UNION ALL

        SELECT TO_CHAR(OUT_DT, 'YYYYMMDD'),
               LINE_NAME, CUSTOMER, PO_NO, STYLE_NO,
               DESCR, COLOR, SZ, WORK_ORDER,
               0, PCS
          FROM BASE
         WHERE OUT_DT >= :p_out_from AND OUT_DT < :p_out_to
       ) E
 WHERE {string.Join(" AND ", conditions)}
 GROUP BY E.EVT_DT, E.LINE_NAME, E.CUSTOMER, E.PO_NO,
          E.STYLE_NO, E.DESCR, E.COLOR, E.SZ
 ORDER BY E.EVT_DT, E.LINE_NAME, E.CUSTOMER,
          E.PO_NO, E.STYLE_NO, E.COLOR";

            var rows = (await _db.QueryAsync<InductionReportRaw>(sql, p)).ToList();

            foreach (var r in rows)
            {
                r.LineName ??= "";
                r.CustomerName ??= "";
                r.PoNo ??= "";
                r.Style ??= "";
                r.GarmentDescription ??= "";
                r.FabricColor ??= "";
                r.Size ??= "";
            }

            return rows;
        }

    }
}