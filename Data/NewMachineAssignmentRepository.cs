using Dapper;
using Virtual_Sweing_Unit_Web_Based.Helpers;
using Virtual_Sweing_Unit_Web_Based.Models.DTO;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.NewOperation;

namespace Virtual_Sweing_Unit_Web_Based.Data
{
    public class MachineAssignmentEnriched
    {
        public string MlomId { get; set; } = string.Empty;
        public string AsgId { get; set; } = string.Empty;
        public string MdlOpId { get; set; } = string.Empty;
        public int SeqOrdr { get; set; }
        public string OpName { get; set; } = string.Empty;
        public string MachineId { get; set; } = string.Empty;
        public string? MachineName { get; set; }
        public string? MachineTagNo { get; set; }
        public string? MachineModel { get; set; }
        public DateTime? CreatedDate { get; set; }
        public string IsAddMch { get; set; } = string.Empty;
    }

    public interface INewMachineAssignmentRepository
    {
        Task<IEnumerable<MachineAssignmentEnriched>> GetByAssignmentAsync(string asgId);
        Task<IEnumerable<VsMachine>> GetAvailableMachinesAsync(string asgId, string? machineType);
        Task<bool> IsMachineAssignedAsync(string machineId);
        Task<ModelOperationMachine> AssignAsync(ModelOperationMachine assignment);
        Task UnassignAsync(string mlomId);
        Task<MachineAssignmentSearchDto?> SearchMachineAssignmentAsync(string machineTagNo);
        Task<int> CloseStaleMappingsForMachineAsync(string machineId);
        Task<int> CloseAllStaleMappingsAsync();
    }

    public class NewMachineAssignmentRepository : INewMachineAssignmentRepository
    {
        private readonly IApplicationDbContext _db;
        private readonly ILogger<NewMachineAssignmentRepository> _logger;
        private readonly IClientInfoProvider _client;

        public NewMachineAssignmentRepository(IApplicationDbContext db,
            ILogger<NewMachineAssignmentRepository> logger, IClientInfoProvider client)
        {
            _db = db;
            _logger = logger;
            _client = client;
        }

        // A mapping is stale when the machine's current line differs from the assignment's line.
        // Oracle: LTRIM(..,'0') of '0000000000' is NULL, so a free machine never equals a line -> stale.
        private const string StaleCondition = @"
              ma.end_date IS NULL
          AND NOT EXISTS (
                SELECT 1
                FROM zpp_vs_machines mc, zpp_vs_model_asg a
                WHERE mc.machine_id   = ma.machine_id
                  AND a.assignment_id = ma.asg_id
                  AND LTRIM(TRIM(TO_CHAR(mc.current_id)), '0')
                    = LTRIM(TRIM(TO_CHAR(a.flow)), '0'))";

        /// <summary>
        /// Called by LineRepository inside its InTransactionAsync block, after the current_id update.
        /// </summary>
        public static Task<int> CloseStaleMappingsAsync(IApplicationDbContext db, string machineId,
            string? mby = null, string? mip = null)
        {
            const string sql = @"
                UPDATE zpp_vs_mdlopmach ma
                   SET end_date = SYSDATE, mdat = SYSDATE,
                       mby = NVL(:mby, ma.mby), mip = NVL(:mip, ma.mip)
                 WHERE ma.machine_id = TO_NUMBER(:machineId)
                   AND " + StaleCondition;

            return db.ExecuteAsync(sql, new { mby, mip, machineId });
        }

        public async Task<int> CloseStaleMappingsForMachineAsync(string machineId)
        {
            var closed = await CloseStaleMappingsAsync(
                _db, machineId, TryGetEmployeeId(), _client.GetIpAddress());
            if (closed > 0)
                _logger.LogInformation("Closed {Count} stale mapping(s) for moved machine {MachineId}",
                    closed, machineId);
            return closed;
        }

