using Dapper;
using System.Data;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;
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
        //public char IsAddMch { get; set; } 
        public string IsAddMch { get; set; } = string.Empty;
    }

    public interface INewMachineAssignmentRepository
    {
        /// <summary>All open machine assignments under one model-to-line assignment (ASG_ID).</summary>
        Task<IEnumerable<MachineAssignmentEnriched>> GetByAssignmentAsync(string asgId);

        /// <summary>
        /// Machines sitting on the line of this assignment (zpp_vs_machines.current_id = line)
        /// that have no OPEN assignment, optionally filtered by machine type.
        /// </summary>
        Task<IEnumerable<VsMachine>> GetAvailableMachinesAsync(string asgId, string? machineType);

        /// <summary>Global exclusivity: a machine may have at most one open assignment.</summary>
        Task<bool> IsMachineAssignedAsync(string machineId);

        Task<ModelOperationMachine> AssignAsync(ModelOperationMachine assignment);
        Task UnassignAsync(string mlomId);
        Task<MachineAssignmentSearchDto?> SearchMachineAssignmentAsync(string machineTagNo);

        /// <summary>Closes open mappings of one machine whose assignment line differs from the machine's current line.</summary>
        Task<int> CloseStaleMappingsForMachineAsync(string machineId);

        /// <summary>Sweep: closes every stale mapping across all machines. Returns rows closed.</summary>
        Task<int> CloseAllStaleMappingsAsync();
    }

    public class NewMachineAssignmentRepository : INewMachineAssignmentRepository
    {
        private readonly SapHanaConnectionFactory _connectionFactory;
        private readonly ILogger<NewMachineAssignmentRepository> _logger;

        public NewMachineAssignmentRepository(SapHanaConnectionFactory connectionFactory, ILogger<NewMachineAssignmentRepository> logger)
        {
            _connectionFactory = connectionFactory;
            _logger = logger;
        }

        private const string StaleCondition = @"
      COALESCE(ma.end_date, 0) = 0
  AND NOT EXISTS (
        SELECT 1
        FROM zpp_vs_machines mc, zpp_vs_model_asg a
        WHERE mc.machine_id   = ma.machine_id
          AND a.assignment_id = ma.asg_id
          AND LTRIM(TRIM(CAST(mc.current_id AS NVARCHAR(50))), '0')
            = LTRIM(TRIM(CAST(a.line_id     AS NVARCHAR(50))), '0'))";

        /// <summary>
        /// Call this INSIDE the same transaction that updates zpp_vs_machines.current_id,
        /// after the update, so the move and the mapping close commit or roll back together.
        /// </summary>
        public static async Task<int> CloseStaleMappingsInTransactionAsync(
            IDbConnection conn, IDbTransaction trans, string machineId)
        {
            const string sql = @"
        UPDATE zpp_vs_mdlopmach ma
        SET end_date = :endStamp
              WHERE TO_INTEGER(ma.machine_id) = TO_INTEGER(:machineId)
          AND " + StaleCondition;

            return await conn.ExecuteAsync(sql, new { endStamp = Stamp(DateTime.Now), machineId }, trans);
        }

        public async Task<int> CloseStaleMappingsForMachineAsync(string machineId)
        {
            var closed = await _connectionFactory.WithConnectionAsync(async conn =>
            {
                using var trans = await conn.BeginTransactionAsync();
                try
                {
                    var n = await CloseStaleMappingsInTransactionAsync(conn, trans, machineId);
                    await trans.CommitAsync();
                    return n;
                }
                catch
                {
                    await trans.RollbackAsync();
                    throw;
                }
            });

            if (closed > 0)
                _logger.LogInformation("Closed {Count} stale mapping(s) for moved machine {MachineId}", closed, machineId);
            return closed;
        }

        public async Task<int> CloseAllStaleMappingsAsync()
        {
            const string sql = @"
        UPDATE zpp_vs_mdlopmach ma
        SET end_date = :endStamp
        WHERE " + StaleCondition;

            var closed = await _connectionFactory.WithConnectionAsync(conn =>
                conn.ExecuteAsync(sql, new { endStamp = Stamp(DateTime.Now) }));

            _logger.LogInformation("Stale-mapping sweep closed {Count} row(s)", closed);
            return closed;
        }


        private static long Stamp(DateTime dt) => long.Parse(dt.ToString("yyyyMMddHHmmss"));

        /// <summary>Open (current) machine assignments under a line assignment.</summary>
        public async Task<IEnumerable<MachineAssignmentEnriched>> GetByAssignmentAsync(string asgId)
        {
            const string sql = @"
                SELECT ma.mlom_id       AS MlomId,
                       ma.asg_id        AS AsgId,
                       ma.mdl_op_id     AS MdlOpId,
                       mo.seq_ordr      AS SeqOrdr,
                       o.op_name        AS OpName,
                       ma.machine_id    AS MachineId,
                       mc.machine_name  AS MachineName,
                       mc.machine_tagno AS MachineTagNo,
                       mc.machine_model AS MachineModel,
                       ma.is_add_mch AS IsAddMch,
                       CASE WHEN ma.created_date > 19000101000000
                            THEN TO_TIMESTAMP(TO_VARCHAR(CAST(ma.created_date AS BIGINT)), 'YYYYMMDDHH24MISS')
                            ELSE NULL END AS CreatedDate
                FROM zpp_vs_mdlopmach ma
                JOIN zpp_vs_modl_op_n mo ON mo.mdl_op_id = ma.mdl_op_id
                JOIN zpp_vs_op_master o  ON o.op_m_id = mo.op_m_id
                LEFT JOIN zpp_vs_machines mc ON mc.machine_id = ma.machine_id
                WHERE ma.asg_id = :asgId
                  AND COALESCE(ma.end_date, 0) = 0
                ORDER BY mo.seq_ordr";

            return await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryAsync<MachineAssignmentEnriched>(sql, new { asgId }));
        }

        /// <summary>
        /// Machines on the assignment's line that have no OPEN assignment,
        /// filtered by machine type when the operation defines one.
        /// Each named parameter appears exactly once (HANA binds per occurrence).
        /// </summary>
        public async Task<IEnumerable<VsMachine>> GetAvailableMachinesAsync(string asgId, string? machineType)
        {
            var sql = @"
                SELECT mc.machine_id       AS MachineId,
                       mc.brand_id         AS BrandId,
                       CAST(mc.type_id AS NVARCHAR(50)) AS TypeId,
                       mc.machine_name     AS MachineName,
                       mc.machine_model    AS MachineModel,
                       mc.machine_tagno    AS MachineTagNo,
                       mc.machine_category AS MachineCategory,
                       mc.current_id       AS CurrentId
                FROM zpp_vs_machines mc
                WHERE LTRIM(TRIM(CAST(mc.current_id AS NVARCHAR(50))), '0') =
                      (SELECT LTRIM(TRIM(CAST(a.line_id AS NVARCHAR(50))), '0')
                       FROM zpp_vs_model_asg a
                       WHERE a.assignment_id = :asgId)
                  AND NOT EXISTS (SELECT 1
                                  FROM zpp_vs_mdlopmach ma
                                  WHERE ma.machine_id = mc.machine_id
                                    AND COALESCE(ma.end_date, 0) = 0)";

            var parameters = new DynamicParameters();
            parameters.Add("asgId", asgId);

            if (!string.IsNullOrWhiteSpace(machineType))
            {
                sql += " AND UPPER(TRIM(CAST(mc.type_id AS NVARCHAR(50)))) = UPPER(TRIM(:machineType))";
                parameters.Add("machineType", machineType.Trim());
            }

            sql += " ORDER BY mc.machine_name";

            return await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryAsync<VsMachine>(sql, parameters));
        }

        /// <summary>True when the machine has an OPEN assignment.</summary>
        public async Task<bool> IsMachineAssignedAsync(string machineId)
        {
            const string sql = @"
                SELECT COUNT(*)
                FROM zpp_vs_mdlopmach
                WHERE machine_id = :machineId AND COALESCE(end_date, 0) = 0";

            var count = await _connectionFactory.WithConnectionAsync(conn =>
                conn.ExecuteScalarAsync<int>(sql, new { machineId }));
            return count > 0;
        }

        /// <summary>Opens a new assignment: START_DATE = now, END_DATE = 0.</summary>
        public async Task<ModelOperationMachine> AssignAsync(ModelOperationMachine assignment)
        {
            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                using var trans = await conn.BeginTransactionAsync();
                try
                {
                    // 1. Serialise concurrent assigns of the same machine (row lock held until commit/rollback)
                    const string lockMachineSql = @"
                        SELECT CAST(machine_id AS NVARCHAR(50))
                        FROM zpp_vs_machines
                        WHERE machine_id = :machineId
                        FOR UPDATE";
                    var lockedMachine = await conn.ExecuteScalarAsync<string?>(
                        lockMachineSql, new { machineId = assignment.MachineId }, trans);
                    if (lockedMachine == null)
                        throw new KeyNotFoundException($"Machine {assignment.MachineId} not found.");

                    // 2. The line assignment must still be active
                    const string asgActiveSql = @"
                        SELECT COUNT(*) FROM zpp_vs_model_asg
                        WHERE assignment_id = :asgId AND is_active = '1'";
                    var asgActive = await conn.ExecuteScalarAsync<int>(
                        asgActiveSql, new { asgId = assignment.AsgId }, trans);
                    if (asgActive == 0)
                        throw new InvalidOperationException(
                            $"Assignment {assignment.AsgId} is not active; machines cannot be assigned to it.");

                    // 3. The operation must belong to the model of this assignment and be active
                    const string opBelongsSql = @"
                        SELECT COUNT(*)
                        FROM zpp_vs_modl_op_n mo
                        JOIN zpp_vs_model_asg a ON a.model_master_id = mo.mdl_mstrid
                        WHERE mo.mdl_op_id = :mdlOpId
                          AND a.assignment_id = :asgId
                          AND UPPER(TRIM(mo.is_active)) IN ('1', 'Y', 'YES')";
                    var opOk = await conn.ExecuteScalarAsync<int>(
                        opBelongsSql, new { mdlOpId = assignment.MdlOpId, asgId = assignment.AsgId }, trans);
                    if (opOk == 0)
                        throw new InvalidOperationException(
                            "This operation does not belong to the model of the selected assignment (or is inactive).");

                    // 4. The machine must currently sit on the line of this assignment
                    const string machineOnLineSql = @"
                        SELECT COUNT(*)
                        FROM zpp_vs_machines mc
                        WHERE mc.machine_id = :machineId
                          AND LTRIM(TRIM(CAST(mc.current_id AS NVARCHAR(50))), '0') =
                              (SELECT LTRIM(TRIM(CAST(a.line_id AS NVARCHAR(50))), '0')
                               FROM zpp_vs_model_asg a
                               WHERE a.assignment_id = :asgId)";
                    var onLine = await conn.ExecuteScalarAsync<int>(
                        machineOnLineSql, new { machineId = assignment.MachineId, asgId = assignment.AsgId }, trans);
                    if (onLine == 0)
                        throw new InvalidOperationException(
                            $"Machine {assignment.MachineId} is not on the line of this assignment.");

                    // 5. Global exclusivity: machine must have no open assignment anywhere
                    const string machineCheckSql = @"
                        SELECT COUNT(*)
                        FROM zpp_vs_mdlopmach
                        WHERE machine_id = :machineId AND COALESCE(end_date, 0) = 0";
                    var machineTaken = await conn.ExecuteScalarAsync<int>(
                        machineCheckSql, new { machineId = assignment.MachineId }, trans);
                    if (machineTaken > 0)
                        throw new InvalidOperationException(
                            $"Machine {assignment.MachineId} is already assigned to another operation.");

                    // 6. One machine per operation slot within this line assignment
                    //const string slotCheckSql = @"
                    //    SELECT COUNT(*) FROM zpp_vs_mdlopmach
                    //    WHERE asg_id = :asgId AND mdl_op_id = :mdlOpId AND COALESCE(end_date, 0) = 0";
                    //var slotTaken = await conn.ExecuteScalarAsync<int>(
                    //    slotCheckSql, new { asgId = assignment.AsgId, mdlOpId = assignment.MdlOpId }, trans);
                    //if (slotTaken > 0)
                    //    throw new InvalidOperationException(
                    //        "This operation already has a machine assigned. Unassign it first.");
                    // 6. Original and additional machine validation

                    if (assignment.IsAddMch == "0")
                    {
                        // Only one original machine is allowed per operation.
                        const string slotCheckSql = @"
                          SELECT COUNT(*)
                          FROM zpp_vs_mdlopmach
                          WHERE asg_id = :asgId
                            AND mdl_op_id = :mdlOpId
                            AND COALESCE(end_date, 0) = 0
                            AND (
                                is_add_mch IS NULL
                                OR TRIM(is_add_mch) = ''
                                OR TRIM(is_add_mch) = '0'
                            )";

                        var originalCount = await conn.ExecuteScalarAsync<int>(slotCheckSql,new{asgId = assignment.AsgId,mdlOpId = assignment.MdlOpId},trans);

                        if (originalCount > 0)
                            throw new InvalidOperationException(
                                "This operation already has an original machine assigned.");
                    }
                    else if (assignment.IsAddMch == "1")
                    {
                        // Additional machine requires an active original machine.
                        const string slotCheckSql = @"
                           SELECT COUNT(*)
                           FROM zpp_vs_mdlopmach
                           WHERE asg_id = :asgId
                             AND mdl_op_id = :mdlOpId
                             AND COALESCE(end_date, 0) = 0
                             AND (
                                 is_add_mch IS NULL
                                 OR TRIM(is_add_mch) = ''
                                 OR TRIM(is_add_mch) = '0'
                             )";
                        
                        var originalCount = await conn.ExecuteScalarAsync<int>(
                            slotCheckSql,new{asgId = assignment.AsgId,mdlOpId = assignment.MdlOpId},trans);
                       
                        if (originalCount == 0)
                            throw new InvalidOperationException("Assign an original machine to this operation first.");
                    }
                    else
                    {
                        throw new InvalidOperationException("Invalid machine assignment type.");
                    }

                    // 7. Safe MAX+1: exclusive table lock until commit so two inserts cannot get the same id.
                    //    (Better long-term: a HANA sequence. Test this LOCK on dev first.)
                    await conn.ExecuteAsync("LOCK TABLE zpp_vs_mdlopmach IN EXCLUSIVE MODE", transaction: trans);
                    string newId = await GenerateNextIdAsync("zpp_vs_mdlopmach", "mlom_id", conn, trans);

                    const string sql = @"
                        INSERT INTO zpp_vs_mdlopmach
                            (mlom_id, asg_id, mdl_op_id, machine_id, created_date, start_date, end_date,is_add_mch)
                        VALUES
                            (:id, :asgId, :mdlOpId, :machineId, :createdDate, :startDate, 0,:isAddMch)";

                    var now = DateTime.Now;
                    var stamp = Stamp(now);

                    await conn.ExecuteAsync(sql, new
                    {
                        id = newId,
                        asgId = assignment.AsgId,
                        mdlOpId = assignment.MdlOpId,
                        machineId = assignment.MachineId,
                        createdDate = stamp,
                        startDate = stamp,
                        isAddMch = assignment.IsAddMch
                    }, trans);

                    await trans.CommitAsync();

                    assignment.MlomId = newId;
                    assignment.CreatedDate = now;
                    _logger.LogInformation(
                        "Assigned machine {MachineId} to model-operation {MdlOpId} (assignment {AsgId}) at {Start}",
                        assignment.MachineId, assignment.MdlOpId, assignment.AsgId, stamp);
                    return assignment;
                }
                catch
                {
                    await trans.RollbackAsync();
                    throw;
                }
            });
        }

        /// <summary>Closes the assignment by stamping END_DATE. The row is kept as history.</summary>
        public async Task UnassignAsync(string mlomId)
        {
            const string sql = @"
                UPDATE zpp_vs_mdlopmach
                SET end_date = :endDate
                WHERE mlom_id = :mlomId
                  AND COALESCE(end_date, 0) = 0";

            var endStamp = Stamp(DateTime.Now);

            var rows = await _connectionFactory.WithConnectionAsync(conn =>
                conn.ExecuteAsync(sql, new { endDate = endStamp, mlomId }));

            // The guard on end_date = 0 stops a double-click from overwriting the original end time
            if (rows == 0)
                throw new KeyNotFoundException(
                    $"Active machine assignment {mlomId} not found (it may already be unassigned)");

            _logger.LogInformation("Closed machine mapping {MlomId} at {End}", mlomId, endStamp);
        }

        /// <summary>Finds where a machine (by tag number) is currently assigned.</summary>
        public async Task<MachineAssignmentSearchDto?> SearchMachineAssignmentAsync(string machineTagNo)
        {
            const string sql = @"
                SELECT
                    MA.MACHINE_ID    AS MachineId,
                    MC.MACHINE_TAGNO AS MachineTagNo,
                    MC.MACHINE_NAME  AS MachineName,

                    MA.MLOM_ID       AS MlomId,
                    MA.ASG_ID        AS AsgId,

                    MA.MDL_OP_ID     AS MdlOpId,
                    MO.OP_M_ID       AS OpMId,
                    OP.OP_NAME       AS OperationName,

                    MO.MDL_MSTRID    AS ModelMasterId,
                    MDL.MODEL_CODE   AS ModelCode,
                    MDL.MODEL_NAME   AS ModelName,

                    GA.LINE_ID       AS LineId,
                    LN.LINE_NAME     AS LineName,

                    CASE WHEN MA.START_DATE > 19000101000000
                         THEN TO_TIMESTAMP(TO_VARCHAR(CAST(MA.START_DATE AS BIGINT)), 'YYYYMMDDHH24MISS')
                         ELSE NULL END AS StartDate,

                    CASE WHEN COALESCE(MA.END_DATE, 0) > 19000101000000
                         THEN TO_TIMESTAMP(TO_VARCHAR(CAST(MA.END_DATE AS BIGINT)), 'YYYYMMDDHH24MISS')
                         ELSE NULL END AS EndDate,

                    GA.IS_ACTIVE     AS AssignmentActive

                FROM ZPP_VS_MDLOPMACH MA
                LEFT JOIN ZPP_VS_MACHINES MC   ON MC.MACHINE_ID = MA.MACHINE_ID
                LEFT JOIN ZPP_VS_MODL_OP_N MO  ON MO.MDL_OP_ID = MA.MDL_OP_ID
                LEFT JOIN ZPP_VS_OP_MASTER OP  ON OP.OP_M_ID = MO.OP_M_ID
                LEFT JOIN ZPP_VS_MODEL MDL     ON MDL.MODEL_MASTER_ID = MO.MDL_MSTRID
                LEFT JOIN ZPP_VS_MODEL_ASG GA  ON GA.ASSIGNMENT_ID = MA.ASG_ID
                LEFT JOIN ZPP_VS_LINE LN       ON LN.LINE_ID = GA.LINE_ID
                WHERE UPPER(TRIM(MC.MACHINE_TAGNO)) = UPPER(TRIM(:machineTagNo))
                  AND COALESCE(MA.END_DATE, 0) = 0
                ORDER BY MA.MACHINE_ID";

            return await _connectionFactory.WithConnectionAsync(conn =>
                conn.QueryFirstOrDefaultAsync<MachineAssignmentSearchDto>(
                    sql, new { machineTagNo = machineTagNo.Trim() }));
        }

        private static async Task<string> GenerateNextIdAsync(string table, string column, IDbConnection conn, IDbTransaction? trans = null)
        {
            var sql = $"SELECT COALESCE(MAX(TO_INTEGER({column})), 0) + 1 FROM {table}";
            var next = await conn.ExecuteScalarAsync<long>(sql, transaction: trans);
            return next.ToString();
        }
    }
}