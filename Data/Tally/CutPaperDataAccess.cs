using Microsoft.Extensions.Logging;
using Sap.Data.Hana;
using System.Data;
using System.Data.Common;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using Virtual_Sweing_Unit_Web_Based.Helpers;
using Virtual_Sweing_Unit_Web_Based.Models.Tally;

namespace Virtual_Sweing_Unit_Web_Based.Data.Tally
{
    public class CutPaperDataAccess
    {
        private readonly SapHanaConnectionFactory _factory;
        private readonly ILogger<CutPaperDataAccess> _logger;

        public CutPaperDataAccess(SapHanaConnectionFactory factory, ILogger<CutPaperDataAccess> logger)
        {
            _factory = factory;
            _logger = logger;
        }

        // =====================================================================
        //  BUNDLES / REF NOS / LINES  (unchanged)
        // =====================================================================
        public async Task<List<BundleTallyDto>> GetBundlesByRangeAsync(string rngId)
            => await GetBundlesByRangesAsync(new List<string> { rngId });


        public async Task<List<BundleTallyDto>> GetBundlesByRangesAsync(List<string> rngIds)
        {
            var bundles = new List<BundleTallyDto>();
            if (rngIds == null || rngIds.Count == 0)
                return bundles;

            var placeholders = string.Join(",", rngIds.Select(_ => "?"));
            var sql = $@"
SELECT B.""BNDID"",
       B.""CJCNO"",
       B.""SOSIZE"",
       COALESCE(B.""TPCS"", 0) - COALESCE(B.""REJPCS"", 0) AS PCS,
       B.""RNGID"",
       TRIM(SOD.""IHREZ_E"")  AS WORK_ORDER,
       TRIM(CUST.""NAME1"")   AS CUSTOMER_NAME,
       TRIM(JC.""VBELN"")     AS PO_NO,
       TRIM(SOD.""BSTKD"")    AS STYLE,
       TRIM(PCOL.""COLORTEXT"") AS FABRIC_COLOR
FROM saphanadb.""ZPP_CJCBUNDLES"" B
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
LEFT JOIN saphanadb.""ZPP_COLORLIST"" PCOL
    ON TRIM(PCOL.""COLORID"") = TRIM(JC.""PCOLID"")
WHERE B.""RNGID"" IN ({placeholders})";

            using var conn = _factory.CreateConnection();
            using var cmd = new HanaCommand(sql, conn);
            foreach (var id in rngIds)
                cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = id });

            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();

            static string? Str(DbDataReader r, int i)
            {
                if (r.IsDBNull(i)) return null;
                var v = r.GetString(i).Trim();
                return v.Length == 0 ? null : v;
            }

