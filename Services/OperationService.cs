
using Dapper;
using Sap.Data.Hana;
using System.Data;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using Virtual_Sweing_Unit_Web_Based.Helpers;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Operation;
using static Virtual_Sweing_Unit_Web_Based.Models.DTO.LineHistoryDto;

namespace Virtual_Sweing_Unit_Web_Based.Services
{
    public interface IOperationService
    {
        Task<PagedResult<OperationDto>> GetPagedAsync(OperationFilterDto filter);

        Task<OperationDto?> GetByIdAsync(int id);
        Task<OperationDto> CreateAsync(CreateOperationDto dto);
        Task<OperationDto> UpdateAsync(newUpdateOperationDto dto);
        Task DeleteAsync(int id);
        Task<IEnumerable<MachineLookupDto>> GetMachineLookupAsync(int? excludeOperationId = null);

        // NEW: unfiltered machine list for filter dropdowns (unlike GetMachineLookupAsync,
        // this does NOT exclude machines that are currently assigned — a history filter
        // needs to find busy machines too, not just ones available for new assignment).
        Task<IEnumerable<MachineLookupDto>> GetAllMachinesLookupAsync();

        Task<MachineAssignmentResponseDto> AssignMachineAsync(MachineAssignmentRequestDto dto);
        Task<MachineAssignmentResponseDto> ReleaseMachineAsync(MachineAssignmentRequestDto dto);
        Task<IEnumerable<MachineAssignmentHistoryDto>> GetAssignmentHistoryAsync(int operationId);
        Task<IEnumerable<MachineAssignmentHistoryDto>> GetCurrentAssignmentsAsync(int? machineId = null);
        Task<PagedResult<MachineAssignmentHistoryDto>> GetHistoryPagedAsync(MachineAssignmentHistoryFilterDto filter);
        Task<IEnumerable<MachineAssignmentHistoryDto>> GetHistoryByMachineAsync(int machineId);
        Task<IEnumerable<ModelLookupDto>> GetModelLookupAsync();
        Task<IEnumerable<LineLookupDto>> GetLineLookupAsync();

        // NEW: line-wise, date-wise grouped history
        Task<IEnumerable<LineHistoryGroupDto>> GetLineWiseHistoryAsync(int? lineId, DateTime? fromDate, DateTime? toDate);
    }

    public class OperationService : IOperationService
    {
        private readonly SapHanaConnectionFactory _connectionFactory;
        private readonly IEmployeeService _employeeService;
        private readonly ILogger<OperationService> _logger;
        private static readonly Random _random = new Random();

        private const string OperationTable = "ZPP_VS_OPERATION";
        private const string MachineTable = "ZPP_VS_MACHINES";
        private const string LineTable = "ZPP_VS_LINE";
        private const string HistoryTable = "SAPHANADB.ZPP_VS_MACHASG_H";
        private const string ModelLineJoinSql = @"
    LEFT JOIN (
        SELECT mo.operation_id, mo.model_master_id,
               ROW_NUMBER() OVER (PARTITION BY mo.operation_id ORDER BY mo.created_date DESC) AS rn
        FROM zpp_vs_model_op mo
        WHERE mo.isactive = '1'
    ) mdl ON mdl.operation_id = o.OPERATION_ID AND mdl.rn = 1
    LEFT JOIN zpp_vs_model mm ON mm.model_master_id = mdl.model_master_id
    LEFT JOIN (
        SELECT ma.model_master_id, ma.line_id,
               ROW_NUMBER() OVER (PARTITION BY ma.model_master_id ORDER BY ma.start_date DESC) AS rn
        FROM zpp_vs_model_asg ma
        WHERE ma.is_active = '1'
    ) asg ON asg.model_master_id = mdl.model_master_id AND asg.rn = 1
    LEFT JOIN zpp_vs_line l ON l.line_id = asg.line_id";


        public OperationService(
            SapHanaConnectionFactory connectionFactory,
            ILogger<OperationService> logger,
            IEmployeeService employeeService)
        {
            _connectionFactory = connectionFactory;
            _logger = logger;
            _employeeService = employeeService;
        }

        // =====================================================================
        // 🔹 READ OPERATIONS
        // =====================================================================

        public async Task<PagedResult<OperationDto>> GetPagedAsync(OperationFilterDto filter)
        {
            var pageSize = Math.Min(filter.PageSize, 100);
            var page = Math.Max(filter.Page, 1);
            var offset = (page - 1) * pageSize;

            var whereConditions = new List<string>();
            var param = new DynamicParameters();
            if (filter.ModelMasterId.HasValue)
            {
                whereConditions.Add("mdl.model_master_id = :modelMasterId");
                param.Add(":modelMasterId", filter.ModelMasterId.Value, DbType.Int32);
            }

            if (filter.LineId.HasValue)
            {
                whereConditions.Add("asg.line_id = :lineId");
                param.Add(":lineId", filter.LineId.Value, DbType.Int32);
            }
            if (filter.MachineId.HasValue)
            {
                whereConditions.Add("o.MACHINE_ID = :machineId");
                param.Add(":machineId", SapIdConverter.ToSap(filter.MachineId.Value), DbType.String, ParameterDirection.Input, 10);
            }

            if (filter.MinSam.HasValue)
            {
                whereConditions.Add("o.OPERATION_SAM >= :minSam");
                param.Add(":minSam", filter.MinSam.Value, DbType.Decimal);
            }

            if (filter.MaxSam.HasValue)
            {
                whereConditions.Add("o.OPERATION_SAM <= :maxSam");
                param.Add(":maxSam", filter.MaxSam.Value, DbType.Decimal);
            }

            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                whereConditions.Add("(LOWER(o.OPERATION_NAME) LIKE :searchTermName OR LOWER(m.MACHINE_TAGNO) LIKE :searchTermTag)");
                var likeValue = $"%{filter.SearchTerm.ToLower()}%";
                param.Add(":searchTermName", likeValue, DbType.String, ParameterDirection.Input, 4000);
                param.Add(":searchTermTag", likeValue, DbType.String, ParameterDirection.Input, 4000);
            }

