using Dapper;
using System.Runtime.CompilerServices;
using Virtual_Sweing_Unit_Web_Based.Helpers;
using Virtual_Sweing_Unit_Web_Based.ViewModels.Cmt;

namespace Virtual_Sweing_Unit_Web_Based.Data.Sap
{
    public class SapHanaDataAccess
    {
        public const string Werks = "20";

        // INDUCTION_DTL2 column names. Verify against your table.
        private const string InlineUserColumn = "INLINE_USER";
        private const string InlineIpColumn = "INLINE_IP";

        private const int EmpIdMaxLength = 12;
        private const int BundleIdMaxLength = 30;
        private const int MaxListLimit = 5000;

        private const string DtlJoin =
            "DI.INDUCTION_NO = DD.INDUCTION_NO AND DI.INDUCTION_ROWID = DD.INDUCTION_ROWID";

        private readonly IApplicationDbContext _db;
        private readonly IClientInfoProvider _client;
        private readonly ILogger<SapHanaDataAccess> _logger;

        public SapHanaDataAccess(
            IApplicationDbContext db,
            IClientInfoProvider client,
            ILogger<SapHanaDataAccess> logger)
        {
            _db = db;
            _client = client;
            _logger = logger;
        }

        // ==================== HELPERS ====================

        private static bool IsNumeric(string? v) =>
            !string.IsNullOrWhiteSpace(v) && decimal.TryParse(v.Trim(), out _);

        private static string TrimOrEmpty(string? v) => v?.Trim() ?? string.Empty;

        private static string? TrimOrNull(string? v)
        {
            var t = v?.Trim();
            return string.IsNullOrEmpty(t) ? null : t;
        }

        private static int SafeInt(decimal? v, int fallback = 0)
        {
            if (!v.HasValue) return fallback;
            if (v.Value >= int.MaxValue) return int.MaxValue;
            if (v.Value <= int.MinValue) return int.MinValue;
            return (int)v.Value;
        }

        private async Task<bool> ExistsAsync(string sql, object param, CancellationToken ct)
        {
            try
            {
                var n = await _db.ExecuteScalarAsync<int>(
                    $"SELECT CASE WHEN EXISTS ({sql}) THEN 1 ELSE 0 END FROM DUAL",
                    param, ct);
                return n == 1;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "ExistsAsync failed");
                return false;
            }
        }

        private static string NormalizeEmpId(string empId)
        {
            if (string.IsNullOrWhiteSpace(empId))
                throw new ArgumentException("Employee ID is required.", nameof(empId));

            empId = empId.Trim();

            if (empId.Length > EmpIdMaxLength)
                throw new ArgumentException(
                    $"Employee ID '{empId}' is longer than {EmpIdMaxLength} characters.",
                    nameof(empId));

            return empId;
        }

        private static string LikeContains(string input) =>
            "%" + input.Trim().ToUpperInvariant()
                       .Replace("\\", "\\\\")
                       .Replace("%", "\\%")
                       .Replace("_", "\\_") + "%";

        private async Task<bool> FloorLineExistsAsync(
            string floorId, string lineId, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(floorId) || !IsNumeric(lineId)) return false;

