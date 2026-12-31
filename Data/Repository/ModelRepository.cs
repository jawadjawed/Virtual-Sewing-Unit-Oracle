using Dapper;
using System.Globalization;
using System.Text.RegularExpressions;
using Virtual_Sweing_Unit_Web_Based.Data;
using Virtual_Sweing_Unit_Web_Based.Data.Repositories;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using Virtual_Sweing_Unit_Web_Based.Helpers;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Model;
using Virtual_Sweing_Unit_Web_Based.Models.Entities;

namespace Virtual_Sweing_Unit_Web_Based.Repositories
{
    public class ModelRepository : IModelRepository
    {
        private readonly IApplicationDbContext _db;
        private readonly IClientInfoProvider _clientInfo;
        private readonly ILogger<ModelRepository> _logger;

        public ModelRepository(
            IApplicationDbContext db,
            IClientInfoProvider clientInfo,
            ILogger<ModelRepository> logger)
        {
            _db = db;
            _clientInfo = clientInfo;
            _logger = logger;
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------
        private const int AvailableLookbackDays = 7;

        private static List<string> SplitLineIds(string lineId) =>
            lineId.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

        // Adds the optional werks / floor / line filters. Column prefixes differ per query.
        private static void AddLineFilters(
            List<string> conditions, DynamicParameters parameters,
            string? werks, string? floorId, string? lineId,
            string werksCol, string floorCol, string lineCol)
        {
            if (!string.IsNullOrEmpty(werks))
            {
                conditions.Add($"{werksCol} = :werks");
                parameters.Add("werks", werks);
            }
            if (!string.IsNullOrEmpty(floorId))
            {
                conditions.Add($"{floorCol} = :floorId");
                parameters.Add("floorId", floorId);
            }
            if (!string.IsNullOrEmpty(lineId))
            {
                var ids = SplitLineIds(lineId);
                if (ids.Count == 1)
                {
                    conditions.Add($"{lineCol} = :lineId");
                    parameters.Add("lineId", ids[0]);
                }
                else if (ids.Count > 1)
                {
                    conditions.Add($"{lineCol} IN :lineIds");
                    parameters.Add("lineIds", ids);
                }
            }
        }

        // Oracle has no TO_INTEGER; MAX+1 is kept to match the old behaviour.
        // Always call inside InTransactionAsync. Prefer a SEQUENCE if you can add one.
        private async Task<long> GenerateNextIdAsync(string table, string column)
        {
            var sql = $"SELECT NVL(MAX(TO_NUMBER({column})), 0) + 1 FROM {table}";
            return await _db.ExecuteScalarAsync<long>(sql);
        }

        // ------------------------------------------------------------------
        // Efficiency: shared SQL
        // ------------------------------------------------------------------

        // All active models of a line collapsed to ONE row.
        // NOTE: ZPP_VS_MODEL_ASG uses FLOW for the line and MODLE_MASTER_ID (sic) for the model.
        private const string ActiveModelPerLineSql = @"
    SELECT X.LINE_ID,
           LISTAGG(X.MODEL_NAME, '|') WITHIN GROUP (ORDER BY X.MODEL_NAME) AS MODEL_NAME,
           MAX(X.TARGET) AS TARGET
    FROM (
        SELECT DISTINCT
               TO_CHAR(ASG.FLOW) AS LINE_ID,
               M.MODEL_MASTER_ID,
               M.MODEL_NAME,
               NVL(M.TARGET, 0) AS TARGET
        FROM ZPP_VS_MODEL_ASG ASG
        INNER JOIN ZPP_VS_MODEL M
            ON M.MODEL_MASTER_ID = ASG.MODLE_MASTER_ID
           AND M.IS_ACTIVE = 1
        WHERE ASG.IS_ACTIVE = 1
    ) X
    GROUP BY X.LINE_ID";

        private const string InductionFrom = @"
  FROM INDUCTION_MST M
  JOIN INDUCTION_DTL1 DI ON DI.INDUCTION_NO = M.INDUCTION_NO
  JOIN INDUCTION_DTL2 DD ON DD.INDUCTION_NO    = DI.INDUCTION_NO
                        AND DD.INDUCTION_ROWID = DI.INDUCTION_ROWID
  JOIN ZPP_VS_LINE L     ON L.LINE_ID = DI.LINE_CODE
                        AND L.WERKS   = '" + SapHanaDataAccess.Werks + @"'";

        private const string OrderJoins = @"
  LEFT JOIN (SELECT CUT_NO, MAX(MARKER_NO) AS MARKER_NO
               FROM CUT_BUNDLE_MST GROUP BY CUT_NO) BM ON BM.CUT_NO = DD.CUT_NO
  LEFT JOIN LOT_PLAN_MST LM ON LM.TRNO = BM.MARKER_NO
  LEFT JOIN WOMST WM        ON WM.WO# = LM.WO
  LEFT JOIN STYLES S        ON S.STYLECODE = LM.STYLECODE";

        private const string DetailColumns = @"
       TO_CHAR(DD.CHILD_BARCODE)                  AS BundleId,
       TO_CHAR(DI.CUT_NO)                         AS RangeNo,
       TO_CHAR(LM.TRNO)                           AS JobCard,
       TO_CHAR(LM.WO)                             AS WorkOrder,
       CRM_VALIDATIONS.customerid(WM.CUSTOMERID)  AS CustomerName,
       TO_CHAR(LM.CUSTPO)                         AS PoNo,
       NVL(S.NAME, TO_CHAR(LM.STYLECODE))         AS Style,
       CRM_VALIDATIONS.colorid(LM.COLOUR)         AS FabricColor,
       TO_CHAR(CRM_VALIDATIONS.sizeid(DD.SIZEID)) AS ""Size"",
       NVL(DD.GQUANTITY, 0)                       AS Pieces";

        private const string ValidRow =
            "M.LOCKED_FLAG = 'Y' AND NVL(DD.STATUS, '-') <> 'X'";

        private static DateTime ParseDay(string date) =>
            DateTime.ParseExact(date, "yyyyMMdd", CultureInfo.InvariantCulture);

        // Builds the WHERE clause and binds the date range + plant/floor/line filters
        private static (string Where, DynamicParameters P) BuildWhere(
            DateTime from, DateTime to, string dateColumn,
            string? werks, string? floorId, string? lineId)
        {
            var conditions = new List<string>
            {
                ValidRow,
                $"{dateColumn} >= :dateFrom",
                $"{dateColumn} < :dateTo"
            };
            var p = new DynamicParameters();
            p.Add("dateFrom", from);
            p.Add("dateTo", to);

            AddLineFilters(conditions, p, werks, floorId, lineId,
                "L.WERKS", "L.FLOOR_ID", "TO_CHAR(L.LINE_ID)");

            return (string.Join(" AND ", conditions), p);
        }

        // ------------------------------------------------------------------
        // Induction inline: inline on the date and not yet offline
        // ------------------------------------------------------------------
        public async Task<List<InductionInlineRaw>> GetInductionInlineAsync(
            string date, string? werks = null, string? floorId = null, string? lineId = null)
        {
            var day = ParseDay(date);
            var (where, p) = BuildWhere(day, day.AddDays(1), "DD.ST_INLINE_DATED",
                                        werks, floorId, lineId);

            var sql = $@"
SELECT TO_CHAR(L.LINE_ID)         AS LineId,
       SUM(NVL(DD.GQUANTITY, 0))  AS Pieces
{InductionFrom}
 WHERE {where}
   AND DD.ST_OFFLINE_DATED IS NULL
 GROUP BY L.LINE_ID";

            return (await _db.QueryAsync<InductionInlineRaw>(sql, p)).ToList();
        }

        // ------------------------------------------------------------------
        // Available induction summary: assigned to lines in the last 7 days
        // ------------------------------------------------------------------
        public async Task<List<AvailableInductionRaw>> GetAvailableInductionAsync(
            string date, string? werks = null, string? floorId = null, string? lineId = null)
        {
            var day = ParseDay(date);
            var (where, p) = BuildWhere(day.AddDays(-AvailableLookbackDays), day.AddDays(1),
                                        "DI.SCAN_DATE", werks, floorId, lineId);

            var sql = $@"
SELECT TO_CHAR(L.LINE_ID)         AS LineId,
       COUNT(DISTINCT DI.CUT_NO)  AS CutPapers,
       SUM(NVL(DD.GQUANTITY, 0))  AS TotalPieces,
       SUM(CASE WHEN DD.ST_INLINE_DATED IS NULL
                THEN NVL(DD.GQUANTITY, 0) ELSE 0 END) AS AvailablePieces,
       SUM(CASE WHEN DD.ST_INLINE_DATED IS NOT NULL
                THEN NVL(DD.GQUANTITY, 0) ELSE 0 END) AS ScannedPieces,
       SUM(CASE WHEN DD.ST_INLINE_DATED IS NOT NULL AND DD.ST_OFFLINE_DATED IS NULL
                THEN NVL(DD.GQUANTITY, 0) ELSE 0 END) AS BalOfflinePieces
{InductionFrom}
 WHERE {where}
 GROUP BY L.LINE_ID
 ORDER BY L.LINE_ID";

            return (await _db.QueryAsync<AvailableInductionRaw>(sql, p)).ToList();
        }

        // ------------------------------------------------------------------
        // Model master (view ZPP_VS_MODEL)
        // Dates are DATE columns: converted to yyyyMMdd strings in SQL for the entity.
        // NOTE: master queries do not filter on IS_ACTIVE, so rows with IS_ACTIVE = 0 are
        //       listed, editable and counted in duplicate-code checks.
        // ------------------------------------------------------------------
        private const string MasterSelect = @"
SELECT TO_CHAR(MODEL_MASTER_ID)            AS ModelMasterId,
       MODEL_CODE                          AS ModelCode,
       MODEL_NAME                          AS ModelName,
       MODEL_DESCRIPTION                   AS ModelDescription,
       CATEGORY                            AS Category,
       TO_CHAR(CREATED_DATE, 'YYYYMMDD')   AS CreatedDate,
       TO_CHAR(MODIFIED_DATE, 'YYYYMMDD')  AS ModifiedDate,
       TARGET                              AS Target,
       TO_CHAR(IS_ACTIVE)                  AS IsActive
FROM ZPP_VS_MODEL";

        public async Task<IEnumerable<ModelMaster>> GetAllMastersAsync()
        {
            var sql = MasterSelect + @"
ORDER BY MODEL_CODE";
            return await _db.QueryAsync<ModelMaster>(sql);
        }

        public async Task<ModelMaster?> GetMasterByIdAsync(string id)
        {
            var sql = MasterSelect + @"
WHERE MODEL_MASTER_ID = :id";
            return await _db.QueryFirstOrDefaultAsync<ModelMaster>(sql, new { id });
        }

        public async Task<ModelMaster?> GetMasterByCodeAsync(string code)
        {
            var sql = MasterSelect + @"
WHERE UPPER(TRIM(MODEL_CODE)) = UPPER(TRIM(:code))";
            return await _db.QueryFirstOrDefaultAsync<ModelMaster>(sql, new { code });
        }

        public async Task<ModelMaster> CreateMasterAsync(ModelMaster master)
        {
            return await _db.InTransactionAsync(async () =>
            {
                var newId = (await GenerateNextIdAsync("ZPP_VS_MODEL", "MODEL_MASTER_ID")).ToString();
                var now = DateTime.Now;
                var today = now.ToString("yyyyMMdd");

                const string sql = @"
INSERT INTO ZPP_VS_MODEL
    (MODEL_MASTER_ID, MODEL_CODE, MODEL_NAME, MODEL_DESCRIPTION,
     CATEGORY, TARGET, CREATED_DATE, MBY, MIP, MODIFIED_DATE, IS_ACTIVE)
VALUES
    (:id, :code, :name, :description,
     :category, :target, :createdDate, :mby, :mip, :modifiedDate, 1)";

                await _db.ExecuteAsync(sql, new
                {
                    id = newId,
                    code = master.ModelCode,
                    name = master.ModelName,
                    description = master.ModelDescription,
                    category = master.Category,
                    target = master.Target,
                    createdDate = now,
                    mby = _clientInfo.GetEmployeeId(),
                    mip = _clientInfo.GetIpAddress(),
                    modifiedDate = now
                });

                master.ModelMasterId = newId;
                master.CreatedDate = today;
                master.ModifiedDate = today;
                master.IsActive = "1";
                return master;
            });
        }

        public async Task UpdateMasterAsync(ModelMaster master)
        {
            await _db.InTransactionAsync(async () =>
            {
                const string sql = @"
UPDATE STYLES
SET PER_DAY_TARGET = :target
WHERE STYLENO = :id";

                var rows = await _db.ExecuteAsync(sql, new
                {
                    target = master.Target,
                    id = master.ModelMasterId
                });

                if (rows == 0)
                    throw new KeyNotFoundException($"Style {master.ModelMasterId} not found");

                // Sets IS_ACTIVE and the MIP / MDAT / MBY audit columns
                await SyncStyleStatusAsync(master.ModelMasterId);
                return true;
            });
        }
        private async Task SyncStyleStatusAsync(string styleNo)
        {
            const string sql = @"
UPDATE STYLES S
SET S.IS_ACTIVE = CASE WHEN EXISTS (
                      SELECT 1 FROM ZPP_VS_MODEL_ASG A
                      WHERE TO_CHAR(A.MODLE_MASTER_ID) = TO_CHAR(S.STYLENO)
                        AND A.IS_ACTIVE = 1)
                  THEN 1 ELSE 0 END,
    S.MIP  = :mip,
    S.MDAT = :mdat,
    S.MBY  = :mby
WHERE S.STYLENO = :styleNo";

            // Keep this order the same as in the SQL (Oracle may bind by position)
            await _db.ExecuteAsync(sql, new
            {
                mip = _clientInfo.GetIpAddress(),
                mdat = DateTime.Now,
                mby = _clientInfo.GetEmployeeId(),
                styleNo
            });
        }
        public async Task<bool> MasterCodeTakenByAnotherAsync(string code, string excludeId)
        {
            const string sql = @"
SELECT COUNT(*) FROM ZPP_VS_MODEL
WHERE UPPER(TRIM(MODEL_CODE)) = UPPER(TRIM(:code))
  AND MODEL_MASTER_ID <> :excludeId";
            var count = await _db.ExecuteScalarAsync<int>(sql, new { code, excludeId });
            return count > 0;
        }

        public async Task DeleteMasterAsync(string id)
        {
            const string checkSql = @"
SELECT COUNT(*) FROM ZPP_VS_MODEL_ASG
WHERE MODLE_MASTER_ID = :id AND IS_ACTIVE = 1";

            // Soft delete: IS_ACTIVE -> 0, with audit info.
            const string deleteSql = @"
UPDATE ZPP_VS_MODEL
SET IS_ACTIVE     = 0,
    MBY           = :mby,
    MIP           = :mip,
    MODIFIED_DATE = :modifiedDate
WHERE MODEL_MASTER_ID = :id";

            await _db.InTransactionAsync(async () =>
            {
                var activeAssignments = await _db.ExecuteScalarAsync<int>(checkSql, new { id });
                if (activeAssignments > 0)
                    throw new InvalidOperationException("Cannot delete model with active line assignments.");

                var rows = await _db.ExecuteAsync(deleteSql, new
                {
                    id,
                    mby = _clientInfo.GetEmployeeId(),
                    mip = _clientInfo.GetIpAddress(),
                    modifiedDate = DateTime.Now
                });

                if (rows == 0) throw new KeyNotFoundException($"Master model {id} not found");
                return true;
            });
        }

        public async Task<bool> MasterExistsAsync(string id)
        {
            const string sql = "SELECT COUNT(*) FROM ZPP_VS_MODEL WHERE MODEL_MASTER_ID = :id";
            return await _db.ExecuteScalarAsync<int>(sql, new { id }) > 0;
        }

        public async Task<bool> MasterCodeExistsAsync(string code)
        {
            const string sql = "SELECT COUNT(*) FROM ZPP_VS_MODEL WHERE UPPER(TRIM(MODEL_CODE)) = UPPER(TRIM(:code))";
            return await _db.ExecuteScalarAsync<int>(sql, new { code }) > 0;
        }

        // ------------------------------------------------------------------
        // Line assignments (table ZPP_VS_MODEL_ASG)
        // ------------------------------------------------------------------
        private const string AssignmentSelect = @"
SELECT TO_CHAR(a.assignment_id)    AS AssignmentId,
       TO_CHAR(a.modle_master_id)  AS ModelMasterId,
       TO_CHAR(a.flow)             AS LineId,
       l.line_name                 AS LineName,
       m.model_code                AS ModelCode,
       m.model_name                AS ModelName,
       NVL(TO_NUMBER(TO_CHAR(a.start_date,   'YYYYMMDD')), 0)         AS StartDate,
       NVL(TO_NUMBER(TO_CHAR(a.end_date,     'YYYYMMDD')), 0)         AS EndDate,
       TO_CHAR(a.is_active)        AS IsActive,
       a.end_reason                AS EndReason,
       NVL(TO_NUMBER(TO_CHAR(a.created_date, 'YYYYMMDDHH24MISS')), 0) AS CreatedDate,
       NVL(TO_NUMBER(TO_CHAR(a.created_date, 'YYYYMMDDHH24MISS')), 0) AS ModifiedDate
FROM ZPP_VS_MODEL_ASG a
JOIN ZPP_VS_LINE  l ON l.line_id = a.flow
JOIN ZPP_VS_MODEL m ON m.model_master_id = a.modle_master_id";

        public async Task<IEnumerable<LineModelAssignment>> GetAllLineAssignmentsAsync()
        {
            var sql = AssignmentSelect + " ORDER BY a.created_date DESC";
            return await _db.QueryAsync<LineModelAssignment>(sql);
        }

        public async Task<LineModelAssignment?> GetActiveAssignmentForLineAsync(string lineId)
        {
            var sql = AssignmentSelect + @"
WHERE a.flow = :lineId
  AND a.is_active = 1
FETCH FIRST 1 ROWS ONLY";
            return await _db.QueryFirstOrDefaultAsync<LineModelAssignment>(sql, new { lineId });
        }

        public async Task<LineModelAssignment?> GetAssignmentByIdAsync(string assignmentId)
        {
            var sql = AssignmentSelect + " WHERE a.assignment_id = :assignmentId";
            return await _db.QueryFirstOrDefaultAsync<LineModelAssignment>(sql, new { assignmentId });
        }

        public async Task<IEnumerable<string>> GetDistinctWerksAsync()
        {
            const string sql = "SELECT DISTINCT TO_CHAR(werks) FROM ZPP_VS_LINE ORDER BY 1";
            return await _db.QueryAsync<string>(sql);
        }

        public async Task<IEnumerable<string>> GetDistinctFloorIdsAsync()
        {
            const string sql = "SELECT DISTINCT TO_CHAR(floor_id) FROM ZPP_VS_LINE ORDER BY 1";
            return await _db.QueryAsync<string>(sql);
        }

        public async Task<LineModelAssignment> CreateAssignmentAsync(LineModelAssignment assignment)
        {
            return await _db.InTransactionAsync(async () =>
            {
                const string dupSql = @"
SELECT COUNT(*) FROM ZPP_VS_MODEL_ASG
WHERE modle_master_id = :modelId AND flow = :lineId AND is_active = 1";

                var dup = await _db.ExecuteScalarAsync<int>(
                    dupSql, new { modelId = assignment.ModelMasterId, lineId = assignment.LineId });
                if (dup > 0)
                    throw new InvalidOperationException("This model is already actively assigned to this line.");

                var newId = (await GenerateNextIdAsync("ZPP_VS_MODEL_ASG", "ASSIGNMENT_ID")).ToString();
                var nowDt = DateTime.Now;

                const string sql = @"
INSERT INTO ZPP_VS_MODEL_ASG
    (assignment_id, modle_master_id, flow, start_date, is_active,
     created_date, created_ip, created_by)
VALUES
    (:id, :modelId, :lineId, :startDate, 1,
     :createdDate, :createdIp, :createdBy)";

                await _db.ExecuteAsync(sql, new
                {
                    id = newId,
                    modelId = assignment.ModelMasterId,
                    lineId = assignment.LineId,
                    startDate = nowDt.Date,
                    createdDate = nowDt,
                    createdIp = _clientInfo.GetIpAddress(),
                    createdBy = _clientInfo.GetEmployeeId()
                });

                // STYLES.IS_ACTIVE -> 1, plus MIP / MDAT / MBY
                await SyncStyleStatusAsync(assignment.ModelMasterId);

                assignment.AssignmentId = newId;
                assignment.IsActive = "1";
                assignment.StartDate = decimal.Parse(nowDt.ToString("yyyyMMdd"));
                assignment.CreatedDate = decimal.Parse(nowDt.ToString("yyyyMMddHHmmss"));
                assignment.ModifiedDate = assignment.CreatedDate;
                return assignment;
            });
        }

        public async Task EndAssignmentAsync(string assignmentId, string? reason = null)
        {
            await _db.InTransactionAsync(async () =>
            {
                const string sql = @"
UPDATE ZPP_VS_MODEL_ASG
SET is_active  = 0,
    end_date   = :endDate,
    end_reason = :reason
WHERE assignment_id = :id AND is_active = 1";

                var rows = await _db.ExecuteAsync(sql, new
                {
                    endDate = DateTime.Now,
                    reason,
                    id = assignmentId
                });

                if (rows == 0)
                    throw new KeyNotFoundException($"Active assignment {assignmentId} not found");

                var styleNo = await _db.ExecuteScalarAsync<string>(
                    "SELECT TO_CHAR(MODLE_MASTER_ID) FROM ZPP_VS_MODEL_ASG WHERE ASSIGNMENT_ID = :id",
                    new { id = assignmentId });

                // Stays 1 if the style is still running on another line
                await SyncStyleStatusAsync(styleNo);

                _logger.LogInformation("Ended assignment {Id}", assignmentId);
                return true;
            });
        }

        // ------------------------------------------------------------------
        // Hourly efficiency: offline pieces per line per hour
        // ------------------------------------------------------------------
        public async Task<List<HourlyPiecesRaw>> GetHourlyEfficiencyAsync(
            string date, string? werks = null, string? floorId = null, string? lineId = null)
        {
            var day = ParseDay(date);
            var (where, p) = BuildWhere(day, day.AddDays(1), "DD.ST_OFFLINE_DATED",
                                        werks, floorId, lineId);

            var sql = $@"
SELECT P.LINE_ID                      AS LineId,
       P.LINE_NAME                    AS LineName,
       NVL(MA.MODEL_NAME, 'No Model') AS ModelName,
       NVL(MA.TARGET, 0)              AS Target,
       P.HR                           AS ""Hour"",
       P.PIECES                       AS Pieces
  FROM (SELECT TO_CHAR(L.LINE_ID) AS LINE_ID,
               L.LINE_NAME,
               TO_NUMBER(TO_CHAR(DD.ST_OFFLINE_DATED, 'HH24')) AS HR,
               SUM(NVL(DD.GQUANTITY, 0)) AS PIECES
        {InductionFrom}
         WHERE {where}
         GROUP BY L.LINE_ID, L.LINE_NAME,
                  TO_NUMBER(TO_CHAR(DD.ST_OFFLINE_DATED, 'HH24'))) P
  LEFT JOIN ({ActiveModelPerLineSql}) MA ON MA.LINE_ID = P.LINE_ID
 ORDER BY P.LINE_ID, P.HR";

            return (await _db.QueryAsync<HourlyPiecesRaw>(sql, p)).ToList();
        }

        // ------------------------------------------------------------------
        // Offline bundle details (modal)
        // ------------------------------------------------------------------
        public async Task<List<OfflineBundleRaw>> GetOfflineBundleDetailsAsync(string date, string lineId)
        {
            var day = ParseDay(date);
            var (where, p) = BuildWhere(day, day.AddDays(1), "DD.ST_OFFLINE_DATED",
                                        null, null, lineId);

            var sql = $@"
SELECT {DetailColumns},
       TO_CHAR(DD.ST_INLINE_DATED,  'YYYYMMDD') AS InlineDate,
       TO_CHAR(DD.ST_INLINE_DATED,  'HH24MISS') AS InlineTime,
       TO_CHAR(DD.ST_OFFLINE_DATED, 'YYYYMMDD') AS OfflineDate,
       TO_CHAR(DD.ST_OFFLINE_DATED, 'HH24MISS') AS OfflineTime
{InductionFrom}
{OrderJoins}
 WHERE {where}
 ORDER BY DI.CUT_NO, DD.CHILD_BARCODE";

            return (await _db.QueryAsync<OfflineBundleRaw>(sql, p)).ToList();
        }

        // ------------------------------------------------------------------
        // Line lookups (ZPP_VS_LINE only)
        // ------------------------------------------------------------------
        public async Task<string?> GetLineIdByNameAsync(string lineName)
        {
            const string sql = @"
SELECT TO_CHAR(LINE_ID)
FROM ZPP_VS_LINE
WHERE UPPER(TRIM(LINE_NAME)) = UPPER(TRIM(:lineName))
FETCH FIRST 1 ROWS ONLY";
            return await _db.QueryFirstOrDefaultAsync<string>(sql, new { lineName });
        }

        private sealed class LineIdNameRow
        {
            public string? LineId { get; set; }
            public string? LineName { get; set; }
        }

        private static string NormalizeLineName(string? name) =>
            Regex.Replace((name ?? string.Empty).Trim(), @"\s+", " ").ToUpperInvariant();

        /// "Line 10" matches "Line 10", "Line 10 A", "Line 10 B" and "Line 10A",
        /// but not "Line 1" or "Line 100" (the next character after the prefix must not be a digit).
        public async Task<List<string>> GetLineIdsByNamesAsync(List<string> lineNames)
        {
            if (lineNames == null || lineNames.Count == 0)
                return new List<string>();

            var wanted = lineNames
                .Select(NormalizeLineName)
                .Where(n => n.Length > 0)
                .Distinct()
                .ToList();

            const string sql = "SELECT TO_CHAR(LINE_ID) AS LineId, LINE_NAME AS LineName FROM ZPP_VS_LINE";

            var rows = await _db.QueryAsync<LineIdNameRow>(sql);

            return rows
                .Where(r => !string.IsNullOrWhiteSpace(r.LineId))
                .Where(r =>
                {
                    var name = NormalizeLineName(r.LineName);
                    return wanted.Any(w =>
                        name == w ||
                        (name.StartsWith(w, StringComparison.Ordinal) &&
                         name.Length > w.Length &&
                         !char.IsDigit(name[w.Length])));
                })
                .Select(r => r.LineId!.Trim())
                .Distinct()
                .ToList();
        }

        // ------------------------------------------------------------------
        // Available (not yet inline) pieces per line
        // ------------------------------------------------------------------
        public async Task<List<AvailableAllDatesRaw>> GetAvailableInductionAllDatesAsync(
            string date, string? werks = null, string? floorId = null, string? lineId = null)
        {
            var day = ParseDay(date);
            var (where, p) = BuildWhere(day.AddDays(-AvailableLookbackDays), day.AddDays(1),
                                        "DI.SCAN_DATE", werks, floorId, lineId);

            var sql = $@"
SELECT P.LINE_ID                      AS LineId,
       P.LINE_NAME                    AS LineName,
       NVL(MA.MODEL_NAME, 'No Model') AS ModelName,
       NVL(MA.TARGET, 0)              AS Target,
       P.PIECES                       AS AvailablePieces
  FROM (SELECT TO_CHAR(L.LINE_ID) AS LINE_ID,
               L.LINE_NAME,
               SUM(NVL(DD.GQUANTITY, 0)) AS PIECES
        {InductionFrom}
         WHERE {where}
           AND DD.ST_INLINE_DATED IS NULL
         GROUP BY L.LINE_ID, L.LINE_NAME) P
  LEFT JOIN ({ActiveModelPerLineSql}) MA ON MA.LINE_ID = P.LINE_ID";

            return (await _db.QueryAsync<AvailableAllDatesRaw>(sql, p)).ToList();
        }

        // ------------------------------------------------------------------
        // Available bundle details (modal)
        // ------------------------------------------------------------------
        public async Task<List<AvailableBundleRaw>> GetAvailableBundleDetailsAsync(string date, string lineId)
        {
            var day = ParseDay(date);
            var (where, p) = BuildWhere(day.AddDays(-AvailableLookbackDays), day.AddDays(1),
                                        "DI.SCAN_DATE", null, null, lineId);

            var sql = $@"
SELECT {DetailColumns},
       TO_NUMBER(TO_CHAR(DI.SCAN_DATE, 'YYYYMMDDHH24MISS')) AS ReceivedRaw
{InductionFrom}
{OrderJoins}
 WHERE {where}
   AND DD.ST_INLINE_DATED IS NULL
   AND NVL(DD.GQUANTITY, 0) > 0
 ORDER BY DI.CUT_NO, DD.CHILD_BARCODE";

            return (await _db.QueryAsync<AvailableBundleRaw>(sql, p)).ToList();
        }
    }

