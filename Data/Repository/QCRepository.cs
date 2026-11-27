//// Data/Sap/QCRepository.cs
//using Dapper;
//using System.Text.Json;
//using Virtual_Sweing_Unit_Web_Based.Models.DTO.QC;


//namespace Virtual_Sweing_Unit_Web_Based.Data.Sap
//{
//    public class QCRepository
//    {
//        private readonly SapHanaConnectionFactory _factory;
//        private readonly ILogger<QCRepository> _logger;

//        public QCRepository(SapHanaConnectionFactory factory, ILogger<QCRepository> logger)
//        {
//            _factory = factory;
//            _logger = logger;
//        }


//        public async Task<BarcodeDetailsDto> GetBundleDetailsAsync(string bndId)
//        {
//            const string sql = @"
//        SELECT 
//            A.""BNDID""           AS BndId,
//            D.""TPCS"" - D.""REJPCS"" AS Tpcs,
//            A.""LINE_ID""         AS LineId,
//            L.""LINE_NAME"" AS LineName,
//            D.""RNGID""           AS RngId,
//            D.""CJCNO""           AS CjcNo,
//            K.""NAME1""           AS Customer,
//            JC.""PMATN""          AS StyleCode,
//            M.""MAKTX""           AS StyleDesc,
//            SOCOL.""COLORTEXT""   AS Color,
//            D.""SOSIZE""          AS Size
//        FROM saphanadb.""ZPP_CMT_TARGET"" A
//        INNER JOIN saphanadb.""ZPP_CJCBUNDLES"" D ON D.""BNDID"" = A.""BNDID""
//        LEFT JOIN saphanadb.""ZPP_VS_LINE"" L ON L.""LINE_ID"" = A.""LINE_ID""
//        LEFT JOIN (
//            SELECT 
//                (CYY || '-' || LPAD(CMM, 2, '0') || '-' || JOBCARD) AS CJCNO,
//                MAX(PMATN) AS PMATN,
//                MAX(VBELN) AS VBELN,
//                MAX(SOCOLID) AS SOCOLID
//            FROM saphanadb.""ZPP_CJCDETAILS""
//            GROUP BY (CYY || '-' || LPAD(CMM, 2, '0') || '-' || JOBCARD)
//        ) JC ON JC.CJCNO = D.""CJCNO""
//        LEFT JOIN saphanadb.""MAKT"" M ON M.""MATNR"" = JC.""PMATN"" AND M.""SPRAS"" = 'E'
//        LEFT JOIN saphanadb.""VBAK"" V ON V.""VBELN"" = JC.""VBELN""
//        LEFT JOIN saphanadb.""KNA1"" K ON K.""KUNNR"" = V.""KUNNR""


//        LEFT JOIN saphanadb.""ZPP_COLORLIST"" SOCOL ON SOCOL.""COLORID"" = JC.""SOCOLID""
//        WHERE A.""BNDID"" = :bndId 
//          AND A.""STATUS"" <> 'X'
//        ORDER BY A.""CPUDT"" DESC, A.""CPUTM"" DESC
//        LIMIT 1";

//            return await _factory.WithConnectionAsync(async conn =>
//                await conn.QueryFirstOrDefaultAsync<BarcodeDetailsDto>(sql, new { bndId }));
//        }


//        public async Task<string> CreateInspectionAsync(string bndId, int tpcs, int actualPcs, string inspectorId)
//        {
//            var inspId = await GetNextInspIdAsync();
//            var cpuDt = DateTime.Now.ToString("yyyyMMdd");

//            const string sql = @"
//        INSERT INTO saphanadb.""ZPP_VS_INSP""
//        (""INSP_ID"", ""BNDID"", ""TPCS"", ""ACTUALPCS"", ""REMARKS"", ""CPUDT"", ""USNAM"")
//        VALUES (:inspId, :bndId, :tpcs, :actualPcs, '', :cpuDt, :inspectorId)";

//            await _factory.WithConnectionAsync(async conn =>
//                await conn.ExecuteAsync(sql, new { inspId, bndId, tpcs, actualPcs, cpuDt, inspectorId }));

//            return inspId;
//        }

//        public async Task InsertPiecesAsync(string inspId, int pieceCount)
//        {
//            const string insertSql = @"
//        INSERT INTO saphanadb.""ZPP_VS_INSPPCS"" 
//        (""INSPIECE_ID"", ""INSP_ID"", ""PIECE_NO"", ""PIECE_DESC"")
//        VALUES (:inspieceId, :inspId, :pieceNo, :desc)";

