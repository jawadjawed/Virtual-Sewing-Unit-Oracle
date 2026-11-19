// Data/Sap/SapHanaDataAccess.cs
using Sap.Data.Hana;
using System.Data.Common;
using System.Runtime.CompilerServices;
using Virtual_Sweing_Unit_Web_Based.ViewModels.Cmt;

namespace Virtual_Sweing_Unit_Web_Based.Data.Sap
{
    public class SapHanaDataAccess
    {
        private const int EmpIdMaxLength = 12;
        private const int BundleIdMaxLength = 10;
        private const int MaxInsertAttempts = 5;

        private readonly SapHanaConnectionFactory _factory;
        private readonly ILogger<SapHanaDataAccess> _logger;

        public SapHanaDataAccess(SapHanaConnectionFactory factory, ILogger<SapHanaDataAccess> logger)
        {
            _factory = factory;
            _logger = logger;
        }

        private static void AddParams(HanaCommand cmd, params string[] values)
        {
            foreach (var v in values)
                cmd.Parameters.Add(new HanaParameter
                {
                    HanaDbType = HanaDbType.NVarChar,
                    Value = (object?)v ?? DBNull.Value
                });
        }

        private async Task<object?> ScalarAsync(string sql, params string[] values)
        {
            using var conn = _factory.CreateConnection();
            using var cmd = new HanaCommand(sql, conn);
            AddParams(cmd, values);
            await conn.OpenAsync();
            return await cmd.ExecuteScalarAsync();
        }

        private async Task<bool> ExistsAsync(string sql, params string[] values)
        {
            var r = await ScalarAsync(sql, values);
            return r != null && r != DBNull.Value;
        }

        private static string? Str(DbDataReader r, int i) => r.IsDBNull(i) ? null : r.GetString(i);

        // Employee ID goes into USNAM. Never truncate: a cut-off ID could belong to another employee.
        private static string NormalizeEmpId(string empId)
        {
            if (string.IsNullOrWhiteSpace(empId))
                throw new ArgumentException("Employee ID is required.", nameof(empId));

            empId = empId.Trim();
            if (empId.Length > EmpIdMaxLength)
                throw new ArgumentException($"Employee ID '{empId}' is longer than {EmpIdMaxLength} characters.", nameof(empId));

            return empId;
        }

        private static bool IsUniqueViolation(HanaException ex) =>
            ex.Message.Contains("unique constraint", StringComparison.OrdinalIgnoreCase);

        // Jitter so two colliding scans don't collide again on the same retry
        private static Task BackoffAsync(int attempt) =>
            Task.Delay(Random.Shared.Next(20, 80) * attempt);

        // Builds a LIKE '%input%' pattern with wildcard characters escaped (pairs with ESCAPE '\')
        private static string LikeContains(string input) =>
            "%" + input.Trim().ToUpperInvariant()
                       .Replace("\\", "\\\\")
                       .Replace("%", "\\%")
                       .Replace("_", "\\_") + "%";

        public async Task<List<FloorListItem>> GetFloorListAsync(string werks)
        {
            var result = new List<FloorListItem>();
            const string sql = @"
SELECT DISTINCT A.""WERKS"", A.""FLOOR_ID"", B.""FLOOR_NAME""
FROM saphanadb.""ZPP_VS_LINE"" A
INNER JOIN saphanadb.""ZPP_FLOOR"" B ON B.""WERKS"" = A.""WERKS"" AND B.""FLOOR_ID"" = A.""FLOOR_ID""
WHERE A.""WERKS"" = ?
ORDER BY A.""FLOOR_ID""";

            using var conn = _factory.CreateConnection();
            using var cmd = new HanaCommand(sql, conn);
            AddParams(cmd, werks);

            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                result.Add(new FloorListItem
                {
                    Werks = reader.GetString(0),
                    FloorId = reader.GetString(1),
                    FloorName = reader.GetString(2)
                });
            }
            return result;
        }

        public async Task<List<LineListItem>> GetLineListAsync(string werks, string floorId)
        {
            var result = new List<LineListItem>();
            const string sql = @"
SELECT A.""WERKS"", A.""FLOOR_ID"", A.""LINE_ID"", A.""LINE_NAME""
FROM saphanadb.""ZPP_VS_LINE"" A
WHERE A.""WERKS"" = ? AND A.""FLOOR_ID"" = ?
ORDER BY A.""LINE_ID""";

            using var conn = _factory.CreateConnection();
            using var cmd = new HanaCommand(sql, conn);
            AddParams(cmd, werks, floorId);

            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                result.Add(new LineListItem
                {
                    Werks = reader.GetString(0),
                    FloorId = reader.GetString(1),
                    LineId = reader.GetString(2),
                    LineName = reader.GetString(3)
                });
            }
            return result;
        }

