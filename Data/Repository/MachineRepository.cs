using Dapper;
using Sap.Data.Hana;
using System.Data;
using Virtual_Sweing_Unit_Web_Based.Data.Repository.Interfaces;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using Virtual_Sweing_Unit_Web_Based.Helpers;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Machine;
using Virtual_Sweing_Unit_Web_Based.Models.Entities;

namespace Virtual_Sweing_Unit_Web_Based.Data.Repository
{
    public class MachineRepository : IMachineRepository
    {
        private readonly SapHanaConnectionFactory _connectionFactory;
        private readonly ILogger<MachineRepository> _logger;

        private const string MachineTable = "ZPP_VS_MACHINES";
        private const string BrandTable = "ZPP_VS_MACHBRND";
        private const string TypeTable = "ZPP_VS_MACHTYP";

        public MachineRepository(
            SapHanaConnectionFactory connectionFactory,
            ILogger<MachineRepository> logger)
        {
            _connectionFactory = connectionFactory;
            _logger = logger;
        }

        // =====================================================================
        // READ OPERATIONS
        // =====================================================================

        public async Task<Machine> GetByTagNoAsync(string tagNo)
        {
            const string sql = @"
                SELECT MACHINE_ID, MACHINE_TAGNO, MACHINE_MODEL, BRAND_ID, TYPE_ID, 
                       MACHINE_NAME, MACHINE_CATEGORY, CURRENT_ID
                FROM ZPP_VS_MACHINES
                WHERE MACHINE_TAGNO = :tagNo
                LIMIT 1";

            var param = new DynamicParameters();
            param.Add("tagNo", tagNo, DbType.String, ParameterDirection.Input, 100);

            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var row = await conn.QueryFirstOrDefaultAsync<dynamic>(sql, param);
                if (row == null) return null;

                return MapFromDynamic(row);
            });
        }

        public async Task<IEnumerable<Machine>> GetAllAsync()
        {
            // FIXED: Added m.BRAND_ID and m.TYPE_ID to SELECT
            const string sql = @"
                SELECT m.MACHINE_ID, m.MACHINE_NAME, m.MACHINE_MODEL, m.MACHINE_TAGNO, 
                       m.MACHINE_CATEGORY, m.CURRENT_ID, m.BRAND_ID, m.TYPE_ID,
                       b.BRAND_NAME, t.TYPE_NAME
                FROM ZPP_VS_MACHINES m
                LEFT JOIN ZPP_VS_MACHBRND b ON m.BRAND_ID = b.BRAND_ID
                LEFT JOIN ZPP_VS_MACHTYP t ON m.TYPE_ID = t.TYPE_ID
                ORDER BY m.MACHINE_NAME";

            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var results = await conn.QueryAsync<dynamic>(sql);
                return results.Select(MapFromDynamicWithJoins).ToList();
            });
        }

        public async Task<Machine> GetByIdAsync(int id)
        {
            var stringId = SapIdConverter.ToSap(id);

            // FIXED: Added m.BRAND_ID and m.TYPE_ID to SELECT
            const string sql = @"
                SELECT m.MACHINE_ID, m.MACHINE_NAME, m.MACHINE_MODEL, m.MACHINE_TAGNO, 
                       m.MACHINE_CATEGORY, m.CURRENT_ID, m.BRAND_ID, m.TYPE_ID,
                       b.BRAND_NAME, t.TYPE_NAME
                FROM ZPP_VS_MACHINES m
                LEFT JOIN ZPP_VS_MACHBRND b ON m.BRAND_ID = b.BRAND_ID
                LEFT JOIN ZPP_VS_MACHTYP t ON m.TYPE_ID = t.TYPE_ID
                WHERE m.MACHINE_ID = :id";

            var param = new DynamicParameters();
            param.Add("id", stringId, DbType.String, ParameterDirection.Input, 10);

            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var row = await conn.QueryFirstOrDefaultAsync<dynamic>(sql, param);
                return row == null ? null : MapFromDynamicWithJoins(row);
            });
        }

        public async Task<IEnumerable<AvailableMachineDto>> GetAvailableMachinesAsync()
        {
            const string sql = @"
                SELECT m.MACHINE_ID, m.MACHINE_TAGNO, m.MACHINE_NAME, m.MACHINE_MODEL,
                       t.TYPE_NAME, b.BRAND_NAME
                FROM ZPP_VS_MACHINES m
                LEFT JOIN ZPP_VS_MACHTYP t ON m.TYPE_ID = t.TYPE_ID
                LEFT JOIN ZPP_VS_MACHBRND b ON m.BRAND_ID = b.BRAND_ID
                WHERE m.IS_ACTIVE = 1";

            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var results = await conn.QueryAsync<dynamic>(sql);
                return results.Select(row => new AvailableMachineDto
                {
                    MachineId = SapIdConverter.FromSap(row.MACHINE_ID?.ToString()),
                    MachineTagNo = row.MACHINE_TAGNO as string,
                    MachineName = row.MACHINE_NAME as string,
                    MachineModel = row.MACHINE_MODEL as string,
                    TypeName = row.TYPE_NAME as string,
                    BrandName = row.BRAND_NAME as string,
                    IsAvailable = true
                }).ToList();
            });
        }

        public async Task<bool> ExistsByTagNoNormalizedAsync(string tagNo)
        {
            if (string.IsNullOrWhiteSpace(tagNo))
                return false;

            string normalizedInput = tagNo.Replace(" ", "").ToUpperInvariant();

            const string sql = @"
                SELECT COUNT(*) 
                FROM ZPP_VS_MACHINES 
                WHERE UPPER(REPLACE(MACHINE_TAGNO, ' ', '')) = :normalizedTag";

            var param = new DynamicParameters();
            param.Add("normalizedTag", normalizedInput, DbType.String, ParameterDirection.Input, 100);

            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var count = await conn.ExecuteScalarAsync<int>(sql, param);
                return count > 0;
            });
        }

        public async Task<Machine> GetByTagNoNormalizedAsync(string tagNo)
        {
            if (string.IsNullOrWhiteSpace(tagNo))
                return null;

            string normalizedInput = tagNo.Replace(" ", "").ToUpperInvariant();

            const string sql = @"
                SELECT MACHINE_ID, MACHINE_TAGNO, MACHINE_NAME, MACHINE_MODEL, BRAND_ID, TYPE_ID, 
                       MACHINE_CATEGORY, CURRENT_ID
                FROM ZPP_VS_MACHINES 
                WHERE UPPER(REPLACE(MACHINE_TAGNO, ' ', '')) = :normalizedTag
                LIMIT 1";

            var param = new DynamicParameters();
            param.Add("normalizedTag", normalizedInput, DbType.String, ParameterDirection.Input, 100);

            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var row = await conn.QueryFirstOrDefaultAsync<dynamic>(sql, param);
                return row == null ? null : MapFromDynamic(row);
            });
        }

        public async Task<IEnumerable<Machine>> GetByLineIdAsync(int lineId)
        {
            var stringLineId = SapIdConverter.ToSap(lineId);

            // FIXED: Added m.BRAND_ID and m.TYPE_ID to SELECT
            const string sql = @"
                SELECT m.MACHINE_ID, m.MACHINE_NAME, m.MACHINE_MODEL, m.MACHINE_TAGNO, 
                       m.MACHINE_CATEGORY, m.CURRENT_ID, m.BRAND_ID, m.TYPE_ID,
                       b.BRAND_NAME, t.TYPE_NAME
                FROM ZPP_VS_MACHINES m
                LEFT JOIN ZPP_VS_MACHBRND b ON m.BRAND_ID = b.BRAND_ID
                LEFT JOIN ZPP_VS_MACHTYP t ON m.TYPE_ID = t.TYPE_ID
                WHERE m.CURRENT_ID = :lineId
                ORDER BY m.MACHINE_NAME";

            var param = new DynamicParameters();
            param.Add("lineId", stringLineId, DbType.String, ParameterDirection.Input, 10);

            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var results = await conn.QueryAsync<dynamic>(sql, param);
                return results.Select(MapFromDynamicWithJoins).ToList();
            });
        }

        // =====================================================================
        // WRITE OPERATIONS
        // =====================================================================

        public async Task AssignToLineAsync(int machineId, int? lineId)
        {
            string sql;

            _logger.LogInformation("AssignToLineAsync: machineId={MachineId}, lineId={LineId}", machineId, lineId);

            var stringMachineId = SapIdConverter.ToSap(machineId);
            _logger.LogDebug("Converted machineId '{MachineId}' → SAP string '{StringId}'", machineId, stringMachineId);

            var param = new DynamicParameters();
            param.Add("machineId", stringMachineId, DbType.String, ParameterDirection.Input, 10);

            if (lineId.HasValue)
            {
                var stringLineId = SapIdConverter.ToSap(lineId.Value);
                sql = "UPDATE ZPP_VS_MACHINES SET CURRENT_ID = :lineId WHERE MACHINE_ID = :machineId";
                param.Add("lineId", stringLineId, DbType.String, ParameterDirection.Input, 10);
                _logger.LogDebug("Setting CURRENT_ID to: '{LineId}'", stringLineId);
            }
            else
            {
                sql = "UPDATE ZPP_VS_MACHINES SET CURRENT_ID = '0' WHERE MACHINE_ID = :machineId";
                _logger.LogDebug("Setting CURRENT_ID to '0' (unassign)");
            }

            try
            {
                var rows = await _connectionFactory.WithConnectionAsync(async conn =>
                {
                    _logger.LogDebug("Executing SQL: {Sql}", sql);
                    return await conn.ExecuteAsync(sql, param, commandTimeout: 30);
                });

                _logger.LogInformation("UPDATE executed: {Rows} row(s) affected", rows);

                if (rows == 0)
                {
                    _logger.LogWarning("No rows updated - machine {MachineId} may not exist", machineId);
                    throw new KeyNotFoundException($"Machine with ID {machineId} not found");
                }

                _logger.LogInformation("Machine {MachineId} successfully {Action}",
                    machineId, lineId.HasValue ? "assigned" : "unassigned");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "FAILED to update machine {MachineId}. SQL: {Sql}", machineId, sql);
                throw;
            }
        }

        // =====================================================================
        // PAGING & FILTERING
        // =====================================================================

        public async Task<PagedMachineResult> GetPagedAsync(
            int page,
            int pageSize,
            string searchTerm = null,
            int? typeId = null,
            int? brandId = null)
        {
            var whereConditions = new List<string>();
            var param = new DynamicParameters();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                whereConditions.Add(@"(UPPER(m.MACHINE_TAGNO) LIKE UPPER(:searchTerm) 
                            OR UPPER(m.MACHINE_NAME) LIKE UPPER(:searchTerm)
                            OR UPPER(m.MACHINE_MODEL) LIKE UPPER(:searchTerm)
                            OR UPPER(b.BRAND_NAME) LIKE UPPER(:searchTerm)
                            OR UPPER(t.TYPE_NAME) LIKE UPPER(:searchTerm))");
                param.Add("searchTerm", $"%{searchTerm}%", DbType.String, ParameterDirection.Input, 255);
            }

            if (typeId.HasValue)
            {
                whereConditions.Add("m.TYPE_ID = :typeId");
                param.Add("typeId", SapIdConverter.ToSap(typeId.Value), DbType.String, ParameterDirection.Input, 10);
            }

            if (brandId.HasValue)
            {
                whereConditions.Add("m.BRAND_ID = :brandId");
                param.Add("brandId", SapIdConverter.ToSap(brandId.Value), DbType.String, ParameterDirection.Input, 10);
            }

            var whereClause = whereConditions.Any() ? "WHERE " + string.Join(" AND ", whereConditions) : string.Empty;

            var countSql = $@"
                SELECT COUNT(m.MACHINE_ID) 
                FROM ZPP_VS_MACHINES m
                LEFT JOIN ZPP_VS_MACHBRND b ON m.BRAND_ID = b.BRAND_ID
                LEFT JOIN ZPP_VS_MACHTYP t ON m.TYPE_ID = t.TYPE_ID
                {whereClause}";

            var totalCount = await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteScalarAsync<int>(countSql, param)
            );

            var offset = (page - 1) * pageSize;

            // FIXED: Added m.BRAND_ID and m.TYPE_ID to SELECT
            var dataSql = $@"
                SELECT m.MACHINE_ID, m.MACHINE_NAME, m.MACHINE_MODEL, m.MACHINE_TAGNO, 
                       m.MACHINE_CATEGORY, m.CURRENT_ID, m.BRAND_ID, m.TYPE_ID,
                       b.BRAND_NAME, t.TYPE_NAME
                FROM ZPP_VS_MACHINES m
                LEFT JOIN ZPP_VS_MACHBRND b ON m.BRAND_ID = b.BRAND_ID
                LEFT JOIN ZPP_VS_MACHTYP t ON m.TYPE_ID = t.TYPE_ID
                {whereClause}
                ORDER BY m.MACHINE_NAME
                LIMIT :pageSize OFFSET :offset";

            param.Add("pageSize", pageSize, DbType.Int32);
            param.Add("offset", offset, DbType.Int32);

            var items = await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var results = await conn.QueryAsync<dynamic>(dataSql, param);
                return results.Select(MapFromDynamicWithJoins).ToList();
            });

            return new PagedMachineResult
            {
                Items = items,
                TotalCount = totalCount
            };
        }

        public async Task<int> GetTotalCountAsync()
        {
            const string sql = "SELECT COUNT(*) FROM ZPP_VS_MACHINES";
            return await _connectionFactory.WithConnectionAsync(async conn =>
                await conn.ExecuteScalarAsync<int>(sql));
        }

        public async Task<bool> ExistsAsync(int id)
        {
            var stringId = SapIdConverter.ToSap(id);

            const string sql = @"
                SELECT COUNT(*) 
                FROM ZPP_VS_MACHINES 
                WHERE MACHINE_ID = :id";

            var param = new DynamicParameters();
            param.Add("id", stringId, DbType.String, ParameterDirection.Input, 10);

            return await _connectionFactory.WithConnectionAsync(async conn =>
            {
                var count = await conn.ExecuteScalarAsync<int>(sql, param);
                return count > 0;
            });
        }

        // =====================================================================
        // HELPERS
        // =====================================================================

        private Machine MapFromDynamic(dynamic row)
        {
            return new Machine
            {
                MachineId = SapIdConverter.FromSap(row.MACHINE_ID?.ToString()),
                MachineTagno = row.MACHINE_TAGNO as string,
                MachineModel = row.MACHINE_MODEL as string,
                BrandId = SapIdConverter.FromSapNullable(row.BRAND_ID?.ToString()),
                TypeId = SapIdConverter.FromSapNullable(row.TYPE_ID?.ToString()),
                MachineName = row.MACHINE_NAME as string,
                MachineCategory = row.MACHINE_CATEGORY as string,
                CurrentLineId = SapIdConverter.FromSapNullable(GetDynamicValue(row, "CURRENT_ID")?.ToString())
            };
        }

        private Machine MapFromDynamicWithJoins(dynamic row)
        {
            return new Machine
            {
                MachineId = SapIdConverter.FromSap(row.MACHINE_ID?.ToString()),
                MachineName = row.MACHINE_NAME as string,
                MachineModel = row.MACHINE_MODEL as string,
                MachineTagno = row.MACHINE_TAGNO as string,
                MachineCategory = row.MACHINE_CATEGORY as string,
                // FIXED: Map BrandId and TypeId explicitly
                BrandId = SapIdConverter.FromSapNullable(GetDynamicValue(row, "BRAND_ID")?.ToString()),
                TypeId = SapIdConverter.FromSapNullable(GetDynamicValue(row, "TYPE_ID")?.ToString()),
                CurrentLineId = SapIdConverter.FromSapNullable(GetDynamicValue(row, "CURRENT_ID")?.ToString()),
                Brand = row.BRAND_NAME != null ? new MachineBrand { BrandName = row.BRAND_NAME as string } : null,
                Type = row.TYPE_NAME != null ? new MachineType { TypeName = row.TYPE_NAME as string } : null
            };
        }

        private static object GetDynamicValue(dynamic row, string columnName)
        {
            if (row == null) return null;

            var variants = new[]
            {
                columnName,
                columnName.ToUpperInvariant(),
                columnName.ToLowerInvariant()
            };

            foreach (var variant in variants)
            {
                try
                {
                    var value = row[variant];
                    if (value != null && !(value is DBNull))
                        return value;
                }
                catch { /* ignore missing property */ }
            }
            return null;
        }
    }

   
    public class PagedMachineResult
    {
        public IEnumerable<Machine> Items { get; set; }
        public int TotalCount { get; set; }
    }
}