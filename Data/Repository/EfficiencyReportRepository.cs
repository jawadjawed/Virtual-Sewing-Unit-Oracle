using Dapper;
using System.Globalization;
using Virtual_Sweing_Unit_Web_Based.Data;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using Virtual_Sweing_Unit_Web_Based.Repositories;

namespace Virtual_Sweing_Unit_Web_Based.Data.Repository
{
    public class EfficiencyReportRepository(IApplicationDbContext db) : IEfficiencyReportRepository
    {
        private readonly IApplicationDbContext _db = db;

        private static DateTime ParseDay(string date) =>
            DateTime.ParseExact(date, "yyyyMMdd", CultureInfo.InvariantCulture);

        public async Task<List<ReportLineRaw>> GetLinesAsync(string? werks, string? floorId)
        {
            var conditions = new List<string> { "1 = 1" };
            var p = new DynamicParameters();

            if (!string.IsNullOrEmpty(werks))
            {
                conditions.Add("WERKS = :werks");
                p.Add("werks", werks);
            }
            if (!string.IsNullOrEmpty(floorId))
            {
                conditions.Add("FLOOR_ID = :floorId");
                p.Add("floorId", floorId);
            }

            var sql = $@"
SELECT TO_CHAR(LINE_ID) AS LineId,
       LINE_NAME        AS LineName
  FROM ZPP_VS_LINE
 WHERE {string.Join(" AND ", conditions)}
 ORDER BY LINE_ID";

            return (await _db.QueryAsync<ReportLineRaw>(sql, p)).ToList();
        }

        public async Task<List<DailyPiecesRaw>> GetDailyPiecesAsync(
            string fromDate, string toDate, string? werks, string? floorId)
        {
            var conditions = new List<string>
            {
                "M.LOCKED_FLAG = 'Y'",
                "NVL(DD.STATUS, '-') <> 'X'",
                "DD.ST_OFFLINE_DATED >= :fromDate",
                "DD.ST_OFFLINE_DATED < :toDate",
                $"L.WERKS = '{SapHanaDataAccess.Werks}'"
            };
            var p = new DynamicParameters();
            p.Add("fromDate", ParseDay(fromDate));
            p.Add("toDate", ParseDay(toDate).AddDays(1));

            if (!string.IsNullOrEmpty(werks))
            {
                conditions.Add("L.WERKS = :werks");
                p.Add("werks", werks);
            }
            if (!string.IsNullOrEmpty(floorId))
            {
                conditions.Add("L.FLOOR_ID = :floorId");
                p.Add("floorId", floorId);
            }

            var sql = $@"
SELECT TO_CHAR(L.LINE_ID)                      AS LineId,
       TO_CHAR(DD.ST_OFFLINE_DATED, 'YYYYMMDD') AS WorkDate,
       SUM(NVL(DD.GQUANTITY, 0))               AS Pieces
  FROM INDUCTION_MST M
  JOIN INDUCTION_DTL1 DI ON DI.INDUCTION_NO = M.INDUCTION_NO
  JOIN INDUCTION_DTL2 DD ON DD.INDUCTION_NO    = DI.INDUCTION_NO
                        AND DD.INDUCTION_ROWID = DI.INDUCTION_ROWID
  JOIN ZPP_VS_LINE L     ON L.LINE_ID = DI.LINE_CODE
 WHERE {string.Join(" AND ", conditions)}
 GROUP BY L.LINE_ID, TO_CHAR(DD.ST_OFFLINE_DATED, 'YYYYMMDD')
 ORDER BY 2, L.LINE_ID";

            return [.. (await _db.QueryAsync<DailyPiecesRaw>(sql, p))];
        }

        public async Task<List<AssignmentHistoryRaw>> GetAssignmentHistoryAsync(
            long fromDate, long toDate, IReadOnlyCollection<string> lineIds)
        {
            if (lineIds == null || lineIds.Count == 0)
                return [];

            // The style's IS_ACTIVE is deliberately not filtered: ended assignments still need a target
            const string sql = @"
SELECT TO_CHAR(a.FLOW)          AS LineId,
       a.ASSIGNMENT_ID          AS AssignmentId,
       TO_NUMBER(TO_CHAR(a.START_DATE, 'YYYYMMDD'))        AS StartDate,
       NVL(TO_NUMBER(TO_CHAR(a.END_DATE, 'YYYYMMDD')), 0)  AS EndDate,
       m.MODEL_NAME             AS ModelName,
       NVL(m.TARGET, 0)         AS Target
  FROM ZPP_VS_MODEL_ASG a
  JOIN ZPP_VS_MODEL m ON m.MODEL_MASTER_ID = a.MODLE_MASTER_ID
 WHERE a.FLOW IN :lineIds
   AND a.START_DATE < :toDate
   AND (a.END_DATE IS NULL OR a.END_DATE >= :fromDate)";

            return [.. (await _db.QueryAsync<AssignmentHistoryRaw>(sql, new
            {
                lineIds = lineIds.ToList(),
                toDate = ParseDay(toDate.ToString()).AddDays(1),
                fromDate = ParseDay(fromDate.ToString())
            }))];
        }
    }
}