        public async Task<string> GetFloorNameAsync(string werks, string floorId)
        {
            var r = await ScalarAsync(
                @"SELECT ""FLOOR_NAME"" FROM saphanadb.""ZPP_FLOOR"" WHERE ""WERKS"" = ? AND ""FLOOR_ID"" = ?",
                werks, floorId);
            return r?.ToString() ?? string.Empty;
        }

        public async Task<string> GetLineNameAsync(string werks, string floorId, string lineId)
        {
            var r = await ScalarAsync(
                @"SELECT ""LINE_NAME"" FROM saphanadb.""ZPP_VS_LINE"" WHERE ""WERKS"" = ? AND ""FLOOR_ID"" = ? AND ""LINE_ID"" = ?",
                werks, floorId, lineId);
            return r?.ToString() ?? string.Empty;
        }

        public async Task<string?> ValidateSelectionAsync(string werks, string floorId, string lineId)
        {
            const string sql = @"
SELECT (SELECT COUNT(*) FROM saphanadb.""ZPP_FLOOR""   WHERE ""WERKS"" = ?),
       (SELECT COUNT(*) FROM saphanadb.""ZPP_FLOOR""   WHERE ""WERKS"" = ? AND ""FLOOR_ID"" = ?),
       (SELECT COUNT(*) FROM saphanadb.""ZPP_VS_LINE"" WHERE ""WERKS"" = ? AND ""FLOOR_ID"" = ? AND ""LINE_ID"" = ?)
FROM DUMMY";

            using var conn = _factory.CreateConnection();
            using var cmd = new HanaCommand(sql, conn);
            AddParams(cmd, werks, werks, floorId, werks, floorId, lineId);

            await conn.OpenAsync();
            using var r = await cmd.ExecuteReaderAsync();
            await r.ReadAsync();

            if (Convert.ToInt32(r.GetValue(0)) == 0) return "Invalid Plant ID";
            if (Convert.ToInt32(r.GetValue(1)) == 0) return "Invalid Floor ID";
            if (Convert.ToInt32(r.GetValue(2)) == 0) return "Invalid Line ID";
            return null;
        }

        public Task<bool> ValidatePlantAsync(string werks) =>
            ExistsAsync(@"SELECT 1 FROM saphanadb.""ZPP_FLOOR"" WHERE ""WERKS"" = ?", werks);

        public Task<bool> ValidateFloorAsync(string werks, string floorId) =>
            ExistsAsync(@"SELECT 1 FROM saphanadb.""ZPP_FLOOR"" WHERE ""WERKS"" = ? AND ""FLOOR_ID"" = ?", werks, floorId);

        public Task<bool> ValidateLineAsync(string werks, string floorId, string lineId) =>
            ExistsAsync(@"SELECT 1 FROM saphanadb.""ZPP_VS_LINE"" WHERE ""WERKS"" = ? AND ""FLOOR_ID"" = ? AND ""LINE_ID"" = ?",
                        werks, floorId, lineId);

