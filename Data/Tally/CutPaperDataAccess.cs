using System.Globalization;
using Dapper;
using Oracle.ManagedDataAccess.Client;
using Virtual_Sweing_Unit_Web_Based.Helpers;
using Virtual_Sweing_Unit_Web_Based.Models.Tally;

namespace Virtual_Sweing_Unit_Web_Based.Data.Tally
{
    /// <summary>One INDUCTION_DTL1 row (a size of a cut paper).</summary>
    public sealed class InductionRow
    {
        public string InductionNo { get; set; } = "";
        public string InductionRowId { get; set; } = "";
        public string? SizeId { get; set; }          
        public string? SizeName { get; set; }
        public string? LineCode { get; set; }
        public string? LineName { get; set; }
        public int NosBundles { get; set; }
        public int Qty { get; set; }
        public int InlineBundles { get; set; }
    }

    /// <summary>One INDUCTION_DTL2 bundle with its order header.</summary>
    public sealed class BundleRow
    {
        public string RngId { get; set; } = "";
        public string BndId { get; set; } = "";
        public string? LineCode { get; set; }
        public string? LineName { get; set; }
        public DateTime? ScanDate { get; set; }
        public string? CjcNo { get; set; }
        public string? SoSize { get; set; }
        public int Pieces { get; set; }
        public string? WorkOrder { get; set; }
        public string? RefNo { get; set; }
        public string? CustomerName { get; set; }
        public string? PoNo { get; set; }
        public string? Style { get; set; }
        public string? StyleName { get; set; }
        public string? FabricColor { get; set; }
        public string? Status { get; set; }
        public DateTime? InlineAt { get; set; }
        public DateTime? OfflineAt { get; set; }
    }

    public class CutPaperDataAccess
    {
        private const string Werks = "20";

        // Oracle caps an IN-list at 1000 items. Keep headroom for other binds
        // in the same statement.
        private const int OracleInListLimit = 900;

        // Page-size ceiling so a bogus pageSize can never hang the DB.
        private const int MaxPageSize = 500;

        // Ceiling on how many range ids a single GetBundlesByRangesAsync call
        // will process. Protects the UI from accidental mass-queries.
        private const int MaxRangeQuerySize = 5000;

        private readonly IApplicationDbContext _db;
        private readonly IClientInfoProvider _client;
        private readonly ILogger<CutPaperDataAccess> _logger;

        public CutPaperDataAccess(
            IApplicationDbContext db,
            IClientInfoProvider client,
            ILogger<CutPaperDataAccess> logger)
        {
            _db = db;
            _client = client;
            _logger = logger;
        }

        // ---------------------------------------------------------------
        //  HELPERS
        // ---------------------------------------------------------------

        /// <summary>
        /// True when the string can safely be bound to a NUMBER(22) column.
        /// Uses decimal (28 digits) because long (19) is too small for NUMBER(22).
        /// </summary>
        private static bool IsNumeric(string? v) =>
            !string.IsNullOrWhiteSpace(v) && decimal.TryParse(v.Trim(), out _);

        private static string TrimOrEmpty(string? v) => v?.Trim() ?? string.Empty;

        private static string? TrimOrNull(string? v)
        {
            var t = v?.Trim();
            return string.IsNullOrEmpty(t) ? null : t;
        }

        /// <summary>Safe conversion from Oracle NUMBER to int. Clamps at int bounds.</summary>
        private static int SafeInt(decimal? v, int fallback = 0)
        {
            if (!v.HasValue) return fallback;
            if (v.Value >= int.MaxValue) return int.MaxValue;
            if (v.Value <= int.MinValue) return int.MinValue;
            return (int)v.Value;
        }

        /// <summary>Escapes LIKE wildcards and upper-cases — use with ESCAPE '\'.</summary>
        private static string LikeContains(string input) =>
            "%" + input.Trim().ToUpperInvariant()
                       .Replace("\\", "\\\\")
                       .Replace("%", "\\%")
                       .Replace("_", "\\_") + "%";