            var whereClause = whereConditions.Any() ? "WHERE " + string.Join(" AND ", whereConditions) : string.Empty;

            var countSql = $@"
    SELECT COUNT(*) 
    FROM {OperationTable} o
    LEFT JOIN {MachineTable} m ON o.MACHINE_ID = m.MACHINE_ID
    {ModelLineJoinSql}
    {whereClause}";

            var totalCount = await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteScalarAsync<int>(countSql, param)
            );

            var dataSql = $@"
    SELECT 
        o.OPERATION_ID, o.OPERATION_NAME, o.OPERATION_SAM, o.OPERATION_RATE,
        o.MACHINE_ID, m.MACHINE_NAME, m.MACHINE_MODEL, m.MACHINE_TAGNO,
        mdl.model_master_id AS MODEL_MASTER_ID, mm.model_code AS MODEL_CODE, mm.model_name AS MODEL_NAME,
        asg.line_id AS LINE_ID, l.line_name AS LINE_NAME
    FROM {OperationTable} o
    LEFT JOIN {MachineTable} m ON o.MACHINE_ID = m.MACHINE_ID
    {ModelLineJoinSql}
    {whereClause}
    ORDER BY o.OPERATION_ID DESC
    LIMIT :pageSize OFFSET :offset";

            param.Add(":pageSize", pageSize, DbType.Int32);
            param.Add(":offset", offset, DbType.Int32);