        public async Task<BundleValidationResult> ValidateBundleAsync(
            string bndId, string? lineId = null, string? floorId = null, string? werks = null)
        {
            var result = new BundleValidationResult();

            // A value longer than the column would be silently truncated by the parameter and could match another bundle.
            if (string.IsNullOrWhiteSpace(bndId) || bndId.Length > BundleIdMaxLength)
            {
                result.ErrorMessage = "Invalid Bundle ID";
                return result;
            }

            const string sql = @"
SELECT B.""RNGID"", B.""SOSIZE"",
       T.""CMTID"", T.""FLOOR_ID"", T.""LINE_ID"", T.""USNAM"", T.""STATUS"",
       TO_DATE(T.""CPUDT"", 'YYYYMMDD') AS CPUDT,
       TO_TIME(T.""CPUTM"", 'HH24MISS') AS CPUTM,
       LT.""LINE_NAME"",
       C.""LINE_ID"",
       L.""LINE_NAME""
FROM saphanadb.""ZPP_CJCBUNDLES"" B
LEFT JOIN saphanadb.""ZPP_CMT_TARGET"" T
       ON T.""BNDID"" = B.""BNDID"" AND T.""STATUS"" <> 'X'
LEFT JOIN saphanadb.""ZPP_VS_LINE"" LT
       ON LT.""FLOOR_ID"" = T.""FLOOR_ID"" AND LT.""LINE_ID"" = T.""LINE_ID""
LEFT JOIN saphanadb.""ZPP_VS_CUTPRCV"" C
       ON C.""RNGID"" = B.""RNGID"" AND TRIM(C.""SOSIZE"") = TRIM(B.""SOSIZE"")
LEFT JOIN saphanadb.""ZPP_VS_LINE"" L
       ON L.""LINE_ID"" = C.""LINE_ID""
WHERE B.""BNDID"" = ?";

            var assigned = new Dictionary<string, string>();   // lineId -> lineName (size-wise cut paper assignments)

            using (var conn = _factory.CreateConnection())
            using (var cmd = new HanaCommand(sql, conn))
            {
                cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Size = BundleIdMaxLength, Value = bndId });
                await conn.OpenAsync();
                using var r = await cmd.ExecuteReaderAsync();

                while (await r.ReadAsync())
                {
                    if (!result.Exists)   // first row carries the bundle + induction info
                    {
                        result.Exists = true;
                        result.RngId = r.IsDBNull(0) ? null : r.GetString(0).Trim();
                        result.SoSize = r.IsDBNull(1) ? null : r.GetString(1).Trim();

                        if (!r.IsDBNull(2))
                        {
                            result.AlreadyInducted = true;
                            result.ExistingCmtId = r.GetInt64(2);
                            result.ExistingFloorId = r.GetString(3);
                            result.ExistingLineId = r.GetString(4);
                            result.ExistingUsrnam = r.GetString(5);   // holds the employee ID
                            result.ExistingStatus = r.GetString(6);
                            result.ExistingCpudt = r.GetDateTime(7);
                            var tv = r.GetValue(8);
                            result.ExistingCputm = tv is TimeSpan ts ? ts : TimeSpan.Parse(tv.ToString()!);
                            result.ExistingLineName = r.IsDBNull(9) ? null : r.GetString(9).Trim();
                        }
                    }

                    if (!r.IsDBNull(10))
                    {
                        var id = r.GetString(10).Trim();
                        if (!assigned.ContainsKey(id))
                            assigned[id] = r.IsDBNull(11) ? id : r.GetString(11).Trim();
                    }
                }
            }

            if (!result.Exists)
            {
                result.ErrorMessage = "Bundle ID Not exist in system";
                _logger.LogWarning("Bundle '{BndId}' not found", bndId);
                return result;
            }

            if (string.IsNullOrWhiteSpace(lineId))
            {
                result.CutPaperErrorMessage = "Line ID is required for cut paper validation.";
            }
            else if (string.IsNullOrEmpty(result.RngId) || string.IsNullOrEmpty(result.SoSize))
            {
                result.CutPaperErrorMessage = "Bundle has no cutting range or size, so cut paper cannot be verified.";
            }
            else
            {
                result.CutPaperScannedAnyLine = assigned.Count > 0;
                result.CutPaperScannedOnLine = assigned.ContainsKey(lineId.Trim());

                if (!result.CutPaperScannedAnyLine)
                    result.CutPaperErrorMessage =
                        $"Cut paper of size '{result.SoSize}' has not been inducted on any line. Please scan the cut paper for this size first.";
                else if (!result.CutPaperScannedOnLine)
                    result.CutPaperErrorMessage =
                        $"Cut paper of size '{result.SoSize}' is inducted on line '{assigned.First().Value}'. You can only induct this size on that line.";
            }

            return result;
        }

        private const string GuardedInsertSql = @"