            return await ExistsAsync(
                @"SELECT 1 FROM ZPP_VS_LINE
                   WHERE WERKS            = :werks
                     AND FLOOR_ID         = :floorId
                     AND TO_CHAR(LINE_ID) = :lineId",
                new { werks = Werks, floorId = floorId.Trim(), lineId = lineId.Trim() },
                ct);
        }

        // ==================== FLOOR / LINE SELECTION ====================

        public async Task<List<FloorListItem>> GetFloorListAsync(
            string werks, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(werks)) return new();

            const string sql = @"
                SELECT DISTINCT
                       WERKS    AS Werks,
                       FLOOR_ID AS FloorId,
                       FLOOR_ID AS FloorName
                  FROM ZPP_VS_LINE
                 WHERE WERKS = :werks
                 ORDER BY FLOOR_ID";

            try
            {
                return (await _db.QueryAsync<FloorListItem>(
                    sql, new { werks = werks.Trim() }, ct)).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetFloorListAsync failed. Werks={Werks}", werks);
                return new();
            }
        }

        public async Task<List<LineListItem>> GetLineListAsync(
            string werks, string floorId, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(werks) || string.IsNullOrWhiteSpace(floorId))
                return new();

            const string sql = @"
                SELECT WERKS     AS Werks,
                       FLOOR_ID  AS FloorId,
                       LINE_ID   AS LineId,
                       LINE_NAME AS LineName
                  FROM ZPP_VS_LINE
                 WHERE WERKS    = :werks
                   AND FLOOR_ID = :floorId
                 ORDER BY LINE_ID";

            try
            {
                return (await _db.QueryAsync<LineListItem>(
                    sql,
                    new { werks = werks.Trim(), floorId = floorId.Trim() },
                    ct)).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "GetLineListAsync failed. Werks={Werks} FloorId={FloorId}",
                    werks, floorId);
                return new();
            }
        }

        public async Task<string> GetFloorNameAsync(
            string werks, string floorId, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(werks) || string.IsNullOrWhiteSpace(floorId))
                return string.Empty;

            try
            {
                var r = await _db.ExecuteScalarAsync<string>(
                    @"SELECT FLOOR_ID
                        FROM ZPP_VS_LINE
                       WHERE WERKS    = :werks
                         AND FLOOR_ID = :floorId
                         AND ROWNUM   = 1",
                    new { werks = werks.Trim(), floorId = floorId.Trim() },
                    ct);
                return r ?? string.Empty;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "GetFloorNameAsync failed. Werks={Werks} FloorId={FloorId}",
                    werks, floorId);
                return string.Empty;
            }
        }

        public async Task<string> GetLineNameAsync(
            string werks, string floorId, string lineId, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(werks)
                || string.IsNullOrWhiteSpace(floorId)
                || string.IsNullOrWhiteSpace(lineId))
                return string.Empty;

            try
            {
                var r = await _db.ExecuteScalarAsync<string>(
                    @"SELECT LINE_NAME
                        FROM ZPP_VS_LINE
                       WHERE WERKS            = :werks
                         AND FLOOR_ID         = :floorId
                         AND TO_CHAR(LINE_ID) = :lineId
                         AND ROWNUM           = 1",
                    new
                    {
                        werks = werks.Trim(),
                        floorId = floorId.Trim(),
                        lineId = lineId.Trim()
                    },
                    ct);
                return r ?? string.Empty;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "GetLineNameAsync failed. Werks={Werks} FloorId={FloorId} LineId={LineId}",
                    werks, floorId, lineId);
                return string.Empty;
            }
        }

        private sealed class SelectionRow
        {
            public decimal PlantCnt { get; set; }
            public decimal FloorCnt { get; set; }
            public decimal LineCnt { get; set; }
        }

        public async Task<string?> ValidateSelectionAsync(
            string werks, string floorId, string lineId, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(werks)) return "Invalid Plant ID";
            if (string.IsNullOrWhiteSpace(floorId)) return "Invalid Floor ID";
            if (string.IsNullOrWhiteSpace(lineId)) return "Invalid Line ID";

            const string sql = @"
                SELECT
                    COUNT(DISTINCT WERKS) AS PlantCnt,
                    COUNT(DISTINCT CASE WHEN FLOOR_ID = :floorId THEN FLOOR_ID END) AS FloorCnt,
                    COUNT(CASE WHEN FLOOR_ID = :floorId
                                AND TO_CHAR(LINE_ID) = :lineId THEN 1 END) AS LineCnt
                FROM ZPP_VS_LINE
                WHERE WERKS = :werks";

            try
            {
                var r = await _db.QueryFirstOrDefaultAsync<SelectionRow>(
                    sql,
                    new
                    {
                        werks = werks.Trim(),
                        floorId = floorId.Trim(),
                        lineId = lineId.Trim()
                    },
                    ct);

                if (r is null || r.PlantCnt == 0) return "Invalid Plant ID";
                if (r.FloorCnt == 0) return "Invalid Floor ID";
                if (r.LineCnt == 0) return "Invalid Line ID";
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "ValidateSelectionAsync failed. Werks={Werks} FloorId={FloorId} LineId={LineId}",
                    werks, floorId, lineId);
                return "Unable to validate selection.";
            }
        }

        public Task<bool> ValidatePlantAsync(string werks, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(werks)) return Task.FromResult(false);
            return ExistsAsync(
                "SELECT 1 FROM ZPP_VS_LINE WHERE WERKS = :werks",
                new { werks = werks.Trim() }, ct);
        }

        public Task<bool> ValidateFloorAsync(
            string werks, string floorId, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(werks) || string.IsNullOrWhiteSpace(floorId))
                return Task.FromResult(false);

            return ExistsAsync(
                @"SELECT 1 FROM ZPP_VS_LINE
                   WHERE WERKS    = :werks
                     AND FLOOR_ID = :floorId",
                new { werks = werks.Trim(), floorId = floorId.Trim() }, ct);
        }

        public Task<bool> ValidateLineAsync(
            string werks, string floorId, string lineId, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(werks)
                || string.IsNullOrWhiteSpace(floorId)
                || string.IsNullOrWhiteSpace(lineId))
                return Task.FromResult(false);

            return ExistsAsync(
                @"SELECT 1 FROM ZPP_VS_LINE
                   WHERE WERKS            = :werks
                     AND FLOOR_ID         = :floorId
                     AND TO_CHAR(LINE_ID) = :lineId",
                new
                {
                    werks = werks.Trim(),
                    floorId = floorId.Trim(),
                    lineId = lineId.Trim()
                }, ct);
        }

        // ==================== BUNDLE VALIDATION ====================

        private sealed class BundleRow
        {
            public string? InductionNo { get; set; }
            public string? RngId { get; set; }
            public string? SoSize { get; set; }
            public decimal? Pcs { get; set; }
            public string? Status { get; set; }
            public DateTime? InlineDated { get; set; }
            public string? ScanBy { get; set; }
            public string? FloorId { get; set; }
            public string? LineId { get; set; }
            public string? LineName { get; set; }
            public string? LockedFlag { get; set; }
        }

        public async Task<BundleValidationResult> ValidateBundleAsync(
            string bndId, CancellationToken ct = default)
        {
            var result = new BundleValidationResult();

            if (string.IsNullOrWhiteSpace(bndId))
            {
                result.ErrorMessage = "Bundle ID is required";
                return result;
            }

            bndId = bndId.Trim();

            if (bndId.Length > BundleIdMaxLength)
            {
                result.ErrorMessage = "Invalid Bundle ID";
                return result;
            }

            if (!IsNumeric(bndId))
            {
                result.ErrorMessage = "Invalid Bundle ID — must be numeric";
                return result;
            }

            const string sql = @"
                SELECT
                       TO_CHAR(M.INDUCTION_NO)           AS InductionNo,
                       TO_CHAR(DI.CUT_NO)                AS RngId,
                       CRM_VALIDATIONS.sizeid(DD.SIZEID) AS SoSize,
                       DD.GQUANTITY                      AS Pcs,
                       DD.STATUS                         AS Status,
                       DD.ST_INLINE_DATED                AS InlineDated,
                       DD." + InlineUserColumn + @"      AS ScanBy,
                       TO_CHAR(DI.LINE_CODE)             AS LineId,
                       VL.LINE_NAME                      AS LineName,
                       VL.FLOOR_ID                       AS FloorId,
                       M.LOCKED_FLAG                     AS LockedFlag
                  FROM INDUCTION_DTL2 DD
                  JOIN INDUCTION_MST M
                    ON M.INDUCTION_NO = DD.INDUCTION_NO
                  JOIN INDUCTION_DTL1 DI
                    ON " + DtlJoin + @"
                  LEFT JOIN ZPP_VS_LINE VL
                    ON VL.LINE_ID = DI.LINE_CODE
                   AND VL.WERKS   = '" + Werks + @"'
                 WHERE DD.CHILD_BARCODE = :bndId
                 ORDER BY CASE WHEN M.LOCKED_FLAG = 'Y' THEN 0 ELSE 1 END
                 FETCH FIRST 1 ROWS ONLY";

            BundleRow? row;
            try
            {
                row = await _db.QueryFirstOrDefaultAsync<BundleRow>(
                    sql, new { bndId }, ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ValidateBundleAsync failed. BndId={BndId}", bndId);
                result.ErrorMessage = "Unable to validate bundle. Please try again.";
                return result;
            }

            if (row is null)
            {
                result.ErrorMessage = $"Bundle '{bndId}' not found in system";
                _logger.LogWarning("Bundle '{BndId}' not found", bndId);
                return result;
            }

            if (row.LockedFlag != "Y")
            {
                result.ErrorMessage =
                    $"Bundle '{bndId}' found but induction is not finalized " +
                    $"(LOCKED_FLAG != 'Y'). Contact SAP/IT to lock the induction.";
                return result;
            }

            var status = TrimOrEmpty(row.Status);
            if (!row.InlineDated.HasValue && (status == "X" || status == "C"))
            {
                result.ErrorMessage =
                    $"Bundle '{bndId}' is marked deleted or completed and cannot be scanned.";
                return result;
            }

            result.Exists = true;
            result.InductionNo = TrimOrNull(row.InductionNo);
            result.RngId = TrimOrNull(row.RngId);
            result.SoSize = TrimOrNull(row.SoSize);
            result.Pcs = SafeInt(row.Pcs);
            result.AssignedLineId = TrimOrNull(row.LineId);
            result.AssignedLineName = TrimOrNull(row.LineName);

            if (row.InlineDated.HasValue)
            {
                result.AlreadyInducted = true;
                result.ExistingFloorId = TrimOrNull(row.FloorId);
                result.ExistingLineId = TrimOrNull(row.LineId);
                result.ExistingLineName = TrimOrNull(row.LineName);
                result.ExistingUsrnam = TrimOrNull(row.ScanBy);
                result.ExistingStatus = TrimOrNull(row.Status);
                result.ExistingCpudt = row.InlineDated.Value.Date;
                result.ExistingCputm = row.InlineDated.Value.TimeOfDay;
            }

            return result;
        }

        // ==================== BUNDLE SCAN ====================
        // Writes ONLY to INDUCTION_DTL2. INDUCTION_DTL1.LINE_CODE is read
        // to make sure the bundle belongs to the selected line.

        public async Task<bool> InductBundleAsync(
            string bndId, string floorId, string lineId, string empId,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(floorId))
                throw new ArgumentException("Floor ID is required.", nameof(floorId));
            if (!IsNumeric(bndId))
                throw new ArgumentException("Bundle ID must be numeric.", nameof(bndId));
            if (!IsNumeric(lineId))
                throw new ArgumentException("Line ID must be numeric.", nameof(lineId));

            bndId = bndId.Trim();
            lineId = lineId.Trim();
            floorId = floorId.Trim();

            var inlineUser = NormalizeEmpId(empId);
            var inlineIp = _client.GetIpAddress();

            if (!await FloorLineExistsAsync(floorId, lineId, ct))
                throw new InvalidOperationException(
                    $"Line '{lineId}' not found in floor '{floorId}'. Cannot scan.");

            const string sql = @"
                UPDATE INDUCTION_DTL2 DD
                   SET DD.ST_INLINE_DATED = SYSDATE,
                       DD.STATUS          = 'O',
                       DD." + InlineUserColumn + @" = :inlineUser,
                       DD." + InlineIpColumn + @" = :inlineIp
                 WHERE DD.CHILD_BARCODE = :bndId
                   AND DD.ST_INLINE_DATED IS NULL
                   AND NVL(DD.STATUS, '-') NOT IN ('X', 'C')
                   AND EXISTS (
                       SELECT 1
                         FROM INDUCTION_MST M
                         JOIN INDUCTION_DTL1 DI
                           ON DI.INDUCTION_NO = M.INDUCTION_NO
                        WHERE M.INDUCTION_NO        = DD.INDUCTION_NO
                          AND DI.INDUCTION_ROWID    = DD.INDUCTION_ROWID
                          AND M.LOCKED_FLAG         = 'Y'
                          AND TO_CHAR(DI.LINE_CODE) = :lineId)";

            _logger.LogInformation(
                "Scanning bundle: BndId={BndId}, Line={LineId}, Emp={Emp}, Ip={Ip}",
                bndId, lineId, inlineUser, inlineIp);

            return await _db.InTransactionAsync(async () =>
            {
                var rows = await _db.ExecuteAsync(
                    sql, new { inlineUser, inlineIp, bndId, lineId }, ct);
                return rows > 0;
            });
        }

        // ==================== SHARED SELECT ====================

        private const string ScannedSelect = @"
            SELECT
                   TO_CHAR(DD.CHILD_BARCODE) AS BndId,
                   TO_CHAR(M.INDUCTION_NO)   AS InductionNo,
                   TO_CHAR(DI.CUT_NO)        AS RngId,
                   TO_CHAR(LM.TRNO)          AS CjcNo,
                   CRM_VALIDATIONS.sizeid(DD.SIZEID) AS SoSize,
                   DD.GQUANTITY              AS Pcs,
                   VL.FLOOR_ID               AS FloorId,
                   VL.FLOOR_ID               AS FloorName,
                   VL.WERKS                  AS Werks,
                   TO_CHAR(DI.LINE_CODE)     AS LineId,
                   VL.LINE_NAME              AS LineName,
                   DD.STATUS                 AS Status,
                   DD." + InlineUserColumn + @" AS ScanBy,
                   DD.ST_INLINE_DATED        AS InlineDated,
                   DD.ST_OFFLINE_DATED       AS OfflineDated,
                   TO_CHAR(LM.WO)            AS WorkOrder,
                   TO_CHAR(WM.ERP#)          AS ErpNo,
                   CRM_VALIDATIONS.customerid(WM.CUSTOMERID) AS CustomerName,
                   TO_CHAR(LM.CUSTPO)        AS PoNo,
                   TO_CHAR(LM.STYLECODE)     AS StyleCode,
                   S.NAME                    AS StyleName,
                   CRM_VALIDATIONS.colorid(LM.COLOUR) AS FabricColor
              FROM INDUCTION_DTL2 DD
              JOIN INDUCTION_MST M
                ON M.INDUCTION_NO = DD.INDUCTION_NO
               AND M.LOCKED_FLAG  = 'Y'
              JOIN INDUCTION_DTL1 DI
                ON " + DtlJoin + @"
              LEFT JOIN ZPP_VS_LINE VL
                ON VL.LINE_ID = DI.LINE_CODE
               AND VL.WERKS   = '" + Werks + @"'
              LEFT JOIN (SELECT CUT_NO, MAX(MARKER_NO) AS MARKER_NO
                           FROM CUT_BUNDLE_MST
                          GROUP BY CUT_NO) BM
                ON BM.CUT_NO = DD.CUT_NO
              LEFT JOIN LOT_PLAN_MST LM
                ON LM.TRNO = BM.MARKER_NO
              LEFT JOIN WOMST WM
                ON WM.WO# = LM.WO
              LEFT JOIN STYLES S
                ON S.STYLECODE = LM.STYLECODE";

        // ==================== SCANNED LIST ====================

        public async Task<ScanSummary> GetScannedBundlesAsync(
            string werks, string floorId, string lineId,
            int limit = 10000, string? bndId = null,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(werks)
                || string.IsNullOrWhiteSpace(floorId)
                || string.IsNullOrWhiteSpace(lineId))
                return ScanSummary.From(new List<ScannedBundleItem>());

            limit = Math.Clamp(limit, 1, MaxListLimit);

            if (bndId is not null && !IsNumeric(bndId))
                return ScanSummary.From(new List<ScannedBundleItem>());

            var sql = ScannedSelect + @"
                WHERE DD.ST_INLINE_DATED IS NOT NULL
                  AND NVL(DD.STATUS, '-') NOT IN ('X', 'C')
                  AND VL.WERKS    = :werks
                  AND VL.FLOOR_ID = :floorId
                  AND TO_CHAR(DI.LINE_CODE) = :lineId"
                + (bndId is null ? "" : @"
                  AND DD.CHILD_BARCODE = :bndId")
                + @"
                ORDER BY DD.ST_INLINE_DATED DESC
                FETCH FIRST :lim ROWS ONLY";

            var p = new DynamicParameters();
            p.Add("werks", werks.Trim());
            p.Add("floorId", floorId.Trim());
            p.Add("lineId", lineId.Trim());
            if (bndId is not null) p.Add("bndId", bndId.Trim());
            p.Add("lim", limit);

            try
            {
                var items = (await _db.QueryAsync<ScannedBundleItem>(sql, p, ct)).ToList();
                return ScanSummary.From(items);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "GetScannedBundlesAsync failed. Werks={Werks} FloorId={FloorId} LineId={LineId}",
                    werks, floorId, lineId);
                return ScanSummary.From(new List<ScannedBundleItem>());
            }
        }

        public async IAsyncEnumerable<ScannedBundleItem> GetScannedBundlesStreamAsync(
            string werks, string floorId, string lineId, int limit = 1000,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            var summary = await GetScannedBundlesAsync(
                werks, floorId, lineId, limit, null, cancellationToken);

            foreach (var item in summary.Items)
            {
                cancellationToken.ThrowIfCancellationRequested();
                yield return item;
            }
        }

        // ==================== INDUCTION HISTORY ====================

        public async Task<ScanSummary> GetInductionHistoryAsync(
            string? werks = null, string? floorId = null, string? lineId = null,
            DateTime? fromDate = null, DateTime? toDate = null,
            string? status = null, string? dateFilterType = "Inline",
            int limit = 10000, string? style = null, string? po = null,
            CancellationToken ct = default)
        {
            limit = Math.Clamp(limit, 1, MaxListLimit);

            var conditions = new List<string>
            {
                "DD.ST_INLINE_DATED IS NOT NULL",
                "NVL(DD.STATUS, '-') <> 'X'"
            };

            var p = new DynamicParameters();

            if (!string.IsNullOrWhiteSpace(werks))
            {
                conditions.Add("VL.WERKS = :werks");
                p.Add("werks", werks.Trim());
            }

            if (!string.IsNullOrWhiteSpace(floorId))
            {
                conditions.Add("VL.FLOOR_ID = :floorId");
                p.Add("floorId", floorId.Trim());
            }

            if (!string.IsNullOrWhiteSpace(lineId))
            {
                conditions.Add("TO_CHAR(DI.LINE_CODE) = :lineId");
                p.Add("lineId", lineId.Trim());
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                conditions.Add("UPPER(DD.STATUS) = UPPER(:status)");
                p.Add("status", status.Trim());
            }

            if (fromDate.HasValue || toDate.HasValue)
            {
                bool isOffline = string.Equals(
                    dateFilterType, "Offline", StringComparison.OrdinalIgnoreCase);

                string dateColumn = isOffline
                    ? "DD.ST_OFFLINE_DATED"
                    : "DD.ST_INLINE_DATED";

                if (isOffline)
                    conditions.Add("DD.ST_OFFLINE_DATED IS NOT NULL");

                if (fromDate.HasValue)
                {
                    conditions.Add($"{dateColumn} >= :fromDate");
                    p.Add("fromDate", fromDate.Value.Date);
                }

                if (toDate.HasValue)
                {
                    conditions.Add($"{dateColumn} < :toDateNext");
                    p.Add("toDateNext", toDate.Value.Date.AddDays(1));
                }
            }

            if (!string.IsNullOrWhiteSpace(style))
            {
                conditions.Add(
                    @"(UPPER(TRIM(LM.STYLECODE)) LIKE :style ESCAPE '\'
                       OR UPPER(TRIM(S.NAME))    LIKE :style ESCAPE '\')");
                p.Add("style", LikeContains(style));
            }

            if (!string.IsNullOrWhiteSpace(po))
            {
                conditions.Add(
                    @"(UPPER(TRIM(LM.CUSTPO)) LIKE :po ESCAPE '\'
                       OR UPPER(TRIM(LM.WO))  LIKE :po ESCAPE '\')");
                p.Add("po", LikeContains(po));
            }

            p.Add("lim", limit);

            var sql = ScannedSelect
                + "\n WHERE " + string.Join(" AND ", conditions)
                + "\n ORDER BY DD.ST_INLINE_DATED DESC"
                + "\n FETCH FIRST :lim ROWS ONLY";

            try
            {
                var items = (await _db.QueryAsync<ScannedBundleItem>(sql, p, ct)).ToList();
                return ScanSummary.From(items);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "GetInductionHistoryAsync failed. Werks={Werks} FloorId={FloorId} LineId={LineId}",
                    werks, floorId, lineId);
                return ScanSummary.From(new List<ScannedBundleItem>());
            }
        }
    }

    // ==================== MODELS ====================

    public class ScannedBundleItem
    {
        public string? BndId { get; set; }
        public string? InductionNo { get; set; }
        public string? RngId { get; set; }
        public string? CjcNo { get; set; }
        public string? SoSize { get; set; }
        public decimal Pcs { get; set; }
        public string? FloorId { get; set; }
        public string? FloorName { get; set; }
        public string? Werks { get; set; }
        public string? LineId { get; set; }
        public string? LineName { get; set; }
        public decimal Shtrg { get; set; }

        public string? Status { get; set; }
        public string? ScanBy { get; set; }
        public DateTime? InlineDated { get; set; }
        public DateTime? OfflineDated { get; set; }
        public string? WorkOrder { get; set; }
        public string? ErpNo { get; set; }
        public string? CustomerName { get; set; }
        public string? PoNo { get; set; }
        public string? StyleCode { get; set; }
        public string? StyleName { get; set; }
        public string? FabricColor { get; set; }

        public string InlineDateFormatted =>
            InlineDated.HasValue ? InlineDated.Value.ToString("dd.MM.yyyy") : "-";

        public string InlineTimeFormatted =>
            InlineDated.HasValue ? InlineDated.Value.ToString("HH:mm:ss") : "-";

        public string OfflineDateFormatted =>
            OfflineDated.HasValue ? OfflineDated.Value.ToString("dd.MM.yyyy") : "-";

        public string OfflineTimeFormatted =>
            OfflineDated.HasValue ? OfflineDated.Value.ToString("HH:mm:ss") : "-";

        public TimeSpan? Duration =>
            InlineDated.HasValue && OfflineDated.HasValue
                ? OfflineDated.Value - InlineDated.Value
                : null;

        public string StatusBadgeClass => Status switch
        {
            "O" => "bg-emerald-100 text-emerald-800 border-emerald-200",
            "X" => "bg-rose-100 text-rose-800 border-rose-200",
            "C" => "bg-blue-100 text-blue-800 border-blue-200",
            _ => "bg-slate-100 text-slate-800 border-slate-200"
        };

        public string StatusText => Status switch
        {
            "O" => "Open",
            "X" => "Deleted",
            "C" => "Completed",
            _ => Status ?? string.Empty
        };
    }

    public class ScanSummary
    {
        public List<ScannedBundleItem> Items { get; set; } = new();
        public int TotalBundles { get; set; }
        public decimal TotalPcs { get; set; }
        public List<SizeTotal> BySize { get; set; } = new();

        public static ScanSummary From(List<ScannedBundleItem> items) => new()
        {
            Items = items,
            TotalBundles = items.Count,
            TotalPcs = items.Sum(i => i.Pcs),
            BySize = [.. items
                .GroupBy(i => i.SoSize ?? string.Empty)
                .Select(g => new SizeTotal
                {
                    SoSize = g.Key,
                    Bundles = g.Count(),
                    Pcs = g.Sum(x => x.Pcs)
                })
                .OrderBy(s => s.SoSize)]
        };
    }

    public class SizeTotal
    {
        public string SoSize { get; set; } = string.Empty;
        public int Bundles { get; set; }
        public decimal Pcs { get; set; }
    }

    public class BundleValidationResult
    {
        public bool Exists { get; set; }
        public bool AlreadyInducted { get; set; }
        public string? ErrorMessage { get; set; }
        public string? InductionNo { get; set; }
        public string? RngId { get; set; }
        public string? SoSize { get; set; }
        public int Pcs { get; set; }
        public string? AssignedLineId { get; set; }
        public string? AssignedLineName { get; set; }
        public string? ExistingFloorId { get; set; }
        public string? ExistingLineId { get; set; }
        public string? ExistingLineName { get; set; }
        public string? ExistingUsrnam { get; set; }
        public string? ExistingStatus { get; set; }
        public DateTime ExistingCpudt { get; set; }
        public TimeSpan ExistingCputm { get; set; }
    }
}