//            const string maxSql = @"
//        SELECT COALESCE(MAX(CAST(""INSPIECE_ID"" AS INT)), 0)
//        FROM saphanadb.""ZPP_VS_INSPPCS""";

//            await _factory.WithConnectionAsync(async conn =>
//            {
//                using var tran = conn.BeginTransaction();
//                try
//                {
//                    // 1. Get current maximum once (will not see uncommitted inserts from this transaction)
//                    int currentMax = await conn.ExecuteScalarAsync<int>(maxSql, transaction: tran);

//                    for (int i = 1; i <= pieceCount; i++)
//                    {
//                        int nextId = currentMax + i;
//                        var inspieceId = nextId.ToString("D10"); // 10-digit zero-padded
//                        var desc = $"Piece {i}";
//                        await conn.ExecuteAsync(insertSql,
//                            new { inspieceId, inspId, pieceNo = i, desc }, tran);
//                    }
//                    tran.Commit();
//                }
//                catch
//                {
//                    tran.Rollback();
//                    throw;
//                }
//            });
//        }

//        public async Task<List<PieceDto>> GetPiecesByInspectionAsync(string inspId, string lineId)
//        {
//            // Query 1: Get all pieces
//            const string piecesSql = @"
//    SELECT ""INSPIECE_ID"" AS InspieceId,    
//           ""PIECE_NO""     AS PieceNo,
//           ""PIECE_DESC""   AS PieceDesc
//    FROM saphanadb.""ZPP_VS_INSPPCS""
//    WHERE ""INSP_ID"" = :inspId
//    ORDER BY ""PIECE_NO""";

//            var pieces = (await _factory.WithConnectionAsync(async conn =>
//                (await conn.QueryAsync<PieceDto>(piecesSql, new { inspId })).ToList())).ToList();

//            //  Early return if no pieces (prevents empty IN clause)
//            if (!pieces.Any()) return pieces;

//            //  Filter out null/empty InspieceId values BEFORE passing to Dapper
//            var pieceIds = pieces
//                .Select(p => p.InspieceId)
//                .Where(id => !string.IsNullOrEmpty(id))
//                .Distinct()
//                .ToList();

//            //  If no valid IDs after filtering, just return pieces with empty faults
//            if (!pieceIds.Any())
//            {
//                foreach (var piece in pieces)
//                    piece.Faults = new List<FaultAssignmentDto>();
//                return pieces;
//            }

//            // Query 2: Get ALL faults for ALL valid pieces in ONE query
//            const string faultsSql = @"
//SELECT 
//    PF.""INSPIECE_ID"" AS InspieceId,
//    PF.""FAULT_ID"" AS FaultId,
// PF.""STATUS"" AS Status,
//    F.""FAULT_NAME"" AS FaultName,
//    PF.""OPERATION_ID"" AS OperationId,
//    O.""OPERATION_NAME"" AS OperationName,
//    E.""EMP_ID"" AS EmployeeId,
//    EM.""EMPNAME"" AS EmployeeName           
//FROM saphanadb.""ZPP_VS_PCFAULT"" PF
//INNER JOIN saphanadb.""ZPP_VS_FAULTS"" F 
//    ON F.""FAULT_ID"" = PF.""FAULT_ID""
//LEFT JOIN saphanadb.""ZPP_VS_OPERATION"" O
//    ON O.""OPERATION_ID"" = PF.""OPERATION_ID""
//LEFT JOIN (
//    SELECT ""EMP_ID"", ""OPERATION_ID"", ""LINE_ID"",
//        ROW_NUMBER() OVER (
//            PARTITION BY ""OPERATION_ID"", ""LINE_ID"" 
//            ORDER BY ""SCAN_IN_TIME"" DESC
//        ) AS rn
//    FROM saphanadb.""ZPP_VS_EMP_SCNLG""
//    WHERE ""LINE_ID"" = :lineId1              
//) E ON E.""OPERATION_ID"" = PF.""OPERATION_ID"" AND E.""LINE_ID"" = :lineId2 AND E.rn = 1
//LEFT JOIN saphanadb.""ZPP_EMPLIST"" EM
//    ON EM.""EMPNO"" = E.""EMP_ID""
//WHERE PF.""INSPIECE_ID"" IN :pieceIds";

