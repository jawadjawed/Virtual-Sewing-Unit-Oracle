using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.QC;

namespace Virtual_Sweing_Unit_Web_Based.Data.Repository
{
    public class QCRepository(IApplicationDbContext db)
    {
        private readonly IApplicationDbContext _db = db;

        // ===================== BUNDLE =====================
        // Header details: same joins as ScannedSelect in SapHanaDataAccess
        public async Task<BarcodeDetailsDto?> GetBundleDetailsAsync(string bndId)
        {
            // CHILD_BARCODE is numeric; text input would raise ORA-01722
            if (!decimal.TryParse(bndId?.Trim(), out _)) return null;

            // SIZE is a reserved word in Oracle, so that alias must be quoted
            const string sql = @"
                SELECT
                    TO_CHAR(DD.CHILD_BARCODE)                   AS BndId,
                    DD.GQUANTITY                                AS Tpcs,
                    TO_CHAR(DI.LINE_CODE)                       AS LineId,
                    VL.LINE_NAME                                AS LineName,
                    TO_CHAR(DI.CUT_NO)                          AS RngId,
                    TO_CHAR(LM.TRNO)                            AS CjcNo,
                    CRM_VALIDATIONS.customerid(WM.CUSTOMERID)   AS Customer,
                    TO_CHAR(LM.STYLECODE)                       AS StyleCode,
                    S.NAME                                      AS StyleDesc,
                    CRM_VALIDATIONS.colorid(LM.COLOUR)          AS Color,
                    CRM_VALIDATIONS.sizeid(DD.SIZEID)           AS ""Size""
                FROM INDUCTION_DTL2 DD
                JOIN INDUCTION_MST M
                  ON M.INDUCTION_NO = DD.INDUCTION_NO
                 AND M.LOCKED_FLAG = 'Y'
                JOIN INDUCTION_DTL1 DI
                  ON DI.INDUCTION_NO = DD.INDUCTION_NO
                 AND DI.INDUCTION_ROWID = DD.INDUCTION_ROWID
                LEFT JOIN ZPP_VS_LINE VL
                  ON VL.LINE_ID = DI.LINE_CODE
                 AND VL.WERKS = :werks
                LEFT JOIN (SELECT CUT_NO, MAX(MARKER_NO) AS MARKER_NO
                             FROM CUT_BUNDLE_MST
                            GROUP BY CUT_NO) BM
                  ON BM.CUT_NO = DD.CUT_NO
                LEFT JOIN LOT_PLAN_MST LM ON LM.TRNO = BM.MARKER_NO
                LEFT JOIN WOMST WM ON WM.WO# = LM.WO
                LEFT JOIN STYLES S ON S.STYLECODE = LM.STYLECODE
                WHERE DD.CHILD_BARCODE = :bndId
                  AND DD.ST_INLINE_DATED IS NOT NULL
                  AND NVL(DD.STATUS, '-') <> 'X'
                ORDER BY DD.ST_INLINE_DATED DESC
                FETCH FIRST 1 ROWS ONLY";

            return await _db.QueryFirstOrDefaultAsync<BarcodeDetailsDto>(
                sql, new { bndId = bndId!.Trim(), werks = SapHanaDataAccess.Werks });
        }

        // ===================== INSPECTION =====================
        public Task<string> CreateInspectionAsync(string bndId, int tpcs, int actualPcs,
            string inspectorId, string eby, string eip)
        {
            return _db.InTransactionAsync(async () =>
            {
                await LockAsync("ZPP_VS_INSP");
                await LockAsync("ZPP_VS_INSPPCS");

                if (await _db.ExecuteScalarAsync<int>(
                        "SELECT COUNT(1) FROM ZPP_VS_INSP WHERE BNDID = :bndId", new { bndId }) > 0)
                    throw new InvalidOperationException($"Bundle {bndId} has already been inspected.");

                var inspId = (await _db.ExecuteScalarAsync<int>(
                    "SELECT NVL(MAX(TO_NUMBER(INSP_ID)), 0) + 1 FROM ZPP_VS_INSP")).ToString("D10");

                const string insertSql = @"
                    INSERT INTO ZPP_VS_INSP
                        (INSP_ID, BNDID, TPCS, ACTUALPCS, REJECT_PCS, REMARKS, EIP, EBY, EDAT)
                    VALUES
                        (:inspId, :bndId, :tpcs, :actualPcs, 0, ' ', :eip, :eby, SYSDATE)";

                await _db.ExecuteAsync(insertSql,
                    new { inspId, bndId, tpcs, actualPcs, eip, eby });

                await InsertPieceRowsAsync(inspId, 1, actualPcs);
                return inspId;
            });
        }

