//// Services/MachineOperationHistoryService.cs
//using Microsoft.EntityFrameworkCore;
//using Oracle.ManagedDataAccess.Client;
//using System.Data;
//using System.Data.Common;
//using Virtual_Sweing_Unit_Web_Based.Data;
//using Virtual_Sweing_Unit_Web_Based.Models;
//using Virtual_Sweing_Unit_Web_Based.Models.DTO;
//using Virtual_Sweing_Unit_Web_Based.Models.DTO.Operation;

//namespace Virtual_Sweing_Unit_Web_Based.Services
//{
//    public interface IMachineOperationHistoryService
//    {
//        Task<Models.DTO.Operation.PagedResult<MachineOperationHistoryDto>> GetHistoryAsync(MachineOperationHistoryFilterDto filter);
//        Task<MachineOperationHistoryDto?> GetByIdAsync(int historyId);
//        Task<IEnumerable<MachineOperationSummaryDto>> GetMachineSummariesAsync(int? machineId = null);
//        Task RecordAssignmentAsync(int machineId, int operationId, string opName, string? assignedBy = null, string? notes = null);
//        Task RecordUnassignmentAsync(int machineId, int operationId, string? unassignedBy = null, string? notes = null);
//        Task<IEnumerable<MachineOperationHistoryDto>> GetCurrentAssignmentsAsync(int? machineId = null);
//    }

//    public class MachineOperationHistoryService : IMachineOperationHistoryService
//    {
//        private readonly ApplicationDbContext _context;
//        private readonly ILogger<MachineOperationHistoryService> _logger;
//        private readonly string _historyTable;
//        private readonly string _machineTable;
//        private readonly string _operationTable;
//        private readonly string _schema;

//        public MachineOperationHistoryService(
//            ApplicationDbContext context,
//            ILogger<MachineOperationHistoryService> logger,
//            IConfiguration configuration)
//        {
//            _context = context;
//            _logger = logger;
//            _schema = configuration.GetValue<string>("Oracle:Schema") ?? "Canteen";
//            _historyTable = $"{_schema}.VS_MACHINE_OP_HISTORY";  // Shortened
//            _machineTable = $"{_schema}.VIRTUALSEWING_MACHINE";
//            _operationTable = $"{_schema}.VIRTUALSEWING_OPERATION";
//        }

//        public async Task<Models.DTO.Operation.PagedResult<MachineOperationHistoryDto>> GetHistoryAsync(MachineOperationHistoryFilterDto filter)
//        {
//            const int maxPageSize = 100;
//            var pageSize = Math.Min(filter.PageSize, maxPageSize);
//            var page = Math.Max(filter.Page, 1);
//            var offset = (page - 1) * pageSize;

//            try
//            {
//                var whereConditions = new List<string> { "1=1" };
//                var parameters = new List<OracleParameter>();

//                if (filter.MachineId.HasValue)
//                {
//                    whereConditions.Add("h.MACHINE_ID = :machineId");
//                    parameters.Add(new OracleParameter("machineId", OracleDbType.Int32)
//                    {
//                        Value = filter.MachineId.Value
//                    });
//                }

//                if (filter.OperationId.HasValue)
//                {
//                    whereConditions.Add("h.OPERATION_ID = :operationId");
//                    parameters.Add(new OracleParameter("operationId", OracleDbType.Int32)
//                    {
//                        Value = filter.OperationId.Value
//                    });
//                }

//                if (filter.FromDate.HasValue)
//                {
//                    whereConditions.Add("h.ASSIGNED_DT >= :fromDate");
//                    parameters.Add(new OracleParameter("fromDate", OracleDbType.Date)
//                    {
//                        Value = filter.FromDate.Value
//                    });
//                }

//                if (filter.ToDate.HasValue)
//                {
//                    whereConditions.Add("h.ASSIGNED_DT <= :toDate");
//                    parameters.Add(new OracleParameter("toDate", OracleDbType.Date)
//                    {
//                        Value = filter.ToDate.Value.AddDays(1).AddSeconds(-1)
//                    });
//                }

//                if (filter.IsCurrent.HasValue)
//                {
//                    whereConditions.Add("h.IS_CURRENT = :isCurrent");
//                    parameters.Add(new OracleParameter("isCurrent", OracleDbType.Char)
//                    {
//                        Value = filter.IsCurrent.Value ? "Y" : "N"
//                    });
//                }