//            var allFaults = await _factory.WithConnectionAsync(async conn =>
//     await conn.QueryAsync<FaultAssignmentDto>(faultsSql, new { pieceIds, lineId1 = lineId, lineId2 = lineId }));
//            // Group faults by piece in memory (O(n) operation)
//            var faultsByPiece = allFaults
//                .Where(f => !string.IsNullOrEmpty(f.InspieceId))
//                .GroupBy(f => f.InspieceId)
//                .ToDictionary(g => g.Key, g => g.ToList());

//            // Assign faults to each piece
//            foreach (var piece in pieces)
//            {
//                piece.Faults = !string.IsNullOrEmpty(piece.InspieceId) &&
//                               faultsByPiece.TryGetValue(piece.InspieceId, out var faults)
//                    ? faults
//                    : new List<FaultAssignmentDto>();
//            }

//            return pieces;
//        }
//        public async Task<bool> InspectionExistsForBundleAsync(string bndId)
//        {
//            const string sql = @"
//        SELECT COUNT(1)
//        FROM saphanadb.""ZPP_VS_INSP""
//        WHERE ""BNDID"" = :bndId";

//            int count = await _factory.WithConnectionAsync(async conn =>
//                await conn.ExecuteScalarAsync<int>(sql, new { bndId }));
//            return count > 0;
//        }



//        public async Task AssignFaultAsync(string inspieceId, string faultId, string operationId)
//        {
//            var pfId = await GetNextPfIdAsync();  
//            const string sql = @"
//        INSERT INTO saphanadb.""ZPP_VS_PCFAULT"" 
//        (""PF_ID"", ""INSPIECE_ID"", ""FAULT_ID"", ""OPERATION_ID"")
//        VALUES (:pfId, :inspieceId, :faultId, :operationId)";

//            await _factory.WithConnectionAsync(async conn =>
//                await conn.ExecuteAsync(sql, new { pfId, inspieceId, faultId, operationId }));
//        }

//        public async Task<List<FaultDto>> GetFaultsAsync()
//        {
//            const string sql = @"SELECT ""FAULT_ID"" AS FaultId, ""FAULT_NAME"" AS FaultName 
//                                 FROM saphanadb.""ZPP_VS_FAULTS"" ORDER BY ""FAULT_ID""";
//            return (await _factory.WithConnectionAsync(async conn =>
//                (await conn.QueryAsync<FaultDto>(sql)).ToList())).ToList();
//        }

//        // Get the actual pieces count for an inspection
//        public async Task<int> GetInspectionActualPcsAsync(string inspId)
//        {
//            const string sql = @"
//        SELECT ""ACTUALPCS""
//        FROM saphanadb.""ZPP_VS_INSP""
//        WHERE ""INSP_ID"" = :inspId
//        LIMIT 1";
//            return await _factory.WithConnectionAsync(conn =>
//                conn.QueryFirstOrDefaultAsync<int>(sql, new { inspId }));
//        }

//        // Update the actual pieces count
//        public async Task UpdateInspectionActualPcsAsync(string inspId, int actualPcs)
//        {
//            const string sql = @"
//        UPDATE saphanadb.""ZPP_VS_INSP""
//        SET ""ACTUALPCS"" = :actualPcs
//        WHERE ""INSP_ID"" = :inspId";
//            await _factory.WithConnectionAsync(conn =>
//                conn.ExecuteAsync(sql, new { inspId, actualPcs }));
//        }


//        public async Task UpdatePieceFaultStatusAsync(string inspieceId, string status)
//        {
//            var cpuDt = DateTime.Now.ToString("yyyyMMddHHmmss");
//            const string sql = @"
//        UPDATE saphanadb.""ZPP_VS_PCFAULT""
//        SET ""STATUS"" = :status, ""CLCPUDT"" = :cpuDt
//        WHERE ""INSPIECE_ID"" = :inspieceId
//          AND IFNULL(""STATUS"", '') <> :currentStatus";

//            await _factory.WithConnectionAsync(conn =>
//                conn.ExecuteAsync(sql, new { status, cpuDt, inspieceId, currentStatus = status }));
//        }
//        public async Task<List<OperationDto>> GetOperationsForLineAsync(string lineId)
//        {

//            const string sql = @"
//               SELECT DISTINCT 
//   E.Operation_id as OperationId,
//    O.""OPERATION_NAME"" AS OperationName

//FROM saphanadb.""ZPP_VS_EMP_SCNLG"" E