        public Task<AddPiecesResultDto> AddPiecesAsync(string inspId, int count, int maxPcs)
        {
            return _db.InTransactionAsync(async () =>
            {
                await LockAsync("ZPP_VS_INSP");
                await LockAsync("ZPP_VS_INSPPCS");

                int existing = await GetPieceCountAsync(inspId);
                int remaining = maxPcs - existing;

                if (remaining <= 0)
                    throw new InvalidOperationException("All pieces of this bundle are already inspected.");
                if (count > remaining)
                    throw new InvalidOperationException($"Only {remaining} piece(s) can be added.");

                int lastPieceNo = await _db.ExecuteScalarAsync<int>(
                    "SELECT NVL(MAX(PIECE_NO), 0) FROM ZPP_VS_INSPPCS WHERE INSP_ID = :inspId", new { inspId });
                var added = await InsertPieceRowsAsync(inspId, lastPieceNo + 1, count);

                int actualPcs = existing + count;
                await _db.ExecuteAsync(
                    "UPDATE ZPP_VS_INSP SET ACTUALPCS = :actualPcs WHERE INSP_ID = :inspId",
                    new { actualPcs, inspId });

                return new AddPiecesResultDto { InspId = inspId, ActualPcs = actualPcs, Pieces = added };
            });
        }

        // Saves faults, rejections and the rejection count in one transaction
        //public Task<int> CompleteInspectionAsync(CompleteInspectionRequest request)
        //{
        //    return _db.InTransactionAsync(async () =>
        //    {
        //        await LockAsync("ZPP_VS_PCFAULT");

        //        var validIds = (await _db.QueryAsync<string>(
        //            "SELECT INSPIECE_ID FROM ZPP_VS_INSPPCS WHERE INSP_ID = :InspId",
        //            new { request.InspId })).ToHashSet();

        //        if (request.Faults.Any(f => !validIds.Contains(f.InspieceId)) ||
        //            request.RejectedPieceIds.Any(id => !validIds.Contains(id)))
        //            throw new InvalidOperationException("A piece does not belong to this inspection.");

        //        foreach (var f in request.Faults)
        //            await InsertFaultAsync(f.InspieceId, f.FaultId, f.OperationId);

        //        int rejected = request.RejectedPieceIds.Distinct().Count();

        //        await _db.ExecuteAsync(@"
        //    UPDATE ZPP_VS_INSP
        //    SET REJECT_PCS = LEAST(NVL(REJECT_PCS, 0) + :rejected, ACTUALPCS),
        //        EDAT = SYSDATE
        //    WHERE INSP_ID = :InspId",
        //            new { rejected, request.InspId });

        //        if (!string.IsNullOrWhiteSpace(request.Remarks))
        //            await _db.ExecuteAsync(
        //                "UPDATE ZPP_VS_INSP SET REMARKS = :Remarks WHERE INSP_ID = :InspId",
        //                new { request.Remarks, request.InspId });

