

// Data/Sap/SapHanaDataAccess.cs
using Sap.Data.Hana;
using System.Data;
using System.Runtime.CompilerServices;
using Virtual_Sweing_Unit_Web_Based.ViewModels.Cmt;

namespace Virtual_Sweing_Unit_Web_Based.Data.Sap
{
    public class SapHanaDataAccess
    {
        private readonly SapHanaConnectionFactory _factory;
        private readonly ILogger<SapHanaDataAccess> _logger;

        public SapHanaDataAccess(SapHanaConnectionFactory factory, ILogger<SapHanaDataAccess> logger)
        {
            _factory = factory;
            _logger = logger;
        }

        // ==================== SELECTION SCREEN DATA ====================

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
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = werks });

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
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = werks });
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = floorId });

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
            const string sql = @"SELECT ""FLOOR_NAME"" FROM saphanadb.""ZPP_FLOOR"" WHERE ""WERKS"" = ? AND ""FLOOR_ID"" = ?";

            using var conn = _factory.CreateConnection();
            using var cmd = new HanaCommand(sql, conn);
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = werks });
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = floorId });

            await conn.OpenAsync();
            var result = await cmd.ExecuteScalarAsync();
            return result?.ToString() ?? string.Empty;
        }

        public async Task<string> GetLineNameAsync(string werks, string floorId, string lineId)
        {
            const string sql = @"SELECT ""LINE_NAME"" FROM saphanadb.""ZPP_VS_LINE"" WHERE ""WERKS"" = ? AND ""FLOOR_ID"" = ? AND ""LINE_ID"" = ?";

            using var conn = _factory.CreateConnection();
            using var cmd = new HanaCommand(sql, conn);
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = werks });
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = floorId });
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = lineId });

            await conn.OpenAsync();
            var result = await cmd.ExecuteScalarAsync();
            return result?.ToString() ?? string.Empty;
        }

        // ==================== VALIDATION (AT SELECTION-SCREEN) ====================

        public async Task<bool> ValidatePlantAsync(string werks)
        {
            const string sql = @"SELECT 1 FROM saphanadb.""ZPP_FLOOR"" WHERE ""WERKS"" = ?";

            using var conn = _factory.CreateConnection();
            using var cmd = new HanaCommand(sql, conn);
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = werks });

            await conn.OpenAsync();
            return await cmd.ExecuteScalarAsync() != null;
        }

        public async Task<bool> ValidateFloorAsync(string werks, string floorId)
        {
            const string sql = @"SELECT 1 FROM saphanadb.""ZPP_FLOOR"" WHERE ""WERKS"" = ? AND ""FLOOR_ID"" = ?";

            using var conn = _factory.CreateConnection();
            using var cmd = new HanaCommand(sql, conn);
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = werks });
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = floorId });

            await conn.OpenAsync();
            return await cmd.ExecuteScalarAsync() != null;
        }

        public async Task<bool> ValidateLineAsync(string werks, string floorId, string lineId)
        {
            const string sql = @"SELECT 1 FROM saphanadb.""ZPP_VS_LINE"" WHERE ""WERKS"" = ? AND ""FLOOR_ID"" = ? AND ""LINE_ID"" = ?";

            using var conn = _factory.CreateConnection();
            using var cmd = new HanaCommand(sql, conn);
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = werks });
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = floorId });
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = lineId });

            await conn.OpenAsync();
            return await cmd.ExecuteScalarAsync() != null;
        }

        // ==================== BUNDLE VALIDATION (SAVE_CMT_TARGET logic) ====================

        //public async Task<BundleValidationResult> ValidateBundleAsync(string bndId
        //    )
        //{

        //    _logger.LogInformation("ValidateBundleAsync called with BNDID: '{BndId}'", bndId);

        //    var result = new BundleValidationResult();

        //    // Check if bundle exists in ZPP_CJCBUNDLES
        //    const string bundleSql = @"SELECT ""BNDID"" FROM saphanadb.""ZPP_CJCBUNDLES"" WHERE ""BNDID"" = ?";

        //    using (var conn = _factory.CreateConnection())
        //    using (var cmd = new HanaCommand(bundleSql, conn))
        //    {
        //        cmd.Parameters.Add(new HanaParameter
        //        {
        //            HanaDbType = HanaDbType.NVarChar,
        //            Size = 10,
        //            Value = bndId
        //        });

        //        await conn.OpenAsync();
        //        var scalarResult = await cmd.ExecuteScalarAsync();

        //        _logger.LogInformation("Bundle lookup result: {Result}", scalarResult ?? "NULL");
        //        result.Exists = scalarResult != null && scalarResult != DBNull.Value;
        //    }

        //    if (!result.Exists)
        //    {
        //        result.ErrorMessage = "Bundle ID Not exist in system";
        //        _logger.LogWarning("Bundle '{BndId}' not found in ZPP_CJCBUNDLES", bndId);
        //        return result;
        //    }

        //    // Check if already inducted (STATUS <> 'X')
        //    const string inductedSql = @"
        //        SELECT ""CMTID"", ""FLOOR_ID"", ""LINE_ID"", ""USNAM"", 
        //               TO_DATE(""CPUDT"", 'YYYYMMDD') AS ""CPUDT"", 
        //               TO_TIME(""CPUTM"", 'HH24MISS') AS ""CPUTM"", 
        //               ""STATUS""
        //        FROM saphanadb.""ZPP_CMT_TARGET""
        //        WHERE ""BNDID"" = ? AND ""STATUS"" <> 'X'";

        //    using (var conn = _factory.CreateConnection())
        //    using (var cmd = new HanaCommand(inductedSql, conn))
        //    {
        //        cmd.Parameters.Add(new HanaParameter
        //        {
        //            HanaDbType = HanaDbType.NVarChar,
        //            Size = 10,
        //            Value = bndId
        //        });

        //        await conn.OpenAsync();
        //        using var reader = await cmd.ExecuteReaderAsync();

        //        if (await reader.ReadAsync())
        //        {
        //            result.AlreadyInducted = true;
        //            result.ExistingCmtId = reader.GetInt64(0);
        //            result.ExistingFloorId = reader.GetString(1);
        //            result.ExistingLineId = reader.GetString(2);
        //            result.ExistingUsrnam = reader.GetString(3);
        //            result.ExistingCpudt = reader.GetDateTime(4);
        //            var timeValue = reader.GetValue(5);
        //            result.ExistingCputm = timeValue is TimeSpan ts ? ts : TimeSpan.Parse(timeValue.ToString());
        //            result.ExistingStatus = reader.GetString(6);

        //            _logger.LogInformation("Bundle '{BndId}' already inducted: CMTID={CmtId}, Status={Status}",
        //                bndId, result.ExistingCmtId, result.ExistingStatus);
        //        }
        //    }

        //    return result;
        //}

        public async Task<BundleValidationResult> ValidateBundleAsync(
    string bndId,
    string lineId = null,   
    string floorId = null,
    string werks = null)
        {
            _logger.LogInformation("ValidateBundleAsync called with BNDID: '{BndId}', LineId: '{LineId}'", bndId, lineId);

            var result = new BundleValidationResult();

            // --- 1. Check bundle existence and get its RNGID ---
            const string bundleSql = @"SELECT ""BNDID"", ""RNGID"" 
                               FROM saphanadb.""ZPP_CJCBUNDLES"" 
                               WHERE ""BNDID"" = ?";

            using (var conn = _factory.CreateConnection())
            using (var cmd = new HanaCommand(bundleSql, conn))
            {
                cmd.Parameters.Add(new HanaParameter
                {
                    HanaDbType = HanaDbType.NVarChar,
                    Size = 10,
                    Value = bndId
                });

                await conn.OpenAsync();
                using var reader = await cmd.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    result.Exists = true;
                    result.RngId = reader.IsDBNull(1) ? null : reader.GetString(1).Trim();
                }
                else
                {
                    result.Exists = false;
                    result.ErrorMessage = "Bundle ID Not exist in system";
                    _logger.LogWarning("Bundle '{BndId}' not found", bndId);
                    return result;
                }
            }

            // --- 2. Existing induction check (unchanged) ---
            const string inductedSql = @"
        SELECT ""CMTID"", ""FLOOR_ID"", ""LINE_ID"", ""USNAM"", 
               TO_DATE(""CPUDT"", 'YYYYMMDD') AS ""CPUDT"", 
               TO_TIME(""CPUTM"", 'HH24MISS') AS ""CPUTM"", 
               ""STATUS""
        FROM saphanadb.""ZPP_CMT_TARGET""
        WHERE ""BNDID"" = ? AND ""STATUS"" <> 'X'";

            using (var conn = _factory.CreateConnection())
            using (var cmd = new HanaCommand(inductedSql, conn))
            {
                cmd.Parameters.Add(new HanaParameter
                {
                    HanaDbType = HanaDbType.NVarChar,
                    Size = 10,
                    Value = bndId
                });

                await conn.OpenAsync();
                using var reader = await cmd.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    result.AlreadyInducted = true;
                    result.ExistingCmtId = reader.GetInt64(0);
                    result.ExistingFloorId = reader.GetString(1);
                    result.ExistingLineId = reader.GetString(2);
                    result.ExistingUsrnam = reader.GetString(3);
                    result.ExistingCpudt = reader.GetDateTime(4);
                    var timeValue = reader.GetValue(5);
                    result.ExistingCputm = timeValue is TimeSpan ts ? ts : TimeSpan.Parse(timeValue.ToString());
                    result.ExistingStatus = reader.GetString(6);
                    _logger.LogInformation("Bundle '{BndId}' already inducted: CMTID={CmtId}, Status={Status}",
                    bndId, result.ExistingCmtId, result.ExistingStatus);
                }
            }

            // --- 3. NEW: Cut‑paper induction check (only if lineId provided and RngId exists) ---
            if (!string.IsNullOrEmpty(lineId) && !string.IsNullOrEmpty(result.RngId))
            {
                // 3a. Check if cut paper was scanned on ANY line
                const string anyLineSql = @"SELECT COUNT(*) FROM saphanadb.""ZPP_VS_CUTPRCV"" WHERE ""RNGID"" = ?";
                using (var conn = _factory.CreateConnection())
                using (var cmd = new HanaCommand(anyLineSql, conn))
                {
                    cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = result.RngId });
                    await conn.OpenAsync();
                    var count = await cmd.ExecuteScalarAsync();
                    result.CutPaperScannedAnyLine = (count != null && Convert.ToInt32(count) > 0);
                }

                // 3b. Check if cut paper was scanned on the SPECIFIC line
                const string thisLineSql = @"SELECT COUNT(*) FROM saphanadb.""ZPP_VS_CUTPRCV"" 
                                     WHERE ""RNGID"" = ? AND ""LINE_ID"" = ?";
                using (var conn = _factory.CreateConnection())
                using (var cmd = new HanaCommand(thisLineSql, conn))
                {
                    cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = result.RngId });
                    cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = lineId });
                    await conn.OpenAsync();
                    var count = await cmd.ExecuteScalarAsync();
                    result.CutPaperScannedOnLine = (count != null && Convert.ToInt32(count) > 0);
                }

                // 3c. Build error message if needed
                if (!result.CutPaperScannedAnyLine)
                {
                    result.CutPaperErrorMessage = "Cut paper has not been inducted on any line. Please scan the cut paper first.";
                }
                //else if (!result.CutPaperScannedOnLine)
                //{
                //    // Optionally fetch the actual line where it was scanned for a better message
                //    string scannedLine = await GetCutPaperLineAsync(result.RngId);
                //    result.CutPaperErrorMessage = $"Cut paper is inducted on line '{scannedLine}'. You can only induct on that line.";
                //}
                else if (!result.CutPaperScannedOnLine)
                {
                    string scannedLine = await GetCutPaperLineAsync(result.RngId);
                    result.CutPaperErrorMessage = $"Cut paper is inducted on line '{scannedLine}'. You can only induct on that line.";
                }
            }

            return result;
        }

        // Helper to get the line where the cut paper was scanned (optional)
        //private async Task<string> GetCutPaperLineAsync(string rngId)
        //{
        //    const string sql = @"SELECT ""LINE_ID"" FROM saphanadb.""ZPP_VS_CUTPRCV"" WHERE ""RNGID"" = ? LIMIT 1";
        //    using var conn = _factory.CreateConnection();
        //    using var cmd = new HanaCommand(sql, conn);
        //    cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = rngId });
        //    await conn.OpenAsync();
        //    var result = await cmd.ExecuteScalarAsync();


        //    return result?.ToString() ?? "?";
        //}
        // Helper to get the LINE NAME where the cut paper was scanned
        private async Task<string> GetCutPaperLineAsync(string rngId)
        {
            const string sql = @"
        SELECT COALESCE(L.""LINE_NAME"", C.""LINE_ID"")
        FROM saphanadb.""ZPP_VS_CUTPRCV"" C
        LEFT JOIN saphanadb.""ZPP_VS_LINE"" L 
            ON L.""LINE_ID"" = C.""LINE_ID""
        WHERE C.""RNGID"" = ?
        LIMIT 1";

            using var conn = _factory.CreateConnection();
            using var cmd = new HanaCommand(sql, conn);
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = rngId });
            await conn.OpenAsync();
            var result = await cmd.ExecuteScalarAsync();

            return result?.ToString() ?? "?";
        }
        public async Task<RangeValidationResult> ValidateRangeAsync(string rngId, string lineId=null)
        {
            var result = new RangeValidationResult();

            // Get all bundles for range
            const string rangeSql = @"SELECT ""BNDID"" FROM saphanadb.""ZPP_CJCBUNDLES"" WHERE ""RNGID"" = ?";

            using (var conn = _factory.CreateConnection())
            using (var cmd = new HanaCommand(rangeSql, conn))
            {
                cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = rngId });
                await conn.OpenAsync();
                using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    result.BundleIds.Add(reader.GetInt64(0));
                }
            }

            if (result.BundleIds.Count == 0)
            {
                result.ErrorMessage = "No bundles found for this Cutting Range ID";
                return result;
            }

            // Check if range already inducted
            const string inductedSql = @"
                SELECT TOP 1 ""CMTID"" FROM saphanadb.""ZPP_CMT_TARGET"" 
                WHERE ""RNGID"" = ? AND ""STATUS"" <> 'X'";

            using (var conn = _factory.CreateConnection())
            using (var cmd = new HanaCommand(inductedSql, conn))
            {
                cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = rngId });
                await conn.OpenAsync();
                result.AlreadyInducted = await cmd.ExecuteScalarAsync() != null;
            }

            if (result.AlreadyInducted)
            {
                result.ErrorMessage = "Bundles from given Cutting Range ID already Inducted";
            }
            if (!string.IsNullOrEmpty(lineId))
            {
                const string anyLineSql = @"SELECT COUNT(*) FROM saphanadb.""ZPP_VS_CUTPRCV"" WHERE ""RNGID"" = ?";
                using (var conn = _factory.CreateConnection())
                using (var cmd = new HanaCommand(anyLineSql, conn))
                {
                    cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = rngId });
                    await conn.OpenAsync();
                    var count = await cmd.ExecuteScalarAsync();
                    bool cutPaperScannedAny = (count != null && Convert.ToInt32(count) > 0);
                    if (!cutPaperScannedAny)
                    {
                        result.ErrorMessage = "Cut paper not inducted on any line. Please scan the cut paper first.";
                        return result;
                    }
                }

                const string thisLineSql = @"SELECT COUNT(*) FROM saphanadb.""ZPP_VS_CUTPRCV"" 
                                     WHERE ""RNGID"" = ? AND ""LINE_ID"" = ?";
                using (var conn = _factory.CreateConnection())
                using (var cmd = new HanaCommand(thisLineSql, conn))
                {
                    cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = rngId });
                    cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = lineId });
                    await conn.OpenAsync();
                    var count = await cmd.ExecuteScalarAsync();
                    //if (count == null || Convert.ToInt32(count) == 0)
                    //{
                    //    string scannedLine = await GetCutPaperLineAsync(rngId); // reuse helper
                    //    result.ErrorMessage = $"Cut paper is inducted on line '{scannedLine}'. Induct on the same line.";
                    //    return result;
                    //}
                    if (count == null || Convert.ToInt32(count) == 0)
                    {
                        string scannedLine = await GetCutPaperLineAsync(rngId);
                        result.ErrorMessage = $"Cut paper is inducted on line '{scannedLine}'. Induct on the same line.";
                        return result;
                    }
                }
            }

            return result;
        }

        // ==================== INSERT OPERATIONS ====================

        public async Task<long> GetNextCmtIdAsync()
        {
            const string sql = @"SELECT MAX(""CMTID"") + 1 FROM saphanadb.""ZPP_CMT_TARGET""";

            using var conn = _factory.CreateConnection();
            using var cmd = new HanaCommand(sql, conn);

            await conn.OpenAsync();
            var result = await cmd.ExecuteScalarAsync();
            return result == DBNull.Value ? 1 : Convert.ToInt64(result);
        }


        public async Task<bool> InsertCmtTargetAsync(long cmtId, string bndId, string rngId, string floorId, string lineId, string user)
        {
            //    // Truncate username to max 10 characters
            //    string sapUser = user?.Length > 10 ? user.Substring(0, 10) : user ?? "SYSTEM";

            //    // ✅ FIX: Format date and time as SAP expects (YYYYMMDD and HHMMSS)
            //    string cpuDate = DateTime.Now.ToString("yyyyMMdd");  // e.g., "20260324"
            //    string cpuTime = DateTime.Now.ToString("HHmmss");      // e.g., "050000"

            //    _logger.LogInformation("Inserting: CMTID={CmtId}, BNDID={BndId}, Date={Date}, Time={Time}, User={User}",
            //        cmtId, bndId, cpuDate, cpuTime, sapUser);
            //    var converted = cmtId.ToString("D10");
            //    const string sql = @"
            //INSERT INTO saphanadb.""ZPP_CMT_TARGET"" 
            //(""CMTID"", ""BNDID"", ""RNGID"", ""FLOOR_ID"", ""LINE_ID"", ""STATUS"", ""USNAM"", ""CPUDT"", ""CPUTM"")
            //VALUES (?, ?, ?, ?, ?, 'O', ?, ?, ?)";  // ✅ Changed from CURRENT_DATE/CURRENT_TIME to parameters

            //    using var conn = _factory.CreateConnection();
            //    using var cmd = new HanaCommand(sql, conn);

            //    cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.BigInt, Value = converted });
            //    cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Size = 10, Value = bndId });
            //    cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = string.IsNullOrEmpty(rngId) ? "" : rngId });
            //    cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = floorId });
            //    cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = lineId });
            //    cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Size = 12, Value = sapUser });
            //    cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Size = 8, Value = cpuDate });  // ✅ YYYYMMDD
            //    cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Size = 6, Value = cpuTime });   // ✅ HHMMSS

            //    await conn.OpenAsync();
            //    var rowsAffected = await cmd.ExecuteNonQueryAsync();
            //    return rowsAffected > 0;

            // Truncate username to max 10 characters
            string sapUser = user?.Length > 10
                ? user.Substring(0, 10)
                : user ?? "SYSTEM";

            _logger.LogInformation(
                "Inserting: CMTID={CmtId}, BNDID={BndId}, User={User}",
                cmtId, bndId, sapUser);

            var converted = cmtId.ToString("D10");

            const string sql = @"
INSERT INTO saphanadb.""ZPP_CMT_TARGET""
(""CMTID"", ""BNDID"", ""RNGID"", ""FLOOR_ID"", ""LINE_ID"", ""STATUS"", ""USNAM"", ""CPUDT"", ""CPUTM"")
VALUES (?, ?, ?, ?, ?, 'O', ?, TO_VARCHAR(CURRENT_DATE, 'YYYYMMDD'), TO_VARCHAR(CURRENT_TIME, 'HH24MISS'))";

            using var conn = _factory.CreateConnection();
            using var cmd = new HanaCommand(sql, conn);

            cmd.Parameters.Add(new HanaParameter
            {
                HanaDbType = HanaDbType.BigInt,
                Value = converted
            });

            cmd.Parameters.Add(new HanaParameter
            {
                HanaDbType = HanaDbType.NVarChar,
                Size = 10,
                Value = bndId
            });

            cmd.Parameters.Add(new HanaParameter
            {
                HanaDbType = HanaDbType.NVarChar,
                Value = string.IsNullOrEmpty(rngId) ? "" : rngId
            });

            cmd.Parameters.Add(new HanaParameter
            {
                HanaDbType = HanaDbType.NVarChar,
                Value = floorId
            });

            cmd.Parameters.Add(new HanaParameter
            {
                HanaDbType = HanaDbType.NVarChar,
                Value = lineId
            });

            cmd.Parameters.Add(new HanaParameter
            {
                HanaDbType = HanaDbType.NVarChar,
                Size = 10,
                Value = sapUser
            });

            await conn.OpenAsync();

            var rowsAffected = await cmd.ExecuteNonQueryAsync();

            return rowsAffected > 0;
        }

        // ==================== GET_TARGET_DATA (Grid Display) ====================

        public async Task<List<TrgListItem>> GetTargetDataAsync(string werks, string floorId, string lineId, int limit = 10000)
        {
            const string sql = @"
WITH TargetData AS (
    SELECT 
        A.""CMTID"",
        A.""BNDID"",

        D.""CJCNO"",
        D.""SOSIZE"",
        D.""RNGID"",
        (D.""TPCS"" - D.""REJPCS"") AS TPCS,

        A.""FLOOR_ID"",
        B.""FLOOR_NAME"",
        B.""WERKS"",
        A.""LINE_ID"",
        C.""LINE_NAME"",

        A.""STATUS"",

        TO_DATE(A.""CPUDT"", 'YYYYMMDD') AS CPUDT,
        TO_TIME(A.""CPUTM"", 'HH24MISS') AS CPUTM,

        JC.""PMATN"",
        M.""MAKTX"",

        JC.""VBELN"",
        JC.""SOCOLID"",
        SOCOL.""COLORTEXT"",

        V.""BSTKD"",
        V.""IHREZ_E"",
        K.""NAME1"",
        K.""NAME4"",

        CSR.""REFNO"",

        -- Employee count (safe)
        (
            SELECT COUNT(*) 
            FROM saphanadb.""ZPP_CMT_EMPS"" E
            WHERE E.""FLOOR_ID"" = A.""FLOOR_ID""
              AND E.""LINE_ID"" = A.""LINE_ID""
        ) AS EMPCOUNT,

        COALESCE(OB.""OBDDTIME_SUM"", 0) AS OBDDTIME

    FROM saphanadb.""ZPP_CMT_TARGET"" A

    INNER JOIN saphanadb.""ZPP_FLOOR"" B 
        ON B.""FLOOR_ID"" = A.""FLOOR_ID""

    INNER JOIN saphanadb.""ZPP_VS_LINE"" C 
        ON C.""FLOOR_ID"" = A.""FLOOR_ID""
       AND C.""LINE_ID"" = A.""LINE_ID""
       AND C.""WERKS"" = B.""WERKS""

    INNER JOIN saphanadb.""ZPP_CJCBUNDLES"" D 
        ON D.""BNDID"" = A.""BNDID""

    -- ✅ FIX 1: JC (force single row)
    LEFT JOIN (
        SELECT 
            (CYY || '-' || LPAD(CMM, 2, '0') || '-' || JOBCARD) AS CJCNO,
            MAX(PMATN) AS PMATN,
            MAX(VBELN) AS VBELN,
            MAX(SOCOLID) AS SOCOLID
        FROM saphanadb.""ZPP_CJCDETAILS""
        GROUP BY (CYY || '-' || LPAD(CMM, 2, '0') || '-' || JOBCARD)
    ) JC 
        ON JC.CJCNO = D.""CJCNO""

    LEFT JOIN saphanadb.""VBAK"" 
        ON ""VBAK"".""VBELN"" = JC.""VBELN""

    LEFT JOIN saphanadb.""VBKD"" V 
        ON V.""VBELN"" = JC.""VBELN"" AND V.""POSNR"" = '000000'

    LEFT JOIN saphanadb.""KNA1"" K 
        ON K.""KUNNR"" = ""VBAK"".""KUNNR""

    LEFT JOIN saphanadb.""ZPP_COLORLIST"" SOCOL 
        ON SOCOL.""COLORID"" = JC.""SOCOLID""

    LEFT JOIN saphanadb.""MAKT"" M 
        ON M.""MATNR"" = JC.""PMATN""

    -- ✅ FIX 2: CSR (force single row)
    LEFT JOIN (
        SELECT 
            ""RNGID"",
            ""CJCNO"",
            MAX(""REFNO"") AS ""REFNO""
        FROM saphanadb.""ZPP_CJCRANGES""
        GROUP BY ""RNGID"", ""CJCNO""
    ) CSR 
        ON CSR.""RNGID"" = D.""RNGID""
       AND CSR.""CJCNO"" = D.""CJCNO""

    -- ✅ FIX 3: OB already grouped (good)
    LEFT JOIN (
        SELECT 
            ""VBELN"",
            ""PMATN"",
            SUM(""OBDDTIME"") AS ""OBDDTIME_SUM""
        FROM saphanadb.""ZPP_OBSHEET""
        GROUP BY ""VBELN"", ""PMATN""
    ) OB 
        ON OB.""VBELN"" = JC.""VBELN""
       AND OB.""PMATN"" = JC.""PMATN""

    WHERE A.""STATUS"" NOT IN ('X', 'C')
      AND A.""FLOOR_ID"" = ?
      AND A.""LINE_ID"" = ?
      AND B.""WERKS"" = ?

     

    ORDER BY A.""CPUDT"" DESC, A.""CPUTM"" DESC
    LIMIT ?
)

SELECT * FROM TargetData;

               ";

            var result = new List<TrgListItem>();

            using var conn = _factory.CreateConnection();
            using var cmd = new HanaCommand(sql, conn);

            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = floorId });
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = lineId });
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = werks });
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.Integer, Value = limit });

            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var empCount = reader.GetInt32(24);
                var obTime = reader.IsDBNull(25) ? 0m : reader.GetDecimal(25);

                result.Add(new TrgListItem
                {
                    CmtId = reader.GetInt64(0),
                    BndId = reader.GetInt64(1),
                    CjcNo = reader.GetString(2),
                    SoSize = reader.GetString(3),
                    RngId = reader.IsDBNull(4) ? null : reader.GetString(4),
                    Tpcs = reader.GetInt32(5),
                    FloorId = reader.GetString(6),
                    FloorName = reader.GetString(7),
                    Werks = reader.GetString(8),
                    LineId = reader.GetString(9),
                    LineName = reader.GetString(10),
                    Status = reader.GetString(11),
                    CpuDt = reader.GetDateTime(12),
                    CpuTm = reader.GetValue(13) is TimeSpan ts ? ts : TimeSpan.Zero,
                    Pmatn = reader.IsDBNull(14) ? null : reader.GetString(14),
                    Maktx = reader.IsDBNull(15) ? null : reader.GetString(15),
                    Vbeln = reader.IsDBNull(16) ? null : reader.GetString(16),
                    SoColId = reader.IsDBNull(17) ? null : reader.GetString(17),
                    SoColName = reader.IsDBNull(18) ? null : reader.GetString(18),
                    Bstkd = reader.IsDBNull(19) ? null : reader.GetString(19),
                    IhrezE = reader.IsDBNull(20) ? null : reader.GetString(20),
                    Name1 = reader.IsDBNull(21) ? null : reader.GetString(21),
                    Name4 = reader.IsDBNull(22) ? null : reader.GetString(22),
                    RefNo = reader.IsDBNull(23) ? null : reader.GetString(23),
                    EmpCount = empCount,
                    Obsmv = obTime,
                    Shtrg = (obTime != 0 && empCount != 0) ? (empCount * 8 * 60) / obTime : 0
                });
            }

            return result;
        }

        public async IAsyncEnumerable<TrgListItem> GetTargetDataStreamAsync(
            string werks,
            string floorId,
            string lineId,
            int limit = 1000,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            const string sql = @"
                WITH TargetData AS (
                    SELECT 
                        A.""CMTID"", A.""BNDID"", D.""CJCNO"", D.""SOSIZE"", D.""RNGID"",
                        D.""TPCS"" - D.""REJPCS"" AS TPCS,
                        A.""FLOOR_ID"", B.""FLOOR_NAME"", B.""WERKS"", A.""LINE_ID"", C.""LINE_NAME"",
                        A.""STATUS"", 
                        TO_DATE(A.""CPUDT"", 'YYYYMMDD') AS CPUDT, 
                        TO_TIME(A.""CPUTM"", 'HH24MISS') AS CPUTM,
                        JC.""PMATN"", M.""MAKTX"", JC.""VBELN"", JC.""SOCOLID"", SOCOL.""COLORTEXT"",
                        V.""BSTKD"", V.""IHREZ_E"", K.""NAME1"", K.""NAME4"",
                        CSR.""REFNO"",
                        (SELECT COUNT(*) FROM saphanadb.""ZPP_CMT_EMPS"" E 
                         WHERE E.""FLOOR_ID"" = A.""FLOOR_ID"" AND E.""LINE_ID"" = A.""LINE_ID"") AS EMPCOUNT,
                        COALESCE(OB.""OBDDTIME_SUM"", 0) AS OBDDTIME
                    FROM saphanadb.""ZPP_CMT_TARGET"" A
                    INNER JOIN saphanadb.""ZPP_FLOOR"" B ON B.""FLOOR_ID"" = A.""FLOOR_ID""
                    INNER JOIN saphanadb.""ZPP_VS_LINE"" C ON C.""FLOOR_ID"" = A.""FLOOR_ID"" 
                        AND C.""LINE_ID"" = A.""LINE_ID"" AND C.""WERKS"" = B.""WERKS""
                    INNER JOIN saphanadb.""ZPP_CJCBUNDLES"" D ON D.""BNDID"" = A.""BNDID""
                    LEFT JOIN saphanadb.""ZPP_CJCDETAILS"" JC ON (JC.""CYY"" || '-' || LPAD(JC.""CMM"", 2, '0') || '-' || JC.""JOBCARD"") = D.""CJCNO""
                    LEFT JOIN saphanadb.""VBAK"" ON ""VBAK"".""VBELN"" = JC.""VBELN""
                    LEFT JOIN saphanadb.""VBKD"" V ON V.""VBELN"" = JC.""VBELN"" AND V.""POSNR"" = '000000'
                    LEFT JOIN saphanadb.""KNA1"" K ON K.""KUNNR"" = ""VBAK"".""KUNNR""
                    LEFT JOIN saphanadb.""ZPP_COLORLIST"" SOCOL ON SOCOL.""COLORID"" = JC.""SOCOLID""
                    LEFT JOIN saphanadb.""MAKT"" M ON M.""MATNR"" = JC.""PMATN""
                    LEFT JOIN (
                        SELECT DISTINCT ""RNGID"", ""CJCNO"", ""REFNO"" 
                        FROM saphanadb.""ZPP_CJCRANGES""
                    ) CSR ON CSR.""RNGID"" = D.""RNGID"" AND CSR.""CJCNO"" = D.""CJCNO""
                    LEFT JOIN (
                        SELECT ""VBELN"", ""PMATN"", SUM(""OBDDTIME"") AS OBDDTIME_SUM 
                        FROM saphanadb.""ZPP_OBSHEET""
                        GROUP BY ""VBELN"", ""PMATN""
                    ) OB ON OB.""VBELN"" = JC.""VBELN"" AND OB.""PMATN"" = JC.""PMATN""
                    WHERE A.""STATUS"" NOT IN ('X', 'C')
                        AND A.""FLOOR_ID"" = ?
                        AND A.""LINE_ID"" = ?
                        AND B.""WERKS"" = ?
                    ORDER BY A.""CPUDT"" DESC, A.""CPUTM"" DESC
                    LIMIT ?
                )
                SELECT * FROM TargetData";

            using var conn = _factory.CreateConnection();
            using var cmd = new HanaCommand(sql, conn);

            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = floorId });
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = lineId });
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = werks });
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.Integer, Value = limit });

            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);

            while (await reader.ReadAsync(cancellationToken))
            {
                var empCount = reader.GetInt32(24);
                var obTime = reader.IsDBNull(25) ? 0m : reader.GetDecimal(25);

                yield return new TrgListItem
                {
                    CmtId = reader.GetInt64(0),
                    BndId = reader.GetInt64(1),
                    CjcNo = reader.GetString(2),
                    SoSize = reader.GetString(3),
                    RngId = reader.IsDBNull(4) ? null : reader.GetString(4),
                    Tpcs = reader.GetInt32(5),
                    FloorId = reader.GetString(6),
                    FloorName = reader.GetString(7),
                    Werks = reader.GetString(8),
                    LineId = reader.GetString(9),
                    LineName = reader.GetString(10),
                    Status = reader.GetString(11),
                    CpuDt = reader.GetDateTime(12),
                    CpuTm = reader.GetValue(13) is TimeSpan ts ? ts : TimeSpan.Zero,
                    Pmatn = reader.IsDBNull(14) ? null : reader.GetString(14),
                    Maktx = reader.IsDBNull(15) ? null : reader.GetString(15),
                    Vbeln = reader.IsDBNull(16) ? null : reader.GetString(16),
                    SoColId = reader.IsDBNull(17) ? null : reader.GetString(17),
                    SoColName = reader.IsDBNull(18) ? null : reader.GetString(18),
                    Bstkd = reader.IsDBNull(19) ? null : reader.GetString(19),
                    IhrezE = reader.IsDBNull(20) ? null : reader.GetString(20),
                    Name1 = reader.IsDBNull(21) ? null : reader.GetString(21),
                    Name4 = reader.IsDBNull(22) ? null : reader.GetString(22),
                    RefNo = reader.IsDBNull(23) ? null : reader.GetString(23),
                    EmpCount = empCount,
                    Obsmv = obTime,
                    Shtrg = (obTime != 0 && empCount != 0) ? (empCount * 8 * 60) / obTime : 0
                };
            }
        }

        // ==================== PRIVATE HELPER METHODS ====================

        private async Task EnrichJobCardDetailsAsync(TrgListItem item)
        {
            const string sql = @"
                SELECT 
                    A.""PMATN"", M.""MAKTX"", A.""VBELN"", A.""SOCOLID"", SOCOL.""COLORTEXT"",
                    V.""BSTKD"", V.""IHREZ_E"", K.""NAME1"", K.""NAME4""
                FROM saphanadb.""ZPP_CJCDETAILS"" A
                INNER JOIN saphanadb.""VBAK"" ON ""VBAK"".""VBELN"" = A.""VBELN""
                INNER JOIN saphanadb.""VBKD"" V ON V.""VBELN"" = A.""VBELN"" AND V.""POSNR"" = '000000'
                INNER JOIN saphanadb.""KNA1"" K ON K.""KUNNR"" = ""VBAK"".""KUNNR""
                INNER JOIN saphanadb.""ZPP_COLORLIST"" SOCOL ON SOCOL.""COLORID"" = A.""SOCOLID""
                INNER JOIN saphanadb.""MAKT"" M ON M.""MATNR"" = A.""PMATN""
                WHERE (A.""CYY"" || '-' || LPAD(A.""CMM"", 2, '0') || '-' || A.""JOBCARD"") = ?";

            using var conn = _factory.CreateConnection();
            using var cmd = new HanaCommand(sql, conn);
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = item.CjcNo });

            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                item.Pmatn = reader.GetString(0);
                item.Maktx = reader.GetString(1);
                item.Vbeln = reader.GetString(2);
                item.SoColId = reader.GetString(3);
                item.SoColName = reader.GetString(4);
                item.Bstkd = reader.IsDBNull(5) ? null : reader.GetString(5);
                item.IhrezE = reader.IsDBNull(6) ? null : reader.GetString(6);
                item.Name1 = reader.IsDBNull(7) ? null : reader.GetString(7);
                item.Name4 = reader.IsDBNull(8) ? null : reader.GetString(8);
            }
        }

        private async Task EnrichCutSheetRefAsync(TrgListItem item)
        {
            if (string.IsNullOrEmpty(item.RngId)) return;

            const string sql = @"
                SELECT DISTINCT ""REFNO"" FROM saphanadb.""ZPP_CJCRANGES"" 
                WHERE ""RNGID"" = ? AND ""CJCNO"" = ?";

            using var conn = _factory.CreateConnection();
            using var cmd = new HanaCommand(sql, conn);
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = item.RngId });
            cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = item.CjcNo });

            await conn.OpenAsync();
            var result = await cmd.ExecuteScalarAsync();
            item.RefNo = result?.ToString();
        }
        //    public async Task<List<TrgListItem>> GetInductionHistoryAsync(
        //string? werks = null,
        //string? floorId = null,
        //string? lineId = null,
        //DateTime? fromDate = null,
        //DateTime? toDate = null,
        //string? status = null,
        //int limit = 10000)

        //    {
        //        var conditions = new List<string> { @"A.""STATUS"" <> 'X'" }; // Exclude deleted
        //        var parameters = new List<HanaParameter>();

        //        if (!string.IsNullOrEmpty(werks))
        //        {
        //            conditions.Add(@"B.""WERKS"" = ?");
        //            parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = werks });
        //        }

        //        if (!string.IsNullOrEmpty(floorId))
        //        {
        //            conditions.Add(@"A.""FLOOR_ID"" = ?");
        //            parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = floorId });
        //        }

        //        if (!string.IsNullOrEmpty(lineId))
        //        {
        //            conditions.Add(@"A.""LINE_ID"" = ?");
        //            parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = lineId });
        //        }

        //        if (!string.IsNullOrEmpty(status))
        //        {
        //            conditions.Add(@"A.""STATUS"" = ?");
        //            parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = status });
        //        }

        //        if (fromDate.HasValue)
        //        {
        //            conditions.Add(@"A.""CPUDT"" >= ?");
        //            parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = fromDate.Value.ToString("yyyyMMdd") });
        //        }

        //        if (toDate.HasValue)
        //        {
        //            conditions.Add(@"A.""CPUDT"" <= ?");
        //            parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = toDate.Value.ToString("yyyyMMdd") });
        //        }

        //        var whereClause = string.Join(" AND ", conditions);
        public async Task<List<TrgListItem>> GetInductionHistoryAsync(
        string? werks = null,
        string? floorId = null,
        string? lineId = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        string? status = null,
        string? dateFilterType = "Inline",   // NEW: "Inline" (default) or "Offline"
        int limit = 10000)
        {
            var conditions = new List<string> { @"A.""STATUS"" <> 'X'" };
            var parameters = new List<HanaParameter>();

            if (!string.IsNullOrEmpty(werks))
            {
                conditions.Add(@"B.""WERKS"" = ?");
                parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = werks });
            }

            if (!string.IsNullOrEmpty(floorId))
            {
                conditions.Add(@"A.""FLOOR_ID"" = ?");
                parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = floorId });
            }

            if (!string.IsNullOrEmpty(lineId))
            {
                conditions.Add(@"A.""LINE_ID"" = ?");
                parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = lineId });
            }

            if (!string.IsNullOrEmpty(status))
            {
                conditions.Add(@"A.""STATUS"" = ?");
                parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = status });
            }

            // NEW: date filter now targets either CPUDT (Inline) or CLCPUDT (Offline)
            if (fromDate.HasValue || toDate.HasValue)
            {
                bool isOffline = string.Equals(dateFilterType, "Offline", StringComparison.OrdinalIgnoreCase);
                string dateColumn = isOffline ? @"A.""CLCPUDT""" : @"A.""CPUDT""";

                if (isOffline)
                {
                    // Only rows that actually have an offline date can match an offline-date filter
                    conditions.Add(@"A.""CLCPUDT"" IS NOT NULL AND TRIM(A.""CLCPUDT"") NOT IN ('', '00000000')");
                }

                if (fromDate.HasValue)
                {
                    conditions.Add($@"{dateColumn} >= ?");
                    parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = fromDate.Value.ToString("yyyyMMdd") });
                }

                if (toDate.HasValue)
                {
                    conditions.Add($@"{dateColumn} <= ?");
                    parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = toDate.Value.ToString("yyyyMMdd") });
                }
            }

            var whereClause = string.Join(" AND ", conditions);

          
            var sql = $@"