//LEFT JOIN saphanadb.""ZPP_VS_OPERATION"" O
//    ON E.""OPERATION_ID"" = O.""OPERATION_ID""

//WHERE E.""LINE_ID"" = :lineId

//ORDER BY E.""OPERATION_ID""";



//            return (await _factory.WithConnectionAsync(async conn =>
//                (await conn.QueryAsync<OperationDto>(sql, new { lineId })).ToList())).ToList();
//        }


//        public async Task<EmployeeDto> GetEmployeeForOperationAsync(string lineId, string operationId)
//        {
//            const string sql = @"
//        SELECT 
//            E.""EMP_ID""              AS EmployeeId,
//            EM.""EMPNAME""            AS EmployeeName  
//        FROM saphanadb.""ZPP_VS_EMP_SCNLG"" E
//        LEFT JOIN saphanadb.""ZPP_EMPLIST"" EM 
//            ON EM.""EMPNO"" = E.""EMP_ID""    
//        WHERE E.""LINE_ID"" = :lineId
//         AND E.""OPERATION_ID"" = :operationId
//        ORDER BY E.""SCAN_IN_TIME"" DESC
//        LIMIT 1";

//            return await _factory.WithConnectionAsync(async conn =>
//                await conn.QueryFirstOrDefaultAsync<EmployeeDto>(sql, new { lineId, operationId }));
//        }


//        private async Task<string> GetNextInspIdAsync()
//        {
//            const string sql = @"
//        SELECT COALESCE(MAX(CAST(""INSP_ID"" AS INT)), 0) + 1
//        FROM saphanadb.""ZPP_VS_INSP""";

//            int nextId = await _factory.WithConnectionAsync(async conn =>
//                await conn.ExecuteScalarAsync<int>(sql));

//            return nextId.ToString("D10");  
//        }

//        private async Task<string> GetNextInspieceIdAsync()
//        {
//            const string sql = @"
//        SELECT COALESCE(MAX(CAST(""INSPIECE_ID"" AS INT)), 0) + 1
//        FROM saphanadb.""ZPP_VS_INSPPCS""";

//            int nextId = await _factory.WithConnectionAsync(async conn =>
//                await conn.ExecuteScalarAsync<int>(sql));

//            return nextId.ToString("D10");
//        }
//        public async Task<string> GetLatestInspectionIdAsync(string bndId)
//        {
//            const string sql = @"
//        SELECT ""INSP_ID""
//        FROM saphanadb.""ZPP_VS_INSP""
//        WHERE ""BNDID"" = :bndId
//        ORDER BY ""CPUDT"" DESC
//        LIMIT 1";

//            return await _factory.WithConnectionAsync(conn =>
//                conn.QueryFirstOrDefaultAsync<string>(sql, new { bndId }));
//        }
//        private async Task<string> GetNextPfIdAsync()
//        {
//            const string sql = @"
//        SELECT COALESCE(MAX(CAST(""PF_ID"" AS INT)), 0) + 1
//        FROM saphanadb.""ZPP_VS_PCFAULT""";

//            int nextId = await _factory.WithConnectionAsync(async conn =>
//                await conn.ExecuteScalarAsync<int>(sql));

//            return nextId.ToString("D10");
//        }
//    }
//}


using System.Data;
using Dapper;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.QC;

namespace Virtual_Sweing_Unit_Web_Based.Data.Sap
{
    public class QCRepository
    {
        private readonly SapHanaConnectionFactory _factory;
        private readonly ILogger<QCRepository> _logger;

        public QCRepository(SapHanaConnectionFactory factory, ILogger<QCRepository> logger)
        {
            _factory = factory;
            _logger = logger;
        }

