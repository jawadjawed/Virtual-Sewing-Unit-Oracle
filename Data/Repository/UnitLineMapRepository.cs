using Dapper;
using System.Data;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.UnitLineMap;

namespace Virtual_Sweing_Unit_Web_Based.Data.Repository
{
    public interface IUnitLineMapRepository
    {
        Task<IReadOnlyList<UnitLineMapUnitDto>> GetUnitsAsync();
        Task<IReadOnlyList<UnitLineMapLineDto>> GetLinesAsync(string werks);
        Task<IReadOnlyList<UnitLineMapEmployeeDto>> SearchEmployeesAsync(string werks, string term, int top);
        Task<bool> EmployeeExistsAsync(string werks, string empNo);
        Task<string?> GetUnitIdBySupervisorAsync(string empNo);
        Task<bool> UnitNameExistsAsync(string unitName, string? excludeUnitId);
        Task<(string UnitId, int MappedLines)> SaveUnitAsync(UnitLineMapSaveRequest req, string werks);
        Task<int> GetLineCountAsync(string unitId);
        Task DeleteUnitAsync(string unitId);
    }

    public class UnitLineMapRepository : IUnitLineMapRepository
    {
        private readonly SapHanaConnectionFactory _factory;
        public UnitLineMapRepository(SapHanaConnectionFactory factory) => _factory = factory;

        private IDbConnection Open()
        {
            var conn = _factory.CreateConnection();
            if (conn.State != ConnectionState.Open) conn.Open();
            return conn;
        }

        // Latest row per employee (ZPP_EMPLIST keeps CPUDT/CPUTM history)
        private const string LatestEmp = @"
        (SELECT EMPNO, EMPNAME, OPRNAME, SKILLSET, SKILLSETDESC, WERKS FROM (
            SELECT EMPNO, EMPNAME, OPRNAME, SKILLSET, SKILLSETDESC, WERKS,
                   ROW_NUMBER() OVER (PARTITION BY EMPNO ORDER BY CPUDT DESC, CPUTM DESC) AS RN
            FROM ZPP_EMPLIST) WHERE RN = 1)";

        // NOTE (SAP HANA provider): parameters bind by position.
        // Never reuse the same :name twice in one statement, and add parameters
        // in the same order the placeholders appear in the SQL.
        // A blank plant (Plant:Werks not configured) skips the WERKS filter.
        private static bool HasPlant(string? werks) => !string.IsNullOrWhiteSpace(werks);

        // ---------------------------------------------------------------- units

        public async Task<IReadOnlyList<UnitLineMapUnitDto>> GetUnitsAsync()
        {
            const string sql = @"
            SELECT U.UNIT_ID AS UnitId, U.UNIT_NAME AS UnitName,
                   IFNULL(U.UNIT_SUPVSRID,'') AS SupervisorId,
                   IFNULL(E.EMPNAME,'') AS SupervisorName,
                   (SELECT COUNT(*) FROM ZPP_VS_LINE L WHERE L.UNIT_ID = U.UNIT_ID) AS LineCount
            FROM ZPP_VS_UNIT U
            LEFT JOIN " + LatestEmp + @" E ON E.EMPNO = U.UNIT_SUPVSRID
            ORDER BY U.UNIT_NAME";

            using var conn = Open();
            return (await conn.QueryAsync<UnitLineMapUnitDto>(sql)).ToList();
        }

        public async Task<string?> GetUnitIdBySupervisorAsync(string empNo)
        {
            const string sql = "SELECT UNIT_ID FROM ZPP_VS_UNIT WHERE UNIT_SUPVSRID = :empNo LIMIT 1";

            using var conn = Open();
            return await conn.QueryFirstOrDefaultAsync<string>(sql, new { empNo });
        }

        public async Task<bool> UnitNameExistsAsync(string unitName, string? excludeUnitId)
        {
            const string sql = @"SELECT COUNT(*) FROM ZPP_VS_UNIT
                                 WHERE UPPER(UNIT_NAME) = UPPER(:unitName) AND UNIT_ID <> :excludeId";

            using var conn = Open();
            return await conn.ExecuteScalarAsync<int>(
                sql, new { unitName, excludeId = excludeUnitId ?? "" }) > 0;
        }

        public async Task<int> GetLineCountAsync(string unitId)
        {
            const string sql = "SELECT COUNT(*) FROM ZPP_VS_LINE WHERE UNIT_ID = :unitId";

            using var conn = Open();
            return await conn.ExecuteScalarAsync<int>(sql, new { unitId });
        }

        // ---------------------------------------------------------------- lines

        public async Task<IReadOnlyList<UnitLineMapLineDto>> GetLinesAsync(string werks)
        {
            var hasPlant = HasPlant(werks);
            var sql = @"
                SELECT L.LINE_ID AS LineId, L.LINE_NAME AS LineName, L.FLOOR_ID AS FloorId,
                       IFNULL(L.UNIT_ID,'') AS UnitId, IFNULL(U.UNIT_NAME,'') AS UnitName
                FROM ZPP_VS_LINE L
                LEFT JOIN ZPP_VS_UNIT U ON U.UNIT_ID = L.UNIT_ID "
                + (hasPlant ? "WHERE L.WERKS = :werks " : "")
                + "ORDER BY L.FLOOR_ID, L.LINE_NAME";

            var p = new DynamicParameters();
            if (hasPlant) p.Add("werks", werks);

            using var conn = Open();
            return (await conn.QueryAsync<UnitLineMapLineDto>(sql, p)).ToList();
        }