INSERT INTO saphanadb.""ZPP_CMT_TARGET""
(""CMTID"", ""BNDID"", ""RNGID"", ""FLOOR_ID"", ""LINE_ID"", ""STATUS"", ""USNAM"", ""CPUDT"", ""CPUTM"")
SELECT CAST(? AS NVARCHAR(10)),
       B.""BNDID"",
       B.""RNGID"",
       CAST(? AS NVARCHAR(100)), CAST(? AS NVARCHAR(100)),
       'O',
       CAST(? AS NVARCHAR(100)),
       TO_VARCHAR(CURRENT_DATE, 'YYYYMMDD'), TO_VARCHAR(CURRENT_TIME, 'HH24MISS')
FROM (SELECT TOP 1 ""BNDID"", ""RNGID"", ""SOSIZE""
      FROM saphanadb.""ZPP_CJCBUNDLES"" WHERE ""BNDID"" = ?) B
WHERE NOT EXISTS (SELECT 1 FROM saphanadb.""ZPP_CMT_TARGET"" T
                  WHERE T.""BNDID"" = B.""BNDID"" AND T.""STATUS"" <> 'X')
  AND EXISTS (SELECT 1 FROM saphanadb.""ZPP_VS_CUTPRCV"" C
              WHERE C.""RNGID"" = B.""RNGID""
                AND TRIM(C.""SOSIZE"") = TRIM(B.""SOSIZE"")
                AND C.""LINE_ID"" = ?)";

        private static async Task<long> NextCmtIdAsync(HanaConnection conn)
        {
            const string sql = @"SELECT COALESCE(MAX(TO_BIGINT(""CMTID"")), 0) + 1 FROM saphanadb.""ZPP_CMT_TARGET""";
            using var cmd = new HanaCommand(sql, conn);
            return Convert.ToInt64(await cmd.ExecuteScalarAsync());
        }

        private static async Task<bool> TryInsertAsync(HanaConnection conn, long cmtId,
            string bndId, string floorId, string lineId, string empId)
        {
            using var cmd = new HanaCommand(GuardedInsertSql, conn);
            AddParams(cmd, cmtId.ToString(), floorId, lineId, empId, bndId, lineId);
            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        public async Task<long> InsertCmtTargetAsync(string bndId, string rngId, string floorId, string lineId, string empId)
        {
            var sapEmpId = NormalizeEmpId(empId);
            _logger.LogInformation("Inserting: BNDID={BndId}, Line={LineId}, EmpId={EmpId}", bndId, lineId, sapEmpId);

            using var conn = _factory.CreateConnection();
            await conn.OpenAsync();

            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    // Autocommit: each attempt sees rows committed by the scan that won the race.
                    var cmtId = await NextCmtIdAsync(conn);
                    return await TryInsertAsync(conn, cmtId, bndId, floorId, lineId, sapEmpId) ? cmtId : 0;
                }
                catch (HanaException ex) when (IsUniqueViolation(ex) && attempt < MaxInsertAttempts)
                {
                    _logger.LogWarning("CMTID collision for BNDID={BndId}, attempt {Attempt}; retrying", bndId, attempt);
                    await BackoffAsync(attempt);
                }
            }
        }

        // ==================== SHARED TARGET / HISTORY SQL ====================
        // One definition used by the grid, the stream and the history report.
        // Column ordinals 0..25 are the base set; history appends 26..27.

        private const string TargetColumns = @"
    A.""CMTID"", A.""BNDID"", D.""CJCNO"", D.""SOSIZE"", D.""RNGID"",
    COALESCE(D.""TPCS"", 0) - COALESCE(D.""REJPCS"", 0) AS TPCS,
    A.""FLOOR_ID"", B.""FLOOR_NAME"", B.""WERKS"", A.""LINE_ID"", C.""LINE_NAME"",
    A.""STATUS"",
    TO_DATE(A.""CPUDT"", 'YYYYMMDD') AS CPUDT,
    TO_TIME(A.""CPUTM"", 'HH24MISS') AS CPUTM,
    JC.""PMATN"", M.""MAKTX"", JC.""VBELN"", JC.""SOCOLID"", SOCOL.""COLORTEXT"",
    V.""BSTKD"", V.""IHREZ_E"", K.""NAME1"", K.""NAME4"",
    CSR.""REFNO"",
    (SELECT COUNT(*) FROM saphanadb.""ZPP_CMT_EMPS"" E
      WHERE E.""FLOOR_ID"" = A.""FLOOR_ID"" AND E.""LINE_ID"" = A.""LINE_ID"") AS EMPCOUNT,
    COALESCE(OB.""OBDDTIME_SUM"", 0) AS OBDDTIME";

        private const string HistoryExtraColumns = @"
    CASE WHEN A.""CLCPUDT"" IS NULL OR TRIM(A.""CLCPUDT"") = '' OR TRIM(A.""CLCPUDT"") = '00000000'
         THEN NULL ELSE TO_DATE(A.""CLCPUDT"", 'YYYYMMDD') END AS CLCPUDT,
    CASE WHEN A.""CLCPUTM"" IS NULL OR TRIM(A.""CLCPUTM"") = '' OR TRIM(A.""CLCPUTM"") = '000000'
         THEN NULL ELSE TO_TIME(A.""CLCPUTM"", 'HH24MISS') END AS CLCPUTM";

        private const string TargetFromJoins = @"