        // ===================== BUNDLE =====================
        public async Task<BarcodeDetailsDto> GetBundleDetailsAsync(string bndId)
        {
            const string sql = @"
                SELECT
                    A.""BNDID""                   AS BndId,
                    D.""TPCS"" - D.""REJPCS""     AS Tpcs,
                    A.""LINE_ID""                 AS LineId,
                    L.""LINE_NAME""               AS LineName,
                    D.""RNGID""                   AS RngId,
                    D.""CJCNO""                   AS CjcNo,
                    K.""NAME1""                   AS Customer,
                    JC.""PMATN""                  AS StyleCode,
                    M.""MAKTX""                   AS StyleDesc,
                    SOCOL.""COLORTEXT""           AS Color,
                    D.""SOSIZE""                  AS Size
                FROM saphanadb.""ZPP_CMT_TARGET"" A
                INNER JOIN saphanadb.""ZPP_CJCBUNDLES"" D ON D.""BNDID"" = A.""BNDID""
                LEFT JOIN saphanadb.""ZPP_VS_LINE"" L ON L.""LINE_ID"" = A.""LINE_ID""
                LEFT JOIN (
                    SELECT
                        (CYY || '-' || LPAD(CMM, 2, '0') || '-' || JOBCARD) AS CJCNO,
                        MAX(PMATN) AS PMATN,
                        MAX(VBELN) AS VBELN,
                        MAX(SOCOLID) AS SOCOLID
                    FROM saphanadb.""ZPP_CJCDETAILS""
                    GROUP BY (CYY || '-' || LPAD(CMM, 2, '0') || '-' || JOBCARD)
                ) JC ON JC.CJCNO = D.""CJCNO""
                LEFT JOIN saphanadb.""MAKT"" M ON M.""MATNR"" = JC.""PMATN"" AND M.""SPRAS"" = 'E'
                LEFT JOIN saphanadb.""VBAK"" V ON V.""VBELN"" = JC.""VBELN""
                LEFT JOIN saphanadb.""KNA1"" K ON K.""KUNNR"" = V.""KUNNR""
                LEFT JOIN saphanadb.""ZPP_COLORLIST"" SOCOL ON SOCOL.""COLORID"" = JC.""SOCOLID""
                WHERE A.""BNDID"" = :bndId
                  AND A.""STATUS"" <> 'X'
                ORDER BY A.""CPUDT"" DESC, A.""CPUTM"" DESC
                LIMIT 1";

            return await _factory.WithConnectionAsync(async conn =>
                await conn.QueryFirstOrDefaultAsync<BarcodeDetailsDto>(sql, new { bndId }));
        }

