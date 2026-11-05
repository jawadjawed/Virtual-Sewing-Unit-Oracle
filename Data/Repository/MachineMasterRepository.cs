using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.MachineMaster;
using Virtual_Sweing_Unit_Web_Based.Repositories.Interfaces;

namespace Virtual_Sweing_Unit_Web_Based.Repositories
{
    public class MachineMasterRepository : IMachineMasterRepository
    {
        private readonly string _connectionString;
        private readonly ILogger<MachineMasterRepository> _logger;

        public MachineMasterRepository(IConfiguration configuration, ILogger<MachineMasterRepository> logger)
        {
            _connectionString = configuration.GetConnectionString("OracleConnection")
                ?? throw new ArgumentNullException("OracleConnection string not found");
            _logger = logger;
        }

        public async Task<IEnumerable<MachineMasterDto>> GetAllMachinesAsync()
        {
            var machines = new List<MachineMasterDto>();

            // SQL that you confirmed works in Oracle
            const string sql = @"
                SELECT 
                    m.MACHINE_ID,
                    m.MACHINE_TAGNO,
                    m.MACHINE_NAME,
                    m.MACHINE_MODEL,
                    l.LINE_ID,
                    l.LINE_NAME,
                    o.OPERATION_NAME,
                    modl.MODEL_NAME,
                    modl.MODEL_DESCRIPTION
                FROM VIRTUALSEWING_MACHINE m
                LEFT JOIN VIRTUALSEWING_LINE l 
                    ON m.CURRENT_LINE_ID = l.LINE_ID
                LEFT JOIN VIRTUALSEWING_OPERATION o 
                    ON m.MACHINE_ID = o.MACHINE_ID
                LEFT JOIN TBL_MODEL_MASTER_OPERATION_MAP mmap 
                    ON o.OPERATION_ID = mmap.OPERATION_ID 
                    AND mmap.IS_ACTIVE = 1
                LEFT JOIN VIRTUALSEWING_MODEL_MASTER modl 
                    ON mmap.MODEL_MASTER_ID = modl.MODEL_MASTER_ID
                ORDER BY m.MACHINE_TAGNO";

            using var conn = new OracleConnection(_connectionString);
            using var cmd = new OracleCommand(sql, conn);

            try
            {
                await conn.OpenAsync();
                using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    machines.Add(MapToMachineMasterDto(reader));
                }

                _logger.LogInformation("Retrieved {Count} machines", machines.Count);
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "Oracle error: {Message}", ex.Message);
                throw;
            }

