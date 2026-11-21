
using Dapper;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Virtual_Sweing_Unit_Web_Based.Data.Repositories;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Model;
using Virtual_Sweing_Unit_Web_Based.Models.Entities;

namespace Virtual_Sweing_Unit_Web_Based.Repositories
{
    public class ModelRepository : IModelRepository
    {
        private readonly SapHanaConnectionFactory _connectionFactory;
        private readonly ILogger<ModelRepository> _logger;

        public ModelRepository(SapHanaConnectionFactory connectionFactory, ILogger<ModelRepository> logger)
        {
            _connectionFactory = connectionFactory;
            _logger = logger;
        }

        // Helper: safe date formatting
        private static string FormatDateForHana(DateTime? date) =>
            (date ?? DateTime.Now).ToString("yyyyMMdd");

        // Helper: split a possibly comma-separated lineId string into a clean list
        private const int AvailableLookbackDays = 7;

        // CPUDT is a decimal YYYYMMDDHHMMSS. Window = (date - 7 days) 00:00:00 .. date 23:59:59
        private static (decimal From, decimal To) GetAvailableWindow(string date)
        {
            var d = DateTime.ParseExact(date, "yyyyMMdd", CultureInfo.InvariantCulture);
            var from = decimal.Parse(d.AddDays(-AvailableLookbackDays).ToString("yyyyMMdd") + "000000");
            var to = decimal.Parse(d.ToString("yyyyMMdd") + "235959");
            return (from, to);
        }
        private static List<string> SplitLineIds(string lineId) =>
            lineId.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();