FROM saphanadb.""ZPP_CMT_TARGET"" A
INNER JOIN saphanadb.""ZPP_FLOOR"" B ON B.""FLOOR_ID"" = A.""FLOOR_ID""
INNER JOIN saphanadb.""ZPP_VS_LINE"" C
        ON C.""FLOOR_ID"" = A.""FLOOR_ID"" AND C.""LINE_ID"" = A.""LINE_ID"" AND C.""WERKS"" = B.""WERKS""
INNER JOIN saphanadb.""ZPP_CJCBUNDLES"" D ON D.""BNDID"" = A.""BNDID""
LEFT JOIN (
    SELECT (""CYY"" || '-' || LPAD(""CMM"", 2, '0') || '-' || ""JOBCARD"") AS ""CJCNO"",
           MAX(""PMATN"") AS ""PMATN"", MAX(""VBELN"") AS ""VBELN"", MAX(""SOCOLID"") AS ""SOCOLID""
    FROM saphanadb.""ZPP_CJCDETAILS""
    GROUP BY (""CYY"" || '-' || LPAD(""CMM"", 2, '0') || '-' || ""JOBCARD"")
) JC ON JC.""CJCNO"" = D.""CJCNO""
LEFT JOIN saphanadb.""VBAK"" ON ""VBAK"".""VBELN"" = JC.""VBELN""
LEFT JOIN saphanadb.""VBKD"" V ON V.""VBELN"" = JC.""VBELN"" AND V.""POSNR"" = '000000'
LEFT JOIN saphanadb.""KNA1"" K ON K.""KUNNR"" = ""VBAK"".""KUNNR""
LEFT JOIN saphanadb.""ZPP_COLORLIST"" SOCOL ON SOCOL.""COLORID"" = JC.""SOCOLID""
LEFT JOIN saphanadb.""MAKT"" M ON M.""MATNR"" = JC.""PMATN"" AND M.""SPRAS"" = 'E'
LEFT JOIN (
    SELECT ""RNGID"", ""CJCNO"", MAX(""REFNO"") AS ""REFNO""
    FROM saphanadb.""ZPP_CJCRANGES""
    GROUP BY ""RNGID"", ""CJCNO""
) CSR ON CSR.""RNGID"" = D.""RNGID"" AND CSR.""CJCNO"" = D.""CJCNO""
LEFT JOIN (
    SELECT ""VBELN"", ""PMATN"", SUM(""OBDDTIME"") AS ""OBDDTIME_SUM""
    FROM saphanadb.""ZPP_OBSHEET""
    GROUP BY ""VBELN"", ""PMATN""
) OB ON OB.""VBELN"" = JC.""VBELN"" AND OB.""PMATN"" = JC.""PMATN""";

        private static string BuildTargetSql(bool byCmtId) =>
            "SELECT " + TargetColumns + TargetFromJoins + @"
WHERE A.""STATUS"" NOT IN ('X', 'C')
  AND A.""FLOOR_ID"" = ?
  AND A.""LINE_ID"" = ?
  AND B.""WERKS"" = ?" + (byCmtId ? @"
  AND A.""CMTID"" = ?" : "") + @"
ORDER BY A.""CPUDT"" DESC, A.""CPUTM"" DESC
LIMIT ?";

        private static TrgListItem MapTarget(DbDataReader r)
        {
            var empCount = r.IsDBNull(24) ? 0 : Convert.ToInt32(r.GetValue(24));
            var obTime = r.IsDBNull(25) ? 0m : Convert.ToDecimal(r.GetValue(25));

            return new TrgListItem
            {
                CmtId = r.GetInt64(0),
                BndId = r.GetInt64(1),
                CjcNo = Str(r, 2),
                SoSize = Str(r, 3),
                RngId = Str(r, 4),
                Tpcs = r.IsDBNull(5) ? 0 : Convert.ToInt32(r.GetValue(5)),
                FloorId = Str(r, 6),
                FloorName = Str(r, 7),
                Werks = Str(r, 8),
                LineId = Str(r, 9),
                LineName = Str(r, 10),
                Status = Str(r, 11),
                CpuDt = r.GetDateTime(12),
                CpuTm = r.GetValue(13) is TimeSpan ts ? ts : TimeSpan.Zero,
                Pmatn = Str(r, 14),
                Maktx = Str(r, 15),
                Vbeln = Str(r, 16),
                SoColId = Str(r, 17),
                SoColName = Str(r, 18),
                Bstkd = Str(r, 19),
                IhrezE = Str(r, 20),
                Name1 = Str(r, 21),
                Name4 = Str(r, 22),
                RefNo = Str(r, 23),
                EmpCount = empCount,
                Obsmv = obTime,
                Shtrg = (obTime != 0 && empCount != 0) ? (empCount * 8 * 60) / obTime : 0
            };
        }

        // ==================== GET_TARGET_DATA (Grid Display) ====================

        // cmtId (optional) fetches just the row that was inserted instead of loading the whole grid.
        public async Task<List<TrgListItem>> GetTargetDataAsync(
            string werks, string floorId, string lineId, int limit = 10000, long? cmtId = null)
        {
            var result = new List<TrgListItem>();
            var sql = BuildTargetSql(cmtId.HasValue);

            using var conn = _factory.CreateConnection();
            using var cmd = new HanaCommand(sql, conn);

            AddParams(cmd, floorId, lineId, werks);
            if (cmtId.HasValue)
                cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.BigInt, Value = cmtId.Value });
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.Integer, Value = limit });

            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                result.Add(MapTarget(reader));

            return result;
        }

        public async IAsyncEnumerable<TrgListItem> GetTargetDataStreamAsync(
            string werks, string floorId, string lineId, int limit = 1000,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            using var conn = _factory.CreateConnection();
            using var cmd = new HanaCommand(BuildTargetSql(false), conn);

            AddParams(cmd, floorId, lineId, werks);
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.Integer, Value = limit });

            await conn.OpenAsync(cancellationToken);
            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
                yield return MapTarget(reader);
        }

        // ==================== INDUCTION HISTORY ====================

        public async Task<List<TrgListItem>> GetInductionHistoryAsync(
            string? werks = null,
            string? floorId = null,
            string? lineId = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            string? status = null,
            string? dateFilterType = "Inline",   // "Inline" (CPUDT) or "Offline" (CLCPUDT)
            int limit = 10000,
            string? style = null,                // VBKD.BSTKD
            string? po = null)                   // JC.VBELN (sales order / PO no.)
        {
            var conditions = new List<string> { @"A.""STATUS"" <> 'X'" };
            var values = new List<string>();

            if (!string.IsNullOrEmpty(werks)) { conditions.Add(@"B.""WERKS"" = ?"); values.Add(werks); }
            if (!string.IsNullOrEmpty(floorId)) { conditions.Add(@"A.""FLOOR_ID"" = ?"); values.Add(floorId); }
            if (!string.IsNullOrEmpty(lineId)) { conditions.Add(@"A.""LINE_ID"" = ?"); values.Add(lineId); }
            if (!string.IsNullOrEmpty(status)) { conditions.Add(@"A.""STATUS"" = ?"); values.Add(status); }

            if (fromDate.HasValue || toDate.HasValue)
            {
                bool isOffline = string.Equals(dateFilterType, "Offline", StringComparison.OrdinalIgnoreCase);
                // dateColumn comes from this fixed pair only, never from user input
                string dateColumn = isOffline ? @"A.""CLCPUDT""" : @"A.""CPUDT""";

                if (isOffline)
                    conditions.Add(@"A.""CLCPUDT"" IS NOT NULL AND TRIM(A.""CLCPUDT"") NOT IN ('', '00000000')");

                if (fromDate.HasValue) { conditions.Add($"{dateColumn} >= ?"); values.Add(fromDate.Value.ToString("yyyyMMdd")); }
                if (toDate.HasValue) { conditions.Add($"{dateColumn} <= ?"); values.Add(toDate.Value.ToString("yyyyMMdd")); }
            }

            // Style = VBKD.BSTKD (case-insensitive contains)
            if (!string.IsNullOrWhiteSpace(style))
            {
                conditions.Add(@"UPPER(TRIM(V.""BSTKD"")) LIKE ? ESCAPE '\'");
                values.Add(LikeContains(style));
            }

            // PO = sales order number VBELN (case-insensitive contains, so '12345' matches '0000012345')
            if (!string.IsNullOrWhiteSpace(po))
            {
                conditions.Add(@"UPPER(TRIM(JC.""VBELN"")) LIKE ? ESCAPE '\'");
                values.Add(LikeContains(po));
            }

            var sql = "SELECT " + TargetColumns + "," + HistoryExtraColumns + TargetFromJoins + @"
