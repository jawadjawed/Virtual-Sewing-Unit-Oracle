//using Dapper;
//using Virtual_Sweing_Unit_Web_Based.Data.Sap;
//using Virtual_Sweing_Unit_Web_Based.Models;
//using Virtual_Sweing_Unit_Web_Based.Models.DTO.Authorization;

//namespace Virtual_Sweing_Unit_Web_Based.Data
//{
//    public interface IAuthorizationRepository
//    {
//        Task<List<string>> GetUserPermIdsAsync(string empId);
//        Task AssignPermissionToUserAsync(string empId, string permId);
//        Task RemovePermissionFromUserAsync(string empId, string permId);
//        Task<UserDto> GetUserByEmpIdAsync(string empId);
//        Task<List<string>> GetUserRolesAsync(string empId);
//        Task<List<string>> GetUserPermissionsAsync(string empId);
//        Task<List<RoleDto>> GetAllRolesAsync();
//        Task<List<PermissionDto>> GetAllPermissionsAsync();
//        Task AssignRoleToUserAsync(string empId, string roleId);
//        Task RemoveRoleFromUserAsync(string empId, string roleId);
//        Task AssignPermissionToRoleAsync(string roleId, string permId);
//        Task RemovePermissionFromRoleAsync(string roleId, string permId);
//        Task<List<PermissionDto>> GetRolePermissionsAsync(string roleId);
//        Task<List<UserDto>> GetAllUsersAsync();

//        // Get roles assigned to a specific user (single empId — used by ManageRoles)
//        Task<List<RoleDto>> GetUserRolesByEmpIdAsync(string empId);

//        // Get roles for a batch of empIds (used by Index for the list page)
//        Task<Dictionary<string, List<RoleDto>>> GetUserRolesByEmpIdsAsync(List<string> empIds);

//        Task<(IEnumerable<UserDto> Users, int TotalCount)> GetUsersPaginatedAsync(
//            int page, int pageSize, string? search = null);
//    }

//    public class AuthorizationRepository : IAuthorizationRepository
//    {
//        private readonly SapHanaConnectionFactory _factory;

//        public AuthorizationRepository(SapHanaConnectionFactory factory)
//        {
//            _factory = factory;
//        }

//        // Used for building login claims — now reads directly by EMPID, not via role
//        public async Task<List<string>> GetUserPermissionsAsync(string empId)
//        {
//            return await _factory.WithConnectionAsync(async conn =>
//            {
//                var sql = @"SELECT TRIM(p.MODULE_1) || '.' || TRIM(p.PERM_NAME) AS PERM_CODE
//                    FROM ZPP_VS_ZPERM p
//                    INNER JOIN ZPP_VS_ZROLEPERM rp ON TRIM(p.PERM_ID) = TRIM(rp.PERM_ID)
//                    WHERE TRIM(rp.ROLE_ID) = :EmpId"; 
//                var perms = await conn.QueryAsync<string>(sql, new { EmpId = empId });
//                return perms.ToList();
//            });
//        }

//        // Used by the admin UI to know which perm pills to highlight for this user
//        public async Task<List<string>> GetUserPermIdsAsync(string empId)
//        {
//            return await _factory.WithConnectionAsync(async conn =>
//            {
//                var sql = @"SELECT TRIM(PERM_ID) FROM ZPP_VS_ZROLEPERM WHERE TRIM(ROLE_ID) = :EmpId";
//                var ids = await conn.QueryAsync<string>(sql, new { EmpId = empId });
//                return ids.ToList();
//            });
//        }

//        public async Task AssignPermissionToUserAsync(string empId, string permId)
//        {
//            await _factory.WithConnectionAsync(async conn =>
//            {
//                var existsSql = @"SELECT COUNT(*) FROM ZPP_VS_ZROLEPERM 
//                           WHERE TRIM(ROLE_ID) = :EmpId AND TRIM(PERM_ID) = :PermId";
//                var exists = await conn.ExecuteScalarAsync<int>(existsSql, new { EmpId = empId, PermId = permId });
//                if (exists > 0) return;

//                var rpermId = Guid.NewGuid().ToString("N").Substring(0, 10).ToUpper();
//                var sql = "INSERT INTO ZPP_VS_ZROLEPERM (RPERM_ID, ROLE_ID, PERM_ID) VALUES (:RpermId, :EmpId, :PermId)";
//                await conn.ExecuteAsync(sql, new { RpermId = rpermId, EmpId = empId, PermId = permId });
//            });
//        }

