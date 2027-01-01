using CMT_Offline_Testing.Models.DTOs;
using CMT_Offline_Testing.Models.Entities;
using Dapper;
using System.Data;
using Virtual_Sweing_Unit_Web_Based.Data.Repository.Interfaces;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using Virtual_Sweing_Unit_Web_Based.Helpers;

namespace Virtual_Sweing_Unit_Web_Based.Data.Repository
{
    public class CmtRepository(IApplicationDbContext db, IClientInfoProvider client) : ICmtRepository
    {
        private readonly IApplicationDbContext _db = db;
        private readonly IClientInfoProvider _client = client;

        // INDUCTION_DTL2 column names. Verify against your table.
        private const string InlineUserColumn = "INLINE_USER";
        private const string OfflineUserColumn = "OFLINE_USER";
        private const string OfflineIpColumn = "OFFLINE_IP";

        private const int EmpIdMaxLength = 12;

        private sealed class BundleRow
        {
            public string? BndId { get; set; }
            public string? InductionNo { get; set; }
            public string? RngId { get; set; }
            public string? CjcNo { get; set; }
            public string? SoSize { get; set; }
            public decimal? Pcs { get; set; }
            public string? FloorId { get; set; }
            public string? FloorName { get; set; }
            public string? Werks { get; set; }
            public string? LineId { get; set; }
            public string? LineName { get; set; }
            public string? Status { get; set; }
            public string? ScanBy { get; set; }
            public string? OfflineBy { get; set; }
            public DateTime? InlineDated { get; set; }
            public DateTime? OfflineDated { get; set; }
            public string? WorkOrder { get; set; }
            public string? ErpNo { get; set; }
            public string? CustomerName { get; set; }
            public string? PoNo { get; set; }
            public string? StyleCode { get; set; }
            public string? StyleName { get; set; }
            public string? FabricColor { get; set; }
        }