SELECT 
    A.""CMTID"",
    A.""BNDID"",
    D.""CJCNO"",
    D.""SOSIZE"",
    D.""RNGID"",
    D.""TPCS"" - D.""REJPCS"" AS TPCS,
    A.""FLOOR_ID"",
    B.""FLOOR_NAME"",
    B.""WERKS"",
    A.""LINE_ID"",
    C.""LINE_NAME"",
    A.""STATUS"",
    TO_DATE(A.""CPUDT"", 'YYYYMMDD') AS CPUDT,
    TO_TIME(A.""CPUTM"", 'HH24MISS') AS CPUTM,
    JC.""PMATN"",
    M.""MAKTX"",
    JC.""VBELN"",
    JC.""SOCOLID"",
    SOCOL.""COLORTEXT"",
    V.""BSTKD"",
    V.""IHREZ_E"",
    K.""NAME1"",
    K.""NAME4"",
    CSR.""REFNO"",
    (SELECT COUNT(*) 
     FROM saphanadb.""ZPP_CMT_EMPS"" E 
     WHERE E.""FLOOR_ID"" = A.""FLOOR_ID"" 
       AND E.""LINE_ID""  = A.""LINE_ID""
    ) AS EMPCOUNT,
    COALESCE(OB.""OBDDTIME_SUM"", 0) AS OBDDTIME,
    CASE 
        WHEN A.""CLCPUDT"" IS NULL OR TRIM(A.""CLCPUDT"") = '' OR TRIM(A.""CLCPUDT"") = '00000000' 
        THEN NULL 
        ELSE TO_DATE(A.""CLCPUDT"", 'YYYYMMDD') 
    END AS CLCPUDT,
    CASE 
        WHEN A.""CLCPUTM"" IS NULL OR TRIM(A.""CLCPUTM"") = '' OR TRIM(A.""CLCPUTM"") = '000000' 
        THEN NULL 
        ELSE TO_TIME(A.""CLCPUTM"", 'HH24MISS') 
    END AS CLCPUTM