//        public async Task RemovePermissionFromUserAsync(string empId, string permId)
//        {
//            await _factory.WithConnectionAsync(async conn =>
//            {
//                var sql = "DELETE FROM ZPP_VS_ZROLEPERM WHERE TRIM(ROLE_ID) = :EmpId AND TRIM(PERM_ID) = :PermId";
//                await conn.ExecuteAsync(sql, new { EmpId = empId, PermId = permId });
//            });
//        }
//        public async Task<(IEnumerable<UserDto> Users, int TotalCount)> GetUsersPaginatedAsync(
//    int page, int pageSize, string? search = null)
//        {
//            return await _factory.WithConnectionAsync(async conn =>
//            {
//                var offset = (page - 1) * pageSize;
//                var startRow = offset + 1;
//                var endRow = offset + pageSize;

//                string whereClause = "";
//                if (!string.IsNullOrWhiteSpace(search))
//                {
//                    whereClause = @" WHERE UPPER(TRIM(U.EMPID)) LIKE :SearchId 
//                              OR UPPER(TRIM(COALESCE(NULLIF(TRIM(U.EMPNAME), ''), TRIM(E.EMPNAME), ''))) LIKE :SearchName";
//                }

//                var countParams = new DynamicParameters();
//                if (!string.IsNullOrWhiteSpace(search))
//                {
//                    var term = $"%{search.Trim().ToUpper()}%";
//                    countParams.Add("SearchId", term);
//                    countParams.Add("SearchName", term);
//                }

//                var countSql = $@"SELECT COUNT(*)
//          FROM ZPP_VS_ZUSERS U
//          LEFT JOIN ZPP_EMPLIST E ON TRIM(U.EMPID) = TRIM(E.EMPNO)
//          {whereClause}";

//                var totalCount = await conn.ExecuteScalarAsync<int>(countSql, countParams);

//                var dataParams = new DynamicParameters();
//                if (!string.IsNullOrWhiteSpace(search))
//                {
//                    var term = $"%{search.Trim().ToUpper()}%";
//                    dataParams.Add("SearchId", term);
//                    dataParams.Add("SearchName", term);
//                }
//                dataParams.Add("Start", startRow);
//                dataParams.Add("End", endRow);

//                var dataSql = $@"SELECT EMPID, EMPNAME
//         FROM (
//             SELECT TRIM(U.EMPID) AS EMPID,
//                    COALESCE(NULLIF(TRIM(U.EMPNAME), ''), TRIM(E.EMPNAME), '(No name on file)') AS EMPNAME,
//                    ROW_NUMBER() OVER (ORDER BY TRIM(U.EMPID)) AS RowNum
//             FROM ZPP_VS_ZUSERS U
//             LEFT JOIN ZPP_EMPLIST E ON TRIM(U.EMPID) = TRIM(E.EMPNO)
//             {whereClause}
//         )
//         WHERE RowNum BETWEEN :Start AND :End";

//                var users = await conn.QueryAsync<UserDto>(dataSql, dataParams);

//                return (users, totalCount);
//            });
//        }
//        public async Task<UserDto> GetUserByEmpIdAsync(string empId)
//        {
//            return await _factory.WithConnectionAsync(async conn =>
//            {

//                var sql = @"SELECT TRIM(EMPID) AS EMPID, TRIM(EMPNAME) AS EMPNAME, 
//                                   PASSWORD_HASH, TRIM(ISACTIVE) AS ISACTIVE 
//                            FROM ZPP_VS_ZUSERS WHERE TRIM(EMPID) = :EmpId";
//                return await conn.QueryFirstOrDefaultAsync<UserDto>(sql, new { EmpId = empId });
//            });
//        }

//        public async Task<List<string>> GetUserRolesAsync(string empId)
//        {
//            return await _factory.WithConnectionAsync(async conn =>
//            {
//                var sql = @"SELECT TRIM(r.ROLE_NAME) AS ROLE_NAME 
//                            FROM ZPP_VS_ZROLES r
//                            INNER JOIN ZPP_VS_ZUSERROLE ur ON TRIM(r.ROLE_ID) = TRIM(ur.ROLE_ID)
//                            WHERE TRIM(ur.EMPID) = :EmpId";
//                var roles = await conn.QueryAsync<string>(sql, new { EmpId = empId });
//                return roles.ToList();
//            });
//        }

