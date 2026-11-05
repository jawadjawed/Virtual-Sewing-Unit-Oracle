using Dapper;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;

namespace Virtual_Sweing_Unit_Web_Based.Repositories
{
    /// <summary>
    /// Read-only queries for the range efficiency report. Same tables and the same
    /// "offlined piece" rule as ModelRepository.GetHourlyEfficiencyAsync, but grouped by day
    /// instead of by hour, so the numbers match the live Hourly Efficiency screen.
    /// </summary>
    public class EfficiencyReportRepository : IEfficiencyReportRepository
    {
        private readonly SapHanaConnectionFactory _connectionFactory;
        private readonly ILogger<EfficiencyReportRepository> _logger;

        public EfficiencyReportRepository(SapHanaConnectionFactory connectionFactory,
                                          ILogger<EfficiencyReportRepository> logger)
        {
            _connectionFactory = connectionFactory;
            _logger = logger;
        }

        public async Task<List<ReportLineRaw>> GetLinesAsync(string? werks, string? floorId)
        {
            var conditions = new List<string> { "1 = 1" };
            var parameters = new DynamicParameters();

            if (!string.IsNullOrEmpty(werks))
            {
                conditions.Add(@"""WERKS"" = :werks");
                parameters.Add("werks", werks);
            }
            if (!string.IsNullOrEmpty(floorId))
            {
                conditions.Add(@"""FLOOR_ID"" = :floorId");
                parameters.Add("floorId", floorId);
            }

            var sql = $@"
SELECT ""LINE_ID""   AS LineId,
       ""LINE_NAME"" AS LineName
FROM saphanadb.""ZPP_VS_LINE""
WHERE {string.Join(" AND ", conditions)}
ORDER BY ""LINE_ID""";

            return (await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryAsync<ReportLineRaw>(sql, parameters))).ToList();
        }

        public async Task<List<DailyPiecesRaw>> GetDailyPiecesAsync(
            string fromDate, string toDate, string? werks, string? floorId)
        {
            var conditions = new List<string>
            {
                @"A.""STATUS"" <> 'X'",
                @"A.""CLCPUDT"" >= :fromDate",
                @"A.""CLCPUDT"" <= :toDate",
                @"COALESCE(TRIM(A.""CLCPUTM""), '') NOT IN ('', '0', '000000')"
            };
            var parameters = new DynamicParameters();
            parameters.Add("fromDate", fromDate);
            parameters.Add("toDate", toDate);

            if (!string.IsNullOrEmpty(werks))
            {
                conditions.Add(@"C.""WERKS"" = :werks");
                parameters.Add("werks", werks);
            }
            if (!string.IsNullOrEmpty(floorId))
            {
                conditions.Add(@"A.""FLOOR_ID"" = :floorId");
                parameters.Add("floorId", floorId);
            }

            var sql = $@"
SELECT
    A.""LINE_ID""   AS LineId,
    A.""CLCPUDT""   AS WorkDate,
    SUM(COALESCE(D.""TPCS"", 0) - COALESCE(D.""REJPCS"", 0)) AS Pieces
FROM saphanadb.""ZPP_CMT_TARGET"" A
INNER JOIN saphanadb.""ZPP_CJCBUNDLES"" D
    ON D.""BNDID"" = A.""BNDID""
INNER JOIN saphanadb.""ZPP_VS_LINE"" C
    ON C.""LINE_ID""  = A.""LINE_ID""
   AND C.""FLOOR_ID"" = A.""FLOOR_ID""
WHERE {string.Join(" AND ", conditions)}
GROUP BY A.""LINE_ID"", A.""CLCPUDT""
ORDER BY A.""CLCPUDT"", A.""LINE_ID""";

            return (await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryAsync<DailyPiecesRaw>(sql, parameters))).ToList();
        }

        public async Task<List<AssignmentHistoryRaw>> GetAssignmentHistoryAsync(
            long fromDate, long toDate, IReadOnlyCollection<string> lineIds)
        {
            if (lineIds == null || lineIds.Count == 0)
                return new List<AssignmentHistoryRaw>();

            // NOTE: the model's is_active flag is deliberately NOT filtered here. A master that was
            // soft-deleted after its assignment ended must still supply its target for past dates.
            const string sql = @"
SELECT a.line_id                              AS LineId,
       a.assignment_id                        AS AssignmentId,
       CAST(a.start_date AS BIGINT)           AS StartDate,
       COALESCE(CAST(a.end_date AS BIGINT), 0) AS EndDate,
       COALESCE(m.model_name, '')             AS ModelName,
       CAST(COALESCE(NULLIF(TRIM(m.target), ''), '0') AS DECIMAL(18, 2)) AS Target
FROM saphanadb.""ZPP_VS_MODEL_ASG"" a
INNER JOIN saphanadb.""ZPP_VS_MODEL"" m
    ON m.model_master_id = a.model_master_id
WHERE a.line_id IN :lineIds
  AND CAST(a.start_date AS BIGINT) <= :toDate
  AND (COALESCE(CAST(a.end_date AS BIGINT), 0) = 0
       OR CAST(a.end_date AS BIGINT) >= :fromDate)";

            return (await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryAsync<AssignmentHistoryRaw>(sql,
                    new { lineIds = lineIds.ToList(), fromDate, toDate }))).ToList();
        }
    }
}