        public async Task<List<InductionInlineRaw>> GetInductionInlineAsync(
            string date, string werks = null, string floorId = null, string lineId = null)
        {
            var conditions = new List<string>
            {
                @"A.""STATUS"" = 'O'",
                @"A.""CLCPUDT"" = '00000000'",
                @"A.""CLCPUTM"" = '000000'",
                @"A.""CPUDT"" = :date"
            };
            var parameters = new DynamicParameters();
            parameters.Add("date", date);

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
            if (!string.IsNullOrEmpty(lineId))
            {
                var ids = SplitLineIds(lineId);
                if (ids.Count == 1)
                {
                    conditions.Add(@"A.""LINE_ID"" = :lineId");
                    parameters.Add("lineId", ids[0]);
                }
                else if (ids.Count > 1)
                {
                    conditions.Add(@"A.""LINE_ID"" IN :lineIds");
                    parameters.Add("lineIds", ids);
                }
            }

            var whereClause = string.Join(" AND ", conditions);

            var sql = $@"
        SELECT
            C.""LINE_ID"" AS LineId,
            SUM(D.""TPCS"") AS Pieces
        FROM saphanadb.""ZPP_CMT_TARGET"" A
        INNER JOIN saphanadb.""ZPP_CJCBUNDLES"" D
            ON D.""BNDID"" = A.""BNDID""
        INNER JOIN saphanadb.""ZPP_VS_LINE"" C
            ON C.""LINE_ID"" = A.""LINE_ID""
           AND C.""FLOOR_ID"" = A.""FLOOR_ID""
        WHERE {whereClause}
        GROUP BY C.""LINE_ID""";

            return (await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryAsync<InductionInlineRaw>(sql, parameters))).ToList();
        }


        //public async Task<List<AvailableInductionRaw>> GetAvailableInductionAsync(
        //    string date, string werks = null, string floorId = null, string lineId = null)
        //{
        //    // CPUDT is a decimal yyyyMMddHHmmss timestamp
        //    var conditions = new List<string>
        //    {
        //        @"CP.""CPUDT"" >= :dateFrom",
        //        @"CP.""CPUDT"" <= :dateTo"
        //    };
        //    var parameters = new DynamicParameters();
        //    parameters.Add("dateFrom", decimal.Parse(date + "000000"));
        //    parameters.Add("dateTo", decimal.Parse(date + "235959"));

        //    if (!string.IsNullOrEmpty(werks))
        //    {
        //        conditions.Add(@"L.""WERKS"" = :werks");
        //        parameters.Add("werks", werks);
        //    }
        //    if (!string.IsNullOrEmpty(floorId))
        //    {
        //        conditions.Add(@"L.""FLOOR_ID"" = :floorId");
        //        parameters.Add("floorId", floorId);
        //    }
        //    if (!string.IsNullOrEmpty(lineId))
        //    {
        //        var ids = SplitLineIds(lineId);
        //        if (ids.Count == 1)
        //        {
        //            conditions.Add(@"CP.""LINE_ID"" = :lineId");
        //            parameters.Add("lineId", ids[0]);
        //        }
        //        else if (ids.Count > 1)
        //        {
        //            conditions.Add(@"CP.""LINE_ID"" IN :lineIds");
        //            parameters.Add("lineIds", ids);
        //        }
        //    }

        //    var whereClause = string.Join(" AND ", conditions);

        //    var sql = $@"
        //SELECT
        //    CP.""LINE_ID"" AS LineId,
        //    COUNT(DISTINCT CP.""RNGID"") AS CutPapers,
        //    SUM(COALESCE(B.""TPCS"", 0) - COALESCE(B.""REJPCS"", 0)) AS TotalPieces,
        //    SUM(CASE WHEN T.""BNDID"" IS NULL OR T.""SCANNED"" = 0
        //             THEN COALESCE(B.""TPCS"", 0) - COALESCE(B.""REJPCS"", 0)
        //             ELSE 0 END) AS AvailablePieces,
        //    SUM(CASE WHEN T.""SCANNED"" = 1
        //             THEN COALESCE(B.""TPCS"", 0) - COALESCE(B.""REJPCS"", 0)
        //             ELSE 0 END) AS ScannedPieces,
        //    SUM(CASE WHEN T.""INDUCED"" = 1 AND T.""COMPLETED"" = 0
        //             THEN COALESCE(B.""TPCS"", 0) - COALESCE(B.""REJPCS"", 0)
        //             ELSE 0 END) AS BalOfflinePieces
        //FROM saphanadb.""ZPP_VS_CUTPRCV"" CP
        //INNER JOIN saphanadb.""ZPP_VS_LINE"" L
        //    ON L.""LINE_ID"" = CP.""LINE_ID""
        //INNER JOIN saphanadb.""ZPP_CJCBUNDLES"" B
        //    ON B.""RNGID"" = CP.""RNGID""
        //LEFT JOIN (
        //    SELECT ""BNDID"",
        //           MAX(CASE WHEN COALESCE(TRIM(""CPUDT""), '') NOT IN ('', '0', '00000000')
        //                     AND COALESCE(TRIM(""CPUTM""), '') NOT IN ('', '0', '000000')
        //                    THEN 1 ELSE 0 END) AS ""INDUCED"",
        //           MAX(CASE WHEN COALESCE(TRIM(""CLCPUDT""), '') NOT IN ('', '0', '00000000')
        //                      OR COALESCE(TRIM(""CLCPUTM""), '') NOT IN ('', '0', '000000')
        //                    THEN 1 ELSE 0 END) AS ""COMPLETED"",
        //           MAX(CASE WHEN COALESCE(TRIM(""CPUDT""), '')   NOT IN ('', '0', '00000000')
        //                      OR COALESCE(TRIM(""CPUTM""), '')   NOT IN ('', '0', '000000')
        //                      OR COALESCE(TRIM(""CLCPUDT""), '') NOT IN ('', '0', '00000000')
        //                      OR COALESCE(TRIM(""CLCPUTM""), '') NOT IN ('', '0', '000000')
        //                    THEN 1 ELSE 0 END) AS ""SCANNED""
        //    FROM saphanadb.""ZPP_CMT_TARGET""
        //    WHERE ""STATUS"" <> 'X'
        //    GROUP BY ""BNDID""
        //) T ON T.""BNDID"" = B.""BNDID""
        //WHERE {whereClause}
        //GROUP BY CP.""LINE_ID""";

        //    return (await _connectionFactory.WithConnectionAsync(conn =>
        //        conn.QueryAsync<AvailableInductionRaw>(sql, parameters))).ToList();
        //}




        public async Task<List<AvailableInductionRaw>> GetAvailableInductionAsync(
            string date,
            string werks = null,
            string floorId = null,
            string lineId = null)
        {

            //var conditions = new List<string> { "1 = 1" };
            ////        {
            ////            @"CP.""CPUDT"" <= :dateTo"
            ////}
            ////        ;

            //var parameters = new DynamicParameters();
            //parameters.Add("dateTo", decimal.Parse(date + "235959"));


            var (dateFrom, dateTo) = GetAvailableWindow(date);
            var conditions = new List<string> { "1 = 1" };

            var parameters = new DynamicParameters();
            parameters.Add("dateFrom", dateFrom);
            parameters.Add("dateTo", dateTo);



            if (!string.IsNullOrEmpty(werks))
            {
                conditions.Add(@"L.""WERKS"" = :werks");
                parameters.Add("werks", werks);
            }

            if (!string.IsNullOrEmpty(floorId))
            {
                conditions.Add(@"L.""FLOOR_ID"" = :floorId");
                parameters.Add("floorId", floorId);
            }

            if (!string.IsNullOrEmpty(lineId))
            {
                var ids = SplitLineIds(lineId);

                if (ids.Count == 1)
                {
                    conditions.Add(@"CP.""LINE_ID"" = :lineId");
                    parameters.Add("lineId", ids[0]);
                }
                else if (ids.Count > 1)
                {
                    conditions.Add(@"CP.""LINE_ID"" IN :lineIds");
                    parameters.Add("lineIds", ids);
                }
            }

            var whereClause = string.Join(" AND ", conditions);

            //            var sql = $@"
            //        SELECT
            //            CP.""LINE_ID"" AS LineId,

            //            COUNT(DISTINCT CP.""RNGID"") AS CutPapers,

            //            SUM(
            //                COALESCE(B.""TPCS"", 0) -
            //                COALESCE(B.""REJPCS"", 0)
            //            ) AS TotalPieces,

            //            SUM(
            //                CASE
            //                    WHEN T.""BNDID"" IS NULL
            //                      OR T.""INDUCED"" = 0
            //                    THEN
            //                        COALESCE(B.""TPCS"", 0) -
            //                        COALESCE(B.""REJPCS"", 0)
            //                    ELSE 0
            //                END
            //            ) AS AvailablePieces,

            //            SUM(
            //                CASE
            //                    WHEN T.""SCANNED"" = 1
            //                    THEN
            //                        COALESCE(B.""TPCS"", 0) -
            //                        COALESCE(B.""REJPCS"", 0)
            //                    ELSE 0
            //                END
            //            ) AS ScannedPieces,

            //            SUM(
            //                CASE
            //                    WHEN T.""INDUCED"" = 1
            //                     AND T.""COMPLETED"" = 0
            //                    THEN
            //                        COALESCE(B.""TPCS"", 0) -
            //                        COALESCE(B.""REJPCS"", 0)
            //                    ELSE 0
            //                END
            //            ) AS BalOfflinePieces

            //        FROM (
            //    SELECT DISTINCT ""RNGID"", ""LINE_ID""
            //    FROM saphanadb.""ZPP_VS_CUTPRCV""
            //    WHERE ""CPUDT"" <= :dateTo
            //) CP

            //        INNER JOIN saphanadb.""ZPP_VS_LINE"" L
            //            ON L.""LINE_ID"" = CP.""LINE_ID""

            //        INNER JOIN saphanadb.""ZPP_CJCBUNDLES"" B
            //            ON B.""RNGID"" = CP.""RNGID""

            //        LEFT JOIN
            //        (
            //            SELECT
            //                ""BNDID"",

            //                MAX(
            //                    CASE
            //                        WHEN COALESCE(TRIM(""CPUDT""), '')
            //                                 NOT IN ('', '0', '00000000')
            //                          OR COALESCE(TRIM(""CPUTM""), '')
            //                                 NOT IN ('', '0', '000000')
            //                        THEN 1
            //                        ELSE 0
            //                    END
            //                ) AS ""INDUCED"",

            //                MAX(
            //                    CASE
            //                        WHEN COALESCE(TRIM(""CLCPUDT""), '')
            //                                 NOT IN ('', '0', '00000000')
            //                          OR COALESCE(TRIM(""CLCPUTM""), '')
            //                                 NOT IN ('', '0', '000000')
            //                        THEN 1
            //                        ELSE 0
            //                    END
            //                ) AS ""COMPLETED"",

            //                MAX(
            //                    CASE
            //                        WHEN COALESCE(TRIM(""CPUDT""), '')
            //                                 NOT IN ('', '0', '00000000')
            //                          OR COALESCE(TRIM(""CPUTM""), '')
            //                                 NOT IN ('', '0', '000000')
            //                          OR COALESCE(TRIM(""CLCPUDT""), '')
            //                                 NOT IN ('', '0', '00000000')
            //                          OR COALESCE(TRIM(""CLCPUTM""), '')
            //                                 NOT IN ('', '0', '000000')
            //                        THEN 1
            //                        ELSE 0
            //                    END
            //                ) AS ""SCANNED""

            //            FROM saphanadb.""ZPP_CMT_TARGET""
            //            WHERE ""STATUS"" <> 'X'
            //            GROUP BY ""BNDID""
            //        ) T
            //            ON T.""BNDID"" = B.""BNDID""

            //        WHERE {whereClause}

            //        GROUP BY CP.""LINE_ID""
            //        ORDER BY CP.""LINE_ID""";
            var sql = $@"
        SELECT
            CP.""LINE_ID"" AS LineId,

            COUNT(DISTINCT CP.""RNGID"") AS CutPapers,

            SUM(
                COALESCE(B.""TPCS"", 0) -
                COALESCE(B.""REJPCS"", 0)
            ) AS TotalPieces,

            SUM(
                CASE
                    WHEN T.""BNDID"" IS NULL
                      OR T.""INDUCED"" = 0
                    THEN
                        COALESCE(B.""TPCS"", 0) -
                        COALESCE(B.""REJPCS"", 0)
                    ELSE 0
                END
            ) AS AvailablePieces,

            SUM(
                CASE
                    WHEN T.""SCANNED"" = 1
                    THEN
                        COALESCE(B.""TPCS"", 0) -
                        COALESCE(B.""REJPCS"", 0)
                    ELSE 0
                END
            ) AS ScannedPieces,

            SUM(
                CASE
                    WHEN T.""INDUCED"" = 1
                     AND T.""COMPLETED"" = 0
                    THEN
                        COALESCE(B.""TPCS"", 0) -
                        COALESCE(B.""REJPCS"", 0)
                    ELSE 0
                END
            ) AS BalOfflinePieces

       FROM (
    SELECT DISTINCT ""RNGID"", ""LINE_ID""
    FROM saphanadb.""ZPP_VS_CUTPRCV""
    WHERE ""CPUDT"" >= :dateFrom
      AND ""CPUDT"" <= :dateTo
) CP

        INNER JOIN saphanadb.""ZPP_VS_LINE"" L
            ON L.""LINE_ID"" = CP.""LINE_ID""

        INNER JOIN saphanadb.""ZPP_CJCBUNDLES"" B
            ON B.""RNGID"" = CP.""RNGID""

        LEFT JOIN
        (
            SELECT
                ""BNDID"",

                MAX(
                    CASE
                        WHEN COALESCE(TRIM(""CPUDT""), '')
                                 NOT IN ('', '0', '00000000')
                          OR COALESCE(TRIM(""CPUTM""), '')
                                 NOT IN ('', '0', '000000')
                        THEN 1
                        ELSE 0
                    END
                ) AS ""INDUCED"",

                MAX(
                    CASE
                        WHEN COALESCE(TRIM(""CLCPUDT""), '')
                                 NOT IN ('', '0', '00000000')
                          OR COALESCE(TRIM(""CLCPUTM""), '')
                                 NOT IN ('', '0', '000000')
                        THEN 1
                        ELSE 0
                    END
                ) AS ""COMPLETED"",

                MAX(
                    CASE
                        WHEN COALESCE(TRIM(""CPUDT""), '')
                                 NOT IN ('', '0', '00000000')
                          OR COALESCE(TRIM(""CPUTM""), '')
                                 NOT IN ('', '0', '000000')
                          OR COALESCE(TRIM(""CLCPUDT""), '')
                                 NOT IN ('', '0', '00000000')
                          OR COALESCE(TRIM(""CLCPUTM""), '')
                                 NOT IN ('', '0', '000000')
                        THEN 1
                        ELSE 0
                    END
                ) AS ""SCANNED""

            FROM saphanadb.""ZPP_CMT_TARGET""
            WHERE ""STATUS"" <> 'X'
            GROUP BY ""BNDID""
        ) T
            ON T.""BNDID"" = B.""BNDID""

        WHERE {whereClause}

        GROUP BY CP.""LINE_ID""
        ORDER BY CP.""LINE_ID""";

            return (await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryAsync<AvailableInductionRaw>(sql, parameters)))
                .ToList();
        }


        public async Task<IEnumerable<ModelMaster>> GetAllMastersAsync()
        {
            const string sql = @"
                SELECT model_master_id as ModelMasterId, model_code as ModelCode,
                       model_name as ModelName, model_description as ModelDescription,
                       category as Category, created_date as CreatedDate,target as Target,
                       modified_date as ModifiedDate, is_active as IsActive
                FROM zpp_vs_model
                WHERE is_active = 1
                ORDER BY model_code";
            return await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryAsync<ModelMaster>(sql));
        }

        public async Task<ModelMaster?> GetMasterByIdAsync(string id)
        {
            //const string sql = @"
            //    SELECT model_master_id as ModelMasterId, model_code as ModelCode,
            //           model_name as ModelName, model_description, category as ModelDescription,
            //           created_date as CreatedDate, modified_date as ModifiedDate,target as Target ,is_active as IsActive
            //    FROM zpp_vs_model
            //    WHERE model_master_id = :id AND is_active = 1";

            const string sql = @"
    SELECT model_master_id as ModelMasterId, model_code as ModelCode,
           model_name as ModelName, model_description as ModelDescription,
           category as Category,
           created_date as CreatedDate, modified_date as ModifiedDate,
           target as Target, is_active as IsActive
    FROM zpp_vs_model
    WHERE model_master_id = :id AND is_active = 1";


            return await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryFirstOrDefaultAsync<ModelMaster>(sql, new { id }));
        }

        public async Task<ModelMaster?> GetMasterByCodeAsync(string code)
        {
            const string sql = @"
                SELECT model_master_id as ModelMasterId, model_code as ModelCode,
                       model_name as ModelName, model_description as ModelDescription,
                       category as Category, created_date as CreatedDate,
                       modified_date as ModifiedDate, target as Target,is_active as IsActive
                FROM zpp_vs_model
                WHERE UPPER(TRIM(model_code)) = UPPER(TRIM(:code)) AND is_active = 1";
            return await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryFirstOrDefaultAsync<ModelMaster>(sql, new { code }));
        }

        public async Task<ModelMaster> CreateMasterAsync(ModelMaster master)
        {
            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                using var trans = await conn.BeginTransactionAsync();
                try
                {
                    string newId = await GenerateNextIdAsync("zpp_vs_model", "model_master_id", conn);
                    var today = DateTime.Now.ToString("yyyyMMdd");

                    const string sql = @"
                        INSERT INTO zpp_vs_model
                            (model_master_id, model_code, model_name, model_description,
                             category,  target, created_date, modified_date, is_active)
                        VALUES
                            (:id, :code, :name, :description, :category, :target,:createdDate, :modifiedDate, '1')";

                    await conn.ExecuteAsync(sql, new
                    {
                        id = newId,
                        code = master.ModelCode,
                        name = master.ModelName,
                        description = (object?)master.ModelDescription ?? DBNull.Value,
                        category = (object?)master.Category ?? DBNull.Value,
                        target = (object?)master.Target ?? DBNull.Value,
                        createdDate = today,
                        modifiedDate = today
                    }, trans);

                    await trans.CommitAsync();

                    master.ModelMasterId = newId;
                    master.CreatedDate = today;
                    master.ModifiedDate = today;
                    master.IsActive = "1";
                    return master;
                }
                catch
                {
                    await trans.RollbackAsync();
                    throw;
                }
            });
        }

        //public async Task UpdateMasterAsync(ModelMaster master)
        //{
        //    const string sql = @"
        //        UPDATE zpp_vs_model
        //        SET model_name = :name,
        //            model_description = :description,
        //            category = :category,
        //            target = :target,
        //            modified_date = :modifiedDate
        //        WHERE model_master_id = :id AND is_active = 1";

        //    var rows = await _connectionFactory.WithConnectionAsync(conn =>
        //        conn.ExecuteAsync(sql, new
        //        {
        //            id = master.ModelMasterId,
        //            name = master.ModelName,
        //            description = (object?)master.ModelDescription ?? DBNull.Value,
        //            category = (object?)master.Category ?? DBNull.Value,
        //            target = (object?)master.Target ?? DBNull.Value,
        //            modifiedDate = FormatDateForHana(DateTime.Now)
        //        }));

        //    if (rows == 0) throw new KeyNotFoundException($"Master model {master.ModelMasterId} not found");
        //}

        public async Task UpdateMasterAsync(ModelMaster master)
        {
            const string sql = @"
        UPDATE zpp_vs_model
        SET model_code = :code,
            model_name = :name,
            model_description = :description,
            category = :category,
            target = :target,
            modified_date = :modifiedDate
        WHERE model_master_id = :id AND is_active = 1";

            var rows = await _connectionFactory.WithConnectionAsync(conn =>
                conn.ExecuteAsync(sql, new
                {
                    id = master.ModelMasterId,
                    code = master.ModelCode,
                    name = master.ModelName,
                    description = (object?)master.ModelDescription ?? DBNull.Value,
                    category = (object?)master.Category ?? DBNull.Value,
                    target = (object?)master.Target ?? DBNull.Value,
                    modifiedDate = FormatDateForHana(DateTime.Now)
                }));

            if (rows == 0) throw new KeyNotFoundException($"Master model {master.ModelMasterId} not found");
        }
        public async Task<bool> MasterCodeTakenByAnotherAsync(string code, string excludeId)
        {
            const string sql = @"
        SELECT COUNT(*) FROM zpp_vs_model
        WHERE UPPER(TRIM(model_code)) = UPPER(TRIM(:code))
          AND model_master_id <> :excludeId
          AND is_active = 1";
            var count = await _connectionFactory.WithConnectionAsync(conn =>
                conn.ExecuteScalarAsync<int>(sql, new { code, excludeId }));
            return count > 0;
        }

        public async Task DeleteMasterAsync(string id)
        {
            const string checkSql = @"
                SELECT COUNT(*) FROM zpp_vs_model_asg
                WHERE model_master_id = :id AND is_active = '1'";

            const string deleteSql = @"
                UPDATE zpp_vs_model
                SET is_active = '0', modified_date = :date
                WHERE model_master_id = :id AND is_active = 1";

            await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var activeAssignments = await conn.ExecuteScalarAsync<int>(checkSql, new { id });
                if (activeAssignments > 0)
                    throw new InvalidOperationException("Cannot delete model with active line assignments.");

                var rows = await conn.ExecuteAsync(deleteSql, new
                {
                    id,
                    date = FormatDateForHana(DateTime.Now)
                });

                if (rows == 0) throw new KeyNotFoundException($"Master model {id} not found");
            });
        }


        public async Task<IEnumerable<LineModelAssignment>> GetAllLineAssignmentsAsync()
        {
            const string sql = @"
        SELECT a.assignment_id   AS AssignmentId,
               a.model_master_id AS ModelMasterId,
               a.line_id         AS LineId,
               l.line_name       AS LineName,
               m.model_code      AS ModelCode,
               m.model_name      AS ModelName,
               CAST(a.start_date    AS BIGINT) AS StartDate,
               CAST(a.end_date      AS BIGINT) AS EndDate,
               a.is_active       AS IsActive,
               a.end_reason      AS EndReason,
               CAST(a.created_date  AS BIGINT) AS CreatedDate,
               CAST(a.modified_date AS BIGINT) AS ModifiedDate
        FROM zpp_vs_model_asg a
        JOIN ZPP_VS_LINE  l ON l.line_id = a.line_id
        JOIN zpp_vs_model m ON m.model_master_id = a.model_master_id
        ORDER BY a.created_date DESC";

            return await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryAsync<LineModelAssignment>(sql));
        }

        public async Task<LineModelAssignment?> GetActiveAssignmentForLineAsync(string lineId)
        {
            const string sql = @"
        SELECT a.assignment_id   AS AssignmentId,
               a.model_master_id AS ModelMasterId,
               a.line_id         AS LineId,
               l.line_name       AS LineName,
               m.model_code      AS ModelCode,
               m.model_name      AS ModelName,
               CAST(a.start_date    AS BIGINT) AS StartDate,
               CAST(a.end_date      AS BIGINT) AS EndDate,
               a.is_active       AS IsActive,
               a.end_reason      AS EndReason,
               CAST(a.created_date  AS BIGINT) AS CreatedDate,
               CAST(a.modified_date AS BIGINT) AS ModifiedDate
        FROM zpp_vs_model_asg a
        JOIN ZPP_VS_LINE  l ON l.line_id = a.line_id
        JOIN zpp_vs_model m ON m.model_master_id = a.model_master_id
        WHERE a.line_id   = :lineId
          AND a.is_active = '1'
        LIMIT 1";

            return await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryFirstOrDefaultAsync<LineModelAssignment>(sql, new { lineId }));
        }

        public async Task<LineModelAssignment?> GetAssignmentByIdAsync(string assignmentId)
        {
            const string sql = @"
                SELECT a.assignment_id   AS AssignmentId,
                       a.model_master_id AS ModelMasterId,
                       a.line_id         AS LineId,
                       l.line_name       AS LineName,
                       m.model_code      AS ModelCode,
                       m.model_name      AS ModelName,
                       CAST(a.start_date    AS BIGINT) AS StartDate,
                       CAST(a.end_date      AS BIGINT) AS EndDate,
                       a.is_active       AS IsActive,
                       a.end_reason      AS EndReason,
                       CAST(a.created_date  AS BIGINT) AS CreatedDate,
                       CAST(a.modified_date AS BIGINT) AS ModifiedDate
                FROM zpp_vs_model_asg a
                JOIN ZPP_VS_LINE  l ON l.line_id = a.line_id
                JOIN zpp_vs_model m ON m.model_master_id = a.model_master_id
                WHERE a.assignment_id = :assignmentId";

            return await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryFirstOrDefaultAsync<LineModelAssignment>(sql, new { assignmentId }));
        }

        public async Task<IEnumerable<string>> GetDistinctWerksAsync()
        {
            const string sql = "SELECT DISTINCT werks FROM ZPP_VS_LINE ORDER BY werks";
            return await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryAsync<string>(sql));
        }

        public async Task<IEnumerable<string>> GetDistinctFloorIdsAsync()
        {
            const string sql = "SELECT DISTINCT floor_id FROM ZPP_VS_LINE ORDER BY floor_id";
            return await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryAsync<string>(sql));
        }

        //public async Task<LineModelAssignment> CreateAssignmentAsync(LineModelAssignment assignment)
        //{
        //    return await _connectionFactory.WithConnectionAsync(async conn =>
        //    {
        //        using var trans = await conn.BeginTransactionAsync();
        //        try
        //        {
        //            string newId = await GenerateNextIdAsync("zpp_vs_model_asg", "assignment_id", conn);
        //            decimal today = decimal.Parse(DateTime.Now.ToString("yyyyMMdd"));
        //            decimal now = decimal.Parse(DateTime.Now.ToString("yyyyMMddHHmmss"));

        //            const string sql = @"
        //                INSERT INTO zpp_vs_model_asg
        //                    (assignment_id, model_master_id, line_id, start_date, is_active, created_date, modified_date)
        //                VALUES
        //                    (:id, :modelId, :lineId, :startDate, '1', :createdDate, :modifiedDate)";

        //            await conn.ExecuteAsync(sql, new
        //            {
        //                id = newId,
        //                modelId = assignment.ModelMasterId,
        //                lineId = assignment.LineId,
        //                startDate = today,
        //                createdDate = now,
        //                modifiedDate = now
        //            }, trans);

        //            await trans.CommitAsync();

        //            assignment.AssignmentId = newId;
        //            assignment.IsActive = "1";
        //            assignment.StartDate = today;
        //            assignment.CreatedDate = now;
        //            assignment.ModifiedDate = now;
        //            return assignment;
        //        }
        //        catch
        //        {
        //            await trans.RollbackAsync();
        //            throw;
        //        }
        //    });
        //}
        public async Task<LineModelAssignment> CreateAssignmentAsync(LineModelAssignment assignment)
        {
            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                using var trans = await conn.BeginTransactionAsync();
                try
                {
                    // Guard: same model already active on the same line
                    const string dupSql = @"
                SELECT COUNT(*) FROM zpp_vs_model_asg
                WHERE model_master_id = :modelId AND line_id = :lineId AND is_active = '1'";
                    var dup = await conn.ExecuteScalarAsync<int>(
                        dupSql, new { modelId = assignment.ModelMasterId, lineId = assignment.LineId }, trans);
                    if (dup > 0)
                        throw new InvalidOperationException("This model is already actively assigned to this line.");

                    string newId = await GenerateNextIdAsync("zpp_vs_model_asg", "assignment_id", conn, trans);
                    decimal today = decimal.Parse(DateTime.Now.ToString("yyyyMMdd"));
                    decimal now = decimal.Parse(DateTime.Now.ToString("yyyyMMddHHmmss"));

                    const string sql = @"
                INSERT INTO zpp_vs_model_asg
                    (assignment_id, model_master_id, line_id, start_date, is_active, created_date, modified_date)
                VALUES
                    (:id, :modelId, :lineId, :startDate, '1', :createdDate, :modifiedDate)";

                    await conn.ExecuteAsync(sql, new
                    {
                        id = newId,
                        modelId = assignment.ModelMasterId,
                        lineId = assignment.LineId,
                        startDate = today,
                        createdDate = now,
                        modifiedDate = now
                    }, trans);

                    await trans.CommitAsync();

                    assignment.AssignmentId = newId;
                    assignment.IsActive = "1";
                    assignment.StartDate = today;
                    assignment.CreatedDate = now;
                    assignment.ModifiedDate = now;
                    return assignment;
                }
                catch
                {
                    await trans.RollbackAsync();
                    throw;
                }
            });
        }
        //public async Task EndAssignmentAsync(string assignmentId, string reason = null)
        //{
        //    decimal today = decimal.Parse(DateTime.Now.ToString("yyyyMMdd"));
        //    decimal now = decimal.Parse(DateTime.Now.ToString("yyyyMMddHHmmss"));

        //    const string sql = @"
        //        UPDATE zpp_vs_model_asg
        //        SET is_active = '0',
        //            end_date = :endDate,
        //            end_reason = :reason,
        //            modified_date = :modifiedDate
        //        WHERE assignment_id = :id AND is_active = '1'";

        //    var rows = await _connectionFactory.WithConnectionAsync(conn =>
        //        conn.ExecuteAsync(sql, new
        //        {
        //            id = assignmentId,
        //            endDate = today,
        //            reason = reason != null ? (object)reason : DBNull.Value,
        //            modifiedDate = now
        //        }));

        //    if (rows == 0)
        //        throw new KeyNotFoundException($"Active assignment {assignmentId} not found");
        //}
        public async Task EndAssignmentAsync(string assignmentId, string reason = null)
        {
            var nowDt = DateTime.Now;
            decimal today = decimal.Parse(nowDt.ToString("yyyyMMdd"));
            decimal now = decimal.Parse(nowDt.ToString("yyyyMMddHHmmss"));
            long endStamp = long.Parse(nowDt.ToString("yyyyMMddHHmmss"));

            const string asgSql = @"
        UPDATE zpp_vs_model_asg
        SET is_active = '0',
            end_date = :endDate,
            end_reason = :reason,
            modified_date = :modifiedDate
        WHERE assignment_id = :id AND is_active = '1'";

            const string machSql = @"
        UPDATE zpp_vs_mdlopmach
        SET end_date = :endStamp
        WHERE asg_id = :id AND COALESCE(end_date, 0) = 0";

            await _connectionFactory.WithConnectionAsync(async conn =>
            {
                using var trans = await conn.BeginTransactionAsync();
                try
                {
                    var rows = await conn.ExecuteAsync(asgSql, new
                    {
                        id = assignmentId,
                        endDate = today,
                        reason = reason != null ? (object)reason : DBNull.Value,
                        modifiedDate = now
                    }, trans);

                    if (rows == 0)
                        throw new KeyNotFoundException($"Active assignment {assignmentId} not found");

                    var closed = await conn.ExecuteAsync(machSql, new { id = assignmentId, endStamp }, trans);

                    await trans.CommitAsync();
                    _logger.LogInformation("Ended assignment {Id}; closed {Count} machine mapping(s)", assignmentId, closed);
                }
                catch
                {
                    await trans.RollbackAsync();
                    throw;
                }
            });
        }
        public async Task<bool> MasterExistsAsync(string id)
        {
            const string sql = "SELECT COUNT(*) FROM zpp_vs_model WHERE model_master_id = :id AND is_active = 1";
            var count = await _connectionFactory.WithConnectionAsync(conn =>
                conn.ExecuteScalarAsync<int>(sql, new { id }));
            return count > 0;
        }

        public async Task<bool> MasterCodeExistsAsync(string code)
        {
            const string sql = "SELECT COUNT(*) FROM zpp_vs_model WHERE UPPER(TRIM(model_code)) = UPPER(TRIM(:code)) AND is_active = 1";
            var count = await _connectionFactory.WithConnectionAsync(conn =>
                conn.ExecuteScalarAsync<int>(sql, new { code }));
            return count > 0;
        }

        //private async Task<string> GenerateNextIdAsync(string table, string column, IDbConnection conn)
        //{
        //    var sql = $"SELECT COALESCE(MAX(TO_INTEGER({column})), 0) + 1 FROM {table}";
        //    var next = await conn.ExecuteScalarAsync<long>(sql);
        //    return next.ToString();
        //}

        private async Task<string> GenerateNextIdAsync(string table, string column, IDbConnection conn, IDbTransaction? trans = null)
        {
            var sql = $"SELECT COALESCE(MAX(TO_INTEGER({column})), 0) + 1 FROM {table}";
            var next = await conn.ExecuteScalarAsync<long>(sql, transaction: trans);
            return next.ToString();
        }
        public async Task<List<HourlyPiecesRaw>> GetHourlyEfficiencyAsync(
            string date, string werks = null, string floorId = null, string lineId = null)
        {
            var conditions = new List<string>
            {
                @"A.""STATUS"" <> 'X'",
                @"A.""CLCPUDT"" = :date",
                @"COALESCE(TRIM(A.""CLCPUTM""), '') NOT IN ('', '0', '000000')"
            };
            var parameters = new DynamicParameters();
            parameters.Add("date", date);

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
            if (!string.IsNullOrEmpty(lineId))
            {
                var ids = SplitLineIds(lineId);
                if (ids.Count == 1)
                {
                    conditions.Add(@"A.""LINE_ID"" = :lineId");
                    parameters.Add("lineId", ids[0]);
                }
                else if (ids.Count > 1)
                {
                    conditions.Add(@"A.""LINE_ID"" IN :lineIds");
                    parameters.Add("lineIds", ids);
                }
            }

            var whereClause = string.Join(" AND ", conditions);

            //            var sql = $@"  SELECT
            //    C.""LINE_ID""   AS LineId,
            //    C.""LINE_NAME"" AS LineName,
            //    COALESCE(M.""MODEL_NAME"", 'No Model') AS ModelName,
            //    CAST(COALESCE(NULLIF(TRIM(M.""TARGET""), ''), '0') AS DECIMAL(18, 2)) AS Target,
            //    CAST(SUBSTRING(LPAD(A.""CLCPUTM"", 6, '0'), 1, 2) AS INTEGER) AS Hour,
            //    SUM(COALESCE(D.""TPCS"", 0) - COALESCE(D.""REJPCS"", 0)) AS Pieces
            //FROM saphanadb.""ZPP_CMT_TARGET"" A
            //INNER JOIN saphanadb.""ZPP_CJCBUNDLES"" D
            //    ON D.""BNDID"" = A.""BNDID""
            //INNER JOIN saphanadb.""ZPP_VS_LINE"" C
            //    ON C.""LINE_ID"" = A.""LINE_ID""
            //   AND C.""FLOOR_ID"" = A.""FLOOR_ID""
            //LEFT JOIN saphanadb.""ZPP_VS_MODEL_ASG"" ASG
            //    ON ASG.""LINE_ID"" = A.""LINE_ID""
            //   AND ASG.""IS_ACTIVE"" = '1'
            //LEFT JOIN saphanadb.""ZPP_VS_MODEL"" M
            //    ON M.""MODEL_MASTER_ID"" = ASG.""MODEL_MASTER_ID""
            //   AND M.""IS_ACTIVE"" = '1'
            //WHERE {whereClause}
            //GROUP BY C.""LINE_ID"", C.""LINE_NAME"", M.""MODEL_NAME"",
            //         CAST(COALESCE(NULLIF(TRIM(M.""TARGET""), ''), '0') AS DECIMAL(18, 2)),
            //         CAST(SUBSTRING(LPAD(A.""CLCPUTM"", 6, '0'), 1, 2) AS INTEGER)
            //ORDER BY C.""LINE_ID"", Hour";

            var sql = $@"
SELECT
    P.""LINE_ID""   AS LineId,
    P.""LINE_NAME"" AS LineName,
    COALESCE(MA.""MODEL_NAME"", 'No Model') AS ModelName,
    COALESCE(MA.""TARGET"", 0)              AS Target,
    P.""HOUR""   AS Hour,
    P.""PIECES"" AS Pieces
FROM (
    -- pieces are aggregated BEFORE any model join, so they can never be multiplied
    SELECT
        C.""LINE_ID"",
        C.""LINE_NAME"",
        CAST(SUBSTRING(LPAD(A.""CLCPUTM"", 6, '0'), 1, 2) AS INTEGER) AS ""HOUR"",
        SUM(COALESCE(D.""TPCS"", 0) - COALESCE(D.""REJPCS"", 0))       AS ""PIECES""
    FROM saphanadb.""ZPP_CMT_TARGET"" A
    INNER JOIN saphanadb.""ZPP_CJCBUNDLES"" D
        ON D.""BNDID"" = A.""BNDID""
    INNER JOIN saphanadb.""ZPP_VS_LINE"" C
        ON C.""LINE_ID""  = A.""LINE_ID""
       AND C.""FLOOR_ID"" = A.""FLOOR_ID""
    WHERE {whereClause}
    GROUP BY C.""LINE_ID"", C.""LINE_NAME"",
             CAST(SUBSTRING(LPAD(A.""CLCPUTM"", 6, '0'), 1, 2) AS INTEGER)
) P
LEFT JOIN (
    -- all active models of a line collapsed to ONE row
    SELECT X.""LINE_ID"",
          STRING_AGG(X.""MODEL_NAME"", '|' ORDER BY X.""MODEL_NAME"") AS ""MODEL_NAME"",
           MAX(X.""TARGET"") AS ""TARGET""
    FROM (
        SELECT DISTINCT
               ASG.""LINE_ID"",
               M.""MODEL_MASTER_ID"",
               M.""MODEL_NAME"",
               CAST(COALESCE(NULLIF(TRIM(M.""TARGET""), ''), '0') AS DECIMAL(18, 2)) AS ""TARGET""
        FROM saphanadb.""ZPP_VS_MODEL_ASG"" ASG
        INNER JOIN saphanadb.""ZPP_VS_MODEL"" M
            ON M.""MODEL_MASTER_ID"" = ASG.""MODEL_MASTER_ID""
           AND M.""IS_ACTIVE"" = '1'
        WHERE ASG.""IS_ACTIVE"" = '1'
    ) X
    GROUP BY X.""LINE_ID""
) MA ON MA.""LINE_ID"" = P.""LINE_ID""
ORDER BY P.""LINE_ID"", P.""HOUR""";

            return (await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryAsync<HourlyPiecesRaw>(sql, parameters))).ToList();
        }