//                if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
//                {
//                    whereConditions.Add("(LOWER(h.OP_NAME) LIKE :searchTerm OR LOWER(m.MACHINE_TAGNO) LIKE :searchTerm OR LOWER(m.MACHINE_NAME) LIKE :searchTerm)");
//                    parameters.Add(new OracleParameter("searchTerm", OracleDbType.Varchar2)
//                    {
//                        Value = $"%{filter.SearchTerm.ToLowerInvariant()}%"
//                    });
//                }

//                var whereClause = string.Join(" AND ", whereConditions);

//                // Oracle 11g compatible pagination using ROWNUM
//                var countSql = $@"
//                    SELECT COUNT(*) 
//                    FROM {_historyTable} h
//                    JOIN {_machineTable} m ON h.MACHINE_ID = m.MACHINE_ID
//                    WHERE {whereClause}";

//                // Oracle 11g pagination with nested queries
//                var dataSql = $@"
//                    SELECT * FROM (
//                        SELECT ROWNUM as rn, inner_query.* FROM (
//                            SELECT 
//                                h.HISTORY_ID,
//                                h.MACHINE_ID,
//                                m.MACHINE_TAGNO,
//                                m.MACHINE_NAME,
//                                m.MACHINE_MODEL,
//                                h.OPERATION_ID,
//                                h.OP_NAME,
//                                o.OPERATION_SAM,
//                                h.ASSIGNED_DT,
//                                h.UNASSIGNED_DT,
//                                h.IS_CURRENT,
//                                h.ASSIGNED_BY,
//                                h.UNASSIGNED_BY,
//                                h.NOTES
//                            FROM {_historyTable} h
//                            JOIN {_machineTable} m ON h.MACHINE_ID = m.MACHINE_ID
//                            LEFT JOIN {_operationTable} o ON h.OPERATION_ID = o.OPERATION_ID
//                            WHERE {whereClause}
//                            ORDER BY h.ASSIGNED_DT DESC
//                        ) inner_query
//                        WHERE ROWNUM <= :maxRow
//                    )
//                    WHERE rn > :offset";

//                var history = new List<MachineOperationHistoryDto>();
//                int totalCount = 0;

//                await using var connection = (DbConnection)_context.Database.GetDbConnection();
//                await connection.OpenAsync();

//                try
//                {
//                    // Get count
//                    using (var countCmd = (DbCommand)connection.CreateCommand())
//                    {
//                        countCmd.CommandText = countSql;
//                        foreach (var param in parameters)
//                        {
//                            countCmd.Parameters.Add(new OracleParameter(param.ParameterName, param.OracleDbType)
//                            {
//                                Value = param.Value
//                            });
//                        }

//                        var countResult = await countCmd.ExecuteScalarAsync();
//                        totalCount = Convert.ToInt32(countResult);
//                    }

//                    // Get data with pagination
//                    using (var dataCmd = (DbCommand)connection.CreateCommand())
//                    {
//                        dataCmd.CommandText = dataSql;

//                        foreach (var param in parameters)
//                        {
//                            dataCmd.Parameters.Add(new OracleParameter(param.ParameterName, param.OracleDbType)
//                            {
//                                Value = param.Value
//                            });
//                        }

//                        dataCmd.Parameters.Add(new OracleParameter("maxRow", OracleDbType.Int32)
//                        {
//                            Value = offset + pageSize
//                        });
//                        dataCmd.Parameters.Add(new OracleParameter("offset", OracleDbType.Int32)
//                        {
//                            Value = offset
//                        });

//                        await using var reader = await dataCmd.ExecuteReaderAsync();
//                        while (await reader.ReadAsync())
//                        {
//                            history.Add(MapHistoryFromReader(reader));
//                        }
//                    }
//                }
//                finally
//                {
//                    await connection.CloseAsync();
//                }

//                return new Models.DTO.Operation.PagedResult<MachineOperationHistoryDto>(history, totalCount, page, pageSize);
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error in GetHistoryAsync with filter: {@Filter}", filter);
//                throw;
//            }
//        }

//        public async Task RecordAssignmentAsync(int machineId, int operationId, string opName,
//            string? assignedBy = null, string? notes = null)
//        {
//            try
//            {
//                // Mark existing assignments for this operation as unassigned
//                var updateSql = $@"
//                    UPDATE {_historyTable}
//                    SET IS_CURRENT = 'N',
//                        UNASSIGNED_DT = SYSDATE,
//                        UNASSIGNED_BY = :unassignedBy
//                    WHERE OPERATION_ID = :operationId 
//                    AND IS_CURRENT = 'Y'";