FROM saphanadb.""ZPP_CMT_TARGET"" A
INNER JOIN saphanadb.""ZPP_FLOOR"" B 
    ON B.""FLOOR_ID"" = A.""FLOOR_ID""
INNER JOIN saphanadb.""ZPP_VS_LINE"" C 
    ON C.""FLOOR_ID"" = A.""FLOOR_ID"" 
   AND C.""LINE_ID""  = A.""LINE_ID"" 
   AND C.""WERKS""    = B.""WERKS""
INNER JOIN saphanadb.""ZPP_CJCBUNDLES"" D 
    ON D.""BNDID"" = A.""BNDID""
LEFT JOIN (
    SELECT DISTINCT 
        ""CYY"", ""CMM"", ""JOBCARD"", 
        ""PMATN"", ""VBELN"", ""SOCOLID""
    FROM saphanadb.""ZPP_CJCDETAILS""
) JC ON (JC.""CYY"" || '-' || LPAD(JC.""CMM"", 2, '0') || '-' || JC.""JOBCARD"") = D.""CJCNO""
LEFT JOIN saphanadb.""VBAK"" 
    ON ""VBAK"".""VBELN"" = JC.""VBELN""
LEFT JOIN saphanadb.""VBKD"" V 
    ON V.""VBELN"" = JC.""VBELN"" 
   AND V.""POSNR"" = '000000'