        /// <summary>Splits a sequence into Oracle-safe IN-list batches.</summary>
        private static IEnumerable<T[]> Chunked<T>(IEnumerable<T> src, int size)
        {
            var buf = new List<T>(size);
            foreach (var x in src)
            {
                buf.Add(x);
                if (buf.Count == size) { yield return buf.ToArray(); buf.Clear(); }
            }
            if (buf.Count > 0) yield return buf.ToArray();
        }

        /// <summary>Quick existence check for a line id (avoids orphan LINE_CODEs).</summary>
        private async Task<bool> LineExistsAsync(string lineId)
        {
            if (!IsNumeric(lineId)) return false;

            const string sql = @"
SELECT CASE WHEN EXISTS (
       SELECT 1
         FROM ZPP_VS_LINE
        WHERE werks            = :pWerks
          AND TO_CHAR(line_id) = :pLineId
) THEN 1 ELSE 0 END
  FROM DUAL";

            try
            {
                var n = await _db.ExecuteScalarAsync<int>(
                    sql, new { pWerks = Werks, pLineId = lineId.Trim() });
                return n == 1;
            }
            catch (OracleException ex)
            {
                _logger.LogWarning(ex,
                    "LineExistsAsync failed. LineId={LineId}", lineId);
                return false;   // conservative: deny on lookup failure
            }
        }

        // ---------------------------------------------------------------
        //  LINES
        // ---------------------------------------------------------------

        private sealed class LineRow
        {
            public string? Werks { get; set; }
            public string? LineId { get; set; }
            public string? FloorId { get; set; }
            public string? LineName { get; set; }
        }

        public async Task<List<(string Werks, string LineId, string FloorId, string LineName)>>
            GetLinesAsync()
        {
            const string sql = @"
SELECT TO_CHAR(werks)    AS Werks,
       TO_CHAR(line_id)  AS LineId,
       TO_CHAR(floor_id) AS FloorId,
       line_name         AS LineName
  FROM ZPP_VS_LINE
 WHERE werks    = :pWerks
   AND floor_id IN ('KT1', 'KT2')";

            try
            {
                var rows = await _db.QueryAsync<LineRow>(sql, new { pWerks = Werks });

                return [.. rows
                    .Select(r => (
                        Werks: TrimOrEmpty(r.Werks),
                        LineId: TrimOrEmpty(r.LineId),
                        FloorId: TrimOrEmpty(r.FloorId),
                        LineName: TrimOrEmpty(r.LineName)))
                    .OrderBy(l => l.FloorId, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(l => l.LineName, NaturalStringComparer1.Instance)
                    .ThenBy(l => l.LineId, StringComparer.Ordinal)];
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "GetLinesAsync failed. Werks={Werks}", Werks);
                return [];
            }
        }

        // ---------------------------------------------------------------
        //  SIZE ROWS OF A CUT PAPER
        // ---------------------------------------------------------------