        // ===================== INSPECTION =====================
        public async Task<string> CreateInspectionAsync(string bndId, int tpcs, int actualPcs, string inspectorId)
        {
            const string existsSql = @"
                SELECT COUNT(1) FROM saphanadb.""ZPP_VS_INSP""
                WHERE ""BNDID"" = :bndId";

            const string nextIdSql = @"
                SELECT COALESCE(MAX(CAST(""INSP_ID"" AS INT)), 0) + 1
                FROM saphanadb.""ZPP_VS_INSP""";

            const string insertSql = @"
                INSERT INTO saphanadb.""ZPP_VS_INSP""
                (""INSP_ID"", ""BNDID"", ""TPCS"", ""ACTUALPCS"", ""REMARKS"", ""CPUDT"", ""USNAM"")
                VALUES (:inspId, :bndId, :tpcs, :actualPcs, '', :cpuDt, :inspectorId)";

            return await InTransactionAsync(async (conn, tran) =>
            {
                await LockTableAsync(conn, tran, "ZPP_VS_INSP");
                await LockTableAsync(conn, tran, "ZPP_VS_INSPPCS");

                if (await conn.ExecuteScalarAsync<int>(existsSql, new { bndId }, tran) > 0)
                    throw new InvalidOperationException($"Bundle {bndId} has already been inspected.");

                var inspId = (await conn.ExecuteScalarAsync<int>(nextIdSql, transaction: tran)).ToString("D10");
                var cpuDt = DateTime.Now.ToString("yyyyMMdd");

                await conn.ExecuteAsync(insertSql,
                    new { inspId, bndId, tpcs, actualPcs, cpuDt, inspectorId }, tran);

                await InsertPieceRowsAsync(conn, tran, inspId, 1, actualPcs);
                return inspId;
            });
        }

        public async Task<AddPiecesResultDto> AddPiecesAsync(string inspId, int count, int maxPcs)
        {
            const string countSql = @"
                SELECT COUNT(*) FROM saphanadb.""ZPP_VS_INSPPCS""
                WHERE ""INSP_ID"" = :inspId";

            const string lastPieceSql = @"
                SELECT COALESCE(MAX(""PIECE_NO""), 0) FROM saphanadb.""ZPP_VS_INSPPCS""
                WHERE ""INSP_ID"" = :inspId";

            const string updateSql = @"
                UPDATE saphanadb.""ZPP_VS_INSP""
                SET ""ACTUALPCS"" = :actualPcs
                WHERE ""INSP_ID"" = :inspId";

            return await InTransactionAsync(async (conn, tran) =>
            {
                await LockTableAsync(conn, tran, "ZPP_VS_INSP");
                await LockTableAsync(conn, tran, "ZPP_VS_INSPPCS");

                int existing = await conn.ExecuteScalarAsync<int>(countSql, new { inspId }, tran);
                int remaining = maxPcs - existing;

                if (remaining <= 0)
                    throw new InvalidOperationException("All pieces of this bundle are already inspected.");
                if (count > remaining)
                    throw new InvalidOperationException($"Only {remaining} piece(s) can be added.");

                int lastPieceNo = await conn.ExecuteScalarAsync<int>(lastPieceSql, new { inspId }, tran);
                var added = await InsertPieceRowsAsync(conn, tran, inspId, lastPieceNo + 1, count);

                int actualPcs = existing + count;
                await conn.ExecuteAsync(updateSql, new { actualPcs, inspId }, tran);

                return new AddPiecesResultDto { InspId = inspId, ActualPcs = actualPcs, Pieces = added };
            });
        }

        public async Task<string> GetLatestInspectionIdAsync(string bndId)
        {
            const string sql = @"
                SELECT ""INSP_ID"" FROM saphanadb.""ZPP_VS_INSP""
                WHERE ""BNDID"" = :bndId
                ORDER BY ""CPUDT"" DESC, ""INSP_ID"" DESC
                LIMIT 1";

            return await _factory.WithConnectionAsync(conn =>
                conn.QueryFirstOrDefaultAsync<string>(sql, new { bndId }));
        }

        public async Task<int> GetInspectionActualPcsAsync(string inspId)
        {
            const string sql = @"
                SELECT ""ACTUALPCS"" FROM saphanadb.""ZPP_VS_INSP""
                WHERE ""INSP_ID"" = :inspId
                LIMIT 1";

            return await _factory.WithConnectionAsync(conn =>
                conn.QueryFirstOrDefaultAsync<int>(sql, new { inspId }));
        }

        public async Task<int> GetPieceCountAsync(string inspId)
        {
            const string sql = @"
                SELECT COUNT(*) FROM saphanadb.""ZPP_VS_INSPPCS""
                WHERE ""INSP_ID"" = :inspId";

            return await _factory.WithConnectionAsync(conn =>
                conn.ExecuteScalarAsync<int>(sql, new { inspId }));
        }

        public async Task<int> GetDefectivePieceCountAsync(string inspId)
        {
            const string sql = @"
                SELECT COUNT(DISTINCT P.""INSPIECE_ID"")
                FROM saphanadb.""ZPP_VS_INSPPCS"" P
                INNER JOIN saphanadb.""ZPP_VS_PCFAULT"" F ON F.""INSPIECE_ID"" = P.""INSPIECE_ID""
                WHERE P.""INSP_ID"" = :inspId";

            return await _factory.WithConnectionAsync(conn =>
                conn.ExecuteScalarAsync<int>(sql, new { inspId }));
        }

        // ===================== PIECES =====================
        public async Task<List<PieceDto>> GetPiecesByInspectionAsync(string inspId, string lineId)
        {
            const string piecesSql = @"
                SELECT ""INSPIECE_ID"" AS InspieceId,
                       ""PIECE_NO""    AS PieceNo,
                       ""PIECE_DESC""  AS PieceDesc
                FROM saphanadb.""ZPP_VS_INSPPCS""
                WHERE ""INSP_ID"" = :inspId
                ORDER BY ""PIECE_NO""";

            var pieces = await _factory.WithConnectionAsync(async conn =>
                (await conn.QueryAsync<PieceDto>(piecesSql, new { inspId })).ToList());

            var pieceIds = pieces
                .Select(p => p.InspieceId)
                .Where(id => !string.IsNullOrEmpty(id))
                .Distinct()
                .ToList();

            foreach (var piece in pieces)
                piece.Faults = new List<FaultAssignmentDto>();

            if (!pieceIds.Any()) return pieces;

            const string faultsSql = @"
                SELECT
                    PF.""INSPIECE_ID""    AS InspieceId,
                    PF.""FAULT_ID""       AS FaultId,
                    PF.""STATUS""         AS Status,
                    F.""FAULT_NAME""      AS FaultName,
                    PF.""OPERATION_ID""   AS OperationId,
                    O.""OPERATION_NAME""  AS OperationName,
                    E.""EMP_ID""          AS EmployeeId,
                    EM.""EMPNAME""        AS EmployeeName
                FROM saphanadb.""ZPP_VS_PCFAULT"" PF
                INNER JOIN saphanadb.""ZPP_VS_FAULTS"" F ON F.""FAULT_ID"" = PF.""FAULT_ID""
                LEFT JOIN saphanadb.""ZPP_VS_OPERATION"" O ON O.""OPERATION_ID"" = PF.""OPERATION_ID""
                LEFT JOIN (
                    SELECT ""EMP_ID"", ""OPERATION_ID"", ""LINE_ID"",
                        ROW_NUMBER() OVER (
                            PARTITION BY ""OPERATION_ID"", ""LINE_ID""
                            ORDER BY ""SCAN_IN_TIME"" DESC
                        ) AS rn
                    FROM saphanadb.""ZPP_VS_EMP_SCNLG""
                    WHERE ""LINE_ID"" = :lineId1
                ) E ON E.""OPERATION_ID"" = PF.""OPERATION_ID"" AND E.""LINE_ID"" = :lineId2 AND E.rn = 1
                LEFT JOIN saphanadb.""ZPP_EMPLIST"" EM ON EM.""EMPNO"" = E.""EMP_ID""
                WHERE PF.""INSPIECE_ID"" IN :pieceIds";

            var allFaults = await _factory.WithConnectionAsync(async conn =>
                await conn.QueryAsync<FaultAssignmentDto>(faultsSql,
                    new { pieceIds, lineId1 = lineId, lineId2 = lineId }));

            var faultsByPiece = allFaults
                .Where(f => !string.IsNullOrEmpty(f.InspieceId))
                .GroupBy(f => f.InspieceId)
                .ToDictionary(g => g.Key, g => g.ToList());

            foreach (var piece in pieces)
            {
                if (!string.IsNullOrEmpty(piece.InspieceId) &&
                    faultsByPiece.TryGetValue(piece.InspieceId, out var faults))
                    piece.Faults = faults;
            }

            return pieces;
        }