//        //        public async Task<List<UserDto>> GetAllUsersAsync()
//        //{
//        //    return await _factory.WithConnectionAsync(async conn =>
//        //    {
//        //        var sql = "SELECT    TRIM(U.EMPID) AS EMPID," +
//        //        "  TRIM(E.EMPNAME) AS EMPNAME FROM ZPP_VS_ZUSERS U" +
//        //        " INNER JOIN ZPP_EMPLIST E ON TRIM(U.EMPID) = TRIM(E.EMPNO);";
//        //        var users = await conn.QueryAsync<UserDto>(sql);
//        //        return users.ToList();
//        //    });
//        //}
//        public async Task<List<UserDto>> GetAllUsersAsync()
//        {
//            return await _factory.WithConnectionAsync(async conn =>
//            {
//                var sql = @"SELECT TRIM(U.EMPID) AS EMPID, 
//                    COALESCE(NULLIF(TRIM(U.EMPNAME), ''), TRIM(E.EMPNAME), '(No name on file)') AS EMPNAME
//                    FROM ZPP_VS_ZUSERS U
//                    LEFT JOIN ZPP_EMPLIST E ON TRIM(U.EMPID) = TRIM(E.EMPNO);";
//                var users = await conn.QueryAsync<UserDto>(sql);
//                return users.ToList();
//            });
//        }
//        //public async Task<List<RoleDto>> GetUserRolesByEmpIdAsync(string empId)
//        //{
//        //    return await _factory.WithConnectionAsync(async conn =>
//        //    {
//        //        var sql = @"SELECT TRIM(r.ROLE_ID) AS ROLE_ID, TRIM(r.ROLE_NAME) AS ROLE_NAME
//        //                    FROM ZPP_VS_ZROLES r
//        //                    INNER JOIN ZPP_VS_ZUSERROLE ur ON TRIM(r.ROLE_ID) = TRIM(ur.ROLE_ID)
//        //                    WHERE TRIM(ur.EMPID) = :EmpId";
//        //        var roles = await conn.QueryAsync<RoleDto>(sql, new { EmpId = empId });
//        //        return roles.ToList();
//        //    });
//        //}


//        public async Task<List<RoleDto>> GetUserRolesByEmpIdAsync(string empId)
//        {
//            return await _factory.WithConnectionAsync(async conn =>
//            {
//                var sql = @"SELECT TRIM(r.ROLE_ID) AS ROLE_ID, TRIM(r.ROLE_NAME) AS ROLE_NAME
//                    FROM ZPP_VS_ZROLES r
//                    INNER JOIN ZPP_VS_ZUSERROLE ur ON TRIM(r.ROLE_ID) = TRIM(ur.ROLE_ID)
//                    WHERE TRIM(ur.EMPID) = :EmpId";
//                var roles = await conn.QueryAsync<RoleDto>(sql, new { EmpId = empId });
//                return roles.ToList();
//            });
//        }
//        public async Task<Dictionary<string, List<RoleDto>>> GetUserRolesByEmpIdsAsync(List<string> empIds)
//        {
//            if (empIds == null || empIds.Count == 0)
//                return new Dictionary<string, List<RoleDto>>();

//            return await _factory.WithConnectionAsync(async conn =>
//            {
//                var sql = @"SELECT TRIM(ur.EMPID) AS EMPID, TRIM(r.ROLE_ID) AS ROLE_ID, TRIM(r.ROLE_NAME) AS ROLE_NAME
//                    FROM ZPP_VS_ZROLES r
//                    INNER JOIN ZPP_VS_ZUSERROLE ur ON TRIM(r.ROLE_ID) = TRIM(ur.ROLE_ID)
//                    WHERE TRIM(ur.EMPID) IN :EmpIds";
//                var rows = await conn.QueryAsync<(string EmpId, string RoleId, string RoleName)>(sql, new { EmpIds = empIds });
//                return rows.GroupBy(x => x.EmpId)
//                           .ToDictionary(g => g.Key,
//                                         g => g.Select(x => new RoleDto { ROLE_ID = x.RoleId, ROLE_NAME = x.RoleName }).ToList());
//            });
//        }