            while (await reader.ReadAsync())
            {
                bundles.Add(new BundleTallyDto
                {
                    BndId = reader.GetString(0).Trim(),
                    CjcNo = reader.IsDBNull(1) ? null : reader.GetString(1),
                    SoSize = reader.IsDBNull(2) ? null : reader.GetString(2).Trim(),
                    Pieces = reader.IsDBNull(3) ? 0 : Convert.ToInt32(reader.GetValue(3)),
                    RngId = reader.GetString(4).Trim(),
                    WorkOrder = Str(reader, 5),
                    CustomerName = Str(reader, 6),
                    PoNo = Str(reader, 7),
                    Style = Str(reader, 8),
                    FabricColor = Str(reader, 9)
                });
            }
            return bundles;
        }
        //public async Task<List<BundleTallyDto>> GetBundlesByRangesAsync(List<string> rngIds)
        //{
        //    var bundles = new List<BundleTallyDto>();
        //    if (rngIds == null || rngIds.Count == 0)
        //        return bundles;

        //    var placeholders = string.Join(",", rngIds.Select(_ => "?"));
        //    var sql = $@"
        //SELECT ""BNDID"", ""CJCNO"", ""SOSIZE"", ""TPCS"" - ""REJPCS"", ""RNGID""
        //FROM saphanadb.""ZPP_CJCBUNDLES""
        //WHERE ""RNGID"" IN ({placeholders})";

        //    using var conn = _factory.CreateConnection();
        //    using var cmd = new HanaCommand(sql, conn);
        //    foreach (var id in rngIds)
        //        cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = id });

        //    await conn.OpenAsync();
        //    using var reader = await cmd.ExecuteReaderAsync();

        //    while (await reader.ReadAsync())
        //    {
        //        bundles.Add(new BundleTallyDto
        //        {
        //            BndId = reader.GetString(0).Trim(),
        //            CjcNo = reader.IsDBNull(1) ? null : reader.GetString(1),
        //            SoSize = reader.IsDBNull(2) ? null : reader.GetString(2).Trim(),   // trimmed so it matches ZPP_VS_CUTPRCV.SOSIZE
        //            Pieces = reader.IsDBNull(3) ? 0 : reader.GetInt32(3),
        //            RngId = reader.GetString(4).Trim()
        //        });
        //    }
        //    return bundles;
        //}

        public async Task<Dictionary<string, string?>> GetRefNosAsync(List<string> rngIds)
        {
            var result = new Dictionary<string, string?>();
            if (rngIds == null || rngIds.Count == 0)
                return result;

            var placeholders = string.Join(",", rngIds.Select(_ => "?"));
            var sql = $@"
        SELECT ""RNGID"", ""REFNO""
        FROM saphanadb.""ZPP_CJCRANGES""
        WHERE ""RNGID"" IN ({placeholders})";

            using var conn = _factory.CreateConnection();
            using var cmd = new HanaCommand(sql, conn);
            foreach (var id in rngIds)
                cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = id });

            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var rngId = reader.GetString(0).Trim();
                var refNo = reader.IsDBNull(1) ? null : reader.GetString(1);
                result[rngId] = refNo;
            }
            return result;
        }

        public async Task<string?> GetRefNoAsync(string rngId)
        {
            const string sql = @"SELECT ""REFNO"" FROM saphanadb.""ZPP_CJCRANGES"" WHERE ""RNGID"" = ? LIMIT 1";
            using var conn = _factory.CreateConnection();
            using var cmd = new HanaCommand(sql, conn);
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = rngId });

            await conn.OpenAsync();
            var result = await cmd.ExecuteScalarAsync();
            return result?.ToString();
        }

        //        public async Task<List<(string Werks, string LineId, string FloorId, string LineName)>> GetLinesAsync()
        //        {
        //            const string sql = @"
        //SELECT ""WERKS"", ""LINE_ID"", ""FLOOR_ID"", ""LINE_NAME""
        //FROM saphanadb.""ZPP_VS_LINE""
        //WHERE ""WERKS"" = '1300'
        //  AND ""FLOOR_ID"" IN ('KT1', 'KT2')
        //ORDER BY
        //    ""FLOOR_ID"",
        //    CASE
        //        WHEN UPPER(""LINE_NAME"") LIKE 'LINE %'
        //        THEN TO_INT(REPLACE(UPPER(""LINE_NAME""), 'LINE ', ''))
        //        ELSE 999999
        //    END,
        //    ""LINE_NAME""";
        //            var lines = new List<(string, string, string, string)>();

        //            using var conn = _factory.CreateConnection();
        //            using var cmd = new HanaCommand(sql, conn);
        //            await conn.OpenAsync();
        //            using var reader = await cmd.ExecuteReaderAsync();
        //            while (await reader.ReadAsync())
        //            {
        //                lines.Add((
        //                    reader.GetString(0).Trim(),
        //                    reader.GetString(1).Trim(),
        //                    reader.GetString(2)?.Trim(),
        //                    reader.GetString(3)?.Trim()
        //                ));
        //            }
        //            return lines;
        //        }

        public async Task<List<(string Werks, string LineId, string FloorId, string LineName)>> GetLinesAsync()
        {
            // No name parsing in SQL. Ordering is done in C# so any line name is safe.
            const string sql = @"
SELECT ""WERKS"", ""LINE_ID"", ""FLOOR_ID"", ""LINE_NAME""
FROM saphanadb.""ZPP_VS_LINE""
WHERE ""WERKS"" = '1300'
  AND ""FLOOR_ID"" IN ('KT1', 'KT2')";

            var lines = new List<(string Werks, string LineId, string FloorId, string LineName)>();

            using var conn = _factory.CreateConnection();
            using var cmd = new HanaCommand(sql, conn);
            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();

            static string S(DbDataReader r, int i) => r.IsDBNull(i) ? string.Empty : r.GetString(i).Trim();

            while (await reader.ReadAsync())
                lines.Add((S(reader, 0), S(reader, 1), S(reader, 2), S(reader, 3)));

            return lines
                .OrderBy(l => l.FloorId, StringComparer.OrdinalIgnoreCase)
                .ThenBy(l => l.LineName, NaturalStringComparer1.Instance)
                .ThenBy(l => l.LineId, StringComparer.Ordinal)
                .ToList();
        }


        // =====================================================================
        //  SIZE AVAILABILITY
        // =====================================================================
        public async Task<List<SizeAvailabilityDto>> GetSizeAvailabilityAsync(string rngId)
        {
            const string sizeSql = @"
SELECT TRIM(b.""SOSIZE""),
       COUNT(*) AS TOTAL_BND,
       SUM(b.""TPCS"" - b.""REJPCS"") AS PCS,
       SUM(CASE WHEN EXISTS (SELECT 1 FROM saphanadb.""ZPP_CMT_TARGET"" t
                             WHERE t.""BNDID"" = b.""BNDID"" AND t.""STATUS"" <> 'X')
                THEN 1 ELSE 0 END) AS SCANNED_BND
FROM saphanadb.""ZPP_CJCBUNDLES"" b
WHERE b.""RNGID"" = ?
GROUP BY TRIM(b.""SOSIZE"")
ORDER BY TRIM(b.""SOSIZE"")";

            const string assignSql = @"
SELECT TRIM(a.""SOSIZE""), a.""LINE_ID"", l.""LINE_NAME""
FROM saphanadb.""ZPP_VS_CUTPRCV"" a
INNER JOIN saphanadb.""ZPP_VS_LINE"" l ON l.""LINE_ID"" = a.""LINE_ID""
WHERE a.""RNGID"" = ?";

            var sizes = new List<SizeAvailabilityDto>();
            using var conn = _factory.CreateConnection();
            await conn.OpenAsync();

            using (var cmd = new HanaCommand(sizeSql, conn))
            {
                cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = rngId });
                using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                {
                    if (r.IsDBNull(0)) continue;
                    sizes.Add(new SizeAvailabilityDto
                    {
                        Size = r.GetString(0).Trim(),
                        TotalBundles = Convert.ToInt32(r.GetValue(1)),
                        TotalPieces = r.IsDBNull(2) ? 0 : Convert.ToInt32(r.GetValue(2)),
                        ScannedBundles = r.IsDBNull(3) ? 0 : Convert.ToInt32(r.GetValue(3))
                    });
                }
            }

            using (var cmd = new HanaCommand(assignSql, conn))
            {
                cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = rngId });
                using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                {
                    var size = r.IsDBNull(0) ? null : r.GetString(0).Trim();
                    var dto = sizes.FirstOrDefault(s => s.Size == size);
                    if (dto == null) continue;
                    dto.AssignedLineId = r.GetString(1).Trim();
                    dto.AssignedLineName = r.IsDBNull(2) ? null : r.GetString(2).Trim();
                }
            }
            return sizes;
        }

        // =====================================================================
        //  ONE LINE'S ROW (range + line + its sizes)
        // =====================================================================
        public async Task<ScanRow?> GetScanRowAsync(string rngId, string lineId)
        {
            const string sql = @"
SELECT b.""LINE_NAME"", MAX(a.""CPUDT""), STRING_AGG(TRIM(a.""SOSIZE""), ',' ORDER BY TRIM(a.""SOSIZE""))
FROM saphanadb.""ZPP_VS_CUTPRCV"" a
INNER JOIN saphanadb.""ZPP_VS_LINE"" b ON a.""LINE_ID"" = b.""LINE_ID""
WHERE a.""RNGID"" = ? AND a.""LINE_ID"" = ?
GROUP BY b.""LINE_NAME""";

            using var conn = _factory.CreateConnection();
            using var cmd = new HanaCommand(sql, conn);
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = rngId });
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = lineId });
            await conn.OpenAsync();
            using var r = await cmd.ExecuteReaderAsync();
            if (!await r.ReadAsync()) return null;

            return new ScanRow(rngId, lineId,
                r.IsDBNull(0) ? null : r.GetString(0).Trim(),
                r.IsDBNull(1) ? DateTime.MinValue : ParseCpudt(r.GetDecimal(1)),
                r.IsDBNull(2) ? new List<string>() : SplitSizes(r.GetString(2)));
        }

        private static List<string> SplitSizes(string csv)
            => csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

        // =====================================================================
        //  INSERT / REPLACE (one row per size, transactional)
        // =====================================================================
        public async Task InsertCutPaperScanAsync(string rngId, string lineId, string userName, IEnumerable<string> sizes)
        {
            using var conn = _factory.CreateConnection();
            await conn.OpenAsync();
            using var tx = conn.BeginTransaction();
            try
            {
                await InsertSizesAsync(conn, tx, rngId, lineId, userName, sizes);
                tx.Commit();
            }
            catch { tx.Rollback(); throw; }
        }

        // "Edit sizes": remove + add in ONE transaction.
        public async Task ReplaceLineSizesAsync(string rngId, string lineId, string userName,
                                                List<string> toAdd, List<string> toRemove)
        {
            using var conn = _factory.CreateConnection();
            await conn.OpenAsync();
            using var tx = conn.BeginTransaction();
            try
            {
                if (toRemove.Count > 0)
                {
                    var ph = string.Join(",", toRemove.Select(_ => "?"));
                    // NOT EXISTS guard: a size whose bundle was scanned a moment ago can't be released.
                    using var del = new HanaCommand($@"
DELETE FROM saphanadb.""ZPP_VS_CUTPRCV"" c
WHERE c.""RNGID"" = ? AND c.""LINE_ID"" = ? AND TRIM(c.""SOSIZE"") IN ({ph})
  AND NOT EXISTS (
      SELECT 1
      FROM saphanadb.""ZPP_CJCBUNDLES"" bnd
      INNER JOIN saphanadb.""ZPP_CMT_TARGET"" t ON t.""BNDID"" = bnd.""BNDID"" AND t.""STATUS"" <> 'X'
      WHERE bnd.""RNGID"" = c.""RNGID"" AND TRIM(bnd.""SOSIZE"") = TRIM(c.""SOSIZE""))", conn, tx);
                    del.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = rngId });
                    del.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = lineId });
                    foreach (var s in toRemove)
                        del.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = s });

                    int deleted = await del.ExecuteNonQueryAsync();
                    if (deleted != toRemove.Count)
                        throw new InvalidOperationException(
                            "A bundle of a size you removed was just scanned inline. Reload and try again.");
                }
                if (toAdd.Count > 0)
                    await InsertSizesAsync(conn, tx, rngId, lineId, userName, toAdd);
                tx.Commit();
            }
            catch { tx.Rollback(); throw; }
        }

        private async Task InsertSizesAsync(HanaConnection conn, HanaTransaction tx,
            string rngId, string lineId, string userName, IEnumerable<string> sizes)
        {
            // Use the DB clock (same source the old code used) and one timestamp for the whole group.
            decimal cpudt;
            using (var tsCmd = new HanaCommand(
                @"SELECT TO_DECIMAL(TO_VARCHAR(CURRENT_TIMESTAMP, 'YYYYMMDDHH24MISS')) FROM DUMMY", conn, tx))
            {
                cpudt = Convert.ToDecimal(await tsCmd.ExecuteScalarAsync());
            }

            int nextId = await GetNextCutPaperIdAsync(conn, tx);

            const string sql = @"
INSERT INTO saphanadb.""ZPP_VS_CUTPRCV""
(""CUTPRCV_ID"", ""RNGID"", ""LINE_ID"", ""SOSIZE"", ""CPUDT"", ""USNAM"")
VALUES (?, ?, ?, ?, ?, ?)";

            foreach (var size in sizes)
            {
                using var cmd = new HanaCommand(sql, conn, tx);
                cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = (nextId++).ToString() });
                cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = rngId });
                cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = lineId });
                cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = size });
                cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.Decimal, Value = cpudt });
                cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = userName });
                await cmd.ExecuteNonQueryAsync();
            }
        }

        private async Task<int> GetNextCutPaperIdAsync(HanaConnection conn, HanaTransaction tx)
        {
            using var cmd = new HanaCommand(
                @"SELECT IFNULL(MAX(TO_INT(""CUTPRCV_ID"")), 0) FROM saphanadb.""ZPP_VS_CUTPRCV""", conn, tx);
            return Convert.ToInt32(await cmd.ExecuteScalarAsync()) + 1;
        }

        // =====================================================================
        //  SCANNED BUNDLE DETAILS / QC  (unchanged)
        // =====================================================================
        public async Task<Dictionary<string, (string Status, DateTime InlineDate, TimeSpan InlineTime,
                                              DateTime? OfflineDate, TimeSpan? OfflineTime)>>
            GetScannedBundleDetailsAsync(List<string> bndIds)
        {
            var result = new Dictionary<string, (string, DateTime, TimeSpan, DateTime?, TimeSpan?)>();
            if (bndIds == null || bndIds.Count == 0)
                return result;

            var placeholders = string.Join(",", bndIds.Select(_ => "?"));
            var sql = $@"
                SELECT ""BNDID"", ""STATUS"",
                       TO_DATE(""CPUDT"", 'YYYYMMDD') AS INLINE_DATE,
                       TO_TIME(""CPUTM"", 'HH24MISS') AS INLINE_TIME,
                       CASE WHEN ""CLCPUDT"" IS NOT NULL AND TRIM(""CLCPUDT"") NOT IN ('', '00000000')
                            THEN TO_DATE(""CLCPUDT"", 'YYYYMMDD') END AS OFFLINE_DATE,
                       CASE WHEN ""CLCPUTM"" IS NOT NULL AND TRIM(""CLCPUTM"") NOT IN ('', '000000')
                            THEN TO_TIME(""CLCPUTM"", 'HH24MISS') END AS OFFLINE_TIME
                FROM saphanadb.""ZPP_CMT_TARGET""
                WHERE ""BNDID"" IN ({placeholders})
                  AND ""STATUS"" <> 'X'";

            using var conn = _factory.CreateConnection();
            using var cmd = new HanaCommand(sql, conn);
            foreach (var id in bndIds)
                cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Size = 10, Value = id });

            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                string bndId = reader.GetString(0).Trim();
                string status = reader.GetString(1);
                DateTime inlineDate = reader.GetDateTime(2);
                TimeSpan inlineTime = reader.IsDBNull(3) ? TimeSpan.Zero :
                                      (reader.GetValue(3) is TimeSpan ts ? ts : TimeSpan.Zero);

                DateTime? offlineDate = reader.IsDBNull(4) ? null : reader.GetDateTime(4);
                TimeSpan? offlineTime = null;
                if (!reader.IsDBNull(5))
                {
                    var val = reader.GetValue(5);
                    offlineTime = val is TimeSpan ts2 ? ts2 : TimeSpan.Parse(val.ToString()!);
                }

                result[bndId] = (status, inlineDate, inlineTime, offlineDate, offlineTime);
            }
            return result;
        }

        public async Task<Dictionary<string, (string InspId, DateTime QcDate)>> GetQcDataForBundlesAsync(List<string> bndIds)
        {
            var result = new Dictionary<string, (string, DateTime)>();
            if (bndIds == null || bndIds.Count == 0)
                return result;

            var placeholders = string.Join(",", bndIds.Select(_ => "?"));
            var sql = $@"
        SELECT insp.""BNDID"", insp.""INSP_ID"",
               TO_DATE(insp.""CPUDT"", 'YYYYMMDD') AS QcDate
        FROM (
            SELECT ""BNDID"", ""INSP_ID"", ""CPUDT"",
                   ROW_NUMBER() OVER (PARTITION BY ""BNDID"" ORDER BY ""CPUDT"" DESC) AS rn
            FROM saphanadb.""ZPP_VS_INSP""
        ) insp
        WHERE insp.""BNDID"" IN ({placeholders}) AND insp.rn = 1";

            using var conn = _factory.CreateConnection();
            using var cmd = new HanaCommand(sql, conn);
            foreach (var id in bndIds)
                cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Size = 10, Value = id });

            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                string bndId = reader.GetString(0).Trim();
                string inspId = reader.GetString(1).Trim();
                DateTime qcDate = reader.GetDateTime(2);
                result[bndId] = (inspId, qcDate);
            }
            return result;
        }

        private static DateTime ParseCpudt(decimal cpuDt)
        {
            string s = cpuDt.ToString("0");
            if (s.Length < 8) return DateTime.MinValue;

            int year = int.Parse(s.Substring(0, 4));
            int month = int.Parse(s.Substring(4, 2));
            int day = int.Parse(s.Substring(6, 2));
            int hour = s.Length >= 10 ? int.Parse(s.Substring(8, 2)) : 0;
            int minute = s.Length >= 12 ? int.Parse(s.Substring(10, 2)) : 0;
            int second = s.Length >= 14 ? int.Parse(s.Substring(12, 2)) : 0;
            return new DateTime(year, month, day, hour, minute, second);
        }

        // =====================================================================
        //  GUARD / DELETE / CHANGE LINE  (per line: only that line's sizes count)
        // =====================================================================
        public async Task<int> GetScannedBundleCountAsync(string rngId, string lineId)
        {
            const string sql = @"
SELECT COUNT(*)
FROM saphanadb.""ZPP_CJCBUNDLES"" bnd
INNER JOIN saphanadb.""ZPP_VS_CUTPRCV"" a
    ON a.""RNGID"" = bnd.""RNGID"" AND TRIM(a.""SOSIZE"") = TRIM(bnd.""SOSIZE"") AND a.""LINE_ID"" = ?
INNER JOIN saphanadb.""ZPP_CMT_TARGET"" t
    ON t.""BNDID"" = bnd.""BNDID"" AND t.""STATUS"" <> 'X'
WHERE bnd.""RNGID"" = ?";

            using var conn = _factory.CreateConnection();
            using var cmd = new HanaCommand(sql, conn);
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = lineId });
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = rngId });
            await conn.OpenAsync();
            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }

        public async Task DeleteCutPaperScanAsync(string rngId, string lineId)
        {
            const string sql = @"
        DELETE FROM saphanadb.""ZPP_VS_CUTPRCV""
        WHERE ""RNGID"" = ? AND ""LINE_ID"" = ?";

            using var conn = _factory.CreateConnection();
            using var cmd = new HanaCommand(sql, conn);
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = rngId });
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = lineId });

            await conn.OpenAsync();
            var rows = await cmd.ExecuteNonQueryAsync();
            if (rows == 0)
                throw new InvalidOperationException($"No scan record found for range '{rngId}' on line '{lineId}'.");
        }

        public async Task UpdateCutPaperLineAsync(string rngId, string currentLineId, string newLineId, string userName)
        {
            const string sql = @"
        UPDATE saphanadb.""ZPP_VS_CUTPRCV""
        SET ""LINE_ID"" = ?,
            ""CPUDT"" = TO_DECIMAL(TO_VARCHAR(CURRENT_TIMESTAMP, 'YYYYMMDDHH24MISS')),
            ""USNAM"" = ?
        WHERE ""RNGID"" = ? AND ""LINE_ID"" = ?";

            using var conn = _factory.CreateConnection();
            using var cmd = new HanaCommand(sql, conn);
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = newLineId });
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = userName });
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = rngId });
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = currentLineId });

            await conn.OpenAsync();
            var rows = await cmd.ExecuteNonQueryAsync();
            if (rows == 0)
                throw new InvalidOperationException($"No scan record found for range '{rngId}' on line '{currentLineId}'.");
        }

        // =====================================================================
        //  PAGED CARD LIST: grouped by (range, line) with that line's sizes
        // =====================================================================
        //        public async Task<(List<ScanRow> Rows, int TotalCount)> GetScannedCardsPagedAsync(
        //            int pageNumber, int pageSize, string? lineId, string? search, string? style, string? poNo, DateTime? dateFrom, DateTime? dateTo)
        //        {
        //            int offset = (pageNumber - 1) * pageSize;
        //            var conditions = new List<string>();
        //            var parameters = new List<HanaParameter>();

        //            if (!string.IsNullOrWhiteSpace(lineId))
        //            {
        //                conditions.Add(@"a.""LINE_ID"" = ?");
        //                parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = lineId });
        //            }
        //            if (!string.IsNullOrWhiteSpace(search))
        //            {
        //                conditions.Add(@"a.""RNGID"" LIKE ?");
        //                parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = $"%{search}%" });
        //            }
        //            if (dateFrom.HasValue)
        //            {
        //                conditions.Add(@"a.""CPUDT"" >= ?");
        //                parameters.Add(new HanaParameter { HanaDbType = HanaDbType.Decimal, Value = decimal.Parse(dateFrom.Value.ToString("yyyyMMdd") + "000000") });
        //            }
        //            if (dateTo.HasValue)
        //            {
        //                conditions.Add(@"a.""CPUDT"" <= ?");
        //                parameters.Add(new HanaParameter { HanaDbType = HanaDbType.Decimal, Value = decimal.Parse(dateTo.Value.ToString("yyyyMMdd") + "235959") });
        //            }
        //            if (!string.IsNullOrWhiteSpace(style))
        //            {
        //                conditions.Add(@"
        //        EXISTS (
        //            SELECT 1
        //            FROM saphanadb.""ZPP_CJCBUNDLES"" B
        //            LEFT JOIN (
        //                SELECT
        //                    TRIM(""CYY"") || '-' || TRIM(""CMM"") || '-' || TRIM(""JOBCARD"") AS ""CJCNO"",
        //                    MAX(""VBELN"") AS ""VBELN""
        //                FROM saphanadb.""ZPP_CJCDETAILS""
        //                WHERE TRIM(""CANCEL"") = ''
        //                  AND TRIM(""STATUS"") IN ('O', 'C')
        //                GROUP BY TRIM(""CYY"") || '-' || TRIM(""CMM"") || '-' || TRIM(""JOBCARD"")
        //            ) JC ON JC.""CJCNO"" = B.""CJCNO""
        //            LEFT JOIN saphanadb.""VBKD"" SOD
        //                ON SOD.""VBELN"" = JC.""VBELN""
        //               AND SOD.""POSNR"" = '000000'
        //            WHERE B.""RNGID"" = a.""RNGID""
        //              AND UPPER(TRIM(SOD.""BSTKD"")) LIKE UPPER(?)
        //        )");

        //                parameters.Add(new HanaParameter
        //                {
        //                    HanaDbType = HanaDbType.NVarChar,
        //                    Value = $"%{style.Trim()}%"
        //                });
        //            }

        //            if (!string.IsNullOrWhiteSpace(poNo))
        //            {
        //                conditions.Add(@"
        //        EXISTS (
        //            SELECT 1
        //            FROM saphanadb.""ZPP_CJCBUNDLES"" B
        //            LEFT JOIN (
        //                SELECT
        //                    TRIM(""CYY"") || '-' || TRIM(""CMM"") || '-' || TRIM(""JOBCARD"") AS ""CJCNO"",
        //                    MAX(""VBELN"") AS ""VBELN""
        //                FROM saphanadb.""ZPP_CJCDETAILS""
        //                WHERE TRIM(""CANCEL"") = ''
        //                  AND TRIM(""STATUS"") IN ('O', 'C')
        //                GROUP BY TRIM(""CYY"") || '-' || TRIM(""CMM"") || '-' || TRIM(""JOBCARD"")
        //            ) JC ON JC.""CJCNO"" = B.""CJCNO""
        //            WHERE B.""RNGID"" = a.""RNGID""
        //              AND UPPER(TRIM(JC.""VBELN"")) LIKE UPPER(?)
        //        )");

        //                parameters.Add(new HanaParameter
        //                {
        //                    HanaDbType = HanaDbType.NVarChar,
        //                    Value = $"%{poNo.Trim()}%"
        //                });
        //            }

        //            string where = conditions.Count > 0 ? "WHERE " + string.Join(" AND ", conditions) : "";
        //            string from = $@"
        //FROM saphanadb.""ZPP_VS_CUTPRCV"" a
        //INNER JOIN saphanadb.""ZPP_VS_LINE"" b ON a.""LINE_ID"" = b.""LINE_ID""
        //{where}";

        //            string countSql = $@"SELECT COUNT(*) FROM (SELECT a.""RNGID"", a.""LINE_ID"" {from} GROUP BY a.""RNGID"", a.""LINE_ID"") t";
        //            string pagedSql = $@"
        //SELECT a.""RNGID"", a.""LINE_ID"", b.""LINE_NAME"", MAX(a.""CPUDT""),
        //       STRING_AGG(TRIM(a.""SOSIZE""), ',' ORDER BY TRIM(a.""SOSIZE""))
        //{from}
        //GROUP BY a.""RNGID"", a.""LINE_ID"", b.""LINE_NAME""
        //ORDER BY MAX(a.""CPUDT"") DESC
        //LIMIT ? OFFSET ?";

        //            using var conn = _factory.CreateConnection();
        //            await conn.OpenAsync();

        //            int totalCount;
        //            using (var countCmd = new HanaCommand(countSql, conn))
        //            {
        //                foreach (var p in parameters)
        //                    countCmd.Parameters.Add(new HanaParameter { HanaDbType = p.HanaDbType, Value = p.Value });
        //                totalCount = Convert.ToInt32(await countCmd.ExecuteScalarAsync());
        //            }

        //            var rows = new List<ScanRow>();
        //            using (var cmd = new HanaCommand(pagedSql, conn))
        //            {
        //                foreach (var p in parameters)
        //                    cmd.Parameters.Add(new HanaParameter { HanaDbType = p.HanaDbType, Value = p.Value });
        //                cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.Integer, Value = pageSize });
        //                cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.Integer, Value = offset });

        //                using var r = await cmd.ExecuteReaderAsync();
        //                while (await r.ReadAsync())
        //                {
        //                    rows.Add(new ScanRow(
        //                        r.GetString(0).Trim(),
        //                        r.GetString(1).Trim(),
        //                        r.IsDBNull(2) ? null : r.GetString(2).Trim(),
        //                        r.IsDBNull(3) ? DateTime.MinValue : ParseCpudt(r.GetDecimal(3)),
        //                        r.IsDBNull(4) ? new List<string>() : SplitSizes(r.GetString(4))));
        //                }
        //            }
        //            return (rows, totalCount);
        //        }
        public async Task<(List<ScanRow> Rows, int TotalCount)> GetScannedCardsPagedAsync(
            int pageNumber, int pageSize, string? lineId, string? search,
            string? style, string? poNo, DateTime? dateFrom, DateTime? dateTo)
        {
            int offset = (pageNumber - 1) * pageSize;
            var conditions = new List<string>();
            var parameters = new List<HanaParameter>();

            // Bundles of this row's (range, size) whose job card matches an extra condition
            static string BundleExists(string extra) => $@"
EXISTS (
    SELECT 1
    FROM saphanadb.""ZPP_CJCBUNDLES"" fb
    INNER JOIN saphanadb.""ZPP_CJCDETAILS"" fd
        ON TRIM(fd.""CYY"") || '-' || TRIM(fd.""CMM"") || '-' || TRIM(fd.""JOBCARD"") = fb.""CJCNO""
       AND TRIM(fd.""CANCEL"") = '' AND TRIM(fd.""STATUS"") IN ('O', 'C')
    LEFT JOIN saphanadb.""VBKD"" fs
        ON fs.""VBELN"" = fd.""VBELN"" AND fs.""POSNR"" = '000000'
    WHERE fb.""RNGID"" = a.""RNGID""
      AND TRIM(fb.""SOSIZE"") = TRIM(a.""SOSIZE"")
      AND {extra})";

            if (!string.IsNullOrWhiteSpace(lineId))
            {
                conditions.Add(@"a.""LINE_ID"" = ?");
                parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = lineId });
            }
            if (!string.IsNullOrWhiteSpace(search))
            {
                conditions.Add(@"a.""RNGID"" LIKE ?");
                parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = $"%{search.Trim()}%" });
            }
            if (!string.IsNullOrWhiteSpace(style))
            {
                conditions.Add(BundleExists(@"UPPER(TRIM(fs.""BSTKD"")) LIKE ?"));
                parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = $"%{style.Trim().ToUpperInvariant()}%" });
            }
            if (!string.IsNullOrWhiteSpace(poNo))
            {
                conditions.Add(BundleExists(@"TRIM(fd.""VBELN"") LIKE ?"));
                parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = $"%{poNo.Trim()}%" });
            }
            if (dateFrom.HasValue)
            {
                conditions.Add(@"a.""CPUDT"" >= ?");
                parameters.Add(new HanaParameter { HanaDbType = HanaDbType.Decimal, Value = decimal.Parse(dateFrom.Value.ToString("yyyyMMdd") + "000000") });
            }
            if (dateTo.HasValue)
            {
                conditions.Add(@"a.""CPUDT"" <= ?");
                parameters.Add(new HanaParameter { HanaDbType = HanaDbType.Decimal, Value = decimal.Parse(dateTo.Value.ToString("yyyyMMdd") + "235959") });
            }

            string where = conditions.Count > 0 ? "WHERE " + string.Join(" AND ", conditions) : "";
            string from = $@"