        public async Task<int> CloseAllStaleMappingsAsync()
        {
            const string sql = @"
                UPDATE zpp_vs_mdlopmach ma
                   SET end_date = SYSDATE, mdat = SYSDATE,
                       mby = NVL(:mby, ma.mby), mip = NVL(:mip, ma.mip)
                 WHERE " + StaleCondition;

            var closed = await _db.ExecuteAsync(sql,
                new { mby = TryGetEmployeeId(), mip = _client.GetIpAddress() });
            _logger.LogInformation("Stale-mapping sweep closed {Count} row(s)", closed);
            return closed;
        }

        /// <summary>Open (current) machine assignments under a line assignment.</summary>
        public async Task<IEnumerable<MachineAssignmentEnriched>> GetByAssignmentAsync(string asgId)
        {
            const string sql = @"
                SELECT TO_CHAR(ma.mlom_id)    AS MlomId,
                       TO_CHAR(ma.asg_id)     AS AsgId,
                       TO_CHAR(ma.mdl_op_id)  AS MdlOpId,
                       mo.seq_ordr            AS SeqOrdr,
                       o.op_name              AS OpName,
                       TO_CHAR(ma.machine_id) AS MachineId,
                       mc.machine_name        AS MachineName,
                       mc.machine_tagno       AS MachineTagNo,
                       mc.machine_model       AS MachineModel,
                       TO_CHAR(NVL(ma.is_add_mach, 0)) AS IsAddMch,
                       ma.created_date        AS CreatedDate
                FROM zpp_vs_mdlopmach ma
                JOIN zpp_vs_modl_op_n mo ON mo.mdl_op_id = ma.mdl_op_id
                JOIN zpp_vs_op_master o  ON o.op_m_id = mo.op_m_id
                LEFT JOIN zpp_vs_machines mc ON mc.machine_id = ma.machine_id
                WHERE ma.asg_id = :asgId
                  AND ma.end_date IS NULL
                ORDER BY mo.seq_ordr";

            return await _db.QueryAsync<MachineAssignmentEnriched>(sql, new { asgId });
        }

        /// <summary>Machines on the assignment's line with no open assignment.</summary>
        public async Task<IEnumerable<VsMachine>> GetAvailableMachinesAsync(string asgId, string? machineType)
        {
            var sql = @"
                SELECT TO_CHAR(mc.machine_id)  AS MachineId,
                       TO_CHAR(mc.brand_id)    AS BrandId,
                       TO_CHAR(mc.type_id)     AS TypeId,
                       mc.machine_name         AS MachineName,
                       mc.machine_model        AS MachineModel,
                       mc.machine_tagno        AS MachineTagNo,
                       mc.machine_category     AS MachineCategory,
                       TO_CHAR(mc.current_id)  AS CurrentId
                FROM zpp_vs_machines mc
                WHERE LTRIM(TRIM(TO_CHAR(mc.current_id)), '0') =
                      (SELECT LTRIM(TRIM(TO_CHAR(a.flow)), '0')
                       FROM zpp_vs_model_asg a
                       WHERE a.assignment_id = :asgId)
                  AND NOT EXISTS (SELECT 1
                                  FROM zpp_vs_mdlopmach ma
                                  WHERE ma.machine_id = mc.machine_id
                                    AND ma.end_date IS NULL)";

            var parameters = new DynamicParameters();
            parameters.Add("asgId", asgId);

            if (!string.IsNullOrWhiteSpace(machineType))
            {
                sql += " AND UPPER(TRIM(TO_CHAR(mc.type_id))) = UPPER(TRIM(:machineType))";
                parameters.Add("machineType", machineType.Trim());
            }

            sql += " ORDER BY mc.machine_name";

            return await _db.QueryAsync<VsMachine>(sql, parameters);
        }

