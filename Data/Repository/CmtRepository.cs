// Repositories/CmtRepository.cs
using Dapper;
using CMT_Offline_Testing.Models.DTOs;
using CMT_Offline_Testing.Models.Entities;
using CMT_Offline_Testing.Repository.Interfaces;
using System.Globalization;

// ADD THIS LINE
using System.Data;

namespace CMT_Offline_Testing.Repository
{
    public class CmtRepository : ICmtRepository
    {
        private readonly IDbConnection _dbConnection;

        public CmtRepository(IDbConnection dbConnection)
        {
            _dbConnection = dbConnection;
        }


       

        public async Task<BundleInfoDto> GetBundleInfoAsync(string bndId)
        {
            var sql = @"
        SELECT 
            A.CMTID as CmtId,
            A.BNDID as BndId,
            A.FLOOR_ID as FloorId,
            B.FLOOR_NAME as FloorName,
            B.WERKS as Werks,
            A.LINE_ID as LineId,
            C.LINE_NAME as LineName,
            D.CJCNO as CjcNo,
            D.SOSIZE as SoSize,
            (D.TPCS - D.REJPCS) as Tpcs,
            E.PMATN as Pmatn,
            M.MAKTX as Maktx,
            E.VBELN as Vbeln,
            E.SOCOLID as SoColId,
            SOCOL.COLORTEXT as SoColName,
            VBKD.BSTKD as Bstkd,
            VBKD.IHREZ_E as IhrezE,
            KNA1.NAME1 as Name1,
            KNA1.NAME4 as Name4,
            A.STATUS as Status,
            A.CPUDT as InductionDateRaw,        -- Raw value from DB
            A.CPUTM as InductionTimeRaw,        -- Raw value from DB
            A.CLCPUDT as OfflineDateRaw,        -- Raw value from DB
            A.CLCPUTM as OfflineTimeRaw,        -- Raw value from DB
            A.USNAM as Usnam,
            RNG.RNGID as RngId
        FROM ZPP_CMT_TARGET A
        LEFT JOIN ZPP_FLOOR B ON B.FLOOR_ID = A.FLOOR_ID
        LEFT JOIN ZPP_VS_LINE C ON C.FLOOR_ID = A.FLOOR_ID 
            AND C.LINE_ID = A.LINE_ID 
            AND C.WERKS = B.WERKS
        INNER JOIN ZPP_CJCBUNDLES D ON D.BNDID = A.BNDID
        LEFT JOIN ZPP_CJCRANGES RNG ON RNG.RNGID = D.RNGID 
            AND RNG.ROLLNO = D.ROLLNO
        LEFT JOIN ZPP_CJCDETAILS E ON 
            CONCAT(CONCAT(CONCAT(CONCAT(E.CYY, '-'), E.CMM), '-'), E.JOBCARD) = RNG.CJCNO
            AND E.PMATNR = RNG.PMATNR
            AND E.MARSRNO = RNG.MARSRNO
            AND E.SOSIZE = D.SOSIZE
        LEFT JOIN VBAK ON VBAK.VBELN = E.VBELN
        LEFT JOIN VBKD ON VBKD.VBELN = E.VBELN AND VBKD.POSNR = '000000'
        LEFT JOIN KNA1 ON KNA1.KUNNR = VBAK.KUNNR
        LEFT JOIN ZPP_COLORLIST SOCOL ON SOCOL.COLORID = E.SOCOLID
        LEFT JOIN MAKT M ON M.MATNR = E.PMATN
        WHERE A.BNDID = :BndId";

            using var connection = _dbConnection;
            connection.Open();

            // Use dynamic to avoid Dapper's auto-mapping issues
            var row = await connection.QueryFirstOrDefaultAsync(sql, new { BndId = bndId });

            if (row == null) return null;

            return new BundleInfoDto
            {
                CmtId = Convert.ToInt64(row.CMTID),           // Safe conversion
                BndId = Convert.ToString(row.BNDID),
                FloorId = Convert.ToString(row.FLOOR_ID),
                FloorName = Convert.ToString(row.FLOOR_NAME),
                Werks = Convert.ToString(row.WERKS),
                LineId = Convert.ToString(row.LINE_ID),
                LineName = Convert.ToString(row.LINE_NAME),
                CjcNo = Convert.ToString(row.CJCNO),
                SoSize = Convert.ToString(row.SOSIZE),
                Tpcs = Convert.ToInt32(row.TPCS ?? 0),
                Pmatn = Convert.ToString(row.PMATN),
                Maktx = Convert.ToString(row.MAKTX),
                Vbeln = Convert.ToString(row.VBELN),
                SoColId = Convert.ToString(row.SOCOLID),
                SoColName = Convert.ToString(row.SOCOLNAME),
                Bstkd = Convert.ToString(row.BSTKD),
                IhrezE = Convert.ToString(row.IHREZ_E),
                Name1 = Convert.ToString(row.NAME1),
                Name4 = Convert.ToString(row.NAME4),
                Status = Convert.ToString(row.STATUS),

                // Use robust parsing that handles all SAP HANA formats
                InductionDate = ParseSapDateTime(row.INDUCTIONDATERAW),
                InductionTime = ParseSapTimeSpan(row.INDUCTIONTIMERAW),
                OfflineDate = ParseSapDateTime(row.OFFLINEDATERAW),
                OfflineTime = ParseSapTimeSpan(row.OFFLINETIMERAW),
                Usnam = Convert.ToString(row.USNAM),
                RngId = Convert.ToString(row.RNGID)
            };
        }
        // Robust parser for SAP HANA dates - handles all formats
        private DateTime? ParseSapDateTime(object value)
        {
            if (value == null || value == DBNull.Value) return null;

            var str = value.ToString()?.Trim();

            // Handle all empty/invalid cases
            if (string.IsNullOrWhiteSpace(str) ||
                str == "00000000" ||
                str == "0" ||
                str.All(c => c == '0'))
                return null;

            // Try yyyyMMdd format (SAP HANA standard)
            if (str.Length == 8 && DateTime.TryParseExact(str, "yyyyMMdd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt1))
                return dt1;

            // Try yyyy-MM-dd format (if TO_CHAR was used)
            if (DateTime.TryParseExact(str, "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt2))
                return dt2;

            // Try standard parsing as fallback
            if (DateTime.TryParse(str, out var dt3))
                return dt3;

            return null;
        }

        // Robust parser for SAP HANA times
        private TimeSpan? ParseSapTimeSpan(object value)
        {
            if (value == null || value == DBNull.Value) return null;

            var str = value.ToString()?.Trim();

            // Handle all empty/invalid cases
            if (string.IsNullOrWhiteSpace(str) ||
                str == "000000" ||
                str == "0" ||
                str.All(c => c == '0'))
                return null;

            // Try HHmmss format (SAP HANA standard)
            if (str.Length == 6 && TimeSpan.TryParseExact(str, "hhmmss",
                CultureInfo.InvariantCulture, out var ts1))
                return ts1;

            // Try HH:mm:ss format (if TO_CHAR was used)
            if (TimeSpan.TryParseExact(str, @"hh\:mm\:ss",
                CultureInfo.InvariantCulture, out var ts2))
                return ts2;

            // Try standard parsing as fallback
            if (TimeSpan.TryParse(str, out var ts3))
                return ts3;

            return null;
        }




        //public async Task<bool> UpdateOfflineStatusAsync(long cmtId, DateTime offlineDate, TimeSpan offlineTime, string userName)
        //{
        //    string offlineDateStr;
        //    string offlineTimeStr;
        //   // string cmtIdStr = cmtId.ToString("D10");
        //    try
        //    {
        //        var shortUserName = userName?.Split('@')[0] ?? "SYSTEM";

        //        // Format dates as SAP HANA strings (yyyyMMdd and HHmmss)
        //        offlineDateStr = offlineDate.ToString("yyyyMMdd");
        //        offlineTimeStr = offlineTime.ToString("hhmmss");

        //        Console.WriteLine($"Updating: CmtId={cmtId}, Date={offlineDateStr}, Time={offlineTimeStr}, User={shortUserName}");

        //        var sql = @"
        //UPDATE ZPP_CMT_TARGET 
        //SET STATUS = 'C',
        //    CLUSNAM = :UserName,
        //    CLCPUDT = :OfflineDate,
        //    CLCPUTM = :OfflineTime
        //WHERE CMTID = :CmtId";

        //        // Use DynamicParameters for explicit type control
        //        var parameters = new DynamicParameters();
        //        parameters.Add("UserName", shortUserName, DbType.String);
        //        parameters.Add("OfflineDate", DateTime.Now.ToString("yyyyMMdd"), DbType.String);
        //        parameters.Add("OfflineTime", DateTime.Now.ToString("HHmmss"), DbType.String);
        //        parameters.Add("CmtId", cmtId, DbType.Int64);

        //        var rows = await _dbConnection.ExecuteAsync(sql, parameters);
        //        Console.WriteLine($"Rows affected: {rows}");
        //        return rows > 0;
        //    }
        //    catch (Exception ex)
        //    {
        //        Console.WriteLine($"Exception: {ex.Message}");
        //        throw;
        //    } // Extract just the username part before @ symbol
        //}

        public async Task<bool> UpdateOfflineStatusAsync(long cmtId, DateTime offlineDate, TimeSpan offlineTime, string empId)
        {
            //try
            //{
            //    // CLUSNAM is a short SAP field, keep it within limit
            //    var clUsnam = (empId ?? "SYSTEM").Trim();
            //    if (clUsnam.Length > 12)
            //        clUsnam = clUsnam.Substring(0, 12);

            //    var sql = @"
            //UPDATE ZPP_CMT_TARGET 
            //SET STATUS = 'C',
            //    CLUSNAM = :UserName,
            //    CLCPUDT = :OfflineDate,
            //    CLCPUTM = :OfflineTime
            //WHERE CMTID = :CmtId";

            //    var parameters = new DynamicParameters();
            //    parameters.Add("UserName", clUsnam, DbType.String);
            //    parameters.Add("OfflineDate", offlineDate.ToString("yyyyMMdd"), DbType.String);
            //    parameters.Add("OfflineTime", offlineTime.ToString("hhmmss"), DbType.String);
            //    parameters.Add("CmtId", cmtId, DbType.Int64);

            //    var rows = await _dbConnection.ExecuteAsync(sql, parameters);
            //    return rows > 0;
            //}
            //catch (Exception ex)
            //{
            //    Console.WriteLine($"Exception: {ex.Message}");
            //    throw;
            //}

            try
            {
                // CLUSNAM is a short SAP field, keep it within limit
                var clUsnam = (empId ?? "SYSTEM").Trim();

                if (clUsnam.Length > 12)
                    clUsnam = clUsnam.Substring(0, 12);

                var sql = @"
        UPDATE ZPP_CMT_TARGET
        SET STATUS = 'C',
            CLUSNAM = :UserName,
            CLCPUDT = TO_VARCHAR(CURRENT_DATE, 'YYYYMMDD'),
            CLCPUTM = REPLACE(TO_VARCHAR(CURRENT_TIME, 'HH24MISS'), ':', '')
        WHERE CMTID = :CmtId";

                var parameters = new DynamicParameters();

                parameters.Add("UserName", clUsnam, DbType.String);
                parameters.Add("CmtId", cmtId, DbType.Int64);

                var rows = await _dbConnection.ExecuteAsync(sql, parameters);

                return rows > 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Exception: {ex.Message}");
                throw;
            }
        }
        public async Task<List<StitchingDataDto>> GetStitchingDataAsync(string bndId)
        {
            var sql = @"
                SELECT 
                    B.WERKS as Werks,
                    A.FLOOR_ID as FloorId,
                    A.LINE_ID as LineId,
                    A.BNDID as BndId,
                    RNG.RNGID as RngId,
                    D.CJCNO as CjcNo,
                    E.SOSIZE as SoSize,
                    E.BATCHID as BatchId,
                    E.VBELN as Vbeln,
                    E.SOCOLID as SoColId,
                    SOCOL.COLORTEXT as SoColName,
                    E.PMATN as Pmatn,
                    MAKT.MAKTX as Maktx,
                    VBKD.BSTKD as Bstkd,
                    VBKD.IHREZ_E as IhrezE,
                    KNA1.NAME1 as Name1,
                    KNA1.NAME4 as Name4,
                    (D.TPCS - D.REJPCS) as Tpcs,
                    B.FLOOR_NAME as FloorName,
                    C.LINE_NAME as LineName
                FROM ZPP_CMT_TARGET A
                INNER JOIN ZPP_FLOOR B ON B.FLOOR_ID = A.FLOOR_ID
                INNER JOIN ZPP_VS_LINE C ON C.FLOOR_ID = A.FLOOR_ID 
                    AND C.LINE_ID = A.LINE_ID 
                    AND C.WERKS = B.WERKS
                INNER JOIN ZPP_CJCBUNDLES D ON D.BNDID = A.BNDID
                INNER JOIN ZPP_CJCRANGES RNG ON RNG.RNGID = D.RNGID 
                    AND RNG.ROLLNO = D.ROLLNO
                LEFT JOIN ZPP_CJCDETAILS E ON 
                    CONCAT(CONCAT(CONCAT(CONCAT(E.CYY, '-'), E.CMM), '-'), E.JOBCARD) = RNG.CJCNO
                    AND E.PMATNR = RNG.PMATNR
                    AND E.MARSRNO = RNG.MARSRNO
                    AND E.SOSIZE = D.SOSIZE
                LEFT JOIN VBAK ON VBAK.VBELN = E.VBELN
                LEFT JOIN VBKD ON VBKD.VBELN = E.VBELN AND VBKD.POSNR = '000000'
                LEFT JOIN KNA1 ON KNA1.KUNNR = VBAK.KUNNR
                LEFT JOIN ZPP_COLORLIST SOCOL ON SOCOL.COLORID = E.SOCOLID
                LEFT JOIN MAKT ON MAKT.MATNR = E.PMATN
                WHERE A.STATUS IN ('X','C') 
                AND A.BNDID = :BndId
                ORDER BY A.FLOOR_ID, A.LINE_ID";

            return (await _dbConnection.QueryAsync<StitchingDataDto>(sql, new { BndId = bndId })).ToList();
        }

        public async Task SaveStitchingConfirmationAsync(StitchingConfirmation confirmation)
        {
            confirmation.CpuDt.ToString("yyyymmdd");
            var sql = @"
                INSERT INTO ZPP_STCHCONF (
                    VBELN, POSNR, BNDID, RNGID, IHREZ_E, BSTKD, KUNNR,
                    SOCOLID, SOCOLNAME, SIZEID, MATNR, MTART, MATKL, AUFNR,
                    CJCNO, TPCS, USNAM, CPUDT, CPUTM
                ) VALUES (
                    :Vbeln, :Posnr, :BndId, :RngId, :IhrezE, :Bstkd, :Kunnr,
                    :SoColId, :SoColName, :SizeId, :Matnr, :Mtart, :Matkl, :Aufnr,
                    :CjcNo, :Tpcs, :Usnam, :CpuDt, :CpuTm
                )";

            await _dbConnection.ExecuteAsync(sql, confirmation);
        }

        public async Task<List<SalesOrderDto>> GetSalesOrdersAsync(string ihrezE, string bstkd, string vbeln, string soColId, string soSize)
        {
            var sql = @"
                SELECT 
                    VBAK.KUNNR as Kunnr,
                    VBKD.VBELN as Vbeln,
                    VBAP.POSNR as Posnr,
                    VBAP.MATNR as SoMatnr,
                    MAKT.MAKTX as SoMaktx
                FROM VBAK
                INNER JOIN VBKD ON VBKD.VBELN = VBAK.VBELN AND VBKD.POSNR = '000000'
                INNER JOIN KNA1 ON KNA1.KUNNR = VBAK.KUNNR
                INNER JOIN VBAP ON VBAP.VBELN = VBAK.VBELN
                INNER JOIN MAKT ON MAKT.MATNR = VBAP.MATNR
                LEFT JOIN ZPP_COLORLIST COMLIST ON COMLIST.COLORID = VBAP.WRF_CHARSTC1
                WHERE VBAK.VKORG = 'LKPL'
                AND VBAP.PSTYV = 'TAN'
                AND VBKD.IHREZ_E = :IhrezE
                AND VBKD.BSTKD = :Bstkd
                AND VBKD.VBELN = :Vbeln
                AND VBAP.WRF_CHARSTC1 = :SoColId
                AND VBAP.WRF_CHARSTC2 = :SoSize
                ORDER BY VBAK.KUNNR, VBKD.VBELN, VBAP.POSNR";

            return (await _dbConnection.QueryAsync<SalesOrderDto>(sql,
                new { IhrezE = ihrezE, Bstkd = bstkd, Vbeln = vbeln, SoColId = soColId, SoSize = soSize })).ToList();
        }

        public async Task<List<MprDetailDto>> GetMprDetailsAsync(string vbeln, string posnr, string soMatnr)
        {
            var sql = @"
                SELECT 
                    D.VBELN,
                    D.POSNR,
                    D.SOMATNR,
                    D.PMATNR,
                    D.PMTART,
                    D.MATNR,
                    D.MTART,
                    D.MATKL,
                   CAST(D.GRREQ AS NVARCHAR) as GrreqRaw,
                    MARA.PRDHA as Prdha,
                    MARA.EXTWG as Extwg,
                    MARA.FSH_MG_AT1 as FshMgAt1,
                    MARA.FSH_MG_AT2 as FshMgAt2,
                    MARA.FSH_MG_AT3 as FshMgAt3,
                    MAKT.MAKTX as Maktx,
                    T134T.MTBEZ as Mtbez,
                    T023T.WGBEZ as Wgbez
                FROM ZPP_MPRDETAIL D
                INNER JOIN ZPP_MPRHEADER H ON H.MPRID = D.MPRID 
                    AND H.VBELN = D.VBELN 
                    AND H.CANCEL <> 'X'
                INNER JOIN MAKT ON MAKT.MATNR = D.MATNR
                INNER JOIN MARA ON MARA.MATNR = D.MATNR
                INNER JOIN T023T ON T023T.MATKL = MARA.MATKL AND T023T.SPRAS = 'E'
                INNER JOIN T134T ON T134T.MTART = MARA.MTART AND T134T.SPRAS = 'E'
                WHERE D.VBELN = :Vbeln
                AND D.POSNR = :Posnr
                AND D.SOMATNR = :SoMatnr
                AND D.MTART = 'ZSTF'
                ORDER BY D.MATNR";

            return (await _dbConnection.QueryAsync<MprDetailDto>(sql,
                new { Vbeln = vbeln, Posnr = posnr, SoMatnr = soMatnr })).ToList();
        }

        public async Task<List<string>> GetProductionOrdersAsync(string vbeln, string posnr, string matnr)
        {
            var sql = @"
                SELECT DISTINCT AUFNR
                FROM AFPO
                WHERE KDAUF = :Vbeln
                AND KDPOS = :Posnr
                AND MATNR = :Matnr
                AND DWERK = '1400'";

            return (await _dbConnection.QueryAsync<string>(sql,
                new { Vbeln = vbeln, Posnr = posnr, Matnr = matnr })).ToList();
        }

        //public async Task<CmtTarget> GetByBundleIdAsync(string bndId)
        //{
        //    var sql = "SELECT * FROM ZPP_CMT_TARGET WHERE BNDID = :BndId";
        //    return await _dbConnection.QueryFirstOrDefaultAsync<CmtTarget>(sql, new { BndId = bndId });
        //}
        public async Task<CmtTarget> GetByBundleIdAsync(string bndId)
        {
            var sql = "SELECT * FROM ZPP_CMT_TARGET WHERE BNDID = :BndId";

            using var connection = _dbConnection;
            connection.Open();

            var row = await connection.QueryFirstOrDefaultAsync(sql, new { BndId = bndId });

            if (row == null) return null;

            return new CmtTarget
            {
                CmtId = Convert.ToInt64(row.CMTID),
                BndId = Convert.ToString(row.BNDID),
                FloorId = Convert.ToString(row.FLOOR_ID),
                LineId = Convert.ToString(row.LINE_ID),
                Status = Convert.ToString(row.STATUS),
                Usnam = Convert.ToString(row.USNAM),

                // Parse SAP dates
                CpuDt = ParseSapDate(row.CPUDT) ?? DateTime.MinValue,  // Handle non-nullable
                CpuTm = ParseSapTime(row.CPUTM) ?? TimeSpan.Zero,     // Handle non-nullable

                ClUsnam = Convert.ToString(row.CLUSNAM),
                ClCpuDt = ParseSapDate(row.CLCPUDT),   // Nullable
                ClCpuTm = ParseSapTime(row.CLCPUTM)    // Nullable
            };
        }

        private DateTime? ParseSapDate(object value)
        {
            if (value == null || value == DBNull.Value) return null;
            var str = value.ToString()?.Trim();
            if (string.IsNullOrWhiteSpace(str) || str == "00000000" || str == "0") return null;
            if (str.Length == 8 && DateTime.TryParseExact(str, "yyyyMMdd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
                return dt;
            if (DateTime.TryParse(str, out var dt2)) return dt2;
            return null;
        }

        private TimeSpan? ParseSapTime(object value)
        {
            if (value == null || value == DBNull.Value) return null;
            var str = value.ToString()?.Trim();
            if (string.IsNullOrWhiteSpace(str) || str == "000000" || str == "0") return null;
            if (str.Length == 6 && TimeSpan.TryParseExact(str, "hhmmss",
                CultureInfo.InvariantCulture, out var ts)) return ts;
            if (TimeSpan.TryParse(str, out var ts2)) return ts2;
            return null;
        }
        public async Task<CmtTarget> GetByCmtIdAsync(long cmtId)
        {
            var sql = "SELECT * FROM ZPP_CMT_TARGET WHERE CMTID = :CmtId";
            return await _dbConnection.QueryFirstOrDefaultAsync<CmtTarget>(sql, new { CmtId = cmtId });
        }

        public async Task<CjcBundle> GetBundleAsync(string bndId)
        {
            var sql = "SELECT * FROM ZPP_CJCBUNDLES WHERE BNDID = :BndId";
            return await _dbConnection.QueryFirstOrDefaultAsync<CjcBundle>(sql, new { BndId = bndId });
        }

        public async Task<CjcDetail> GetBundleDetailsAsync(string cjcNo)
        {
            var sql = @"
                SELECT * FROM ZPP_CJCDETAILS 
                WHERE CONCAT(CONCAT(CONCAT(CYY, '-'), CMM), '-'), JOBCARD) = :CjcNo";
            return await _dbConnection.QueryFirstOrDefaultAsync<CjcDetail>(sql, new { CjcNo = cjcNo });
        }
    }
}