        // ===================== FAULTS =====================
        public async Task AssignFaultAsync(string inspieceId, string faultId, string operationId)
        {
            const string pieceSql = @"
                SELECT COUNT(1) FROM saphanadb.""ZPP_VS_INSPPCS""
                WHERE ""INSPIECE_ID"" = :inspieceId";

            const string duplicateSql = @"
                SELECT COUNT(1) FROM saphanadb.""ZPP_VS_PCFAULT""
                WHERE ""INSPIECE_ID"" = :inspieceId
                  AND ""FAULT_ID"" = :faultId
                  AND ""OPERATION_ID"" = :operationId";

            const string nextIdSql = @"
                SELECT COALESCE(MAX(CAST(""PF_ID"" AS INT)), 0) + 1
                FROM saphanadb.""ZPP_VS_PCFAULT""";

            const string insertSql = @"
                INSERT INTO saphanadb.""ZPP_VS_PCFAULT""
                (""PF_ID"", ""INSPIECE_ID"", ""FAULT_ID"", ""OPERATION_ID"")
                VALUES (:pfId, :inspieceId, :faultId, :operationId)";

            await InTransactionAsync(async (conn, tran) =>
            {
                await LockTableAsync(conn, tran, "ZPP_VS_PCFAULT");

                if (await conn.ExecuteScalarAsync<int>(pieceSql, new { inspieceId }, tran) == 0)
                    throw new InvalidOperationException("Piece not found.");

                // Already saved (for example a retry), so do nothing
                if (await conn.ExecuteScalarAsync<int>(duplicateSql,
                        new { inspieceId, faultId, operationId }, tran) > 0)
                    return false;

                var pfId = (await conn.ExecuteScalarAsync<int>(nextIdSql, transaction: tran)).ToString("D10");
                await conn.ExecuteAsync(insertSql, new { pfId, inspieceId, faultId, operationId }, tran);
                return true;
            });
        }

        public async Task<List<FaultDto>> GetFaultsAsync()
        {
            const string sql = @"
                SELECT ""FAULT_ID"" AS FaultId, ""FAULT_NAME"" AS FaultName
                FROM saphanadb.""ZPP_VS_FAULTS""
                ORDER BY ""FAULT_ID""";

            return await _factory.WithConnectionAsync(async conn =>
                (await conn.QueryAsync<FaultDto>(sql)).ToList());
        }