WHERE " + string.Join(" AND ", conditions) + @"
ORDER BY A.""CPUDT"" DESC, A.""CPUTM"" DESC
LIMIT ?";

            var result = new List<TrgListItem>();

            using var conn = _factory.CreateConnection();
            using var cmd = new HanaCommand(sql, conn);
            AddParams(cmd, values.ToArray());   // same order as the ? placeholders
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.Integer, Value = limit });

            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var item = MapTarget(reader);
                item.ClCpuDt = reader.IsDBNull(26) ? null : reader.GetDateTime(26);
                if (!reader.IsDBNull(27))
                {
                    var v = reader.GetValue(27);
                    item.ClCpuTm = v is TimeSpan t ? t : TimeSpan.Parse(v.ToString()!);
                }
                result.Add(item);
            }
            return result;
        }
    }

    public class BundleValidationResult
    {
        public bool Exists { get; set; }
        public bool AlreadyInducted { get; set; }
        public string? ErrorMessage { get; set; }
        public long ExistingCmtId { get; set; }
        public string? ExistingFloorId { get; set; }
        public string? ExistingLineId { get; set; }
        public string? ExistingLineName { get; set; }
        public string? ExistingUsrnam { get; set; }         
        public DateTime ExistingCpudt { get; set; }
        public TimeSpan ExistingCputm { get; set; }
        public string? ExistingStatus { get; set; }
        public string? RngId { get; set; }                  
        public string? SoSize { get; set; }                  
        public bool CutPaperScannedAnyLine { get; set; }     
        public bool CutPaperScannedOnLine { get; set; }      
        public string? CutPaperErrorMessage { get; set; }
    }
}