//        //public async Task<List<string>> GetUserPermissionsAsync(string empId)
//        //{
//        //    return await _factory.WithConnectionAsync(async conn =>
//        //    {
//        //        var sql = @"SELECT TRIM(p.PERM_NAME) AS PERM_NAME 
//        //                    FROM ZPP_VS_ZPERM p
//        //                    INNER JOIN ZPP_VS_ZROLEPERM rp ON TRIM(p.PERM_ID) = TRIM(rp.PERM_ID)
//        //                    INNER JOIN ZPP_VS_ZUSERROLE ur ON TRIM(rp.ROLE_ID) = TRIM(ur.ROLE_ID)
//        //                    WHERE TRIM(ur.EMPID) = :EmpId";
//        //        var perms = await conn.QueryAsync<string>(sql, new { EmpId = empId });
//        //        return perms.ToList();
//        //    });
//        //}
//        public async Task<List<PermissionDto>> GetRolePermissionsAsync(string roleId)
//        {
//            return await _factory.WithConnectionAsync(async conn =>
//            {
//                var sql = @"SELECT TRIM(p.PERM_ID) AS PERM_ID, TRIM(p.PERM_NAME) AS PERM_NAME, TRIM(p.MODULE_1) AS MODULE_1
//                    FROM ZPP_VS_ZPERM p
//                    INNER JOIN ZPP_VS_ZROLEPERM rp ON TRIM(p.PERM_ID) = TRIM(rp.PERM_ID)
//                    WHERE TRIM(rp.ROLE_ID) = :RoleId";
//                var perms = await conn.QueryAsync<PermissionDto>(sql, new { RoleId = roleId });
//                return perms.ToList();
//            });
//        }
//        //public async Task<List<string>> GetUserPermissionsAsync(string empId)
//        //{
//        //    return await _factory.WithConnectionAsync(async conn =>
//        //    {
//        //        var sql = @"SELECT TRIM(p.MODULE_1) || '.' || TRIM(p.PERM_NAME) AS PERM_CODE
//        //            FROM ZPP_VS_ZPERM p
//        //            INNER JOIN ZPP_VS_ZROLEPERM rp ON TRIM(p.PERM_ID) = TRIM(rp.PERM_ID)
//        //            INNER JOIN ZPP_VS_ZUSERROLE ur ON TRIM(rp.ROLE_ID) = TRIM(ur.ROLE_ID)
//        //            WHERE TRIM(ur.EMPID) = :EmpId";
//        //        var perms = await conn.QueryAsync<string>(sql, new { EmpId = empId });
//        //        return perms.ToList();
//        //    });
//        //}
//        public async Task<List<RoleDto>> GetAllRolesAsync()
//        {
//            return await _factory.WithConnectionAsync(async conn =>
//            {
//                var sql = "SELECT TRIM(ROLE_ID) AS ROLE_ID, TRIM(ROLE_NAME) AS ROLE_NAME FROM ZPP_VS_ZROLES";
//                var roles = await conn.QueryAsync<RoleDto>(sql);
//                return roles.ToList();
//            });
//        }

//        public async Task<List<PermissionDto>> GetAllPermissionsAsync()
//        {
//            return await _factory.WithConnectionAsync(async conn =>
//            {
//                var sql = "SELECT TRIM(PERM_ID) AS PERM_ID, TRIM(PERM_NAME) AS PERM_NAME, TRIM(MODULE_1) AS MODULE_1 FROM ZPP_VS_ZPERM";
//                var perms = await conn.QueryAsync<PermissionDto>(sql);
//                return perms.ToList();
//            });
//        }

//        public async Task AssignRoleToUserAsync(string empId, string roleId)
//        {
//            await _factory.WithConnectionAsync(async conn =>
//            {

//                var maxSql = "SELECT COALESCE(MAX(TO_INT(USERROLE_ID)), 0) FROM ZPP_VS_ZUSERROLE";
//                var maxId = await conn.ExecuteScalarAsync<int>(maxSql);
//                var newId = (maxId + 1).ToString(); 

//                var insertSql = @"INSERT INTO ZPP_VS_ZUSERROLE (USERROLE_ID, EMPID, ROLE_ID)
//                          VALUES (:UserroleId, :EmpId, :RoleId)";
//                await conn.ExecuteAsync(insertSql, new { UserroleId = newId, EmpId = empId, RoleId = roleId });
//            });
//        }