        public async Task<List<InductionRow>> GetInductionRowsAsync(string rngId)
        {
            // CUT_NO is NUMBER(22). Pre-validate to avoid ORA-01722 on the bind.
            if (!IsNumeric(rngId))
            {
                _logger.LogInformation(
                    "GetInductionRowsAsync: cut id '{RngId}' is not numeric — returning empty.",
                    rngId);
                return [];
            }

            const string sql = @"
SELECT TO_CHAR(M.INDUCTION_NO)                     AS InductionNo,
       TO_CHAR(D.INDUCTION_ROWID)                  AS InductionRowId,
       TO_CHAR(CRM_VALIDATIONS.sizeid(D.SIZEID))   AS SizeName,
       TO_CHAR(D.LINE_CODE)                        AS LineCode,
       MAX(L.LINE_NAME)                            AS LineName,
       COUNT(DD.CHILD_BARCODE)                     AS NosBundles,
       NVL(SUM(DD.GQUANTITY), 0)                   AS Qty,
       COUNT(DD.ST_INLINE_DATED)                   AS InlineBundles
  FROM INDUCTION_MST M
  JOIN INDUCTION_DTL1 D
    ON D.INDUCTION_NO = M.INDUCTION_NO
  JOIN INDUCTION_DTL2 DD
    ON DD.INDUCTION_NO    = D.INDUCTION_NO
      AND DD.INDUCTION_ROWID = D.INDUCTION_ROWID
  LEFT JOIN ZPP_VS_LINE L
    ON TO_CHAR(L.LINE_ID) = TO_CHAR(D.LINE_CODE)
   AND L.WERKS = :pWerks
 WHERE D.CUT_NO = :pRngId
   AND UPPER(NVL(TRIM(M.LOCKED_FLAG), 'N')) = 'Y'
 GROUP BY M.INDUCTION_NO, D.INDUCTION_ROWID, D.SIZEID, D.LINE_CODE
 ORDER BY 3";

            try
            {
                return [.. (await _db.QueryAsync<InductionRow>(
                    sql, new { pWerks = Werks, pRngId = rngId.Trim() }))];
            }
            catch (OracleException ex) when (ex.Number == 1722)
            {
                _logger.LogWarning(ex,
                    "GetInductionRowsAsync: ORA-01722 for cut id '{RngId}' — " +
                    "value was not castable to NUMBER.", rngId);
                return [];
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex,
                    "GetInductionRowsAsync failed. Werks={Werks}, RngId={RngId}",
                    Werks, rngId);
                throw;
            }
        }

      

        private sealed class DiagnoseRow
        {
            public int CuttingExists { get; set; }
            public int InductExists { get; set; }
            public int InductLocked { get; set; }
        }

        
        public async Task<string?> DiagnoseMissingInductionAsync(string rngId)
        {
            if (!IsNumeric(rngId))
                return $"'{rngId}' is not a numeric cut-paper range. " +
                       $"Cut paper barcodes are numeric — scan the lay barcode from the cut paper.";

            const string sql = @"
SELECT
  CASE WHEN EXISTS (
        SELECT 1 FROM MARKER_DTL1 T WHERE T.LAY_BARCODE = :pRngId
  ) THEN 1 ELSE 0 END AS CuttingExists,

  CASE WHEN EXISTS (
        SELECT 1
          FROM INDUCTION_MST M
          JOIN INDUCTION_DTL1 D ON D.INDUCTION_NO = M.INDUCTION_NO
         WHERE D.CUT_NO = :pRngId
            OR D.MARKER_NO IN (SELECT T.MARKER_NO
                                 FROM MARKER_DTL1 T
                                WHERE T.LAY_BARCODE = :pRngId)
  ) THEN 1 ELSE 0 END AS InductExists,

  CASE WHEN EXISTS (
        SELECT 1
          FROM INDUCTION_MST M
          JOIN INDUCTION_DTL1 D ON D.INDUCTION_NO = M.INDUCTION_NO
         WHERE UPPER(NVL(TRIM(M.LOCKED_FLAG), 'N')) = 'Y'
           AND (D.CUT_NO = :pRngId
                OR D.MARKER_NO IN (SELECT T.MARKER_NO
                                     FROM MARKER_DTL1 T
                                    WHERE T.LAY_BARCODE = :pRngId))
  ) THEN 1 ELSE 0 END AS InductLocked
  FROM DUAL";

            try
            {
                var row = await _db.QueryFirstOrDefaultAsync<DiagnoseRow>(
                    sql, new { pRngId = rngId.Trim() });

                if (row is null) return null;

                if (row.CuttingExists == 0)
                    return $"Range '{rngId}' does not exist in cutting data " +
                           $"(MARKER_DTL1.LAY_BARCODE). Check the lay barcode on the cut paper.";

                if (row.InductExists == 0)
                    return $"Range '{rngId}' exists in cutting data but has no INDUCTION " +
                           $"records yet — the cut paper has not been inducted on the SAP side.";

                if (row.InductLocked == 0)
                    return $"Range '{rngId}' has INDUCTION records but INDUCTION_MST.LOCKED_FLAG " +
                           $"is not 'Y'. The induction is not finalized.";

                return null;
            }
            catch (OracleException ex)
            {
                _logger.LogWarning(ex,
                    "DiagnoseMissingInductionAsync failed. RngId={RngId}", rngId);
                return null;
            }
        }

