// Data/Sap/QCRepository.cs
using Dapper;
using System.Text.Json;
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

        
        public async Task<BarcodeDetailsDto> GetBundleDetailsAsync(string bndId)
        {
            const string sql = @"
        SELECT 
            A.""BNDID""           AS BndId,
            D.""TPCS"" - D.""REJPCS"" AS Tpcs,
            A.""LINE_ID""         AS LineId,
            L.""LINE_NAME"" AS LineName,
            D.""RNGID""           AS RngId,
            D.""CJCNO""           AS CjcNo,
            K.""NAME1""           AS Customer,
            JC.""PMATN""          AS StyleCode,
            M.""MAKTX""           AS StyleDesc,
            SOCOL.""COLORTEXT""   AS Color,
            D.""SOSIZE""          AS Size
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


        public async Task<string> CreateInspectionAsync(string bndId, int tpcs, int actualPcs, string inspectorId)
        {
            var inspId = await GetNextInspIdAsync();
            var cpuDt = DateTime.Now.ToString("yyyyMMdd");

            const string sql = @"
        INSERT INTO saphanadb.""ZPP_VS_INSP""
        (""INSP_ID"", ""BNDID"", ""TPCS"", ""ACTUALPCS"", ""REMARKS"", ""CPUDT"", ""USNAM"")
        VALUES (:inspId, :bndId, :tpcs, :actualPcs, '', :cpuDt, :inspectorId)";

            await _factory.WithConnectionAsync(async conn =>
                await conn.ExecuteAsync(sql, new { inspId, bndId, tpcs, actualPcs, cpuDt, inspectorId }));

            return inspId;
        }

        public async Task InsertPiecesAsync(string inspId, int pieceCount)
        {
            const string insertSql = @"
        INSERT INTO saphanadb.""ZPP_VS_INSPPCS"" 
        (""INSPIECE_ID"", ""INSP_ID"", ""PIECE_NO"", ""PIECE_DESC"")
        VALUES (:inspieceId, :inspId, :pieceNo, :desc)";

            const string maxSql = @"
        SELECT COALESCE(MAX(CAST(""INSPIECE_ID"" AS INT)), 0)
        FROM saphanadb.""ZPP_VS_INSPPCS""";

            await _factory.WithConnectionAsync(async conn =>
            {
                using var tran = conn.BeginTransaction();
                try
                {
                    // 1. Get current maximum once (will not see uncommitted inserts from this transaction)
                    int currentMax = await conn.ExecuteScalarAsync<int>(maxSql, transaction: tran);

                    for (int i = 1; i <= pieceCount; i++)
                    {
                        int nextId = currentMax + i;
                        var inspieceId = nextId.ToString("D10"); // 10-digit zero-padded
                        var desc = $"Piece {i}";
                        await conn.ExecuteAsync(insertSql,
                            new { inspieceId, inspId, pieceNo = i, desc }, tran);
                    }
                    tran.Commit();
                }
                catch
                {
                    tran.Rollback();
                    throw;
                }
            });
        }

        public async Task<List<PieceDto>> GetPiecesByInspectionAsync(string inspId, string lineId)
        {
            // Query 1: Get all pieces
            const string piecesSql = @"
    SELECT ""INSPIECE_ID"" AS InspieceId,    
           ""PIECE_NO""     AS PieceNo,
           ""PIECE_DESC""   AS PieceDesc
    FROM saphanadb.""ZPP_VS_INSPPCS""
    WHERE ""INSP_ID"" = :inspId
    ORDER BY ""PIECE_NO""";

            var pieces = (await _factory.WithConnectionAsync(async conn =>
                (await conn.QueryAsync<PieceDto>(piecesSql, new { inspId })).ToList())).ToList();

            //  Early return if no pieces (prevents empty IN clause)
            if (!pieces.Any()) return pieces;

            //  Filter out null/empty InspieceId values BEFORE passing to Dapper
            var pieceIds = pieces
                .Select(p => p.InspieceId)
                .Where(id => !string.IsNullOrEmpty(id))
                .Distinct()
                .ToList();

            //  If no valid IDs after filtering, just return pieces with empty faults
            if (!pieceIds.Any())
            {
                foreach (var piece in pieces)
                    piece.Faults = new List<FaultAssignmentDto>();
                return pieces;
            }

            // Query 2: Get ALL faults for ALL valid pieces in ONE query
            const string faultsSql = @"
SELECT 
    PF.""INSPIECE_ID"" AS InspieceId,
    PF.""FAULT_ID"" AS FaultId,
 PF.""STATUS"" AS Status,
    F.""FAULT_NAME"" AS FaultName,
    PF.""OPERATION_ID"" AS OperationId,
    O.""OPERATION_NAME"" AS OperationName,
    E.""EMP_ID"" AS EmployeeId,
    EM.""EMPNAME"" AS EmployeeName           
FROM saphanadb.""ZPP_VS_PCFAULT"" PF
INNER JOIN saphanadb.""ZPP_VS_FAULTS"" F 
    ON F.""FAULT_ID"" = PF.""FAULT_ID""
LEFT JOIN saphanadb.""ZPP_VS_OPERATION"" O
    ON O.""OPERATION_ID"" = PF.""OPERATION_ID""
LEFT JOIN (
    SELECT ""EMP_ID"", ""OPERATION_ID"", ""LINE_ID"",
        ROW_NUMBER() OVER (
            PARTITION BY ""OPERATION_ID"", ""LINE_ID"" 
            ORDER BY ""SCAN_IN_TIME"" DESC
        ) AS rn
    FROM saphanadb.""ZPP_VS_EMP_SCNLG""
    WHERE ""LINE_ID"" = :lineId1              
) E ON E.""OPERATION_ID"" = PF.""OPERATION_ID"" AND E.""LINE_ID"" = :lineId2 AND E.rn = 1
LEFT JOIN saphanadb.""ZPP_EMPLIST"" EM
    ON EM.""EMPNO"" = E.""EMP_ID""
WHERE PF.""INSPIECE_ID"" IN :pieceIds";

            var allFaults = await _factory.WithConnectionAsync(async conn =>
     await conn.QueryAsync<FaultAssignmentDto>(faultsSql, new { pieceIds, lineId1 = lineId, lineId2 = lineId }));
            // Group faults by piece in memory (O(n) operation)
            var faultsByPiece = allFaults
                .Where(f => !string.IsNullOrEmpty(f.InspieceId))
                .GroupBy(f => f.InspieceId)
                .ToDictionary(g => g.Key, g => g.ToList());

            // Assign faults to each piece
            foreach (var piece in pieces)
            {
                piece.Faults = !string.IsNullOrEmpty(piece.InspieceId) &&
                               faultsByPiece.TryGetValue(piece.InspieceId, out var faults)
                    ? faults
                    : new List<FaultAssignmentDto>();
            }

            return pieces;
        }
        public async Task<bool> InspectionExistsForBundleAsync(string bndId)
        {
            const string sql = @"
        SELECT COUNT(1)
        FROM saphanadb.""ZPP_VS_INSP""
        WHERE ""BNDID"" = :bndId";

            int count = await _factory.WithConnectionAsync(async conn =>
                await conn.ExecuteScalarAsync<int>(sql, new { bndId }));
            return count > 0;
        }


        //public async Task AssignFaultAsync(string inspieceId, string faultId, string operationId)
        //{
        //    var pfId = Guid.NewGuid().ToString("N").Substring(0, 10).ToUpper();
        //    const string sql = @"
        //        INSERT INTO saphanadb.""ZPP_VS_PCFAULT"" 
        //        (""PF_ID"", ""INSPIECE_ID"", ""FAULT_ID"", ""OPERATION_ID"")
        //        VALUES (:pfId, :inspieceId, :faultId, :operationId)";

        //    await _factory.WithConnectionAsync(async conn =>
        //        await conn.ExecuteAsync(sql, new { pfId, inspieceId, faultId, operationId }));
        //}
        public async Task AssignFaultAsync(string inspieceId, string faultId, string operationId)
        {
            var pfId = await GetNextPfIdAsync();  
            const string sql = @"
        INSERT INTO saphanadb.""ZPP_VS_PCFAULT"" 
        (""PF_ID"", ""INSPIECE_ID"", ""FAULT_ID"", ""OPERATION_ID"")
        VALUES (:pfId, :inspieceId, :faultId, :operationId)";

            await _factory.WithConnectionAsync(async conn =>
                await conn.ExecuteAsync(sql, new { pfId, inspieceId, faultId, operationId }));
        }
      
        public async Task<List<FaultDto>> GetFaultsAsync()
        {
            const string sql = @"SELECT ""FAULT_ID"" AS FaultId, ""FAULT_NAME"" AS FaultName 
                                 FROM saphanadb.""ZPP_VS_FAULTS"" ORDER BY ""FAULT_ID""";
            return (await _factory.WithConnectionAsync(async conn =>
                (await conn.QueryAsync<FaultDto>(sql)).ToList())).ToList();
        }

        // Get the actual pieces count for an inspection
        public async Task<int> GetInspectionActualPcsAsync(string inspId)
        {
            const string sql = @"
        SELECT ""ACTUALPCS""
        FROM saphanadb.""ZPP_VS_INSP""
        WHERE ""INSP_ID"" = :inspId
        LIMIT 1";
            return await _factory.WithConnectionAsync(conn =>
                conn.QueryFirstOrDefaultAsync<int>(sql, new { inspId }));
        }

        // Update the actual pieces count
        public async Task UpdateInspectionActualPcsAsync(string inspId, int actualPcs)
        {
            const string sql = @"
        UPDATE saphanadb.""ZPP_VS_INSP""
        SET ""ACTUALPCS"" = :actualPcs
        WHERE ""INSP_ID"" = :inspId";
            await _factory.WithConnectionAsync(conn =>
                conn.ExecuteAsync(sql, new { inspId, actualPcs }));
        }

        // Update the status and closure date for all fault rows of a piece
        // (or you can store a single piece status in a dedicated row – here we update all faults)
        //public async Task UpdatePieceFaultStatusAsync(string inspieceId, string status)
        //{
        //    var cpuDt = DateTime.Now.ToString("yyyyMMddHHmmss");  // 14 digits
        //    const string sql = @"
        //UPDATE saphanadb.""ZPP_VS_PCFAULT""
        //SET ""STATUS"" = :status, ""CLCPUDT"" = :cpuDt
        //WHERE ""INSPIECE_ID"" = :inspieceId";
        //    await _factory.WithConnectionAsync(conn =>
        //        conn.ExecuteAsync(sql, new { inspieceId, status, cpuDt }));
        //}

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
        public async Task<List<OperationDto>> GetOperationsForLineAsync(string lineId)
        {
           
            const string sql = @"
               SELECT DISTINCT 
   E.Operation_id as OperationId,
    O.""OPERATION_NAME"" AS OperationName

FROM saphanadb.""ZPP_VS_EMP_SCNLG"" E

LEFT JOIN saphanadb.""ZPP_VS_OPERATION"" O
    ON E.""OPERATION_ID"" = O.""OPERATION_ID""

WHERE E.""LINE_ID"" = :lineId

ORDER BY E.""OPERATION_ID""";



            return (await _factory.WithConnectionAsync(async conn =>
                (await conn.QueryAsync<OperationDto>(sql, new { lineId })).ToList())).ToList();
        }

      
        public async Task<EmployeeDto> GetEmployeeForOperationAsync(string lineId, string operationId)
        {
            const string sql = @"
        SELECT 
            E.""EMP_ID""              AS EmployeeId,
            EM.""EMPNAME""            AS EmployeeName  
        FROM saphanadb.""ZPP_VS_EMP_SCNLG"" E
        LEFT JOIN saphanadb.""ZPP_EMPLIST"" EM 
            ON EM.""EMPNO"" = E.""EMP_ID""    
        WHERE E.""LINE_ID"" = :lineId
         AND E.""OPERATION_ID"" = :operationId
        ORDER BY E.""SCAN_IN_TIME"" DESC
        LIMIT 1";

            return await _factory.WithConnectionAsync(async conn =>
                await conn.QueryFirstOrDefaultAsync<EmployeeDto>(sql, new { lineId, operationId }));
        }
       

        private async Task<string> GetNextInspIdAsync()
        {
            const string sql = @"
        SELECT COALESCE(MAX(CAST(""INSP_ID"" AS INT)), 0) + 1
        FROM saphanadb.""ZPP_VS_INSP""";

            int nextId = await _factory.WithConnectionAsync(async conn =>
                await conn.ExecuteScalarAsync<int>(sql));

            return nextId.ToString("D10");  
        }

        private async Task<string> GetNextInspieceIdAsync()
        {
            const string sql = @"
        SELECT COALESCE(MAX(CAST(""INSPIECE_ID"" AS INT)), 0) + 1
        FROM saphanadb.""ZPP_VS_INSPPCS""";

            int nextId = await _factory.WithConnectionAsync(async conn =>
                await conn.ExecuteScalarAsync<int>(sql));

            return nextId.ToString("D10");
        }
        public async Task<string> GetLatestInspectionIdAsync(string bndId)
        {
            const string sql = @"
        SELECT ""INSP_ID""
        FROM saphanadb.""ZPP_VS_INSP""
        WHERE ""BNDID"" = :bndId
        ORDER BY ""CPUDT"" DESC
        LIMIT 1";

            return await _factory.WithConnectionAsync(conn =>
                conn.QueryFirstOrDefaultAsync<string>(sql, new { bndId }));
        }
        private async Task<string> GetNextPfIdAsync()
        {
            const string sql = @"
        SELECT COALESCE(MAX(CAST(""PF_ID"" AS INT)), 0) + 1
        FROM saphanadb.""ZPP_VS_PCFAULT""";

            int nextId = await _factory.WithConnectionAsync(async conn =>
                await conn.ExecuteScalarAsync<int>(sql));

            return nextId.ToString("D10");
        }
    }
}