        /// <summary>True when the machine has an open assignment.</summary>
        public async Task<bool> IsMachineAssignedAsync(string machineId)
        {
            const string sql = @"
                SELECT COUNT(*)
                FROM zpp_vs_mdlopmach
                WHERE machine_id = :machineId AND end_date IS NULL";

            return await _db.ExecuteScalarAsync<int>(sql, new { machineId }) > 0;
        }

        /// <summary>Opens a new assignment: START_DATE = now, END_DATE = NULL.</summary>
        //public async Task<ModelOperationMachine> AssignAsync(ModelOperationMachine assignment)
        //{
        //    var addFlag = string.IsNullOrWhiteSpace(assignment.IsAddMch) ? "0" : assignment.IsAddMch.Trim();
        //    if (addFlag != "0" && addFlag != "1")
        //        throw new InvalidOperationException("Invalid machine assignment type.");

        //    var eby = _client.GetEmployeeId();
        //    var eip = _client.GetIpAddress();
        //    var now = DateTime.Now;

        //    var newId = await _db.InTransactionAsync(async () =>
        //    {
        //        // 1. Serialise concurrent assigns of the same machine
        //        var lockedMachine = await _db.ExecuteScalarAsync<string>(@"
        //            SELECT TO_CHAR(machine_id)
        //            FROM zpp_vs_machines
        //            WHERE machine_id = :machineId
        //            FOR UPDATE", new { machineId = assignment.MachineId });
        //        if (lockedMachine == null)
        //            throw new KeyNotFoundException($"Machine {assignment.MachineId} not found.");

        //        // 2. The line assignment must still be active
        //        var asgActive = await _db.ExecuteScalarAsync<int>(@"
        //            SELECT COUNT(*) FROM zpp_vs_model_asg
        //            WHERE assignment_id = :asgId AND is_active = '1'",
        //            new { asgId = assignment.AsgId });
        //        if (asgActive == 0)
        //            throw new InvalidOperationException(
        //                $"Assignment {assignment.AsgId} is not active; machines cannot be assigned to it.");

        //        // 3. The operation must belong to this assignment's model and be active
        //        var opOk = await _db.ExecuteScalarAsync<int>(@"
        //            SELECT COUNT(*)
        //            FROM zpp_vs_modl_op_n mo
        //            JOIN zpp_vs_model_asg a ON a.modle_master_id = mo.MDL_MASTER_ID
        //            WHERE mo.mdl_op_id = :mdlOpId
        //              AND a.assignment_id = :asgId
        //              AND UPPER(TRIM(mo.is_active)) IN ('1', 'Y', 'YES')",
        //            new { mdlOpId = assignment.MdlOpId, asgId = assignment.AsgId });
        //        if (opOk == 0)
        //            throw new InvalidOperationException(
        //                "This operation does not belong to the model of the selected assignment (or is inactive).");

        //        // 4. The machine must be on this assignment's line
        //        var onLine = await _db.ExecuteScalarAsync<int>(@"
        //            SELECT COUNT(*)
        //            FROM zpp_vs_machines mc
        //            WHERE mc.machine_id = :machineId
        //              AND LTRIM(TRIM(TO_CHAR(mc.current_id)), '0') =
        //                  (SELECT LTRIM(TRIM(TO_CHAR(a.flow)), '0')
        //                   FROM zpp_vs_model_asg a
        //                   WHERE a.assignment_id = :asgId)",
        //            new { machineId = assignment.MachineId, asgId = assignment.AsgId });
        //        if (onLine == 0)
        //            throw new InvalidOperationException(
        //                $"Machine {assignment.MachineId} is not on the line of this assignment.");

        //        // Lock before the checks below, so two users cannot both pass them
        //        await _db.ExecuteAsync("LOCK TABLE zpp_vs_mdlopmach IN EXCLUSIVE MODE WAIT 10");