        // ------------------------------------------------------------ employees

        public async Task<IReadOnlyList<UnitLineMapEmployeeDto>> SearchEmployeesAsync(string werks, string term, int top)
        {
            var hasPlant = HasPlant(werks);
            var sql = @"
                SELECT E.EMPNO AS EmpNo, E.EMPNAME AS EmpName, IFNULL(E.OPRNAME,'') AS OprName,
                       IFNULL(E.SKILLSET,'') AS SkillSet, IFNULL(E.SKILLSETDESC,'') AS SkillSetDesc
                FROM " + LatestEmp + @" E
                WHERE " + (hasPlant ? "E.WERKS = :werks AND " : "") + @"
                      (E.EMPNO LIKE :termNo OR UPPER(E.EMPNAME) LIKE UPPER(:termName))
                ORDER BY E.EMPNAME
                LIMIT " + top;

            var like = $"%{term}%";
            var p = new DynamicParameters();
            if (hasPlant) p.Add("werks", werks);   // order must match the placeholders
            p.Add("termNo", like);
            p.Add("termName", like);

            using var conn = Open();
            return (await conn.QueryAsync<UnitLineMapEmployeeDto>(sql, p)).ToList();
        }

        public async Task<bool> EmployeeExistsAsync(string werks, string empNo)
        {
            var hasPlant = HasPlant(werks);
            var sql = "SELECT COUNT(*) FROM ZPP_EMPLIST WHERE "
                      + (hasPlant ? "WERKS = :werks AND " : "") + "EMPNO = :empNo";

            var p = new DynamicParameters();
            if (hasPlant) p.Add("werks", werks);
            p.Add("empNo", empNo);

            using var conn = Open();
            return await conn.ExecuteScalarAsync<int>(sql, p) > 0;
        }

        // ----------------------------------------------------------------- save

        public async Task<(string UnitId, int MappedLines)> SaveUnitAsync(UnitLineMapSaveRequest req, string werks)
        {
            var hasPlant = HasPlant(werks);

            using var conn = Open();
            using var tx = conn.BeginTransaction();

            var unitId = req.UnitId;
            var supervisor = req.SupervisorId ?? "";

            if (string.IsNullOrWhiteSpace(unitId))
            {
                // next numeric id, computed in C# so non-numeric legacy ids can't break it
                var existing = await conn.QueryAsync<string>(
                    "SELECT UNIT_ID FROM ZPP_VS_UNIT", transaction: tx);

                long max = 0;
                foreach (var id in existing)
                    if (long.TryParse(id?.Trim(), out var n) && n > max) max = n;

                unitId = (max + 1).ToString().PadLeft(10, '0');

                await conn.ExecuteAsync(
                    @"INSERT INTO ZPP_VS_UNIT (UNIT_ID, UNIT_NAME, UNIT_SUPVSRID)
                      VALUES (:unitId, :unitName, :supervisor)",
                    new { unitId, unitName = req.UnitName, supervisor }, tx);
            }
            else
            {
                await conn.ExecuteAsync(
                    @"UPDATE ZPP_VS_UNIT SET UNIT_NAME = :unitName, UNIT_SUPVSRID = :supervisor
                      WHERE UNIT_ID = :unitId",
                    new { unitName = req.UnitName, supervisor, unitId }, tx);
            }

            // release this unit's current lines
            if (hasPlant)
                await conn.ExecuteAsync(
                    "UPDATE ZPP_VS_LINE SET UNIT_ID = '' WHERE UNIT_ID = :unitId AND WERKS = :werks",
                    new { unitId, werks }, tx);
            else
                await conn.ExecuteAsync(
                    "UPDATE ZPP_VS_LINE SET UNIT_ID = '' WHERE UNIT_ID = :unitId",
                    new { unitId }, tx);

            // map the selected lines (only those still free)
            if (req.LineIds.Count > 0)
            {
                if (hasPlant)
                    await conn.ExecuteAsync(
                        @"UPDATE ZPP_VS_LINE SET UNIT_ID = :unitId
                          WHERE LINE_ID = :lineId AND WERKS = :werks AND IFNULL(UNIT_ID,'') = ''",
                        req.LineIds.Select(id => new { unitId, lineId = id, werks }), tx);
                else
                    await conn.ExecuteAsync(
                        @"UPDATE ZPP_VS_LINE SET UNIT_ID = :unitId
                          WHERE LINE_ID = :lineId AND IFNULL(UNIT_ID,'') = ''",
                        req.LineIds.Select(id => new { unitId, lineId = id }), tx);
            }

            var mapped = await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM ZPP_VS_LINE WHERE UNIT_ID = :unitId", new { unitId }, tx);

            tx.Commit();
            return (unitId!, mapped);
        }

       
        public async Task DeleteUnitAsync(string unitId)
        {
            using var conn = Open();
            await conn.ExecuteAsync(
                "DELETE FROM ZPP_VS_UNIT WHERE UNIT_ID = :unitId", new { unitId });
        }
    }
}