//        public async Task RemoveRoleFromUserAsync(string empId, string roleId)
//        {
//            await _factory.WithConnectionAsync(async conn =>
//            {
//                var sql = "DELETE FROM ZPP_VS_ZUSERROLE WHERE EMPID = :EmpId AND ROLE_ID = :RoleId";
//                await conn.ExecuteAsync(sql, new { EmpId = empId, RoleId = roleId });
//            });
//        }

//        public async Task AssignPermissionToRoleAsync(string roleId, string permId)
//        {
//            await _factory.WithConnectionAsync(async conn =>
//            {
//                // Generate a 10-char unique ID for RPERM_ID
//                var rpermId = Guid.NewGuid().ToString("N").Substring(0, 10).ToUpper();
//                var sql = "INSERT INTO ZPP_VS_ZROLEPERM (RPERM_ID, ROLE_ID, PERM_ID) VALUES (:RpermId, :RoleId, :PermId)";
//                await conn.ExecuteAsync(sql, new { RpermId = rpermId, RoleId = roleId, PermId = permId });
//            });
//        }

//        public async Task RemovePermissionFromRoleAsync(string roleId, string permId)
//        {
//            await _factory.WithConnectionAsync(async conn =>
//            {
//                var sql = "DELETE FROM ZPP_VS_ZROLEPERM WHERE ROLE_ID = :RoleId AND PERM_ID = :PermId";
//                await conn.ExecuteAsync(sql, new { RoleId = roleId, PermId = permId });
//            });
//        }
//    }
//}

using Dapper;
using Virtual_Sweing_Unit_Web_Based.Data.Sap;
using Virtual_Sweing_Unit_Web_Based.Models;
using Virtual_Sweing_Unit_Web_Based.Models.DTO.Authorization;

namespace Virtual_Sweing_Unit_Web_Based.Data
{
    public interface IAuthorizationRepository
    {
        Task<List<string>> GetUserPermIdsAsync(string empId);
        Task AssignPermissionToUserAsync(string empId, string permId);
        Task RemovePermissionFromUserAsync(string empId, string permId);
        Task<UserDto> GetUserByEmpIdAsync(string empId);
        Task<List<string>> GetUserRolesAsync(string empId);
        Task<List<string>> GetUserPermissionsAsync(string empId);
        Task<List<RoleDto>> GetAllRolesAsync();
        Task<List<PermissionDto>> GetAllPermissionsAsync();
        Task AssignRoleToUserAsync(string empId, string roleId);
        Task RemoveRoleFromUserAsync(string empId, string roleId);
        Task AssignPermissionToRoleAsync(string roleId, string permId);
        Task RemovePermissionFromRoleAsync(string roleId, string permId);
        Task<List<PermissionDto>> GetRolePermissionsAsync(string roleId);
        Task<List<UserDto>> GetAllUsersAsync();

        // Get roles assigned to a specific user (single empId — used by ManageRoles)
        Task<List<RoleDto>> GetUserRolesByEmpIdAsync(string empId);

        // Get roles for a batch of empIds (used by Index for the list page)
        Task<Dictionary<string, List<RoleDto>>> GetUserRolesByEmpIdsAsync(List<string> empIds);

        Task<(IEnumerable<UserDto> Users, int TotalCount)> GetUsersPaginatedAsync(
            int page, int pageSize, string? search = null);

        // NEW: used by the change-password feature
        Task<bool> UpdatePasswordHashAsync(string empId, string newHash);
    }

    public class AuthorizationRepository : IAuthorizationRepository
    {
        private readonly SapHanaConnectionFactory _factory;

        public AuthorizationRepository(SapHanaConnectionFactory factory)
        {
            _factory = factory;
        }

        // Used for building login claims — reads directly by EMPID
        public async Task<List<string>> GetUserPermissionsAsync(string empId)
        {
            return await _factory.WithConnectionAsync(async conn =>
            {
                var sql = @"SELECT TRIM(p.MODULE_1) || '.' || TRIM(p.PERM_NAME) AS PERM_CODE
                    FROM ZPP_VS_ZPERM p
                    INNER JOIN ZPP_VS_ZROLEPERM rp ON TRIM(p.PERM_ID) = TRIM(rp.PERM_ID)
                    WHERE TRIM(rp.ROLE_ID) = :EmpId";
                var perms = await conn.QueryAsync<string>(sql, new { EmpId = empId });
                return perms.ToList();
            });
        }