LEFT JOIN saphanadb.""KNA1"" K 
    ON K.""KUNNR"" = ""VBAK"".""KUNNR""
LEFT JOIN saphanadb.""ZPP_COLORLIST"" SOCOL 
    ON SOCOL.""COLORID"" = JC.""SOCOLID""
LEFT JOIN saphanadb.""MAKT"" M 
    ON M.""MATNR"" = JC.""PMATN"" 
   AND M.""SPRAS"" = 'E'
LEFT JOIN (
    SELECT 
        ""RNGID"", 
        ""CJCNO"", 
        MIN(""REFNO"") AS ""REFNO""
    FROM saphanadb.""ZPP_CJCRANGES""
    GROUP BY ""RNGID"", ""CJCNO""
) CSR ON CSR.""RNGID"" = D.""RNGID"" 
      AND CSR.""CJCNO"" = D.""CJCNO""
LEFT JOIN (
    SELECT ""VBELN"", ""PMATN"", SUM(""OBDDTIME"") AS OBDDTIME_SUM 
    FROM saphanadb.""ZPP_OBSHEET""
    GROUP BY ""VBELN"", ""PMATN""
) OB ON OB.""VBELN"" = JC.""VBELN"" 
    AND OB.""PMATN"" = JC.""PMATN""
WHERE {whereClause}
ORDER BY A.""CPUDT"" DESC, A.""CPUTM"" DESC
LIMIT ?";


            parameters.Add(new HanaParameter { HanaDbType = HanaDbType.Integer, Value = limit });

            var result = new List<TrgListItem>();

            using var conn = _factory.CreateConnection();
            using var cmd = new HanaCommand(sql, conn);
            parameters.ForEach(p => cmd.Parameters.Add(p));

            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var empCount = reader.GetInt32(24);
                var obTime = reader.IsDBNull(25) ? 0m : reader.GetDecimal(25);

                // Inline datetime (CPUDT + CPUTM)
                DateTime cpuDt = reader.GetDateTime(12);
                TimeSpan cpuTm = reader.GetValue(13) is TimeSpan ts ? ts : TimeSpan.Zero;

                // Offline datetime (CLCPUDT + CLCPUTM) — nullable
                DateTime? clCpuDt = reader.IsDBNull(26) ? null : reader.GetDateTime(26);
                TimeSpan? clCpuTm = null;
                if (!reader.IsDBNull(27))
                {
                    var val = reader.GetValue(27);
                    clCpuTm = val is TimeSpan ts2 ? ts2 : TimeSpan.Parse(val.ToString());
                }

                result.Add(new TrgListItem
                {
                    CmtId = reader.GetInt64(0),
                    BndId = reader.GetInt64(1),
                    CjcNo = reader.GetString(2),
                    SoSize = reader.GetString(3),
                    RngId = reader.IsDBNull(4) ? null : reader.GetString(4),
                    Tpcs = reader.GetInt32(5),
                    FloorId = reader.GetString(6),
                    FloorName = reader.GetString(7),
                    Werks = reader.GetString(8),
                    LineId = reader.GetString(9),
                    LineName = reader.GetString(10),
                    Status = reader.GetString(11),
                    CpuDt = cpuDt,
                    CpuTm = cpuTm,
                    Pmatn = reader.IsDBNull(14) ? null : reader.GetString(14),
                    Maktx = reader.IsDBNull(15) ? null : reader.GetString(15),
                    Vbeln = reader.IsDBNull(16) ? null : reader.GetString(16),
                    SoColId = reader.IsDBNull(17) ? null : reader.GetString(17),
                    SoColName = reader.IsDBNull(18) ? null : reader.GetString(18),
                    Bstkd = reader.IsDBNull(19) ? null : reader.GetString(19),
                    IhrezE = reader.IsDBNull(20) ? null : reader.GetString(20),
                    Name1 = reader.IsDBNull(21) ? null : reader.GetString(21),
                    Name4 = reader.IsDBNull(22) ? null : reader.GetString(22),
                    RefNo = reader.IsDBNull(23) ? null : reader.GetString(23),
                    EmpCount = empCount,
                    Obsmv = obTime,
                    Shtrg = (obTime != 0 && empCount != 0) ? (empCount * 8 * 60) / obTime : 0,
                    // ✅ NEW offline columns
                    ClCpuDt = clCpuDt,
                    ClCpuTm = clCpuTm
                });
            }

            return result;
        }
        private async Task CalculateTargetsAsync(TrgListItem item)
        {
            const string empSql = @"
                SELECT COUNT(*) FROM saphanadb.""ZPP_CMT_EMPS"" 
                WHERE ""FLOOR_ID"" = ? AND ""LINE_ID"" = ?";

            using (var conn = _factory.CreateConnection())
            using (var cmd = new HanaCommand(empSql, conn))
            {
                cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = item.FloorId });
                cmd.Parameters.Add(new HanaParameter { HanaDbType = HanaDbType.NVarChar, Value = item.LineId });
                await conn.OpenAsync();
                item.EmpCount = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            }

            const string obSql = @"
                SELECT SUM(""OBDDTIME"") FROM saphanadb.""ZPP_OBSHEET"" 
                WHERE ""VBELN"" = ? AND ""PMATN"" = ?";

            using (var conn = _factory.CreateConnection())
            using (var cmd = new HanaCommand(obSql, conn))
            {
                cmd.Parameters.Add(new HanaParameter
                {
                    HanaDbType = HanaDbType.NVarChar,
                    Value = item.Vbeln ?? (object)DBNull.Value
                });
                cmd.Parameters.Add(new HanaParameter
                {
                    HanaDbType = HanaDbType.NVarChar,
                    Value = item.Pmatn ?? (object)DBNull.Value
                });
                await conn.OpenAsync();
                var result = await cmd.ExecuteScalarAsync();
                item.Obsmv = result == DBNull.Value ? 0 : Convert.ToDecimal(result);
            }

            if (item.Obsmv != 0 && item.EmpCount != 0)
            {
                item.Shtrg = (item.EmpCount * 8 * 60) / item.Obsmv;
            }
            else
            {
                item.Shtrg = 0;
            }
        }
    }

    public class BundleValidationResult
    {
        public bool Exists { get; set; }
        public bool AlreadyInducted { get; set; }
        public string ErrorMessage { get; set; }
        public long ExistingCmtId { get; set; }
        public string ExistingFloorId { get; set; }
        public string ExistingLineId { get; set; }
        public string ExistingUsrnam { get; set; }
        public DateTime ExistingCpudt { get; set; }
        public TimeSpan ExistingCputm { get; set; }
        public string ExistingStatus { get; set; }
        public string RngId { get; set; }                  // RNGID of the bundle
        public bool CutPaperScannedAnyLine { get; set; }   // true if ANY cut-paper scan exists
        public bool CutPaperScannedOnLine { get; set; }    // true if scan exists for the requested line
        public string CutPaperErrorMessage { get; set; }
    }

    public class RangeValidationResult
    {
        public List<long> BundleIds { get; set; } = new();
        public bool AlreadyInducted { get; set; }
        public string ErrorMessage { get; set; }
    }
}