//                var insertSql = $@"
//                    INSERT INTO {_historyTable} (
//                        HISTORY_ID, MACHINE_ID, OPERATION_ID, OP_NAME, 
//                        ASSIGNED_DT, IS_CURRENT, ASSIGNED_BY, NOTES
//                    ) VALUES (
//                        Canteen.SEQ_VS_MACH_OP_HIST.NEXTVAL, :machineId, :operationId, :opName,
//                        SYSDATE, 'Y', :assignedBy, :notes
//                    )";

//                await using var connection = (DbConnection)_context.Database.GetDbConnection();
//                await connection.OpenAsync();

//                try
//                {
//                    // Update existing
//                    using (var updateCmd = (DbCommand)connection.CreateCommand())
//                    {
//                        updateCmd.CommandText = updateSql;
//                        updateCmd.Parameters.Add(new OracleParameter("unassignedBy", OracleDbType.Varchar2)
//                        {
//                            Value = (object?)assignedBy ?? DBNull.Value
//                        });
//                        updateCmd.Parameters.Add(new OracleParameter("operationId", OracleDbType.Int32)
//                        {
//                            Value = operationId
//                        });

//                        await updateCmd.ExecuteNonQueryAsync();
//                    }

//                    // Insert new
//                    using (var insertCmd = (DbCommand)connection.CreateCommand())
//                    {
//                        insertCmd.CommandText = insertSql;
//                        insertCmd.Parameters.Add(new OracleParameter("machineId", OracleDbType.Int32)
//                        {
//                            Value = machineId
//                        });
//                        insertCmd.Parameters.Add(new OracleParameter("operationId", OracleDbType.Int32)
//                        {
//                            Value = operationId
//                        });
//                        insertCmd.Parameters.Add(new OracleParameter("opName", OracleDbType.Varchar2)
//                        {
//                            Value = opName
//                        });
//                        insertCmd.Parameters.Add(new OracleParameter("assignedBy", OracleDbType.Varchar2)
//                        {
//                            Value = (object?)assignedBy ?? DBNull.Value
//                        });
//                        insertCmd.Parameters.Add(new OracleParameter("notes", OracleDbType.Varchar2)
//                        {
//                            Value = (object?)notes ?? DBNull.Value
//                        });

//                        await insertCmd.ExecuteNonQueryAsync();
//                    }

//                    _logger.LogInformation(
//                        "Recorded assignment: Machine {MachineId} -> Operation {OperationId} ({OpName})",
//                        machineId, operationId, opName);
//                }
//                finally
//                {
//                    await connection.CloseAsync();
//                }
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error recording assignment for Machine {MachineId}, Operation {OperationId}",
//                    machineId, operationId);
//                throw;
//            }
//        }

//        public async Task RecordUnassignmentAsync(int machineId, int operationId,
//            string? unassignedBy = null, string? notes = null)
//        {
//            try
//            {
//                var sql = $@"
//                    UPDATE {_historyTable}
//                    SET IS_CURRENT = 'N',
//                        UNASSIGNED_DT = SYSDATE,
//                        UNASSIGNED_BY = :unassignedBy,
//                        NOTES = NVL(NOTES, '') || :additionalNote
//                    WHERE MACHINE_ID = :machineId 
//                    AND OPERATION_ID = :operationId
//                    AND IS_CURRENT = 'Y'";

//                await using var connection = (DbConnection)_context.Database.GetDbConnection();
//                await connection.OpenAsync();

//                try
//                {
//                    using var cmd = (DbCommand)connection.CreateCommand();
//                    cmd.CommandText = sql;
//                    cmd.Parameters.Add(new OracleParameter("unassignedBy", OracleDbType.Varchar2)
//                    {
//                        Value = (object?)unassignedBy ?? DBNull.Value
//                    });
//                    cmd.Parameters.Add(new OracleParameter("additionalNote", OracleDbType.Varchar2)
//                    {
//                        Value = (object?)notes != null ? $" | Unassigned: {notes}" : " | Unassigned"
//                    });
//                    cmd.Parameters.Add(new OracleParameter("machineId", OracleDbType.Int32)
//                    {
//                        Value = machineId
//                    });
//                    cmd.Parameters.Add(new OracleParameter("operationId", OracleDbType.Int32)
//                    {
//                        Value = operationId
//                    });