        // Used by the admin UI to know which perm pills to highlight for this user
        public async Task<List<string>> GetUserPermIdsAsync(string empId)
        {
            return await _factory.WithConnectionAsync(async conn =>
            {
                var sql = @"SELECT TRIM(PERM_ID) FROM ZPP_VS_ZROLEPERM WHERE TRIM(ROLE_ID) = :EmpId";
                var ids = await conn.QueryAsync<string>(sql, new { EmpId = empId });
                return ids.ToList();
            });
        }

        public async Task AssignPermissionToUserAsync(string empId, string permId)
        {
            await _factory.WithConnectionAsync(async conn =>
            {
                var existsSql = @"SELECT COUNT(*) FROM ZPP_VS_ZROLEPERM 
                           WHERE TRIM(ROLE_ID) = :EmpId AND TRIM(PERM_ID) = :PermId";
                var exists = await conn.ExecuteScalarAsync<int>(existsSql, new { EmpId = empId, PermId = permId });
                if (exists > 0) return;

                var rpermId = Guid.NewGuid().ToString("N").Substring(0, 10).ToUpper();
                var sql = "INSERT INTO ZPP_VS_ZROLEPERM (RPERM_ID, ROLE_ID, PERM_ID) VALUES (:RpermId, :EmpId, :PermId)";
                await conn.ExecuteAsync(sql, new { RpermId = rpermId, EmpId = empId, PermId = permId });
            });
        }

        public async Task RemovePermissionFromUserAsync(string empId, string permId)
        {
            await _factory.WithConnectionAsync(async conn =>
            {
                var sql = "DELETE FROM ZPP_VS_ZROLEPERM WHERE TRIM(ROLE_ID) = :EmpId AND TRIM(PERM_ID) = :PermId";
                await conn.ExecuteAsync(sql, new { EmpId = empId, PermId = permId });
            });
        }

        public async Task<(IEnumerable<UserDto> Users, int TotalCount)> GetUsersPaginatedAsync(
            int page, int pageSize, string? search = null)
        {
            return await _factory.WithConnectionAsync(async conn =>
            {
                var offset = (page - 1) * pageSize;
                var startRow = offset + 1;
                var endRow = offset + pageSize;

                string whereClause = "";
                if (!string.IsNullOrWhiteSpace(search))
                {
                    whereClause = @" WHERE UPPER(TRIM(U.EMPID)) LIKE :SearchId 
                              OR UPPER(TRIM(COALESCE(NULLIF(TRIM(U.EMPNAME), ''), TRIM(E.EMPNAME), ''))) LIKE :SearchName";
                }

                var countParams = new DynamicParameters();
                if (!string.IsNullOrWhiteSpace(search))
                {
                    var term = $"%{search.Trim().ToUpper()}%";
                    countParams.Add("SearchId", term);
                    countParams.Add("SearchName", term);
                }

                var countSql = $@"SELECT COUNT(*)
          FROM ZPP_VS_ZUSERS U
          LEFT JOIN ZPP_EMPLIST E ON TRIM(U.EMPID) = TRIM(E.EMPNO)
          {whereClause}";

                var totalCount = await conn.ExecuteScalarAsync<int>(countSql, countParams);

                var dataParams = new DynamicParameters();
                if (!string.IsNullOrWhiteSpace(search))
                {
                    var term = $"%{search.Trim().ToUpper()}%";
                    dataParams.Add("SearchId", term);
                    dataParams.Add("SearchName", term);
                }
                dataParams.Add("Start", startRow);
                dataParams.Add("End", endRow);

                var dataSql = $@"SELECT EMPID, EMPNAME
         FROM (
             SELECT TRIM(U.EMPID) AS EMPID,
                    COALESCE(NULLIF(TRIM(U.EMPNAME), ''), TRIM(E.EMPNAME), '(No name on file)') AS EMPNAME,
                    ROW_NUMBER() OVER (ORDER BY TRIM(U.EMPID)) AS RowNum
             FROM ZPP_VS_ZUSERS U
             LEFT JOIN ZPP_EMPLIST E ON TRIM(U.EMPID) = TRIM(E.EMPNO)
             {whereClause}
         )
         WHERE RowNum BETWEEN :Start AND :End";

                var users = await conn.QueryAsync<UserDto>(dataSql, dataParams);

                return (users, totalCount);
            });
        }