        // ---------------------------------------------------------------
        //  BUNDLES + HEADER DETAILS
        // ---------------------------------------------------------------

        public async Task<List<BundleRow>> GetBundlesByRangesAsync(List<string> rngIds)
        {
            if (rngIds is null || rngIds.Count == 0) return new();

            // Filter to numeric before the IN-bind — D.CUT_NO is NUMBER(22).
            var numeric = rngIds
                .Where(IsNumeric)
                .Select(s => s.Trim())
                .Distinct()
                .ToList();

            if (numeric.Count == 0)
            {
                _logger.LogWarning(
                    "GetBundlesByRangesAsync: no numeric range ids among {Count} inputs.",
                    rngIds.Count);
                return new();
            }

            if (numeric.Count > MaxRangeQuerySize)
            {
                _logger.LogWarning(
                    "GetBundlesByRangesAsync: {Count} ids clipped to {Max}.",
                    numeric.Count, MaxRangeQuerySize);
                numeric = numeric.Take(MaxRangeQuerySize).ToList();
            }

            const string sql = @"
SELECT TO_CHAR(D.CUT_NO)                              AS RngId,
       TO_CHAR(DD.CHILD_BARCODE)                      AS BndId,
       TO_CHAR(D.LINE_CODE)                           AS LineCode,
       L.LINE_NAME                                    AS LineName,
       D.SCAN_DATE                                    AS ScanDate,
       TO_CHAR(LM.TRNO)                               AS CjcNo,
       TO_CHAR(CRM_VALIDATIONS.sizeid(DD.SIZEID))     AS SoSize,
       NVL(DD.GQUANTITY, 0)                           AS Pieces,
       TO_CHAR(LM.WO)                                 AS WorkOrder,
       TO_CHAR(WM.ERP#)                               AS RefNo,
       TO_CHAR(CRM_VALIDATIONS.customerid(WM.CUSTOMERID)) AS CustomerName,
       TO_CHAR(LM.CUSTPO)                             AS PoNo,
       TO_CHAR(LM.STYLECODE)                          AS Style,
       S.NAME                                         AS StyleName,
       TO_CHAR(CRM_VALIDATIONS.colorid(LM.COLOUR))    AS FabricColor,
       TO_CHAR(DD.STATUS)                             AS Status,
       DD.ST_INLINE_DATED                             AS InlineAt,
       DD.ST_OFFLINE_DATED                            AS OfflineAt
  FROM INDUCTION_MST M
  JOIN INDUCTION_DTL1 D
    ON D.INDUCTION_NO = M.INDUCTION_NO
  JOIN INDUCTION_DTL2 DD
    ON DD.INDUCTION_NO    = D.INDUCTION_NO
     AND DD.INDUCTION_ROWID = D.INDUCTION_ROWID
  LEFT JOIN (SELECT CUT_NO, MAX(MARKER_NO) AS MARKER_NO
               FROM CUT_BUNDLE_MST
              GROUP BY CUT_NO) BM
    ON BM.CUT_NO = DD.CUT_NO
  LEFT JOIN LOT_PLAN_MST LM ON LM.TRNO       = BM.MARKER_NO
  LEFT JOIN WOMST        WM ON WM.WO#        = LM.WO
  LEFT JOIN STYLES       S  ON S.STYLECODE   = LM.STYLECODE
  LEFT JOIN ZPP_VS_LINE  L  ON TO_CHAR(L.LINE_ID) = TO_CHAR(D.LINE_CODE)
                           AND L.WERKS = :pWerks
 WHERE D.CUT_NO IN :pRngIds
   AND UPPER(NVL(TRIM(M.LOCKED_FLAG), 'N')) = 'Y'
 ORDER BY D.CUT_NO, DD.CHILD_BARCODE";

            var all = new List<BundleRow>();

            foreach (var chunk in Chunked(numeric, OracleInListLimit))
            {
                try
                {
                    var rows = await _db.QueryAsync<BundleRow>(
                        sql, new { pWerks = Werks, pRngIds = chunk });
                    all.AddRange(rows);
                }
                catch (OracleException ex)
                {
                    _logger.LogError(ex,
                        "GetBundlesByRangesAsync chunk failed. ChunkSize={Size}",
                        chunk.Length);
                    throw;
                }
            }

            return all;
        }

        // ---------------------------------------------------------------
        //  QC
        // ---------------------------------------------------------------

        private sealed class QcRow
        {
            public string? BndId { get; set; }
            public string? InspId { get; set; }
            public object? Cpudt { get; set; }
        }

        public async Task<Dictionary<string, (string InspId, DateTime? QcDate)>>
            GetQcDataForBundlesAsync(List<string> bndIds)
        {
            var result = new Dictionary<string, (string, DateTime?)>();
            if (bndIds is null || bndIds.Count == 0) return result;

            var clean = bndIds
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s.Trim())
                .Distinct()
                .ToList();

            if (clean.Count == 0) return result;

            const string sql = @"
SELECT BndId, InspId, Cpudt
  FROM (SELECT TO_CHAR(BNDID)   AS BndId,
               TO_CHAR(INSP_ID) AS InspId,
               CPUDT            AS Cpudt,
               ROW_NUMBER() OVER (PARTITION BY BNDID ORDER BY CPUDT DESC) AS rn
          FROM ZPP_VS_INSP
         WHERE BNDID IN :pBndIds)
 WHERE rn = 1";

            try
            {
                foreach (var chunk in Chunked(clean, OracleInListLimit))
                {
                    foreach (var r in await _db.QueryAsync<QcRow>(
                                         sql, new { pBndIds = chunk }))
                    {
                        var key = TrimOrEmpty(r.BndId);
                        if (key.Length == 0) continue;

                        result[key] = (TrimOrEmpty(r.InspId), ToDate(r.Cpudt));
                    }
                }
            }
            catch (OracleException ex) when (ex.Number is 942 or 904)
            {
                _logger.LogWarning(ex,
                    "QC data unavailable in Oracle (ZPP_VS_INSP) — continuing without QC.");
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "GetQcDataForBundlesAsync failed.");
                throw;
            }