//                    var rowsAffected = await cmd.ExecuteNonQueryAsync();

//                    _logger.LogInformation(
//                        "Recorded unassignment: Machine {MachineId} -> Operation {OperationId}, Rows affected: {Rows}",
//                        machineId, operationId, rowsAffected);
//                }
//                finally
//                {
//                    await connection.CloseAsync();
//                }
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error recording unassignment for Machine {MachineId}, Operation {OperationId}",
//                    machineId, operationId);
//                throw;
//            }
//        }

//        public async Task<IEnumerable<MachineOperationHistoryDto>> GetCurrentAssignmentsAsync(int? machineId = null)
//        {
//            var filter = new MachineOperationHistoryFilterDto
//            {
//                IsCurrent = true,
//                MachineId = machineId,
//                PageSize = 1000
//            };

//            var result = await GetHistoryAsync(filter);
//            return result.Items;
//        }

//        public async Task<IEnumerable<MachineOperationSummaryDto>> GetMachineSummariesAsync(int? machineId = null)
//        {
//            try
//            {
//                var whereClause = machineId.HasValue ? "WHERE MACHINE_ID = :machineId" : "";
//                var parameters = new List<OracleParameter>();

//                if (machineId.HasValue)
//                {
//                    parameters.Add(new OracleParameter("machineId", OracleDbType.Int32)
//                    {
//                        Value = machineId.Value
//                    });
//                }

//                var sql = $@"
//                    SELECT 
//                        m.MACHINE_ID,
//                        m.MACHINE_TAGNO,
//                        m.MACHINE_NAME,
//                        COUNT(*) as TOTAL_OPERATIONS,
//                        SUM(CASE WHEN IS_CURRENT = 'Y' THEN 1 ELSE 0 END) as CURRENT_OPERATIONS,
//                        MIN(ASSIGNED_DT) as FIRST_ASSIGNED,
//                        MAX(ASSIGNED_DT) as LAST_ASSIGNED,
//                        SUM(CASE 
//                            WHEN UNASSIGNED_DT IS NOT NULL 
//                            THEN (UNASSIGNED_DT - ASSIGNED_DT) * 24 * 60 
//                            ELSE (SYSDATE - ASSIGNED_DT) * 24 * 60 
//                        END) as TOTAL_MINUTES
//                    FROM {_historyTable} h
//                    JOIN {_machineTable} m ON h.MACHINE_ID = m.MACHINE_ID
//                    {whereClause}
//                    GROUP BY m.MACHINE_ID, m.MACHINE_TAGNO, m.MACHINE_NAME
//                    ORDER BY CURRENT_OPERATIONS DESC, LAST_ASSIGNED DESC";

//                var summaries = new List<MachineOperationSummaryDto>();

//                await using var connection = (DbConnection)_context.Database.GetDbConnection();
//                await connection.OpenAsync();

//                try
//                {
//                    using var cmd = (DbCommand)connection.CreateCommand();
//                    cmd.CommandText = sql;

//                    foreach (var param in parameters)
//                    {
//                        cmd.Parameters.Add(param);
//                    }

//                    await using var reader = await cmd.ExecuteReaderAsync();
//                    while (await reader.ReadAsync())
//                    {
//                        var totalMinutes = reader.IsDBNull(reader.GetOrdinal("TOTAL_MINUTES"))
//                            ? 0
//                            : reader.GetDouble(reader.GetOrdinal("TOTAL_MINUTES"));

//                        summaries.Add(new MachineOperationSummaryDto
//                        {
//                            MachineId = reader.GetInt32(reader.GetOrdinal("MACHINE_ID")),
//                            MachineTagno = reader.GetString(reader.GetOrdinal("MACHINE_TAGNO")),
//                            MachineName = reader.GetString(reader.GetOrdinal("MACHINE_NAME")),
//                            TotalOperations = reader.GetInt32(reader.GetOrdinal("TOTAL_OPERATIONS")),
//                            CurrentOperations = reader.GetInt32(reader.GetOrdinal("CURRENT_OPERATIONS")),
//                            FirstAssigned = reader.IsDBNull(reader.GetOrdinal("FIRST_ASSIGNED"))
//                                ? null
//                                : reader.GetDateTime(reader.GetOrdinal("FIRST_ASSIGNED")),
//                            LastAssigned = reader.IsDBNull(reader.GetOrdinal("LAST_ASSIGNED"))
//                                ? null
//                                : reader.GetDateTime(reader.GetOrdinal("LAST_ASSIGNED")),
//                            TotalActiveDuration = TimeSpan.FromMinutes(totalMinutes)
//                        });
//                    }
//                }
//                finally
//                {
//                    await connection.CloseAsync();
//                }