            var items = await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var results = await conn.QueryAsync<dynamic>(dataSql, param);
                return results.Select(MapOperationFromDynamic).ToList();
            });

            return new PagedResult<OperationDto>(items, totalCount, page, pageSize);
        }


        public async Task<IEnumerable<ModelLookupDto>> GetModelLookupAsync()
        {
            var sql = @"
        SELECT model_master_id AS ModelMasterId,
               model_code || ' - ' || COALESCE(model_name, '') AS DisplayName
        FROM zpp_vs_model
        WHERE is_active = '1'
        ORDER BY model_code";

            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var results = await conn.QueryAsync<dynamic>(sql);
                return results.Select(row => new ModelLookupDto(
                    Convert.ToInt32(row.MODELMASTERID),
                    row.DISPLAYNAME as string
                )).ToList();
            });
        }

        public async Task<IEnumerable<LineLookupDto>> GetLineLookupAsync()
        {
            var sql = @"
        SELECT line_id AS LineId, line_name AS DisplayName
        FROM zpp_vs_line
        ORDER BY line_name";

            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var results = await conn.QueryAsync<dynamic>(sql);
                return results.Select(row => new LineLookupDto(
                    Convert.ToInt32(row.LINEID),
                    row.DISPLAYNAME as string
                )).ToList();
            });
        }

        public async Task<OperationDto?> GetByIdAsync(int id)
        {
            var stringId = SapIdConverter.ToSap(id);
            var sql = $@"
    SELECT 
        o.OPERATION_ID, o.OPERATION_NAME, o.OPERATION_SAM, o.OPERATION_RATE,
        o.MACHINE_ID, m.MACHINE_NAME, m.MACHINE_MODEL, m.MACHINE_TAGNO,
        mdl.model_master_id AS MODEL_MASTER_ID, mm.model_code AS MODEL_CODE, mm.model_name AS MODEL_NAME,
        asg.line_id AS LINE_ID, l.line_name AS LINE_NAME
    FROM {OperationTable} o
    LEFT JOIN {MachineTable} m ON o.MACHINE_ID = m.MACHINE_ID
    {ModelLineJoinSql}
    WHERE o.OPERATION_ID = :id";

            var param = new DynamicParameters();
            param.Add(":id", stringId, DbType.String, ParameterDirection.Input, 10);

            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var row = await conn.QueryFirstOrDefaultAsync<dynamic>(sql, param);
                return row == null ? null : MapOperationFromDynamic(row);
            });
        }

        public async Task<IEnumerable<MachineLookupDto>> GetMachineLookupAsync(int? excludeOperationId = null)
        {
            var sql = $@"
        SELECT 
            m.MACHINE_ID,
            m.MACHINE_TAGNO || ' - ' || COALESCE(m.MACHINE_NAME, 'NO-NAME') || 
                CASE WHEN m.MACHINE_MODEL IS NOT NULL THEN ' (' || m.MACHINE_MODEL || ')' ELSE '' END as DISPLAY_NAME
        FROM {MachineTable} m
        WHERE 1=1";

            var param = new DynamicParameters();

            if (excludeOperationId.HasValue)
            {
                var stringExcludeId = SapIdConverter.ToSap(excludeOperationId.Value);

                string? assignedMachineId = null;
                var getMachineSql = $@"
            SELECT MACHINE_ID 
            FROM {OperationTable} 
            WHERE OPERATION_ID = :opId AND MACHINE_STATUS = 'ASSIGNED'";

                var getMachineParam = new DynamicParameters();
                getMachineParam.Add(":opId", stringExcludeId, DbType.String, ParameterDirection.Input, 10);

                assignedMachineId = await _connectionFactory.WithConnectionAsync(async conn =>
                    await conn.QueryFirstOrDefaultAsync<string>(getMachineSql, getMachineParam));

                if (!string.IsNullOrEmpty(assignedMachineId))
                {
                    sql += @"
                AND (
                    NOT EXISTS (
                        SELECT 1 FROM ZPP_VS_OPERATION o 
                        WHERE o.MACHINE_ID = m.MACHINE_ID 
                          AND o.MACHINE_STATUS = 'ASSIGNED'
                          AND o.OPERATION_ID != :excludeId
                    )
                    OR m.MACHINE_ID = :currentMachineId
                )";
                    param.Add(":excludeId", stringExcludeId, DbType.String, ParameterDirection.Input, 10);
                    param.Add(":currentMachineId", assignedMachineId, DbType.String, ParameterDirection.Input, 10);
                }
                else
                {
                    sql += @"
                AND NOT EXISTS (
                    SELECT 1 FROM ZPP_VS_OPERATION o 
                    WHERE o.MACHINE_ID = m.MACHINE_ID 
                      AND o.MACHINE_STATUS = 'ASSIGNED'
                )";
                }
            }
            else
            {
                sql += @"
            AND NOT EXISTS (
                SELECT 1 FROM ZPP_VS_OPERATION o 
                WHERE o.MACHINE_ID = m.MACHINE_ID 
                  AND o.MACHINE_STATUS = 'ASSIGNED'
            )";
            }

            sql += " ORDER BY m.MACHINE_TAGNO";

            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var results = await conn.QueryAsync<dynamic>(sql, param);
                return results.Select(row => new MachineLookupDto(
                    SapIdConverter.FromSap(row.MACHINE_ID?.ToString()),
                    row.DISPLAY_NAME as string
                )).ToList();
            });
        }

        
        public async Task<IEnumerable<MachineLookupDto>> GetAllMachinesLookupAsync()
        {
            var sql = $@"
        SELECT 
            m.MACHINE_ID,
            m.MACHINE_TAGNO || ' - ' || COALESCE(m.MACHINE_NAME, 'NO-NAME') || 
                CASE WHEN m.MACHINE_MODEL IS NOT NULL THEN ' (' || m.MACHINE_MODEL || ')' ELSE '' END as DISPLAY_NAME
        FROM {MachineTable} m
        ORDER BY m.MACHINE_TAGNO";

            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var results = await conn.QueryAsync<dynamic>(sql);
                return results.Select(row => new MachineLookupDto(
                    SapIdConverter.FromSap(row.MACHINE_ID?.ToString()),
                    row.DISPLAY_NAME as string
                )).ToList();
            });
        }

     

        public async Task<OperationDto> CreateAsync(CreateOperationDto dto)
        {
            try
            {
                _logger.LogInformation("Creating operation: {@Dto}", dto);

                var maxIdSql = $"SELECT MAX(CAST(OPERATION_ID AS INTEGER)) FROM {OperationTable}";
                var maxId = await _connectionFactory.WithConnectionAsync(async conn =>
                    await conn.ExecuteScalarAsync<int?>(maxIdSql)
                );
                var newId = ((maxId ?? 0) + 1).ToString();

                var machineStatus = dto.MachineId.HasValue ? "ASSIGNED" : "UNASSIGNED";

                var sql = $@"
            INSERT INTO {OperationTable} (
                OPERATION_ID, OPERATION_NAME, OPERATION_SAM, OPERATION_RATE,
                MACHINE_ID, MACHINE_STATUS
            ) VALUES (
                :id, :name, :sam, :rate, :machineId, :status
            )";

                var param = new DynamicParameters();
                param.Add(":id", newId, DbType.String, ParameterDirection.Input, 10);
                param.Add(":name", dto.OperationName, DbType.String, ParameterDirection.Input, 100);
                param.Add(":sam", dto.OperationSam ?? (object)DBNull.Value, DbType.Decimal);
                param.Add(":rate", dto.OperationRate ?? (object)DBNull.Value, DbType.Decimal);
                param.Add(":machineId", dto.MachineId.HasValue ? SapIdConverter.ToSap(dto.MachineId.Value) : (object)DBNull.Value, DbType.String, ParameterDirection.Input, 10);
                param.Add(":status", machineStatus, DbType.String, ParameterDirection.Input, 20);

                await _connectionFactory.WithConnectionAsync(async conn =>
                    await conn.ExecuteAsync(sql, param, commandTimeout: 30)
                );

                if (dto.MachineId.HasValue)
                {
                    try
                    {
                        await RecordAssignmentAsync(newId, dto.MachineId.Value, "Initial assignment on creation");
                    }
                    catch (Exception histEx)
                    {
                        _logger.LogError(histEx, "History recording failed but operation {OperationId} was created", newId);
                    }
                }

                var createdOp = await GetByIdAsync(SapIdConverter.FromSap(newId));
                if (createdOp == null)
                    throw new InvalidOperationException($"Failed to retrieve created operation with ID {newId}");

                return createdOp;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "FAILED to create operation");
                throw;
            }
        }

        public async Task<OperationDto> UpdateAsync(newUpdateOperationDto dto)
        {
            var stringId = SapIdConverter.ToSap(dto.OperationId);
            var oldOperation = await GetByIdAsync(dto.OperationId);
            if (oldOperation == null)
                throw new KeyNotFoundException($"Operation {dto.OperationId} not found");

            var machineChanged = oldOperation.MachineId != dto.MachineId;

            if (machineChanged)
            {
                var stringOpId = SapIdConverter.ToSap(dto.OperationId);

                if (oldOperation.MachineId.HasValue)
                {
                    try { await RecordReleaseAsync(stringOpId, oldOperation.MachineId.Value, "Reassigned to different machine"); }
                    catch (Exception ex) { _logger.LogError(ex, "History recording failed during reassign release"); }

                    try
                    {
                        var oldMachineIdString = SapIdConverter.ToSap(oldOperation.MachineId.Value);
                        await _employeeService.TransferActiveScansForMachineAsync(oldMachineIdString, null);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to close active scans for old machine during reassignment");
                    }
                }

                if (dto.MachineId.HasValue)
                {
                    try { await RecordAssignmentAsync(stringOpId, dto.MachineId.Value, "Reassignment from update"); }
                    catch (Exception ex) { _logger.LogError(ex, "History recording failed during reassign assignment"); }

                    try
                    {
                        var newMachineIdString = SapIdConverter.ToSap(dto.MachineId.Value);
                        var transferredCount = await _employeeService.TransferActiveScansForMachineAsync(newMachineIdString, stringOpId);
                        if (transferredCount == 0)
                        {
                            await _employeeService.AutoReopenLastScanForMachineAsync(newMachineIdString, stringOpId);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to transfer/resume scans for new machine during reassignment");
                    }
                }
            }

            var machineStatus = dto.MachineId.HasValue ? "ASSIGNED" : "RELEASED";
            var sql = $@"
        UPDATE {OperationTable}
        SET OPERATION_NAME = :name,
            OPERATION_SAM = :sam,
            OPERATION_RATE = :rate,
            MACHINE_ID = :machineId,
            MACHINE_STATUS = :status
        WHERE OPERATION_ID = :id";

            var param = new DynamicParameters();
            param.Add(":name", dto.OperationName, DbType.String, ParameterDirection.Input, 100);
            param.Add(":sam", dto.OperationSam ?? (object)DBNull.Value, DbType.Decimal);
            param.Add(":rate", dto.OperationRate ?? (object)DBNull.Value, DbType.Decimal);
            param.Add(":machineId", dto.MachineId.HasValue ? SapIdConverter.ToSap(dto.MachineId.Value) : (object)DBNull.Value, DbType.String, ParameterDirection.Input, 10);
            param.Add(":status", machineStatus, DbType.String, ParameterDirection.Input, 20);
            param.Add(":id", stringId, DbType.String, ParameterDirection.Input, 10);

            await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteAsync(sql, param, commandTimeout: 30)
            );

            return await GetByIdAsync(dto.OperationId) ?? throw new InvalidOperationException("Failed to retrieve updated operation");
        }

        public async Task DeleteAsync(int id)
        {
            var stringId = SapIdConverter.ToSap(id);
            var sql = $"DELETE FROM {OperationTable} WHERE OPERATION_ID = :id";
            var param = new DynamicParameters();
            param.Add(":id", stringId, DbType.String, ParameterDirection.Input, 10);

            var rows = await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteAsync(sql, param, commandTimeout: 30)
            );

            if (rows == 0)
                throw new KeyNotFoundException($"Operation {id} not found");
        }

        // =====================================================================
        // 🔹 MACHINE ASSIGNMENT / RELEASE
        // =====================================================================

        public async Task<MachineAssignmentResponseDto> AssignMachineAsync(MachineAssignmentRequestDto dto)
        {
            var currentOp = await GetByIdAsync(dto.OperationId);
            if (currentOp == null)
                throw new KeyNotFoundException($"Operation {dto.OperationId} not found");

            if (!dto.MachineId.HasValue)
                throw new InvalidOperationException("MachineId is required for assignment");

            var response = new MachineAssignmentResponseDto
            {
                OperationId = dto.OperationId,
                OperationName = currentOp.OperationName,
                Timestamp = DateTime.Now
            };

            var stringOpId = SapIdConverter.ToSap(dto.OperationId);
            var stringMachineId = SapIdConverter.ToSap(dto.MachineId.Value);

            if (currentOp.MachineId.HasValue && currentOp.MachineId != dto.MachineId)
            {
                try { await RecordReleaseAsync(stringOpId, currentOp.MachineId.Value, "Reassigned to different machine"); }
                catch (Exception ex) { _logger.LogError(ex, "History recording failed during reassign release"); }
                response.PreviousMachine = $"{currentOp.MachineTagno} - {currentOp.MachineName}";
                response.Status = "REASSIGNED";
            }
            else if (!currentOp.MachineId.HasValue)
            {
                response.Status = "ASSIGNED";
            }
            else
            {
                response.Status = "NO_CHANGE";
                return response;
            }

            var updateSql = $@"
        UPDATE {OperationTable}
        SET MACHINE_ID = :machineId,
            MACHINE_STATUS = 'ASSIGNED'
        WHERE OPERATION_ID = :operationId";

            var updateParam = new DynamicParameters();
            updateParam.Add(":machineId", stringMachineId, DbType.String, ParameterDirection.Input, 10);
            updateParam.Add(":operationId", stringOpId, DbType.String, ParameterDirection.Input, 10);

            await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteAsync(updateSql, updateParam, commandTimeout: 30));
            try
            {
                var transferredCount = await _employeeService.TransferActiveScansForMachineAsync(stringMachineId, stringOpId);
                if (transferredCount == 0)
                {
                    await _employeeService.AutoReopenLastScanForMachineAsync(stringMachineId, stringOpId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to transfer/resume scans for machine {MachineId} to operation {OperationId}",
                    stringMachineId, stringOpId);
            }
            try
            {
                await RecordAssignmentAsync(stringOpId, dto.MachineId.Value, dto.Notes);
            }
            catch (Exception histEx)
            {
                _logger.LogError(histEx, "History recording failed but machine {MachineId} was assigned to operation {OperationId}", dto.MachineId, dto.OperationId);
            }

            return response;
        }

        public async Task<MachineAssignmentResponseDto> ReleaseMachineAsync(MachineAssignmentRequestDto dto)
        {
            var currentOp = await GetByIdAsync(dto.OperationId);
            if (currentOp == null)
                throw new KeyNotFoundException($"Operation {dto.OperationId} not found");

            if (!currentOp.MachineId.HasValue)
                throw new InvalidOperationException("Operation has no machine assigned");

            var response = new MachineAssignmentResponseDto
            {
                OperationId = dto.OperationId,
                OperationName = currentOp.OperationName,
                PreviousMachine = $"{currentOp.MachineTagno} - {currentOp.MachineName}",
                Status = "RELEASED",
                Timestamp = DateTime.Now
            };

            var stringOpId = SapIdConverter.ToSap(dto.OperationId);

            var updateSql = $@"
        UPDATE {OperationTable}
        SET MACHINE_ID = '',
            MACHINE_STATUS = 'RELEASED'
        WHERE OPERATION_ID = :operationId";

            var param = new DynamicParameters();
            param.Add(":operationId", stringOpId, DbType.String, ParameterDirection.Input, 10);

            await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteAsync(updateSql, param, commandTimeout: 30)
            );
            var releasedMachineIdString = SapIdConverter.ToSap(currentOp.MachineId!.Value);
            try
            {
                await _employeeService.TransferActiveScansForMachineAsync(releasedMachineIdString, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to close active scans for released machine {MachineId}", releasedMachineIdString);
            }
            double? durationMinutes = null;
            try
            {
                durationMinutes = await RecordReleaseAsync(stringOpId, currentOp.MachineId.Value, dto.Notes);
            }
            catch (Exception histEx)
            {
                _logger.LogError(histEx, "History recording failed but machine was released from operation {OperationId}", dto.OperationId);
            }

            if (durationMinutes.HasValue)
            {
                var hours = (int)(durationMinutes.Value / 60);
                var mins = (int)(durationMinutes.Value % 60);
                response.Duration = hours > 0 ? $"{hours}h {mins}m" : $"{mins}m";
            }

            return response;
        }


        private string HistorySelectWithJoinsSql => $@"
        SELECT 
            h.ASSIGNMENT_ID, 
            h.OPERATION_ID, 
            o.OPERATION_NAME,
            h.MACHINE_ID, 
            m.MACHINE_TAGNO,
            m.MACHINE_NAME,
            m.MACHINE_MODEL,
            h.LINE_ID, 
            l.LINE_NAME,
            h.MODEL_MASTER_ID,
            mm.model_code AS MODEL_CODE,
            h.ASSIGNMENT_TYPE, 
            h.ASSIGNED_AT,
            h.RELEASED_AT,
            h.NOTES, 
            h.DURATION, 
            h.ISCURRENT
        FROM {HistoryTable} h
        LEFT JOIN {OperationTable} o ON o.OPERATION_ID = h.OPERATION_ID
        LEFT JOIN {MachineTable} m ON m.MACHINE_ID = h.MACHINE_ID
        LEFT JOIN {LineTable} l ON l.LINE_ID = h.LINE_ID
        LEFT JOIN zpp_vs_model mm ON mm.model_master_id = h.MODEL_MASTER_ID";

        public async Task<IEnumerable<MachineAssignmentHistoryDto>> GetAssignmentHistoryAsync(int operationId)
        {
            var stringOpId = SapIdConverter.ToSap(operationId);

            var sql = $@"
        {HistorySelectWithJoinsSql}
        WHERE h.OPERATION_ID = :operationId
        ORDER BY h.ASSIGNED_AT DESC";

            var param = new DynamicParameters();
            param.Add(":operationId", stringOpId, DbType.String, ParameterDirection.Input, 10);

            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var results = await conn.QueryAsync<dynamic>(sql, param);
                return results.Select(MapHistoryFromDynamic).ToList();
            });
        }

        public async Task<IEnumerable<MachineAssignmentHistoryDto>> GetCurrentAssignmentsAsync(int? machineId = null)
        {
            var whereClause = machineId.HasValue ? "AND h.MACHINE_ID = :machineId" : "";
            var param = new DynamicParameters();

            if (machineId.HasValue)
                param.Add(":machineId", SapIdConverter.ToSap(machineId.Value), DbType.String, ParameterDirection.Input, 10);

            var sql = $@"
        {HistorySelectWithJoinsSql}
        WHERE h.ISCURRENT = 'Y' {whereClause}
        ORDER BY h.ASSIGNED_AT DESC";

            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var results = await conn.QueryAsync<dynamic>(sql, param);
                return results.Select(MapHistoryFromDynamic).ToList();
            });
        }

        public async Task<PagedResult<MachineAssignmentHistoryDto>> GetHistoryPagedAsync(MachineAssignmentHistoryFilterDto filter)
        {
            var whereConditions = new List<string> { "1=1" };
            var param = new DynamicParameters();

            if (filter.MachineId.HasValue)
            {
                whereConditions.Add("h.MACHINE_ID = :machineId");
                param.Add(":machineId", SapIdConverter.ToSap(filter.MachineId.Value), DbType.String, ParameterDirection.Input, 10);
            }

            if (filter.OperationId.HasValue)
            {
                whereConditions.Add("h.OPERATION_ID = :operationId");
                param.Add(":operationId", SapIdConverter.ToSap(filter.OperationId.Value), DbType.String, ParameterDirection.Input, 10);
            }

            // NEW: filter by the line snapshotted on the history row.
            if (filter.LineId.HasValue)
            {
                whereConditions.Add("h.LINE_ID = :lineId");
                param.Add(":lineId", SapIdConverter.ToSap(filter.LineId.Value), DbType.String, ParameterDirection.Input, 10);
            }

            if (filter.FromDate.HasValue)
            {
                whereConditions.Add("h.ASSIGNED_AT >= :fromDate");
                param.Add(":fromDate", DateTimeToSapDecimal(filter.FromDate.Value), DbType.Decimal);
            }

            if (filter.ToDate.HasValue)
            {
                whereConditions.Add("h.ASSIGNED_AT <= :toDate");
                param.Add(":toDate", DateTimeToSapDecimal(filter.ToDate.Value.AddDays(1).AddTicks(-1)), DbType.Decimal);
            }

            if (filter.IsCurrent.HasValue)
            {
                whereConditions.Add("h.ISCURRENT = :isCurrent");
                param.Add(":isCurrent", filter.IsCurrent.Value ? "Y" : "N", DbType.String, ParameterDirection.Input, 1);
            }

            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                // Search across notes, operation name, and machine tag/name now that they're joined in.
                whereConditions.Add(@"(
                    LOWER(h.NOTES) LIKE :searchTerm 
                    OR LOWER(o.OPERATION_NAME) LIKE :searchTerm 
                    OR LOWER(m.MACHINE_TAGNO) LIKE :searchTerm 
                    OR LOWER(m.MACHINE_NAME) LIKE :searchTerm
                )");
                param.Add(":searchTerm", $"%{filter.SearchTerm.ToLower()}%", DbType.String, ParameterDirection.Input, 4000);
            }

            var whereClause = "WHERE " + string.Join(" AND ", whereConditions);

          
            var countSql = $@"
        SELECT COUNT(*) 
        FROM {HistoryTable} h
        LEFT JOIN {OperationTable} o ON o.OPERATION_ID = h.OPERATION_ID
        LEFT JOIN {MachineTable} m ON m.MACHINE_ID = h.MACHINE_ID
        {whereClause}";

            var totalCount = await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteScalarAsync<int>(countSql, param)
            );

            var offset = (filter.Page - 1) * filter.PageSize;
            var dataSql = $@"
        {HistorySelectWithJoinsSql}
        {whereClause}
        ORDER BY h.ASSIGNED_AT DESC
        LIMIT :pageSize OFFSET :offset";

            param.Add(":pageSize", filter.PageSize, DbType.Int32);
            param.Add(":offset", offset, DbType.Int32);

            var items = await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var results = await conn.QueryAsync<dynamic>(dataSql, param);
                return results.Select(MapHistoryFromDynamic).ToList();
            });

            return new PagedResult<MachineAssignmentHistoryDto>(items, totalCount, filter.Page, filter.PageSize);
        }

        public async Task<IEnumerable<MachineAssignmentHistoryDto>> GetHistoryByMachineAsync(int machineId)
        {
            var stringMachineId = SapIdConverter.ToSap(machineId);

            var sql = $@"
        {HistorySelectWithJoinsSql}
        WHERE h.MACHINE_ID = :machineId
        ORDER BY h.ASSIGNED_AT DESC";

            var param = new DynamicParameters();
            param.Add(":machineId", stringMachineId, DbType.String, ParameterDirection.Input, 10);

            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var results = await conn.QueryAsync<dynamic>(sql, param);
                return results.Select(MapHistoryFromDynamic).ToList();
            });
        }

        // =====================================================================
        // 🔹 NEW: LINE-WISE, DATE-WISE HISTORY
        // =====================================================================

        public async Task<IEnumerable<LineHistoryGroupDto>> GetLineWiseHistoryAsync(
            int? lineId, DateTime? fromDate, DateTime? toDate)
        {
            var where = new List<string> { "h.LINE_ID IS NOT NULL" };
            var param = new DynamicParameters();

            if (lineId.HasValue)
            {
                where.Add("h.LINE_ID = :lineId");
                param.Add(":lineId", SapIdConverter.ToSap(lineId.Value), DbType.String, ParameterDirection.Input, 10);
            }

            if (fromDate.HasValue)
            {
                where.Add("h.ASSIGNED_AT >= :fromDate");
                param.Add(":fromDate", DateTimeToSapDecimal(fromDate.Value), DbType.Decimal);
            }

            if (toDate.HasValue)
            {
                where.Add("h.ASSIGNED_AT <= :toDate");
                param.Add(":toDate", DateTimeToSapDecimal(toDate.Value.AddDays(1).AddTicks(-1)), DbType.Decimal);
            }

            var sql = $@"
        {HistorySelectWithJoinsSql}
        WHERE {string.Join(" AND ", where)}
        ORDER BY l.LINE_NAME, h.ASSIGNED_AT DESC";

            var rows = await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var results = await conn.QueryAsync<dynamic>(sql, param);
                return results.Select(MapHistoryFromDynamic).ToList();
            });


            return rows
                .GroupBy(r => new { r.LineId, r.LineName })
                .Select(g => new LineHistoryGroupDto(
                    g.Key.LineId,
                    g.Key.LineName,
                    g.GroupBy(r => r.AssignedDt?.Date)
                     .OrderByDescending(d => d.Key)
                     .Select(d => new LineHistoryDayDto(
                         d.Key,
                         d.Select(r => new LineHistoryEntryDto(
                             r.MachineTagno,
                             r.MachineName,
                             r.OperationName,
                             r.AssignedDt,
                             r.ReleasedDt,
                             r.DurationMinutes,
                             r.Duration,
                             r.IsCurrent
                         )).ToList()
                     ))
                     .ToList()
                ))
                .OrderBy(g => g.LineName)
                .ToList();
        }

        // =====================================================================
        // 🔹 HISTORY RECORDING (with retry on duplicate key)
        // =====================================================================

        private async Task<string> GenerateHistoryIdAsync()
        {
            const int maxRetries = 3;
            for (int attempt = 0; attempt < maxRetries; attempt++)
            {
                await Task.Delay(TimeSpan.FromTicks(_random.Next(0, 10000)));

                var maxIdSql = $"SELECT MAX(CAST(ASSIGNMENT_ID AS INTEGER)) FROM {HistoryTable}";
                var maxId = await _connectionFactory.WithConnectionAsync(async conn =>
                    await conn.ExecuteScalarAsync<int?>(maxIdSql));
                return ((maxId ?? 0) + 1).ToString();
            }
            throw new InvalidOperationException("Could not generate a unique history ID after retries.");
        }


        private async Task<string?> ResolveMachineLineIdAsync(string stringMachineId)
        {
            var sql = $@"
        SELECT CURRENT_ID
        FROM {MachineTable}
        WHERE MACHINE_ID = :machineId";

            var param = new DynamicParameters();
            param.Add(":machineId", stringMachineId, DbType.String, ParameterDirection.Input, 10);

            return await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.QueryFirstOrDefaultAsync<string>(sql, param));
        }

        private async Task RecordAssignmentAsync(string operationId, int machineId, string? notes)
        {
            var stringOpId = operationId;
            var stringMachineId = SapIdConverter.ToSap(machineId);
            var lineId = await ResolveMachineLineIdAsync(stringMachineId);

            var closeSql = $@"
        UPDATE {HistoryTable}
        SET ISCURRENT = 'N'
        WHERE OPERATION_ID = :operationId AND ISCURRENT = 'Y'";

            var closeParam = new DynamicParameters();
            closeParam.Add(":operationId", stringOpId, DbType.String, ParameterDirection.Input, 10);

            await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteAsync(closeSql, closeParam, commandTimeout: 30));

            var insertSql = $@"
        INSERT INTO {HistoryTable} (
            ASSIGNMENT_ID, OPERATION_ID, MACHINE_ID, LINE_ID,
            ASSIGNMENT_TYPE, ASSIGNED_AT, RELEASED_AT, 
            NOTES, DURATION, ISCURRENT
        ) VALUES (
            :assignmentId, :operationId, :machineId, :lineId,
            :assignmentType, :assignedAt, :releasedAt,  
            :notes, :duration, :isCurrent
        )";

            var insertParam = new DynamicParameters();
            insertParam.Add(":operationId", stringOpId, DbType.String, ParameterDirection.Input, 10);
            insertParam.Add(":machineId", stringMachineId, DbType.String, ParameterDirection.Input, 10);
            insertParam.Add(":lineId", (object?)lineId ?? DBNull.Value, DbType.String, ParameterDirection.Input, 10);
            insertParam.Add(":assignmentType", "ASSIGNED", DbType.String, ParameterDirection.Input, 20);
            insertParam.Add(":releasedAt", 0M, DbType.Decimal);
            insertParam.Add(":assignedAt", DateTimeToSapDecimal(DateTime.Now), DbType.Decimal);
            insertParam.Add(":notes", notes ?? (object)DBNull.Value, DbType.String, ParameterDirection.Input, 500);
            insertParam.Add(":duration", 0M, DbType.Decimal, ParameterDirection.Input);
            insertParam.Add(":isCurrent", "Y", DbType.String, ParameterDirection.Input, 1);

            const int maxRetries = 3;
            for (int attempt = 0; attempt < maxRetries; attempt++)
            {
                try
                {
                    insertParam = new DynamicParameters(insertParam);
                    var newId = await GenerateHistoryIdAsync();
                    insertParam.Add(":assignmentId", newId, DbType.String, ParameterDirection.Input, 15);

                    await _connectionFactory.WithConnectionAsync(async conn =>
                        await conn.ExecuteAsync(insertSql, insertParam, commandTimeout: 30));
                    return;
                }
                catch (HanaException ex) when (ex.ErrorCode == 301 && attempt < maxRetries - 1)
                {
                    _logger.LogWarning("Duplicate key on history insert, retrying (attempt {Attempt})", attempt + 1);
                }
            }
        }

        private async Task<double?> RecordReleaseAsync(string operationId, int machineId, string? notes)
        {
            var stringOpId = operationId;
            var stringMachineId = SapIdConverter.ToSap(machineId);
            var lineId = await ResolveMachineLineIdAsync(stringMachineId);

            var selectSql = $@"
        SELECT ASSIGNED_AT
        FROM {HistoryTable}
        WHERE OPERATION_ID = :operationId AND MACHINE_ID = :machineId AND ISCURRENT = 'Y'
        LIMIT 1";

            var selectParam = new DynamicParameters();
            selectParam.Add(":operationId", stringOpId, DbType.String, ParameterDirection.Input, 10);
            selectParam.Add(":machineId", stringMachineId, DbType.String, ParameterDirection.Input, 10);

            decimal? assignedAtDecimal = null;
            await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var row = await conn.QueryFirstOrDefaultAsync<dynamic>(selectSql, selectParam);
                if (row != null && row.ASSIGNED_AT is not DBNull)
                    assignedAtDecimal = Convert.ToDecimal(row.ASSIGNED_AT);
            });

            if (assignedAtDecimal == null)
            {
                _logger.LogWarning("No current assignment found for {OpId}/{MachineId}; skipping release history.", stringOpId, stringMachineId);
                return null;
            }

            var updateOldSql = $@"
        UPDATE {HistoryTable}
        SET ISCURRENT = 'N'
        WHERE OPERATION_ID = :operationId AND MACHINE_ID = :machineId AND ISCURRENT = 'Y'";

            await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteAsync(updateOldSql, selectParam, commandTimeout: 30));

            DateTime? assignedDt = SapDecimalToDateTime(assignedAtDecimal);
            double? durationMinutes = null;
            if (assignedDt.HasValue)
                durationMinutes = (DateTime.Now - assignedDt.Value).TotalMinutes;

            var insertSql = $@"
        INSERT INTO {HistoryTable} (
            ASSIGNMENT_ID, OPERATION_ID, MACHINE_ID, LINE_ID,
            ASSIGNMENT_TYPE, ASSIGNED_AT, RELEASED_AT, 
            NOTES, DURATION, ISCURRENT
        ) VALUES (
            :assignmentId, :operationId, :machineId, :lineId,
            :assignmentType, :assignedAt, :releasedAt,  
            :notes, :duration, :isCurrent
        )";

            var insertParam = new DynamicParameters();
            insertParam.Add(":operationId", stringOpId, DbType.String, ParameterDirection.Input, 10);
            insertParam.Add(":machineId", stringMachineId, DbType.String, ParameterDirection.Input, 10);
            insertParam.Add(":lineId", (object?)lineId ?? DBNull.Value, DbType.String, ParameterDirection.Input, 10);
            insertParam.Add(":assignmentType", "RELEASED", DbType.String, ParameterDirection.Input, 20);
            insertParam.Add(":assignedAt", assignedAtDecimal, DbType.Decimal);
            insertParam.Add(":releasedAt", DateTimeToSapDecimal(DateTime.Now), DbType.Decimal);
            insertParam.Add(":notes", notes ?? (object)DBNull.Value, DbType.String, ParameterDirection.Input, 500);
            insertParam.Add(":duration", durationMinutes ?? (object)DBNull.Value, DbType.Decimal);
            insertParam.Add(":isCurrent", "N", DbType.String, ParameterDirection.Input, 1);

            const int maxRetries = 3;
            for (int attempt = 0; attempt < maxRetries; attempt++)
            {
                try
                {
                    insertParam = new DynamicParameters(insertParam);
                    var newId = await GenerateHistoryIdAsync();
                    insertParam.Add(":assignmentId", newId, DbType.String, ParameterDirection.Input, 15);

                    await _connectionFactory.WithConnectionAsync(async conn =>
                        await conn.ExecuteAsync(insertSql, insertParam, commandTimeout: 30));
                    return durationMinutes;
                }
                catch (HanaException ex) when (ex.ErrorCode == 301 && attempt < maxRetries - 1)
                {
                    _logger.LogWarning("Duplicate key on history insert, retrying (attempt {Attempt})", attempt + 1);
                }
            }
            throw new InvalidOperationException("Failed to record release history after all retries.");
        }

        // =====================================================================
        // 🔹 MAPPING HELPERS
        // =====================================================================

        private OperationDto MapOperationFromDynamic(dynamic row)
        {
            static decimal? SafeGetDecimal(dynamic value)
            {
                if (value is null || value is DBNull) return null;
                try { return Convert.ToDecimal(value); }
                catch { return null; }
            }

            static int? SafeGetInt(dynamic value)
            {
                if (value is null || value is DBNull) return null;
                try { return Convert.ToInt32(value); }
                catch { return null; }
            }

            return new OperationDto(
                SapIdConverter.FromSap(row.OPERATION_ID?.ToString()),
                row.OPERATION_NAME as string ?? string.Empty,
                SafeGetDecimal(row.OPERATION_SAM),
                SafeGetDecimal(row.OPERATION_RATE),
                SapIdConverter.FromSapNullable(row.MACHINE_ID?.ToString()),
                row.MACHINE_NAME as string,
                row.MACHINE_MODEL as string,
                row.MACHINE_TAGNO as string,
                SafeGetInt(row.MODEL_MASTER_ID),
                row.MODEL_CODE as string,
                row.MODEL_NAME as string,
                SafeGetInt(row.LINE_ID),
                row.LINE_NAME as string
            );
        }

        private long DateTimeToSapDecimal(DateTime dt, bool useSapFormat = true)
        {
            if (useSapFormat)
                return long.Parse(dt.ToString("yyyyMMddHHmmss"));
            else
                return new DateTimeOffset(dt).ToUnixTimeSeconds();
        }

        private DateTime? SapDecimalToDateTime(decimal? sapDecimal)
        {
            if (!sapDecimal.HasValue || sapDecimal.Value == 0) return null;
            var value = sapDecimal.Value.ToString("F0");
            try
            {
                if (value.Length == 14 && long.TryParse(value, out _))
                    return DateTime.ParseExact(value, "yyyyMMddHHmmss", null);
                if (value.Length == 10 && long.TryParse(value, out _))
                    return DateTimeOffset.FromUnixTimeSeconds(long.Parse(value)).DateTime;
                if (long.TryParse(value, out var ticks) && ticks > 100000000000000000)
                    return new DateTime(ticks);
            }
            catch { _logger.LogWarning("Failed to parse SAP decimal timestamp: {Value}", sapDecimal); }
            return null;
        }

        private object? ToSapDecimalParam(DateTime? dt, bool useSapFormat = true)
        {
            if (!dt.HasValue) return DBNull.Value;
            return DateTimeToSapDecimal(dt.Value, useSapFormat);
        }

        private MachineAssignmentHistoryDto MapHistoryFromDynamic(dynamic row)
        {
            static decimal? SafeGetDecimal(dynamic value)
            {
                if (value is null || value is DBNull) return null;
                try { return Convert.ToDecimal(value); }
                catch { return null; }
            }

            static double? SafeGetDouble(dynamic value)
            {
                if (value is null || value is DBNull) return null;
                try { return Convert.ToDouble(value); }
                catch { return null; }
            }

            var assignedDt = SapDecimalToDateTime(SafeGetDecimal(row.ASSIGNED_AT));
            var releasedDt = SapDecimalToDateTime(SafeGetDecimal(row.RELEASED_AT));
            var durationMinutes = SafeGetDouble(row.DURATION);

            string? durationFormatted = null;
            if (durationMinutes.HasValue)
            {
                var hours = (int)(durationMinutes.Value / 60);
                var mins = (int)(durationMinutes.Value % 60);
                durationFormatted = hours > 0 ? $"{hours}h {mins}m" : $"{mins}m";
            }

            return new MachineAssignmentHistoryDto
            {
                AssignmentId = SapIdConverter.FromSap(row.ASSIGNMENT_ID?.ToString()),
                OperationId = SapIdConverter.FromSap(row.OPERATION_ID?.ToString()),
                OperationName = row.OPERATION_NAME as string,
                MachineId = SapIdConverter.FromSapNullable(row.MACHINE_ID?.ToString()),
                MachineTagno = row.MACHINE_TAGNO as string,
                MachineName = row.MACHINE_NAME as string,
                MachineModel = row.MACHINE_MODEL as string,
                LineId = SapIdConverter.FromSapNullable(row.LINE_ID?.ToString()),
                LineName = row.LINE_NAME as string,
                ModelMasterId = SapIdConverter.FromSapNullable(row.MODEL_MASTER_ID?.ToString()),
                ModelCode = row.MODEL_CODE as string,
                AssignmentType = row.ASSIGNMENT_TYPE as string,
                AssignedDt = assignedDt,
                ReleasedDt = releasedDt,
                Notes = row.NOTES as string,
                DurationMinutes = durationMinutes,
                Duration = durationFormatted,
                IsCurrent = row.ISCURRENT?.ToString() == "Y"
            };
        }

        private DateTime? ParseSapDate(string? sapDateStr)
        {
            if (string.IsNullOrWhiteSpace(sapDateStr)) return null;
            if (DateTime.TryParse(sapDateStr, out var result)) return result;
            return null;
        }
    }
}