            return machines;
        }

        // FIXED: Proper mapping using column names with correct type handling
        private MachineMasterDto MapToMachineMasterDto(OracleDataReader reader)
        {
            return new MachineMasterDto
            {
                MachineId = GetInt(reader, "MACHINE_ID"),                    // Non-nullable int
                MachineTagNo = GetString(reader, "MACHINE_TAGNO"),           // Should show tag now
                MachineName = GetString(reader, "MACHINE_NAME"),
                MachineModel = GetString(reader, "MACHINE_MODEL"),
                LineNo = GetIntNullable(reader, "LINE_ID")?.ToString(),      // Nullable int
                LineName = GetString(reader, "LINE_NAME"),
                OperationName = GetString(reader, "OPERATION_NAME") ?? "Not Assigned",
                ModelName = GetString(reader, "MODEL_NAME") ?? "Not Assigned", // Should show name not ID
                ModelDescription = GetString(reader, "MODEL_DESCRIPTION"),
                IsActive = true
            };
        }

        // Helper: Non-nullable int (returns 0 if null)
        private int GetInt(OracleDataReader reader, string columnName)
        {
            try
            {
                var ordinal = reader.GetOrdinal(columnName);
                return reader.IsDBNull(ordinal) ? 0 : reader.GetInt32(ordinal);
            }
            catch (IndexOutOfRangeException ex)
            {
                _logger.LogError(ex, "Column {Column} not found", columnName);
                throw;
            }
        }

        // Helper: Nullable int (returns null if DB null)
        private int? GetIntNullable(OracleDataReader reader, string columnName)
        {
            try
            {
                var ordinal = reader.GetOrdinal(columnName);
                return reader.IsDBNull(ordinal) ? (int?)null : reader.GetInt32(ordinal);
            }
            catch (IndexOutOfRangeException ex)
            {
                _logger.LogError(ex, "Column {Column} not found", columnName);
                throw;
            }
        }

        // Helper: String (returns null if DB null)
        private string GetString(OracleDataReader reader, string columnName)
        {
            try
            {
                var ordinal = reader.GetOrdinal(columnName);
                return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
            }
            catch (IndexOutOfRangeException ex)
            {
                _logger.LogError(ex, "Column {Column} not found", columnName);
                throw;
            }
        }

        public async Task<IEnumerable<MachineMasterDto>> SearchMachinesAsync(string searchTerm)
        {
            var machines = new List<MachineMasterDto>();

            const string sql = @"
                SELECT 
                    m.MACHINE_ID,
                    m.MACHINE_TAGNO,
                    m.MACHINE_NAME,
                    m.MACHINE_MODEL,
                    l.LINE_ID,
                    l.LINE_NAME,
                    o.OPERATION_NAME,
                    modl.MODEL_NAME,
                    modl.MODEL_DESCRIPTION
                FROM VIRTUALSEWING_MACHINE m
                LEFT JOIN VIRTUALSEWING_LINE l 
                    ON m.CURRENT_LINE_ID = l.LINE_ID
                LEFT JOIN VIRTUALSEWING_OPERATION o 
                    ON m.MACHINE_ID = o.MACHINE_ID
                LEFT JOIN TBL_MODEL_MASTER_OPERATION_MAP mmap 
                    ON o.OPERATION_ID = mmap.OPERATION_ID 
                    AND mmap.IS_ACTIVE = 1
                LEFT JOIN VIRTUALSEWING_MODEL_MASTER modl 
                    ON mmap.MODEL_MASTER_ID = modl.MODEL_MASTER_ID
                WHERE UPPER(m.MACHINE_TAGNO) LIKE UPPER(:search)
                   OR UPPER(m.MACHINE_NAME) LIKE UPPER(:search)
                   OR UPPER(l.LINE_NAME) LIKE UPPER(:search)
                   OR UPPER(o.OPERATION_NAME) LIKE UPPER(:search)
                ORDER BY m.MACHINE_TAGNO";

            using var conn = new OracleConnection(_connectionString);
            using var cmd = new OracleCommand(sql, conn);
            cmd.Parameters.Add(new OracleParameter("search", $"%{searchTerm}%"));

            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                machines.Add(MapToMachineMasterDto(reader));
            }

            return machines;
        }

        public async Task<MachineMasterDto> GetMachineByIdAsync(int machineId)
        {
            const string sql = @"
                SELECT 
                    m.MACHINE_ID,
                    m.MACHINE_TAGNO,
                    m.MACHINE_NAME,
                    m.MACHINE_MODEL,
                    l.LINE_ID,
                    l.LINE_NAME,
                    o.OPERATION_NAME,
                    modl.MODEL_NAME,
                    modl.MODEL_DESCRIPTION
                FROM VIRTUALSEWING_MACHINE m
                LEFT JOIN VIRTUALSEWING_LINE l 
                    ON m.CURRENT_LINE_ID = l.LINE_ID
                LEFT JOIN VIRTUALSEWING_OPERATION o 
                    ON m.MACHINE_ID = o.MACHINE_ID
                LEFT JOIN TBL_MODEL_MASTER_OPERATION_MAP mmap 
                    ON o.OPERATION_ID = mmap.OPERATION_ID 
                    AND mmap.IS_ACTIVE = 1
                LEFT JOIN VIRTUALSEWING_MODEL_MASTER modl 
                    ON mmap.MODEL_MASTER_ID = modl.MODEL_MASTER_ID
                WHERE m.MACHINE_ID = :machineId";

            using var conn = new OracleConnection(_connectionString);
            using var cmd = new OracleCommand(sql, conn);
            cmd.Parameters.Add(new OracleParameter("machineId", machineId));

            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                return MapToMachineMasterDto(reader);
            }

            return null;
        }
    }
}