        //        // 5. Machine must have no open assignment anywhere
        //        var machineTaken = await _db.ExecuteScalarAsync<int>(@"
        //            SELECT COUNT(*)
        //            FROM zpp_vs_mdlopmach
        //            WHERE machine_id = :machineId AND end_date IS NULL",
        //            new { machineId = assignment.MachineId });
        //        if (machineTaken > 0)
        //            throw new InvalidOperationException(
        //                $"Machine {assignment.MachineId} is already assigned to another operation.");

        //        // 6. Original vs additional machine validation
        //        var originalCount = await _db.ExecuteScalarAsync<int>(@"
        //            SELECT COUNT(*)
        //            FROM zpp_vs_mdlopmach
        //            WHERE asg_id = :asgId
        //              AND mdl_op_id = :mdlOpId
        //              AND end_date IS NULL
        //              AND NVL(is_add_mach, 0) = 0",
        //            new { asgId = assignment.AsgId, mdlOpId = assignment.MdlOpId });

        //        if (addFlag == "0" && originalCount > 0)
        //            throw new InvalidOperationException("This operation already has an original machine assigned.");
        //        if (addFlag == "1" && originalCount == 0)
        //            throw new InvalidOperationException("Assign an original machine to this operation first.");

        //        // 7. Insert (the table lock makes MAX + 1 safe)
        //        var id = await GenerateNextIdAsync("zpp_vs_mdlopmach", "mlom_id");

        //        await _db.ExecuteAsync(@"
        //            INSERT INTO zpp_vs_mdlopmach
        //                (mlom_id, asg_id, mdl_op_id, machine_id, eby, eip,
        //                 created_date, start_date, end_date, is_add_mach)
        //            VALUES
        //                (:id, :asgId, :mdlOpId, :machineId, :eby, :eip,
        //                 SYSDATE, SYSDATE, NULL, :isAddMch)",
        //            new
        //            {
        //                id,
        //                asgId = assignment.AsgId,
        //                mdlOpId = assignment.MdlOpId,
        //                machineId = assignment.MachineId,
        //                eby,
        //                eip,
        //                isAddMch = int.Parse(addFlag)
        //            });

        //        return id;
        //    });

        //    assignment.MlomId = newId;
        //    assignment.CreatedDate = now;
        //    _logger.LogInformation(
        //        "Assigned machine {MachineId} to model-operation {MdlOpId} (assignment {AsgId}) at {Start}",
        //        assignment.MachineId, assignment.MdlOpId, assignment.AsgId, now);
        //    return assignment;
        //}