        private const string BundleSelect = @"
            SELECT
                   TO_CHAR(DD.CHILD_BARCODE)          AS BndId,
                   TO_CHAR(DD.INDUCTION_NO)           AS InductionNo,
                   TO_CHAR(DI.CUT_NO)                 AS RngId,
                   TO_CHAR(LM.TRNO)                   AS CjcNo,
                   CRM_VALIDATIONS.sizeid(DD.SIZEID)  AS SoSize,
                   DD.GQUANTITY                       AS Pcs,
                   VL.FLOOR_ID                        AS FloorId,
                   VL.FLOOR_ID                        AS FloorName,
                   VL.WERKS                           AS Werks,
                   TO_CHAR(DI.LINE_CODE)              AS LineId,
                   VL.LINE_NAME                       AS LineName,
                   DD.STATUS                          AS Status,
                   DD." + InlineUserColumn + @"       AS ScanBy,
                   DD." + OfflineUserColumn + @"      AS OfflineBy,
                   DD.ST_INLINE_DATED                 AS InlineDated,
                   DD.ST_OFFLINE_DATED                AS OfflineDated,
                   TO_CHAR(LM.WO)                     AS WorkOrder,
                   TO_CHAR(WM.ERP#)                   AS ErpNo,
                   CRM_VALIDATIONS.customerid(WM.CUSTOMERID) AS CustomerName,
                   TO_CHAR(LM.CUSTPO)                 AS PoNo,
                   TO_CHAR(LM.STYLECODE)              AS StyleCode,
                   S.NAME                             AS StyleName,
                   CRM_VALIDATIONS.colorid(LM.COLOUR) AS FabricColor
              FROM INDUCTION_DTL2 DD
              JOIN INDUCTION_MST M
                ON M.INDUCTION_NO = DD.INDUCTION_NO
               AND M.LOCKED_FLAG  = 'Y'
              JOIN INDUCTION_DTL1 DI
                ON DI.INDUCTION_NO    = DD.INDUCTION_NO
               AND DI.INDUCTION_ROWID = DD.INDUCTION_ROWID
              LEFT JOIN ZPP_VS_LINE VL
                ON VL.LINE_ID = DI.LINE_CODE
               AND VL.WERKS   = '" + SapHanaDataAccess.Werks + @"'
              LEFT JOIN CUT_BUNDLE_MST BM
                ON BM.CUT_NO = DD.CUT_NO
              LEFT JOIN LOT_PLAN_MST LM
                ON LM.TRNO = BM.MARKER_NO
              LEFT JOIN WOMST WM
                ON WM.WO# = LM.WO
              LEFT JOIN STYLES S
                ON S.STYLECODE = LM.STYLECODE
             WHERE DD.CHILD_BARCODE = :bndId
             FETCH FIRST 1 ROWS ONLY";

        private async Task<BundleRow?> GetRowAsync(string bndId)
        {
            // CHILD_BARCODE is NUMBER, so reject other input to avoid ORA-01722
            if (string.IsNullOrWhiteSpace(bndId) || !decimal.TryParse(bndId.Trim(), out _))
                return null;

            return await _db.QueryFirstOrDefaultAsync<BundleRow>(
                BundleSelect, new { bndId = bndId.Trim() });
        }

        // ------------------------------------------------------------------
        // BUNDLE INFO (used by the offline screen after a scan)
        // ------------------------------------------------------------------
        public async Task<BundleInfoDto?> GetBundleInfoAsync(string bndId)
        {
            var r = await GetRowAsync(bndId);
            if (r is null) return null;

            return new BundleInfoDto
            {
                CmtId = long.TryParse(r.BndId, out var id) ? id : 0,
                BndId = r.BndId,
                RngId = r.RngId,
                CjcNo = r.CjcNo,
                SoSize = r.SoSize,
                Tpcs = (int)(r.Pcs ?? 0),

                Werks = r.Werks,
                FloorId = r.FloorId,
                FloorName = r.FloorName,
                LineId = r.LineId,
                LineName = r.LineName,

                WorkOrder = r.WorkOrder,
                ErpNo = r.ErpNo,
                PoNo = r.PoNo,
                CustomerName = r.CustomerName,
                StyleCode = r.StyleCode,
                StyleName = r.StyleName,
                FabricColor = r.FabricColor,

                Status = r.Status,
                Usnam = r.ScanBy,

                InductionDate = r.InlineDated?.Date,
                InductionTime = r.InlineDated?.TimeOfDay,
                OfflineDate = r.OfflineDated?.Date,
                OfflineTime = r.OfflineDated?.TimeOfDay
            };
        }
        public async Task<decimal> GetTotalSamByLineAsync(string lineId)
        {
            var sql = @"
        SELECT COALESCE(SUM(X.OP_SAM), 0)
        FROM
        (
            SELECT DISTINCT
                M.MODEL_MASTER_ID,
                M.MODEL_CODE,
                M.MODEL_NAME,
                MA.flow,
                MO.OP_M_ID,
                MO.OP_SAM
            FROM ZPP_VS_MODEL M
            INNER JOIN ZPP_VS_MODEL_ASG MA
                ON MA.MODLE_MASTER_ID = M.MODEL_MASTER_ID
               AND MA.IS_ACTIVE = '1'
            INNER JOIN ZPP_VS_MODL_OP_N MO
                ON MO.MDL_MASTER_ID = M.MODEL_MASTER_ID
            WHERE MA.flow = :LineId
        ) X";

            return await _db.QueryFirstOrDefaultAsync<decimal>(sql,new { LineId = lineId }
        );
        }
        // ------------------------------------------------------------------
        // OFFLINE: status 'C' + date/time, user and IP.
        // offlineDate/offlineTime are ignored: the database clock is used.
        // Returns false if the bundle was never inline, is already
        // offline/deleted, or its induction is not locked.
        // ------------------------------------------------------------------
        public async Task<bool> UpdateOfflineStatusAsync(
            long cmtId, DateTime offlineDate, TimeSpan offlineTime, string empId)
        {
            var offlineUser = empId?.Trim();
            if (string.IsNullOrEmpty(offlineUser) || offlineUser.Length > EmpIdMaxLength)
                throw new ArgumentException("A valid employee ID is required.", nameof(empId));

            var offlineIp = _client.GetIpAddress();

            const string sql = @"
                UPDATE INDUCTION_DTL2 DD
                   SET DD.STATUS           = 'C',
                       DD.ST_OFFLINE_DATED = SYSDATE,
                       DD." + OfflineUserColumn + @" = :offlineUser,
                       DD." + OfflineIpColumn + @" = :offlineIp
                 WHERE DD.CHILD_BARCODE = :bndId
                   AND DD.ST_INLINE_DATED IS NOT NULL
                   AND DD.ST_OFFLINE_DATED IS NULL
                   AND NVL(DD.STATUS, '-') NOT IN ('X', 'C')
                   AND EXISTS (
                       SELECT 1
                         FROM INDUCTION_MST M
                        WHERE M.INDUCTION_NO = DD.INDUCTION_NO
                          AND M.LOCKED_FLAG  = 'Y')";

            var rows = await _db.ExecuteAsync(
                sql, new { offlineUser, offlineIp, bndId = cmtId });
            return rows > 0;
        }

        // ------------------------------------------------------------------
        // Entity lookups
        // ------------------------------------------------------------------
        public async Task<CmtTarget?> GetByBundleIdAsync(string bndId)
        {
            var r = await GetRowAsync(bndId);
            if (r is null) return null;

            return new CmtTarget
            {
                CmtId = long.TryParse(r.BndId, out var id) ? id : 0,
                BndId = r.BndId,
                FloorId = r.FloorId,
                LineId = r.LineId,
                Status = r.Status,
                Usnam = r.ScanBy,

                CpuDt = r.InlineDated?.Date ?? DateTime.MinValue,
                CpuTm = r.InlineDated?.TimeOfDay ?? TimeSpan.Zero,

                ClUsnam = r.OfflineBy,
                ClCpuDt = r.OfflineDated?.Date,
                ClCpuTm = r.OfflineDated?.TimeOfDay
            };
        }
        public async Task<bool> UpdateOfflineStatusAsync(long cmtId, string empId)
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

                var rows = await _db.ExecuteAsync(
       sql, parameters);



                return rows > 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Exception: {ex.Message}");
                throw;
            }
        }
        public Task<CmtTarget?> GetByCmtIdAsync(long cmtId)
            => GetByBundleIdAsync(cmtId.ToString());
    }
}