    // Raw row classes
    public class HourlyPiecesRaw
    {
        public string LineId { get; set; }
        public string LineName { get; set; }
        public string ModelName { get; set; }
        public decimal Target { get; set; }
        public int Hour { get; set; }
        public int Pieces { get; set; }
    }

    public class InductionInlineRaw
    {
        public string LineId { get; set; }
        public int Pieces { get; set; }
    }

    public class AvailableInductionRaw
    {
        public string LineId { get; set; }
        public int CutPapers { get; set; }
        public int TotalPieces { get; set; }
        public int AvailablePieces { get; set; }
        public int ScannedPieces { get; set; }
        public int BalOfflinePieces { get; set; }
    }

    public class AvailableAllDatesRaw
    {
        public string LineId { get; set; }
        public string LineName { get; set; }
        public string ModelName { get; set; }
        public decimal Target { get; set; }
        public int AvailablePieces { get; set; }
    }

    public class AvailableBundleRaw
    {
        public string BundleId { get; set; }
        public string RangeNo { get; set; }
        public string JobCard { get; set; }
        public string WorkOrder { get; set; }
        public string CustomerName { get; set; }
        public string PoNo { get; set; }
        public string Style { get; set; }
        public string FabricColor { get; set; }
        public string Size { get; set; }
        public int Pieces { get; set; }
        public decimal ReceivedRaw { get; set; }
    }

    public class OfflineBundleRaw
    {
        public string BundleId { get; set; }
        public string RangeNo { get; set; }
        public string JobCard { get; set; }
        public string WorkOrder { get; set; }
        public string CustomerName { get; set; }
        public string PoNo { get; set; }
        public string Style { get; set; }
        public string FabricColor { get; set; }
        public string Size { get; set; }
        public int Pieces { get; set; }
        public string InlineDate { get; set; }
        public string InlineTime { get; set; }
        public string OfflineDate { get; set; }
        public string OfflineTime { get; set; }
    }
}