using Dapper;
using System.Data;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using Virtual_Sweing_Unit_Web_Based.Models.DTO;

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
    }

    public interface INewMachineAssignmentRepository
    {
        /// <summary>All machine assignments under one model-to-line assignment (ASG_ID).</summary>
        Task<IEnumerable<MachineAssignmentEnriched>> GetByAssignmentAsync(string asgId);

        /// <summary>
        /// Machines sitting on the line of this assignment (zpp_vs_machines.current_id = line)
        /// that are NOT already assigned to any operation, optionally filtered by machine type.
        /// </summary>
        Task<IEnumerable<VsMachine>> GetAvailableMachinesAsync(string asgId, string? machineType);

        /// <summary>Global exclusivity: a machine may be assigned to at most one operation at a time.</summary>
        Task<bool> IsMachineAssignedAsync(string machineId);

        Task<ModelOperationMachine> AssignAsync(ModelOperationMachine assignment);
        Task UnassignAsync(string mlomId);
    }
    public class NewMachineAssignmentRepository:INewMachineAssignmentRepository
    {
        private readonly SapHanaConnectionFactory _connectionFactory;
        private readonly ILogger<NewMachineAssignmentRepository> _logger;

        public NewMachineAssignmentRepository(SapHanaConnectionFactory connectionFactory, ILogger<NewMachineAssignmentRepository> logger)
        {
            _connectionFactory = connectionFactory;
            _logger = logger;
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
        //public async Task<IEnumerable<VsMachine>> GetAvailableMachinesAsync(string asgId, string? machineType)
        //{
        //    var sql = @"
        //        SELECT mc.machine_id       AS MachineId,
        //               mc.brand_id         AS BrandId,
        //               CAST(mc.type_id AS NVARCHAR(50)) AS TypeId,
        //               mc.machine_name     AS MachineName,
        //               mc.machine_model    AS MachineModel,
        //               mc.machine_tagno    AS MachineTagNo,
        //               mc.machine_category AS MachineCategory,
        //               mc.current_id       AS CurrentId
        //        FROM zpp_vs_machines mc
        //        WHERE mc.current_id = (SELECT a.line_id
        //                               FROM zpp_vs_model_asg a
        //                               WHERE a.assignment_id = :asgId)
        //          AND NOT EXISTS (SELECT 1
        //                          FROM zpp_vs_mdlopmach ma
        //                          WHERE ma.machine_id = mc.machine_id
        //                            AND COALESCE(ma.end_date, 0) = 0)";

        //    var parameters = new DynamicParameters();
        //    parameters.Add("asgId", asgId);

        //    if (!string.IsNullOrWhiteSpace(machineType))
        //    {
        //        sql += " AND UPPER(TRIM(CAST(mc.type_id AS NVARCHAR(50)))) = UPPER(TRIM(:machineType))";
        //        parameters.Add("machineType", machineType.Trim());
        //    }

        //    sql += " ORDER BY mc.machine_name";

        //    return await _connectionFactory.WithConnectionAsync(conn =>
        //        conn.QueryAsync<VsMachine>(sql, parameters));
        //}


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
                          JOIN zpp_vs_model_asg ga ON ga.assignment_id = ma.asg_id
                                                  AND ga.is_active = '1'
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
            //const string sql = @"
            //    SELECT COUNT(*) FROM zpp_vs_mdlopmach
            //    WHERE machine_id = :machineId AND COALESCE(end_date, 0) = 0";
            const string sql = @"
    SELECT COUNT(*)
    FROM zpp_vs_mdlopmach ma
    JOIN zpp_vs_model_asg ga ON ga.assignment_id = ma.asg_id AND ga.is_active = '1'
    WHERE ma.machine_id = :machineId AND COALESCE(ma.end_date, 0) = 0";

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
                    // Re-check inside the transaction to survive concurrent requests.
                    // Only OPEN rows block a machine; closed rows are history.
                    //const string machineCheckSql = @"
                    //    SELECT COUNT(*) FROM zpp_vs_mdlopmach
                    //    WHERE machine_id = :machineId AND COALESCE(end_date, 0) = 0";

                    const string machineCheckSql = @"
    SELECT COUNT(*)
    FROM zpp_vs_mdlopmach ma
    JOIN zpp_vs_model_asg ga ON ga.assignment_id = ma.asg_id AND ga.is_active = '1'
    WHERE ma.machine_id = :machineId AND COALESCE(ma.end_date, 0) = 0";

                    var machineTaken = await conn.ExecuteScalarAsync<int>(
                        machineCheckSql, new { machineId = assignment.MachineId }, trans);
                    if (machineTaken > 0)
                        throw new InvalidOperationException(
                            $"Machine {assignment.MachineId} is already assigned to another operation.");

                    // One machine per operation slot within this line assignment
                    const string slotCheckSql = @"
                        SELECT COUNT(*) FROM zpp_vs_mdlopmach
                        WHERE asg_id = :asgId AND mdl_op_id = :mdlOpId AND COALESCE(end_date, 0) = 0";
                    var slotTaken = await conn.ExecuteScalarAsync<int>(
                        slotCheckSql, new { asgId = assignment.AsgId, mdlOpId = assignment.MdlOpId }, trans);
                    if (slotTaken > 0)
                        throw new InvalidOperationException(
                            "This operation already has a machine assigned. Unassign it first.");

                    string newId = await GenerateNextIdAsync("zpp_vs_mdlopmach", "mlom_id", conn, trans);

                    const string sql = @"
                        INSERT INTO zpp_vs_mdlopmach
                            (mlom_id, asg_id, mdl_op_id, machine_id, created_date, start_date, end_date)
                        VALUES
                            (:id, :asgId, :mdlOpId, :machineId, :createdDate, :startDate, 0)";

                    var now = DateTime.Now;
                    var stamp = Stamp(now);

                    await conn.ExecuteAsync(sql, new
                    {
                        id = newId,
                        asgId = assignment.AsgId,
                        mdlOpId = assignment.MdlOpId,
                        machineId = assignment.MachineId,
                        createdDate = stamp,
                        startDate = stamp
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

        private static async Task<string> GenerateNextIdAsync(string table, string column, IDbConnection conn, IDbTransaction? trans = null)
        {
            var sql = $"SELECT COALESCE(MAX(TO_INTEGER({column})), 0) + 1 FROM {table}";
            var next = await conn.ExecuteScalarAsync<long>(sql, transaction: trans);
            return next.ToString();
        }
    }


}