        //        return await GetRejectedPieceCountAsync(request.InspId);
        //    });
        //}
        public Task<int> CompleteInspectionAsync(CompleteInspectionRequest request)
        {
            return _db.InTransactionAsync(async () =>
            {
                await LockAsync("ZPP_VS_PCFAULT");
                var validIds = (await _db.QueryAsync<string>(
                    @"SELECT INSPIECE_ID
      FROM ZPP_VS_INSPPCS
      WHERE INSP_ID = :InspId",
                    new { request.InspId }))
                    .Select(id => id?.Trim().TrimStart('0'))
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                var invalidFaultIds = request.Faults
                    .Where(f => !validIds.Contains(
                        f.InspieceId?.Trim().TrimStart('0') ?? ""))
                    .Select(f => f.InspieceId)
                    .Distinct()
                    .ToList();

                var invalidRejectedIds = request.RejectedPieceIds
                    .Where(id => !validIds.Contains(
                        id?.Trim().TrimStart('0') ?? ""))
                    .Distinct()
                    .ToList();

                if (invalidFaultIds.Any() || invalidRejectedIds.Any())
                {
                    throw new InvalidOperationException(
                        $"Piece validation failed for InspId: {request.InspId}. " +
                        $"Invalid Fault IDs: [{string.Join(", ", invalidFaultIds)}]. " +
                        $"Invalid Rejected IDs: [{string.Join(", ", invalidRejectedIds)}]");
                }

                foreach (var f in request.Faults)
                    await InsertFaultAsync(request.InspId, f.InspieceId, f.FaultId, f.OperationId);

                int rejected = request.RejectedPieceIds
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Count();

                await _db.ExecuteAsync(@"
            UPDATE ZPP_VS_INSP
            SET REJECT_PCS = LEAST(NVL(REJECT_PCS, 0) + :rejected, ACTUALPCS),
                EDAT = SYSDATE
            WHERE INSP_ID = :InspId",
                    new { rejected, request.InspId });

                if (!string.IsNullOrWhiteSpace(request.Remarks))
                {
                    await _db.ExecuteAsync(
                        "UPDATE ZPP_VS_INSP SET REMARKS = :Remarks WHERE INSP_ID = :InspId",
                        new { request.Remarks, request.InspId });
                }

                return await GetRejectedPieceCountAsync(request.InspId);
            });
        }
        // INSP_ID is sequential; EDAT changes on edits, so it is not used for ordering
        public Task<string?> GetLatestInspectionIdAsync(string bndId) =>
            _db.QueryFirstOrDefaultAsync<string>(@"
                SELECT INSP_ID FROM ZPP_VS_INSP
                WHERE BNDID = :bndId
                ORDER BY INSP_ID DESC
                FETCH FIRST 1 ROWS ONLY", new { bndId });

        public Task<int> GetInspectionActualPcsAsync(string inspId) =>
            _db.QueryFirstOrDefaultAsync<int>(
                "SELECT ACTUALPCS FROM ZPP_VS_INSP WHERE INSP_ID = :inspId", new { inspId });

        public Task<int> GetPieceCountAsync(string inspId) =>
            _db.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM ZPP_VS_INSPPCS WHERE INSP_ID = :inspId", new { inspId });

        public Task<int> GetDefectivePieceCountAsync(string inspId) =>
            _db.ExecuteScalarAsync<int>(@"
                SELECT COUNT(DISTINCT P.INSPIECE_ID)
                FROM ZPP_VS_INSPPCS P
                INNER JOIN ZPP_VS_PCFAULT F ON F.INSPIECE_ID = P.INSPIECE_ID
                WHERE P.INSP_ID = :inspId", new { inspId });

        public Task<int> GetRejectedPieceCountAsync(string inspId) =>
            _db.ExecuteScalarAsync<int>(
                "SELECT NVL(MAX(REJECT_PCS), 0) FROM ZPP_VS_INSP WHERE INSP_ID = :inspId", new { inspId });

        // ===================== PIECES =====================
        public async Task<List<PieceDto>> GetPiecesByInspectionAsync(string inspId, string lineId)
        {
            var pieces = (await _db.QueryAsync<PieceDto>(@"
                SELECT INSPIECE_ID AS InspieceId, PIECE_NO AS PieceNo, PIECE_DESC AS PieceDesc
                FROM ZPP_VS_INSPPCS
                WHERE INSP_ID = :inspId
                ORDER BY PIECE_NO", new { inspId })).ToList();

            const string faultsSql = @"
    SELECT
        PF.INSPIECE_ID           AS InspieceId,
        PF.FAULT_ID              AS FaultId,
     
        F.FAULT_NAME             AS FaultName,
        PF.OPERATION_ID          AS OperationId,
        O.OP_NAME                AS OperationName,
        TO_CHAR(E.EMP_ID)        AS EmployeeId,
        EM.EMPNAME               AS EmployeeName
    FROM ZPP_VS_INSPPCS P
    INNER JOIN ZPP_VS_PCFAULT PF ON PF.INSPIECE_ID = P.INSPIECE_ID
    INNER JOIN ZPP_VS_FAULTS F ON F.FAULT_ID = PF.FAULT_ID
    LEFT JOIN ZPP_VS_OP_MASTER O ON TO_CHAR(O.OP_M_ID) = PF.OPERATION_ID
    LEFT JOIN (
        SELECT EMP_ID, OPERATION_ID,
            ROW_NUMBER() OVER (PARTITION BY OPERATION_ID ORDER BY SCAN_IN_TIME DESC) AS RN
        FROM ZPP_VS_EMP_SCNLG
        WHERE FLOW = :lineId
    ) E ON E.OPERATION_ID = PF.OPERATION_ID AND E.RN = 1
    LEFT JOIN ZPP_EMPLIST EM ON EM.EMPNO = E.EMP_ID
    WHERE P.INSP_ID = :inspId";

            var faults = (await _db.QueryAsync<FaultAssignmentDto>(faultsSql, new { inspId, lineId }))
                .ToLookup(f => f.InspieceId);

            foreach (var piece in pieces)
                piece.Faults = faults[piece.InspieceId].ToList();

            return pieces;
        }

        // ===================== FAULTS =====================
        public async Task<List<FaultDto>> GetFaultsAsync() =>
            (await _db.QueryAsync<FaultDto>(
                "SELECT FAULT_ID AS FaultId, FAULT_NAME AS FaultName FROM ZPP_VS_FAULTS ORDER BY FAULT_ID"))
            .ToList();

        // Used by the Edit screen and by Save; keeps REJECT_PCS and EDAT in step
        //public Task UpdatePieceFaultStatusAsync(string inspieceId, string status)
        //{
        //    return _db.InTransactionAsync(async () =>
        //    {
        //        await _db.ExecuteAsync(@"
        //            UPDATE ZPP_VS_PCFAULT
        //            SET STATUS = :status
        //            WHERE INSPIECE_ID = :inspieceId
        //              AND NVL(STATUS, ' ') <> :currentStatus",
        //            new { status, inspieceId, currentStatus = status ?? " " });

        //        var inspId = await _db.QueryFirstOrDefaultAsync<string>(
        //            "SELECT INSP_ID FROM ZPP_VS_INSPPCS WHERE INSPIECE_ID = :inspieceId", new { inspieceId });

        //        if (inspId is not null)
        //        {
        //            await _db.ExecuteAsync(
        //                "UPDATE ZPP_VS_INSP SET EDAT = SYSDATE WHERE INSP_ID = :inspId", new { inspId });
        //            await RefreshRejectCountAsync(inspId);
        //        }
        //        return true;
        //    });
        //}
        public Task UpdatePieceFaultStatusAsync(string inspieceId, string status) =>
    throw new InvalidOperationException("Changing a fault status is not supported: there is no status column.");
        // ===================== OPERATIONS / EMPLOYEE =====================
        public async Task<List<OperationDto>> GetOperationsForLineAsync(string lineId) =>
    [.. (await _db.QueryAsync<OperationDto>(@"
        SELECT TO_CHAR(E.OPERATION_ID) AS OperationId, O.OP_NAME AS OperationName
        FROM ZPP_VS_EMP_SCNLG E
        LEFT JOIN ZPP_VS_OP_MASTER O ON TO_CHAR(O.OP_M_ID) = TO_CHAR(E.OPERATION_ID)
        WHERE E.FLOW = :lineId
        GROUP BY E.OPERATION_ID, O.OP_NAME
        ORDER BY E.OPERATION_ID", new { lineId }))];

        public Task<EmployeeDto?> GetEmployeeForOperationAsync(string lineId, string operationId) =>
            _db.QueryFirstOrDefaultAsync<EmployeeDto>(@"
        SELECT TO_CHAR(E.EMP_ID) AS EmployeeId, EM.EMPNAME AS EmployeeName
        FROM ZPP_VS_EMP_SCNLG E
        LEFT JOIN ZPP_EMPLIST EM ON EM.EMPNO = E.EMP_ID
        WHERE E.FLOW = :lineId AND E.OPERATION_ID = :operationId
        ORDER BY E.SCAN_IN_TIME DESC
        FETCH FIRST 1 ROWS ONLY", new { lineId, operationId });

        // ===================== HELPERS =====================
        // Held until commit/rollback, so MAX + 1 is safe. Readers are not blocked.
        private Task LockAsync(string table) =>
            _db.ExecuteAsync($"LOCK TABLE {table} IN EXCLUSIVE MODE WAIT 10");

        // A piece is rejected when any of its faults is C or B-C
        private Task RefreshRejectCountAsync(string inspId) =>
            _db.ExecuteAsync(@"
                UPDATE ZPP_VS_INSP
                SET REJECT_PCS = (
                    SELECT COUNT(DISTINCT P.INSPIECE_ID)
                    FROM ZPP_VS_INSPPCS P
                    INNER JOIN ZPP_VS_PCFAULT F ON F.INSPIECE_ID = P.INSPIECE_ID
                    WHERE P.INSP_ID = :inspId AND F.STATUS IN ('C', 'B-C'))
                WHERE INSP_ID = :inspId", new { inspId });

        // Call only inside a transaction that has locked ZPP_VS_PCFAULT
        private async Task InsertFaultAsync(string inspId, string inspieceId, string faultId, string operationId)
        {
            var args = new { inspId, inspieceId, faultId, operationId };

            if (await _db.ExecuteScalarAsync<int>(@"
                    SELECT COUNT(1) FROM ZPP_VS_PCFAULT
                    WHERE INSP_ID = :inspId AND INSPIECE_ID = :inspieceId AND FAULT_ID = :faultId
                      AND OPERATION_ID = :operationId", args) > 0)
                return;

            var pfId = (await _db.ExecuteScalarAsync<int>(
                "SELECT NVL(MAX(TO_NUMBER(PF_ID)), 0) + 1 FROM ZPP_VS_PCFAULT")).ToString("D10");

            await _db.ExecuteAsync(@"
                INSERT INTO ZPP_VS_PCFAULT (PF_ID,INSP_ID, INSPIECE_ID, FAULT_ID, OPERATION_ID)
                VALUES (:pfId, :inspId, :inspieceId, :faultId, :operationId)",
                new { pfId, inspId, inspieceId, faultId, operationId });
        }

        private async Task<List<PieceDto>> InsertPieceRowsAsync(string inspId, int firstPieceNo, int count)
        {
            int maxId = await _db.ExecuteScalarAsync<int>(
                "SELECT NVL(MAX(TO_NUMBER(INSPIECE_ID)), 0) FROM ZPP_VS_INSPPCS");
            var added = new List<PieceDto>();

            for (int i = 0; i < count; i++)
            {
                var inspieceId = (maxId + i + 1).ToString("D10");
                var pieceNo = firstPieceNo + i;
                var pieceDesc = $"Piece {pieceNo}";

                // :desc is a reserved word in Oracle, hence :pieceDesc
                await _db.ExecuteAsync(@"
                    INSERT INTO ZPP_VS_INSPPCS (INSPIECE_ID, INSP_ID, PIECE_NO, PIECE_DESC)
                    VALUES (:inspieceId, :inspId, :pieceNo, :pieceDesc)",
                    new { inspieceId, inspId, pieceNo, pieceDesc });

                added.Add(new PieceDto
                {
                    InspieceId = inspieceId,
                    PieceNo = pieceNo,
                    PieceDesc = pieceDesc,
                    Faults = []
                });
            }

            return added;
        }
    }
}