//                return summaries;
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error in GetMachineSummariesAsync");
//                throw;
//            }
//        }

//        public async Task<MachineOperationHistoryDto?> GetByIdAsync(int historyId)
//        {
//            try
//            {
//                var sql = $@"
//                    SELECT 
//                        h.HISTORY_ID,
//                        h.MACHINE_ID,
//                        m.MACHINE_TAGNO,
//                        m.MACHINE_NAME,
//                        m.MACHINE_MODEL,
//                        h.OPERATION_ID,
//                        h.OP_NAME,
//                        o.OPERATION_SAM,
//                        h.ASSIGNED_DT,
//                        h.UNASSIGNED_DT,
//                        h.IS_CURRENT,
//                        h.ASSIGNED_BY,
//                        h.UNASSIGNED_BY,
//                        h.NOTES
//                    FROM {_historyTable} h
//                    JOIN {_machineTable} m ON h.MACHINE_ID = m.MACHINE_ID
//                    LEFT JOIN {_operationTable} o ON h.OPERATION_ID = o.OPERATION_ID
//                    WHERE h.HISTORY_ID = :historyId";

//                await using var connection = (DbConnection)_context.Database.GetDbConnection();
//                await connection.OpenAsync();

//                try
//                {
//                    using var cmd = (DbCommand)connection.CreateCommand();
//                    cmd.CommandText = sql;
//                    cmd.Parameters.Add(new OracleParameter("historyId", OracleDbType.Int32)
//                    {
//                        Value = historyId
//                    });

//                    await using var reader = await cmd.ExecuteReaderAsync();

//                    if (await reader.ReadAsync())
//                    {
//                        return MapHistoryFromReader(reader);
//                    }

//                    return null;
//                }
//                finally
//                {
//                    await connection.CloseAsync();
//                }
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error in GetByIdAsync for {HistoryId}", historyId);
//                throw;
//            }
//        }

//        private static MachineOperationHistoryDto MapHistoryFromReader(DbDataReader reader)
//        {
//            var assignedDt = reader.GetDateTime(reader.GetOrdinal("ASSIGNED_DT"));
//            var unassignedDt = reader.IsDBNull(reader.GetOrdinal("UNASSIGNED_DT"))
//                ? (DateTime?)null
//                : reader.GetDateTime(reader.GetOrdinal("UNASSIGNED_DT"));

//            TimeSpan? duration = null;
//            if (unassignedDt.HasValue)
//            {
//                duration = unassignedDt.Value - assignedDt;
//            }
//            else
//            {
//                duration = DateTime.Now - assignedDt;
//            }

//            return new MachineOperationHistoryDto(
//                reader.GetInt32(reader.GetOrdinal("HISTORY_ID")),
//                reader.GetInt32(reader.GetOrdinal("MACHINE_ID")),
//                reader.GetString(reader.GetOrdinal("MACHINE_TAGNO")),
//                reader.IsDBNull(reader.GetOrdinal("MACHINE_NAME")) ? null : reader.GetString(reader.GetOrdinal("MACHINE_NAME")),
//                reader.IsDBNull(reader.GetOrdinal("MACHINE_MODEL")) ? null : reader.GetString(reader.GetOrdinal("MACHINE_MODEL")),
//                reader.GetInt32(reader.GetOrdinal("OPERATION_ID")),
//                reader.GetString(reader.GetOrdinal("OP_NAME")),
//                reader.IsDBNull(reader.GetOrdinal("OPERATION_SAM")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("OPERATION_SAM")),
//                assignedDt,
//                unassignedDt,
//                reader.GetString(reader.GetOrdinal("IS_CURRENT")) == "Y",
//                reader.IsDBNull(reader.GetOrdinal("ASSIGNED_BY")) ? null : reader.GetString(reader.GetOrdinal("ASSIGNED_BY")),
//                reader.IsDBNull(reader.GetOrdinal("UNASSIGNED_BY")) ? null : reader.GetString(reader.GetOrdinal("UNASSIGNED_BY")),
//                reader.IsDBNull(reader.GetOrdinal("NOTES")) ? null : reader.GetString(reader.GetOrdinal("NOTES")),
//                duration
//            );
//        }
//    }
//}