        public async Task<ModelOperationMachine> AssignAsync(ModelOperationMachine assignment)
        {
            var addFlag = string.IsNullOrWhiteSpace(assignment.IsAddMch) ? "0" : assignment.IsAddMch.Trim();
            if (addFlag != "0" && addFlag != "1")
                throw new InvalidOperationException("Invalid machine assignment type.");

            var eby = _client.GetEmployeeId();
            var eip = _client.GetIpAddress();
            var now = DateTime.Now;

            var newId = await _db.InTransactionAsync(async () =>
            {
                // 1. Serialise concurrent assigns of the same machine
                var lockedMachine = await _db.ExecuteScalarAsync<string>(@"
                    SELECT TO_CHAR(machine_id)
                    FROM zpp_vs_machines
                    WHERE machine_id = :machineId
                    FOR UPDATE", new { machineId = assignment.MachineId });
                if (lockedMachine == null)
                    throw new KeyNotFoundException($"Machine {assignment.MachineId} not found.");

                // 2. The line assignment must still be active
                var asgActive = await _db.ExecuteScalarAsync<int>(@"
                    SELECT COUNT(*) FROM zpp_vs_model_asg
                    WHERE assignment_id = :asgId AND is_active = '1'",
                    new { asgId = assignment.AsgId });
                if (asgActive == 0)
                    throw new InvalidOperationException(
                        $"Assignment {assignment.AsgId} is not active; machines cannot be assigned to it.");

                // 3. The operation must belong to this assignment's model and be active
                var opOk = await _db.ExecuteScalarAsync<int>(@"
                    SELECT COUNT(*)
                    FROM zpp_vs_modl_op_n mo
                    JOIN zpp_vs_model_asg a ON a.modle_master_id = mo.MDL_MASTER_ID
                    WHERE mo.mdl_op_id = :mdlOpId
                      AND a.assignment_id = :asgId
                      ",
                    new { mdlOpId = assignment.MdlOpId, asgId = assignment.AsgId });
                if (opOk == 0)
                    throw new InvalidOperationException(
                        "This operation does not belong to the model of the selected assignment (or is inactive).");

                // 4. The machine must be on this assignment's line
                var onLine = await _db.ExecuteScalarAsync<int>(@"
                    SELECT COUNT(*)
                    FROM zpp_vs_machines mc
                    WHERE mc.machine_id = :machineId
                      AND LTRIM(TRIM(TO_CHAR(mc.current_id)), '0') =
                          (SELECT LTRIM(TRIM(TO_CHAR(a.flow)), '0')
                           FROM zpp_vs_model_asg a
                           WHERE a.assignment_id = :asgId)",
                    new { machineId = assignment.MachineId, asgId = assignment.AsgId });
                if (onLine == 0)
                    throw new InvalidOperationException(
                        $"Machine {assignment.MachineId} is not on the line of this assignment.");

                // Lock before the checks below, so two users cannot both pass them
                await _db.ExecuteAsync("LOCK TABLE zpp_vs_mdlopmach IN EXCLUSIVE MODE WAIT 10");

                // 5. Machine must have no open assignment anywhere
                var machineTaken = await _db.ExecuteScalarAsync<int>(@"
                    SELECT COUNT(*)
                    FROM zpp_vs_mdlopmach
                    WHERE machine_id = :machineId AND end_date IS NULL",
                    new { machineId = assignment.MachineId });
                if (machineTaken > 0)
                    throw new InvalidOperationException(
                        $"Machine {assignment.MachineId} is already assigned to another operation.");

                // 6. Original vs additional machine validation
                var originalCount = await _db.ExecuteScalarAsync<int>(@"
                    SELECT COUNT(*)
                    FROM zpp_vs_mdlopmach
                    WHERE asg_id = :asgId
                      AND mdl_op_id = :mdlOpId
                      AND end_date IS NULL
                      AND NVL(is_add_mach, 0) = 0",
                    new { asgId = assignment.AsgId, mdlOpId = assignment.MdlOpId });

                if (addFlag == "0" && originalCount > 0)
                    throw new InvalidOperationException("This operation already has an original machine assigned.");
                if (addFlag == "1" && originalCount == 0)
                    throw new InvalidOperationException("Assign an original machine to this operation first.");

                // 7. Insert (the table lock makes MAX + 1 safe)
                var id = await GenerateNextIdAsync("zpp_vs_mdlopmach", "mlom_id");

                await _db.ExecuteAsync(@"
                    INSERT INTO zpp_vs_mdlopmach
                        (mlom_id, asg_id, mdl_op_id, machine_id, eby, eip,
                         created_date, start_date, end_date, is_add_mach)
                    VALUES
                        (:id, :asgId, :mdlOpId, :machineId, :eby, :eip,
                         SYSDATE, SYSDATE, NULL, :isAddMch)",
                    new
                    {
                        id,
                        asgId = assignment.AsgId,
                        mdlOpId = assignment.MdlOpId,
                        machineId = assignment.MachineId,
                        eby,
                        eip,
                        isAddMch = int.Parse(addFlag)
                    });

                return id;
            });

            assignment.MlomId = newId;
            assignment.CreatedDate = now;
            _logger.LogInformation(
                "Assigned machine {MachineId} to model-operation {MdlOpId} (assignment {AsgId}) at {Start}",
                assignment.MachineId, assignment.MdlOpId, assignment.AsgId, now);
            return assignment;
        }


        /// <summary>Closes the assignment by stamping END_DATE. The row is kept as history.</summary>
        public async Task UnassignAsync(string mlomId)
        {
            const string sql = @"
                UPDATE zpp_vs_mdlopmach
                   SET end_date = SYSDATE, mdat = SYSDATE, mby = :mby, mip = :mip
                 WHERE mlom_id = :mlomId
                   AND end_date IS NULL";

            var rows = await _db.ExecuteAsync(sql,
                new { mby = _client.GetEmployeeId(), mip = _client.GetIpAddress(), mlomId });

            if (rows == 0)
                throw new KeyNotFoundException(
                    $"Active machine assignment {mlomId} not found (it may already be unassigned)");

            _logger.LogInformation("Closed machine mapping {MlomId}", mlomId);
        }

        /// <summary>Finds where a machine (by tag number) is currently assigned.</summary>
        public Task<MachineAssignmentSearchDto?> SearchMachineAssignmentAsync(string machineTagNo)
        {
            const string sql = @"
                SELECT
                    TO_CHAR(MA.MACHINE_ID)   AS MachineId,
                    MC.MACHINE_TAGNO         AS MachineTagNo,
                    MC.MACHINE_NAME          AS MachineName,
                    TO_CHAR(MA.MLOM_ID)      AS MlomId,
                    TO_CHAR(MA.ASG_ID)       AS AsgId,
                    TO_CHAR(MA.MDL_OP_ID)    AS MdlOpId,
                    TO_CHAR(MO.OP_M_ID)      AS OpMId,
                    OP.OP_NAME               AS OperationName,
                    TO_CHAR(MO.MDL_MASTER_ID)   AS ModelMasterId,
                    MDL.MODEL_CODE           AS ModelCode,
                    MDL.MODEL_NAME           AS ModelName,
                    TO_CHAR(GA.flow)      AS LineId,
                    LN.LINE_NAME             AS LineName,
                    MA.START_DATE            AS StartDate,
                    MA.END_DATE              AS EndDate,
                    GA.IS_ACTIVE             AS AssignmentActive
                FROM ZPP_VS_MDLOPMACH MA
                LEFT JOIN ZPP_VS_MACHINES MC   ON MC.MACHINE_ID = MA.MACHINE_ID
                LEFT JOIN ZPP_VS_MODL_OP_N MO  ON MO.MDL_OP_ID = MA.MDL_OP_ID
                LEFT JOIN ZPP_VS_OP_MASTER OP  ON OP.OP_M_ID = MO.OP_M_ID
                LEFT JOIN ZPP_VS_MODEL MDL     ON MDL.MDL_MASTER_ID = MO.MDL_MASTER_ID
                LEFT JOIN ZPP_VS_MODEL_ASG GA  ON GA.ASSIGNMENT_ID = MA.ASG_ID
                LEFT JOIN ZPP_VS_LINE LN       ON LTRIM(TRIM(TO_CHAR(LN.LINE_ID)), '0')
                                                = LTRIM(TRIM(TO_CHAR(GA.flow)), '0')
                WHERE UPPER(TRIM(MC.MACHINE_TAGNO)) = UPPER(TRIM(:machineTagNo))
                  AND MA.END_DATE IS NULL
                ORDER BY MA.MACHINE_ID";

            return _db.QueryFirstOrDefaultAsync<MachineAssignmentSearchDto>(
                sql, new { machineTagNo = machineTagNo.Trim() });
        }

        // The stale sweeps may run without a logged-in user
        private string? TryGetEmployeeId()
        {
            try { return _client.GetEmployeeId(); }
            catch (InvalidOperationException) { return null; }
        }

        private async Task<string> GenerateNextIdAsync(string table, string column)
        {
            var next = await _db.ExecuteScalarAsync<long>(
                $"SELECT COALESCE(MAX(TO_NUMBER({column})), 0) + 1 FROM {table}");
            return next.ToString();
        }
    }
}