        public async Task UpdatePieceFaultStatusAsync(string inspieceId, string status)
        {
            var cpuDt = DateTime.Now.ToString("yyyyMMddHHmmss");
            const string sql = @"
                UPDATE saphanadb.""ZPP_VS_PCFAULT""
                SET ""STATUS"" = :status, ""CLCPUDT"" = :cpuDt
                WHERE ""INSPIECE_ID"" = :inspieceId
                  AND IFNULL(""STATUS"", '') <> :currentStatus";

            await _factory.WithConnectionAsync(conn =>
                conn.ExecuteAsync(sql, new { status, cpuDt, inspieceId, currentStatus = status }));
        }

        // ===================== OPERATIONS / EMPLOYEE =====================
        public async Task<List<OperationDto>> GetOperationsForLineAsync(string lineId)
        {
            const string sql = @"
                SELECT DISTINCT
                    E.""OPERATION_ID""   AS OperationId,
                    O.""OPERATION_NAME"" AS OperationName
                FROM saphanadb.""ZPP_VS_EMP_SCNLG"" E
                LEFT JOIN saphanadb.""ZPP_VS_OPERATION"" O ON E.""OPERATION_ID"" = O.""OPERATION_ID""
                WHERE E.""LINE_ID"" = :lineId
                ORDER BY E.""OPERATION_ID""";

            return await _factory.WithConnectionAsync(async conn =>
                (await conn.QueryAsync<OperationDto>(sql, new { lineId })).ToList());
        }

        public async Task<EmployeeDto> GetEmployeeForOperationAsync(string lineId, string operationId)
        {
            const string sql = @"
                SELECT E.""EMP_ID"" AS EmployeeId, EM.""EMPNAME"" AS EmployeeName
                FROM saphanadb.""ZPP_VS_EMP_SCNLG"" E
                LEFT JOIN saphanadb.""ZPP_EMPLIST"" EM ON EM.""EMPNO"" = E.""EMP_ID""
                WHERE E.""LINE_ID"" = :lineId
                  AND E.""OPERATION_ID"" = :operationId
                ORDER BY E.""SCAN_IN_TIME"" DESC
                LIMIT 1";

            return await _factory.WithConnectionAsync(async conn =>
                await conn.QueryFirstOrDefaultAsync<EmployeeDto>(sql, new { lineId, operationId }));
        }

        // ===================== HELPERS =====================
        private Task<T> InTransactionAsync<T>(Func<IDbConnection, IDbTransaction, Task<T>> work)
        {
            return _factory.WithConnectionAsync(async conn =>
            {
                using var tran = conn.BeginTransaction();
                try
                {
                    var result = await work(conn, tran);
                    tran.Commit();
                    return result;
                }
                catch
                {
                    tran.Rollback();
                    throw;
                }
            });
        }

        // Held until commit/rollback, so MAX + 1 is safe. Reads are not blocked.
        private static Task LockTableAsync(IDbConnection conn, IDbTransaction tran, string table) =>
            conn.ExecuteAsync($@"LOCK TABLE saphanadb.""{table}"" IN EXCLUSIVE MODE", transaction: tran);

        private static async Task<List<PieceDto>> InsertPieceRowsAsync(
            IDbConnection conn, IDbTransaction tran, string inspId, int firstPieceNo, int count)
        {
            const string maxIdSql = @"
                SELECT COALESCE(MAX(CAST(""INSPIECE_ID"" AS INT)), 0)
                FROM saphanadb.""ZPP_VS_INSPPCS""";

            const string insertSql = @"
                INSERT INTO saphanadb.""ZPP_VS_INSPPCS""
                (""INSPIECE_ID"", ""INSP_ID"", ""PIECE_NO"", ""PIECE_DESC"")
                VALUES (:inspieceId, :inspId, :pieceNo, :desc)";

            int maxId = await conn.ExecuteScalarAsync<int>(maxIdSql, transaction: tran);
            var added = new List<PieceDto>();

            for (int i = 0; i < count; i++)
            {
                var inspieceId = (maxId + i + 1).ToString("D10");
                var pieceNo = firstPieceNo + i;
                var desc = $"Piece {pieceNo}";

                await conn.ExecuteAsync(insertSql, new { inspieceId, inspId, pieceNo, desc }, tran);

                added.Add(new PieceDto
                {
                    InspieceId = inspieceId,
                    PieceNo = pieceNo,
                    PieceDesc = desc,
                    Faults = new List<FaultAssignmentDto>()
                });
            }

            return added;
        }
    }
}