        // UPDATED: name now falls back to ZPP_EMPLIST when ZPP_VS_ZUSERS.EMPNAME is empty
        public async Task<UserDto> GetUserByEmpIdAsync(string empId)
        {
            return await _factory.WithConnectionAsync(async conn =>
            {
                var sql = @"SELECT TRIM(U.EMPID) AS EMPID,
                                   COALESCE(NULLIF(TRIM(U.EMPNAME), ''), TRIM(E.EMPNAME), '') AS EMPNAME,
                                   U.PASSWORD_HASH,
                                   TRIM(U.ISACTIVE) AS ISACTIVE
                            FROM ZPP_VS_ZUSERS U
                            LEFT JOIN ZPP_EMPLIST E ON TRIM(U.EMPID) = TRIM(E.EMPNO)
                            WHERE TRIM(U.EMPID) = :EmpId";
                return await conn.QueryFirstOrDefaultAsync<UserDto>(sql, new { EmpId = empId });
            });
        }

        // NEW: change password
        public async Task<bool> UpdatePasswordHashAsync(string empId, string newHash)
        {
            return await _factory.WithConnectionAsync(async conn =>
            {
                var sql = @"UPDATE ZPP_VS_ZUSERS
                            SET PASSWORD_HASH = :Hash
                            WHERE TRIM(EMPID) = :EmpId";
                var rows = await conn.ExecuteAsync(sql, new { Hash = newHash, EmpId = empId });
                return rows > 0;
            });
        }

        public async Task<List<string>> GetUserRolesAsync(string empId)
        {
            return await _factory.WithConnectionAsync(async conn =>
            {
                var sql = @"SELECT TRIM(r.ROLE_NAME) AS ROLE_NAME 
                            FROM ZPP_VS_ZROLES r
                            INNER JOIN ZPP_VS_ZUSERROLE ur ON TRIM(r.ROLE_ID) = TRIM(ur.ROLE_ID)
                            WHERE TRIM(ur.EMPID) = :EmpId";
                var roles = await conn.QueryAsync<string>(sql, new { EmpId = empId });
                return roles.ToList();
            });
        }

        public async Task<List<UserDto>> GetAllUsersAsync()
        {
            return await _factory.WithConnectionAsync(async conn =>
            {
                var sql = @"SELECT TRIM(U.EMPID) AS EMPID, 
                    COALESCE(NULLIF(TRIM(U.EMPNAME), ''), TRIM(E.EMPNAME), '(No name on file)') AS EMPNAME
                    FROM ZPP_VS_ZUSERS U
                    LEFT JOIN ZPP_EMPLIST E ON TRIM(U.EMPID) = TRIM(E.EMPNO);";
                var users = await conn.QueryAsync<UserDto>(sql);
                return users.ToList();
            });
        }

        public async Task<List<RoleDto>> GetUserRolesByEmpIdAsync(string empId)
        {
            return await _factory.WithConnectionAsync(async conn =>
            {
                var sql = @"SELECT TRIM(r.ROLE_ID) AS ROLE_ID, TRIM(r.ROLE_NAME) AS ROLE_NAME
                    FROM ZPP_VS_ZROLES r
                    INNER JOIN ZPP_VS_ZUSERROLE ur ON TRIM(r.ROLE_ID) = TRIM(ur.ROLE_ID)
                    WHERE TRIM(ur.EMPID) = :EmpId";
                var roles = await conn.QueryAsync<RoleDto>(sql, new { EmpId = empId });
                return roles.ToList();
            });
        }

        public async Task<Dictionary<string, List<RoleDto>>> GetUserRolesByEmpIdsAsync(List<string> empIds)
        {
            if (empIds == null || empIds.Count == 0)
                return new Dictionary<string, List<RoleDto>>();

            return await _factory.WithConnectionAsync(async conn =>
            {
                var sql = @"SELECT TRIM(ur.EMPID) AS EMPID, TRIM(r.ROLE_ID) AS ROLE_ID, TRIM(r.ROLE_NAME) AS ROLE_NAME
                    FROM ZPP_VS_ZROLES r
                    INNER JOIN ZPP_VS_ZUSERROLE ur ON TRIM(r.ROLE_ID) = TRIM(ur.ROLE_ID)
                    WHERE TRIM(ur.EMPID) IN :EmpIds";
                var rows = await conn.QueryAsync<(string EmpId, string RoleId, string RoleName)>(sql, new { EmpIds = empIds });
                return rows.GroupBy(x => x.EmpId)
                           .ToDictionary(g => g.Key,
                                         g => g.Select(x => new RoleDto { ROLE_ID = x.RoleId, ROLE_NAME = x.RoleName }).ToList());
            });
        }