        public async Task<List<OfflineBundleRaw>> GetOfflineBundleDetailsAsync(string date, string lineId)
        {
            const string sql = @"
SELECT
    B.""BNDID""                           AS BundleId,
    B.""RNGID""                           AS RangeNo,
    B.""CJCNO""                           AS JobCard,
    TRIM(SOD.""IHREZ_E"")                 AS WorkOrder,
    TRIM(CUST.""NAME1"")                  AS CustomerName,
    TRIM(JC.""VBELN"")                    AS PoNo,
    TRIM(SOD.""BSTKD"")                   AS Style,
    TRIM(PCOL.""COLORTEXT"")              AS FabricColor,
    TRIM(B.""SOSIZE"")                    AS Size,
    COALESCE(B.""TPCS"", 0) - COALESCE(B.""REJPCS"", 0) AS Pieces,
    A.""CPUDT""                           AS InlineDate,
    A.""CPUTM""                           AS InlineTime,
    A.""CLCPUDT""                         AS OfflineDate,
    A.""CLCPUTM""                         AS OfflineTime
FROM saphanadb.""ZPP_CMT_TARGET"" A
INNER JOIN saphanadb.""ZPP_CJCBUNDLES"" B
    ON B.""BNDID"" = A.""BNDID""
INNER JOIN saphanadb.""ZPP_VS_LINE"" C
    ON C.""LINE_ID""  = A.""LINE_ID""
   AND C.""FLOOR_ID"" = A.""FLOOR_ID""
LEFT JOIN (
    
    SELECT TRIM(""CYY"") || '-' || TRIM(""CMM"") || '-' || TRIM(""JOBCARD"") AS ""CJCNO"",
           MAX(""VBELN"")   AS ""VBELN"",
           MAX(""SOCOLID"") AS ""SOCOLID"",
           MAX(""PCOLID"")  AS ""PCOLID""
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
LEFT JOIN saphanadb.""ZPP_COLORLIST"" SOCOL
    ON TRIM(SOCOL.""COLORID"") = TRIM(JC.""SOCOLID"")
LEFT JOIN saphanadb.""ZPP_COLORLIST"" PCOL
    ON TRIM(PCOL.""COLORID"") = TRIM(JC.""PCOLID"")
WHERE A.""STATUS"" <> 'X'
  AND A.""CLCPUDT"" = :date
  AND COALESCE(TRIM(A.""CLCPUTM""), '') NOT IN ('', '0', '000000')
  AND A.""LINE_ID"" = :lineId
ORDER BY B.""RNGID"", B.""BNDID""";

            return (await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryAsync<OfflineBundleRaw>(sql, new { date, lineId }))).ToList();
        }

        public async Task<string?> GetLineIdByNameAsync(string lineName)
        {
            const string sql = @"
                SELECT ""LINE_ID""
                FROM ""ZPP_VS_LINE""
                WHERE UPPER(TRIM(""LINE_NAME"")) = UPPER(TRIM(:lineName))";
            return await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryFirstOrDefaultAsync<string>(sql, new { lineName }));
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

            // Matching is done in C#, so the query has no name parsing and works for any line name.
            const string sql = @"SELECT ""LINE_ID"" AS LineId, ""LINE_NAME"" AS LineName FROM ""ZPP_VS_LINE""";

            var rows = await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryAsync<LineIdNameRow>(sql));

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
        //public async Task<List<string>> GetLineIdsByNamesAsync(List<string> lineNames)
        //{
        //    if (lineNames == null || !lineNames.Any())
        //        return new List<string>();

        //    var upperNames = lineNames.Select(n => n.Trim().ToUpperInvariant()).ToList();

        //    const string sql = @"
        //        SELECT ""LINE_ID""
        //        FROM ""ZPP_VS_LINE""
        //        WHERE UPPER(TRIM(""LINE_NAME"")) IN :lineNames";

        //    var result = await _connectionFactory.WithConnectionAsync(conn =>
        //        conn.QueryAsync<string>(sql, new { lineNames = upperNames }));

        //    return result.ToList();
        //}
        public async Task<List<AvailableAllDatesRaw>> GetAvailableInductionAllDatesAsync(
    string date, string werks = null, string floorId = null, string lineId = null)
        {

            var (dateFrom, dateTo) = GetAvailableWindow(date);
            var conditions = new List<string>
{
    @"CP.""CPUDT"" >= :dateFrom",
    @"CP.""CPUDT"" <= :dateTo"
};
            var parameters = new DynamicParameters();
            parameters.Add("dateFrom", dateFrom);
            parameters.Add("dateTo", dateTo);
           

            if (!string.IsNullOrEmpty(werks))
            {
                conditions.Add(@"L.""WERKS"" = :werks");
                parameters.Add("werks", werks);
            }
            if (!string.IsNullOrEmpty(floorId))
            {
                conditions.Add(@"L.""FLOOR_ID"" = :floorId");
                parameters.Add("floorId", floorId);
            }
            if (!string.IsNullOrEmpty(lineId))
            {
                var ids = SplitLineIds(lineId);
                if (ids.Count == 1)
                {
                    conditions.Add(@"CP.""LINE_ID"" = :lineId");
                    parameters.Add("lineId", ids[0]);
                }
                else if (ids.Count > 1)
                {
                    conditions.Add(@"CP.""LINE_ID"" IN :lineIds");
                    parameters.Add("lineIds", ids);
                }
            }

            var whereClause = string.Join(" AND ", conditions);

            //            var sql = $@"
            //SELECT
            //    P.""LINE_ID""  AS LineId,
            //    P.""LINE_NAME"" AS LineName,
            //    COALESCE(MA.""MODEL_NAME"", 'No Model') AS ModelName,
            //    COALESCE(MA.""TARGET"", 0) AS Target,
            //    P.""PIECES"" AS AvailablePieces
            //FROM (

            //    SELECT R.""LINE_ID"", R.""LINE_NAME"",
            //           SUM(COALESCE(B.""TPCS"", 0) - COALESCE(B.""REJPCS"", 0)) AS ""PIECES""
            //    FROM (
            //        SELECT DISTINCT CP.""RNGID"", CP.""LINE_ID"", L.""LINE_NAME""
            //        FROM saphanadb.""ZPP_VS_CUTPRCV"" CP
            //        INNER JOIN saphanadb.""ZPP_VS_LINE"" L
            //            ON L.""LINE_ID"" = CP.""LINE_ID""
            //        WHERE {whereClause}
            //    ) R
            //    INNER JOIN saphanadb.""ZPP_CJCBUNDLES"" B
            //        ON B.""RNGID"" = R.""RNGID""
            //    WHERE NOT EXISTS (

            //        SELECT 1
            //        FROM saphanadb.""ZPP_CMT_TARGET"" T
            //        WHERE T.""BNDID"" = B.""BNDID""
            //          AND T.""RNGID"" = B.""RNGID""
            //          AND T.""STATUS"" <> 'X'
            //          AND ( COALESCE(TRIM(T.""CPUDT""), '') NOT IN ('', '0', '00000000')
            //             OR COALESCE(TRIM(T.""CPUTM""), '') NOT IN ('', '0', '000000') )
            //    )
            //    GROUP BY R.""LINE_ID"", R.""LINE_NAME""
            //) P
            //LEFT JOIN (

            //    SELECT ASG.""LINE_ID"",
            //           MAX(M.""MODEL_NAME"") AS ""MODEL_NAME"",
            //           MAX(CAST(COALESCE(NULLIF(TRIM(M.""TARGET""), ''), '0') AS DECIMAL(18, 2))) AS ""TARGET""
            //    FROM saphanadb.""ZPP_VS_MODEL_ASG"" ASG
            //    INNER JOIN saphanadb.""ZPP_VS_MODEL"" M
            //        ON M.""MODEL_MASTER_ID"" = ASG.""MODEL_MASTER_ID""
            //       AND M.""IS_ACTIVE"" = '1'
            //    WHERE ASG.""IS_ACTIVE"" = '1'
            //    GROUP BY ASG.""LINE_ID""
            //) MA ON MA.""LINE_ID"" = P.""LINE_ID""";
            var sql = $@"
SELECT
    P.""LINE_ID""  AS LineId,
    P.""LINE_NAME"" AS LineName,
    COALESCE(MA.""MODEL_NAME"", 'No Model') AS ModelName,
    COALESCE(MA.""TARGET"", 0) AS Target,
    P.""PIECES"" AS AvailablePieces
FROM (
   
    SELECT R.""LINE_ID"", R.""LINE_NAME"",
           SUM(COALESCE(B.""TPCS"", 0) - COALESCE(B.""REJPCS"", 0)) AS ""PIECES""
    FROM (
        SELECT DISTINCT CP.""RNGID"", CP.""LINE_ID"", L.""LINE_NAME""
        FROM saphanadb.""ZPP_VS_CUTPRCV"" CP
        INNER JOIN saphanadb.""ZPP_VS_LINE"" L
            ON L.""LINE_ID"" = CP.""LINE_ID""
        WHERE {whereClause}
    ) R
    INNER JOIN saphanadb.""ZPP_CJCBUNDLES"" B
        ON B.""RNGID"" = R.""RNGID""
    WHERE NOT EXISTS (
     
        SELECT 1
        FROM saphanadb.""ZPP_CMT_TARGET"" T
        WHERE T.""BNDID"" = B.""BNDID""
          AND T.""RNGID"" = B.""RNGID""
          AND T.""STATUS"" <> 'X'
          AND ( COALESCE(TRIM(T.""CPUDT""), '') NOT IN ('', '0', '00000000')
             OR COALESCE(TRIM(T.""CPUTM""), '') NOT IN ('', '0', '000000') )
    )
    GROUP BY R.""LINE_ID"", R.""LINE_NAME""
) P
LEFT JOIN (
    -- all active models per line, collapsed to one row so pieces are never multiplied
    SELECT X.""LINE_ID"",
           STRING_AGG(X.""MODEL_NAME"", '|' ORDER BY X.""MODEL_NAME"") AS ""MODEL_NAME"",
           MAX(X.""TARGET"") AS ""TARGET""
    FROM (
        SELECT DISTINCT
               ASG.""LINE_ID"",
               M.""MODEL_MASTER_ID"",
               M.""MODEL_NAME"",
               CAST(COALESCE(NULLIF(TRIM(M.""TARGET""), ''), '0') AS DECIMAL(18, 2)) AS ""TARGET""
        FROM saphanadb.""ZPP_VS_MODEL_ASG"" ASG
        INNER JOIN saphanadb.""ZPP_VS_MODEL"" M
            ON M.""MODEL_MASTER_ID"" = ASG.""MODEL_MASTER_ID""
           AND M.""IS_ACTIVE"" = '1'
        WHERE ASG.""IS_ACTIVE"" = '1'
    ) X
    GROUP BY X.""LINE_ID""
) MA ON MA.""LINE_ID"" = P.""LINE_ID""";

            return (await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryAsync<AvailableAllDatesRaw>(sql, parameters))).ToList();
        }
        public async Task<List<AvailableBundleRaw>> GetAvailableBundleDetailsAsync(string date, string lineId)
        {
            const string sql = @"
SELECT
    B.""BNDID""                           AS BundleId,
    B.""RNGID""                           AS RangeNo,
    B.""CJCNO""                           AS JobCard,
    TRIM(SOD.""IHREZ_E"")                 AS WorkOrder,
    TRIM(CUST.""NAME1"")                  AS CustomerName,
    TRIM(JC.""VBELN"")                    AS PoNo,
    TRIM(SOD.""BSTKD"")                   AS Style,
    TRIM(PCOL.""COLORTEXT"")              AS FabricColor,
    TRIM(B.""SOSIZE"")                    AS Size,
    COALESCE(B.""TPCS"", 0) - COALESCE(B.""REJPCS"", 0) AS Pieces,
    CAST(R.""RCVDT"" AS DECIMAL(18, 0))   AS ReceivedRaw
FROM (
    -- one row per (range, line) so a range received twice is not doubled
    SELECT CP.""RNGID"", CP.""LINE_ID"", MIN(CP.""CPUDT"") AS ""RCVDT""
    FROM saphanadb.""ZPP_VS_CUTPRCV"" CP
   WHERE CP.""LINE_ID"" = :lineId
  AND CP.""CPUDT"" >= :dateFrom
  AND CP.""CPUDT"" <= :dateTo
    GROUP BY CP.""RNGID"", CP.""LINE_ID""
) R
INNER JOIN saphanadb.""ZPP_CJCBUNDLES"" B
    ON B.""RNGID"" = R.""RNGID""
LEFT JOIN (
    -- identical to the summary query: per bundle, was it ever inducted?
    SELECT ""BNDID"",
           MAX(CASE WHEN COALESCE(TRIM(""CPUDT""), '') NOT IN ('', '0', '00000000')
                      OR COALESCE(TRIM(""CPUTM""), '') NOT IN ('', '0', '000000')
                    THEN 1 ELSE 0 END) AS ""INDUCED""
    FROM saphanadb.""ZPP_CMT_TARGET""
    WHERE ""STATUS"" <> 'X'
    GROUP BY ""BNDID""
) T ON T.""BNDID"" = B.""BNDID""
LEFT JOIN (
    SELECT TRIM(""CYY"") || '-' || TRIM(""CMM"") || '-' || TRIM(""JOBCARD"") AS ""CJCNO"",
           MAX(""VBELN"")   AS ""VBELN"",
           MAX(""PCOLID"")  AS ""PCOLID""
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
WHERE (T.""BNDID"" IS NULL OR T.""INDUCED"" = 0)
  AND COALESCE(B.""TPCS"", 0) - COALESCE(B.""REJPCS"", 0) > 0
ORDER BY B.""RNGID"", B.""BNDID""";

            var (dateFrom, dateTo) = GetAvailableWindow(date);

            return (await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryAsync<AvailableBundleRaw>(sql, new { lineId, dateFrom, dateTo }))).ToList();
        }

    } // end class ModelRepository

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
        public int AvailablePieces { get; set; }  // all 4 scan fields empty
        public int ScannedPieces { get; set; }    // inline + offline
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
        public decimal ReceivedRaw { get; set; }   // yyyyMMddHHmmss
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