FROM saphanadb.""ZPP_VS_CUTPRCV"" a
INNER JOIN saphanadb.""ZPP_VS_LINE"" b ON a.""LINE_ID"" = b.""LINE_ID""
{where}";

            string countSql = $@"SELECT COUNT(*) FROM (SELECT a.""RNGID"", a.""LINE_ID"" {from} GROUP BY a.""RNGID"", a.""LINE_ID"") t";
            string pagedSql = $@"
SELECT a.""RNGID"", a.""LINE_ID"", b.""LINE_NAME"", MAX(a.""CPUDT""),
       STRING_AGG(TRIM(a.""SOSIZE""), ',' ORDER BY TRIM(a.""SOSIZE""))
{from}
GROUP BY a.""RNGID"", a.""LINE_ID"", b.""LINE_NAME""
ORDER BY MAX(a.""CPUDT"") DESC
LIMIT ? OFFSET ?";

            using var conn = _factory.CreateConnection();
            await conn.OpenAsync();

            int totalCount;
            using (var countCmd = new HanaCommand(countSql, conn))
            {
                foreach (var p in parameters)
                    countCmd.Parameters.Add(new HanaParameter { HanaDbType = p.HanaDbType, Value = p.Value });
                totalCount = Convert.ToInt32(await countCmd.ExecuteScalarAsync());
            }

            var rows = new List<ScanRow>();
            using (var cmd = new HanaCommand(pagedSql, conn))
            {
                foreach (var p in parameters)
                    cmd.Parameters.Add(new HanaParameter { HanaDbType = p.HanaDbType, Value = p.Value });
                cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.Integer, Value = pageSize });
                cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.Integer, Value = offset });

                using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                {
                    rows.Add(new ScanRow(
                        r.GetString(0).Trim(),
                        r.GetString(1).Trim(),
                        r.IsDBNull(2) ? null : r.GetString(2).Trim(),
                        r.IsDBNull(3) ? DateTime.MinValue : ParseCpudt(r.GetDecimal(3)),
                        r.IsDBNull(4) ? new List<string>() : SplitSizes(r.GetString(4))));
                }
            }
            return (rows, totalCount);
        }
    }
}