        public async Task<List<PermissionDto>> GetRolePermissionsAsync(string roleId)
        {
            return await _factory.WithConnectionAsync(async conn =>
            {
                var sql = @"SELECT TRIM(p.PERM_ID) AS PERM_ID, TRIM(p.PERM_NAME) AS PERM_NAME, TRIM(p.MODULE_1) AS MODULE_1
                    FROM ZPP_VS_ZPERM p
                    INNER JOIN ZPP_VS_ZROLEPERM rp ON TRIM(p.PERM_ID) = TRIM(rp.PERM_ID)
                    WHERE TRIM(rp.ROLE_ID) = :RoleId";
                var perms = await conn.QueryAsync<PermissionDto>(sql, new { RoleId = roleId });
                return perms.ToList();
            });
        }

        public async Task<List<RoleDto>> GetAllRolesAsync()
        {
            return await _factory.WithConnectionAsync(async conn =>
            {
                var sql = "SELECT TRIM(ROLE_ID) AS ROLE_ID, TRIM(ROLE_NAME) AS ROLE_NAME FROM ZPP_VS_ZROLES";
                var roles = await conn.QueryAsync<RoleDto>(sql);
                return roles.ToList();
            });
        }

        public async Task<List<PermissionDto>> GetAllPermissionsAsync()
        {
            return await _factory.WithConnectionAsync(async conn =>
            {
                var sql = "SELECT TRIM(PERM_ID) AS PERM_ID, TRIM(PERM_NAME) AS PERM_NAME, TRIM(MODULE_1) AS MODULE_1 FROM ZPP_VS_ZPERM";
                var perms = await conn.QueryAsync<PermissionDto>(sql);
                return perms.ToList();
            });
        }

        public async Task AssignRoleToUserAsync(string empId, string roleId)
        {
            await _factory.WithConnectionAsync(async conn =>
            {
                var maxSql = "SELECT COALESCE(MAX(TO_INT(USERROLE_ID)), 0) FROM ZPP_VS_ZUSERROLE";
                var maxId = await conn.ExecuteScalarAsync<int>(maxSql);
                var newId = (maxId + 1).ToString();

                var insertSql = @"INSERT INTO ZPP_VS_ZUSERROLE (USERROLE_ID, EMPID, ROLE_ID)
                          VALUES (:UserroleId, :EmpId, :RoleId)";
                await conn.ExecuteAsync(insertSql, new { UserroleId = newId, EmpId = empId, RoleId = roleId });
            });
        }

        public async Task RemoveRoleFromUserAsync(string empId, string roleId)
        {
            await _factory.WithConnectionAsync(async conn =>
            {
                var sql = "DELETE FROM ZPP_VS_ZUSERROLE WHERE EMPID = :EmpId AND ROLE_ID = :RoleId";
                await conn.ExecuteAsync(sql, new { EmpId = empId, RoleId = roleId });
            });
        }

        public async Task AssignPermissionToRoleAsync(string roleId, string permId)
        {
            await _factory.WithConnectionAsync(async conn =>
            {
                // Generate a 10-char unique ID for RPERM_ID
                var rpermId = Guid.NewGuid().ToString("N").Substring(0, 10).ToUpper();
                var sql = "INSERT INTO ZPP_VS_ZROLEPERM (RPERM_ID, ROLE_ID, PERM_ID) VALUES (:RpermId, :RoleId, :PermId)";
                await conn.ExecuteAsync(sql, new { RpermId = rpermId, RoleId = roleId, PermId = permId });
            });
        }

        public async Task RemovePermissionFromRoleAsync(string roleId, string permId)
        {
            await _factory.WithConnectionAsync(async conn =>
            {
                var sql = "DELETE FROM ZPP_VS_ZROLEPERM WHERE ROLE_ID = :RoleId AND PERM_ID = :PermId";
                await conn.ExecuteAsync(sql, new { RoleId = roleId, PermId = permId });
            });
        }
    }
}