            return result;
        }

        private static DateTime? ToDate(object? value)
        {
            if (value is DateTime d) return d;

            var s = value?.ToString()?.Trim();
            return s is { Length: >= 8 }
                && DateTime.TryParseExact(s[..8], "yyyyMMdd",
                       CultureInfo.InvariantCulture, DateTimeStyles.None,
                       out var parsed)
                ? parsed
                : null;
        }

        // ---------------------------------------------------------------
        //  WRITES (LINE_CODE on INDUCTION_DTL1)
        // ---------------------------------------------------------------

        private const string NotInline = @"
   AND NOT EXISTS (SELECT 1
                     FROM INDUCTION_DTL2 X
                    WHERE X.INDUCTION_NO    = D.INDUCTION_NO
                    AND X.INDUCTION_ROWID = D.INDUCTION_ROWID
                    AND X.ST_INLINE_DATED IS NOT NULL)";

        public async Task SaveLineRowsAsync(
            string lineId, string userName,
            List<InductionRow> toAssign, List<InductionRow> toRelease)
        {
            if (!IsNumeric(lineId))
                throw new InvalidOperationException(
                    $"Line id '{lineId}' is not numeric.");

            if (!await LineExistsAsync(lineId))
                throw new InvalidOperationException(
                    $"Line '{lineId}' does not exist in plant {Werks}.");

            const string assignSql = @"
UPDATE INDUCTION_DTL1 D
   SET D.LINE_CODE = :pLineId,
       D.SCAN_BY   = :pUser,
       D.SCAN_IP   = :pIp,
       D.SCAN_DATE = SYSDATE
 WHERE D.INDUCTION_NO    = :pInductionNo
   AND D.INDUCTION_ROWID = :pRowId
   AND D.LINE_CODE       IS NULL" + NotInline;

            const string releaseSql = @"
UPDATE INDUCTION_DTL1 D
   SET D.LINE_CODE = NULL,
       D.SCAN_BY   = NULL,
       D.SCAN_IP   = NULL,
       D.SCAN_DATE = NULL
 WHERE D.INDUCTION_NO    = :pInductionNo
   AND D.INDUCTION_ROWID = :pRowId
   AND D.LINE_CODE       = :pLineId" + NotInline;

            var ip = _client.GetIpAddress();

            _logger.LogInformation(
                "SaveLineRows: Line={LineId}, User={User}, Release={Release}, Assign={Assign}",
                lineId, userName, toRelease.Count, toAssign.Count);

            await _db.InTransactionAsync(async () =>
            {
                foreach (var row in toRelease)
                {
                    var n = await _db.ExecuteAsync(releaseSql, new
                    {
                        pInductionNo = row.InductionNo,
                        pRowId = row.InductionRowId,
                        pLineId = lineId
                    });
                    if (n != 1)
                        throw new InvalidOperationException(
                            "A size you removed was just changed or scanned inline. " +
                            "Reload and try again.");
                }

                foreach (var row in toAssign)
                {
                    var n = await _db.ExecuteAsync(assignSql, new
                    {
                        pInductionNo = row.InductionNo,
                        pRowId = row.InductionRowId,
                        pLineId = lineId,
                        pUser = userName,
                        pIp = ip
                    });
                    if (n != 1)
                        throw new InvalidOperationException(
                            "Another user just assigned one of these sizes. Reload and try again.");
                }

                return true;
            });
        }

        public async Task UpdateCutPaperLineAsync(
            List<InductionRow> rows,
            string currentLineId, string newLineId, string userName)
        {
            if (string.Equals(currentLineId, newLineId, StringComparison.Ordinal)) return;

            if (!IsNumeric(newLineId))
                throw new InvalidOperationException(
                    $"Line id '{newLineId}' is not numeric.");

            if (!await LineExistsAsync(newLineId))
                throw new InvalidOperationException(
                    $"Line '{newLineId}' does not exist in plant {Werks}.");

            const string sql = @"
UPDATE INDUCTION_DTL1 D
   SET D.LINE_CODE = :pNewLineId,
       D.SCAN_BY   = :pUser,
       D.SCAN_IP   = :pIp,
       D.SCAN_DATE = SYSDATE
 WHERE D.INDUCTION_NO    = :pInductionNo
   AND D.INDUCTION_ROWID = :pRowId
   AND D.LINE_CODE       = :pCurrentLineId" + NotInline;

            var ip = _client.GetIpAddress();

            _logger.LogInformation(
                "UpdateCutPaperLine: {Current} -> {New}, User={User}, Rows={Rows}",
                currentLineId, newLineId, userName, rows.Count);

            await _db.InTransactionAsync(async () =>
            {
                foreach (var row in rows)
                {
                    var n = await _db.ExecuteAsync(sql, new
                    {
                        pInductionNo = row.InductionNo,
                        pRowId = row.InductionRowId,
                        pCurrentLineId = currentLineId,
                        pNewLineId = newLineId,
                        pUser = userName,
                        pIp = ip
                    });
                    if (n != 1)
                        throw new InvalidOperationException(
                            "The cut paper was just changed or scanned inline. Reload and try again.");
                }
                return true;
            });
        }

        // ---------------------------------------------------------------
        //  CARD LIST (one card per cut paper + line)
        // ---------------------------------------------------------------

        private sealed class CardKey
        {
            public string RngId { get; set; } = "";
            public string LineId { get; set; } = "";
            public string? LineName { get; set; }
            public DateTime? ScanDate { get; set; }
        }

        public async Task<(List<ScanRow> Rows, int TotalCount)> GetScannedCardsPagedAsync(
            int pageNumber, int pageSize,
            string? lineId, string? search,
            string? style, string? poNo,
            DateTime? dateFrom, DateTime? dateTo)
        {
            pageNumber = Math.Max(1, pageNumber);
            pageSize = pageSize < 1 ? 1 : (pageSize > MaxPageSize ? MaxPageSize : pageSize);

            var where = new List<string>
            {
                "UPPER(NVL(TRIM(M.LOCKED_FLAG), 'N')) = 'Y'",
                "D.LINE_CODE IS NOT NULL"
            };
            var p = new DynamicParameters();
            p.Add("pWerks", Werks);

            static string OrderExists(string condition) => $@"
EXISTS (SELECT 1
          FROM CUT_BUNDLE_MST BM
          JOIN LOT_PLAN_MST LM ON LM.TRNO = BM.MARKER_NO
          LEFT JOIN STYLES S   ON S.STYLECODE = LM.STYLECODE
         WHERE BM.CUT_NO = D.CUT_NO
           AND {condition})";

            if (!string.IsNullOrWhiteSpace(lineId))
            {
                where.Add("TO_CHAR(D.LINE_CODE) = :pLineId");
                p.Add("pLineId", lineId.Trim());
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                where.Add("TO_CHAR(D.CUT_NO) LIKE :pSearch ESCAPE '\\'");
                p.Add("pSearch", LikeContains(search));
            }

            if (!string.IsNullOrWhiteSpace(style))
            {
                where.Add(OrderExists(
                    "(UPPER(TRIM(LM.STYLECODE)) LIKE :pStyle ESCAPE '\\' " +
                    " OR UPPER(TRIM(S.NAME))    LIKE :pStyle ESCAPE '\\')"));
                p.Add("pStyle", LikeContains(style));
            }

            if (!string.IsNullOrWhiteSpace(poNo))
            {
                where.Add(OrderExists(
                    "UPPER(TRIM(LM.CUSTPO)) LIKE :pPoNo ESCAPE '\\'"));
                p.Add("pPoNo", LikeContains(poNo));
            }

            if (dateFrom.HasValue)
            {
                where.Add("D.SCAN_DATE >= :pDateFrom");
                p.Add("pDateFrom", dateFrom.Value.Date);
            }

            if (dateTo.HasValue)
            {
                where.Add("D.SCAN_DATE < :pDateTo");
                p.Add("pDateTo", dateTo.Value.Date.AddDays(1));
            }

            var from = $@"
  FROM INDUCTION_MST M
  JOIN INDUCTION_DTL1 D ON D.INDUCTION_NO = M.INDUCTION_NO
  LEFT JOIN ZPP_VS_LINE L
    ON TO_CHAR(L.LINE_ID) = TO_CHAR(D.LINE_CODE)
   AND L.WERKS = :pWerks
 WHERE {string.Join(" AND ", where)}
 GROUP BY D.CUT_NO, D.LINE_CODE";

            try
            {
                var total = await _db.ExecuteScalarAsync<int>(
                    $"SELECT COUNT(*) FROM (SELECT D.CUT_NO, D.LINE_CODE {from})", p);

                p.Add("pSkip", (pageNumber - 1) * pageSize);
                p.Add("pTake", pageSize);

                var keys = await _db.QueryAsync<CardKey>($@"
SELECT TO_CHAR(D.CUT_NO)       AS RngId,
       TO_CHAR(D.LINE_CODE)    AS LineId,
       MAX(L.LINE_NAME)        AS LineName,
       MAX(D.SCAN_DATE)        AS ScanDate
{from}
 ORDER BY MAX(D.SCAN_DATE) DESC NULLS LAST, D.CUT_NO, D.LINE_CODE
OFFSET :pSkip ROWS FETCH NEXT :pTake ROWS ONLY", p);

                var rows = keys.Select(k => new ScanRow(
                    TrimOrEmpty(k.RngId),
                    TrimOrEmpty(k.LineId),
                    TrimOrNull(k.LineName),
                    k.ScanDate ?? DateTime.MinValue,
                    null)).ToList();

                return (rows, total);
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex,
                    "GetScannedCardsPagedAsync failed. Page={Page} Size={Size}",
                    pageNumber, pageSize);
                throw;
            }
        }
    }
}