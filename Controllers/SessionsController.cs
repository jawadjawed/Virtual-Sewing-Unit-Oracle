



using Microsoft.AspNetCore.Mvc;
using Dapper;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;   // contains SapHanaConnectionFactory
using System.Data;

namespace Virtual_Sweing_Unit_Web_Based.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SessionsController : Controller
    {
        private readonly SapHanaConnectionFactory _connectionFactory;

        // DTOs for clean mapping from Dapper
        public class ActiveSessionDto
        {
            public int ScanId { get; set; }
            public string? EmpId { get; set; }
            public string? EmpName { get; set; }
            public int? MachineId { get; set; }
            public string? MachineModel { get; set; }
            public string? MachineTagNo { get; set; }
            public int? ModelId { get; set; }
            public string? ModelDescription { get; set; }
            public int? LineId { get; set; }
            public string? LineName { get; set; }
            public int? OperationId { get; set; }
            public string? OperationName { get; set; }
            public DateTime? ScanInTime { get; set; }
        }

        public SessionsController(SapHanaConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        }

        // ==================== MVC VIEW ACTION ====================
        [HttpGet("active-sessions")]
        public IActionResult ActiveSessions()
        {
            return View();
        }

        // ==================== API ENDPOINTS ====================
        // GET: api/sessions/active
        [HttpGet("active")]
        public async Task<IActionResult> GetActiveSessions()
        {
            try
            {
                var sessions = await _connectionFactory.WithConnectionAsync(async conn =>
                {
                    const string sql = @"
                        SELECT 
                            s.scan_id               AS ScanId,
                            s.emp_id                AS EmpId,
                            el.empname              AS EmpName,
                            m.machine_id            AS MachineId,
                            m.machine_model         AS MachineModel,
                            m.machine_tagno         AS MachineTagNo,
                            mod.model_master_id     AS ModelId,
                            mod.model_description   AS ModelDescription,
                            l.line_id               AS LineId,
                            l.line_name             AS LineName,
                            o.operation_id          AS OperationId,
                            o.operation_name        AS OperationName,
                            TO_TIMESTAMP(TO_NVARCHAR(s.scan_in_time), 'YYYYMMDDHH24MISS') AS ScanInTime
                        FROM zpp_vs_emp_scnlg s
                            JOIN zpp_vs_machines m 
                                ON m.machine_id = s.machine_id
                            JOIN zpp_emplist el 
                                ON el.empno = s.emp_id
                            JOIN zpp_vs_operation o 
                                ON o.machine_id = m.machine_id 
                                AND o.machine_status = 'ASSIGNED'
                            JOIN zpp_vs_model_op mo 
                                ON mo.operation_id = o.operation_id 
                                AND mo.isactive = 1
                            JOIN zpp_vs_model mod 
                                ON mod.model_master_id = mo.model_master_id 
                                AND mod.is_active = 1
                            JOIN ZPP_VS_LINE l 
                                ON l.line_id = m.current_id
                        WHERE (s.scan_out_time = 0 OR s.scan_out_time IS NULL)
                        ORDER BY ScanInTime DESC";

                    return (await conn.QueryAsync<ActiveSessionDto>(sql)).AsList();
                });

                return Ok(new { success = true, data = sessions });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        // GET: api/sessions/filters
        [HttpGet("filters")]
        public async Task<IActionResult> GetFilters()
        {
            try
            {
                // Using Dapper's QueryMultiple or separate queries for clarity.
                var (lines, machines, operators) = await _connectionFactory.WithConnectionAsync(async conn =>
                {
                    const string sql = @"
                        SELECT DISTINCT 
                            l.line_name            AS LineName,
                            m.machine_model        AS MachineModel,
                            el.empname             AS EmpName
                        FROM zpp_vs_emp_scnlg s
                            JOIN zpp_vs_machines m 
                                ON m.machine_id = s.machine_id
                            LEFT JOIN ZPP_VS_LINE l 
                                ON l.line_id = m.current_id
                            JOIN zpp_emplist el 
                                ON el.empno = s.emp_id
                        WHERE (s.scan_out_time = 0 OR s.scan_out_time IS NULL)";

                    var rows = await conn.QueryAsync<(string LineName, string MachineModel, string EmpName)>(sql);

                    var lineSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    var machineSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    var operatorSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                    foreach (var row in rows)
                    {
                        if (!string.IsNullOrWhiteSpace(row.LineName))
                            lineSet.Add(row.LineName);
                        if (!string.IsNullOrWhiteSpace(row.MachineModel))
                            machineSet.Add(row.MachineModel);
                        if (!string.IsNullOrWhiteSpace(row.EmpName))
                            operatorSet.Add(row.EmpName);
                    }

                    return (
                        lineSet.OrderBy(x => x),
                        machineSet.OrderBy(x => x),
                        operatorSet.OrderBy(x => x)
                    );
                });

                return Ok(new
                {
                    success = true,
                    lines = lines,
                    machines = machines,
                    operators = operators
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
    }
}