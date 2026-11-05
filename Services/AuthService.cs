//using DocumentFormat.OpenXml.Math;
//using Microsoft.AspNetCore.Authentication.Cookies;
//using System.Security.Claims;
//using Virtual_Sweing_Unit_Web_Based.Data;

//namespace Virtual_Sweing_Unit_Web_Based.Services
//{
//    public interface IAuthService
//    {
//        Task<ClaimsPrincipal> SignInAsync(string empId, string password);
//    }

//    public class AuthService : IAuthService
//    {
//        private readonly IAuthorizationRepository _repository;

//        public AuthService(IAuthorizationRepository repository)
//        {
//            _repository = repository;
//        }

//        public async Task<ClaimsPrincipal> SignInAsync(string empId, string password)
//        {
//            var user = await _repository.GetUserByEmpIdAsync(empId);
//            Console.WriteLine($"[Auth] User found: {user != null}, Active: {user?.ISACTIVE}");

//            if (user == null || user.ISACTIVE != "1")
//                return null;
//            bool passwordOk = BCrypt.Net.BCrypt.Verify(password, user.PASSWORD_HASH);
//            Console.WriteLine($"[Auth] Password match: {passwordOk}");
//            if (!passwordOk)
//            {

//                return null;
//            }


//            var roles = await _repository.GetUserRolesAsync(empId);
//            var permissions = await _repository.GetUserPermissionsAsync(empId);
//            Console.WriteLine($"[Auth] Roles count: {roles.Count}, Permissions count: {permissions.Count}");

//            var claims = new List<Claim>
//            {
//                new Claim(ClaimTypes.NameIdentifier, user.EMPID),

//                new Claim("EmpId", user.EMPID) // Custom claim
//            };
//            var displayName = !string.IsNullOrWhiteSpace(user.EMPNAME) ? user.EMPNAME.Trim() : user.EMPID;
//            claims.Add(new Claim(ClaimTypes.Name, displayName));

//            foreach (var role in roles)
//                claims.Add(new Claim(ClaimTypes.Role, role));

//            // Add Permissions as custom claims
//            foreach (var perm in permissions)
//                claims.Add(new Claim("Permission", perm));

//            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
//            return new ClaimsPrincipal(identity);
//        }
//    }
//}

using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;
using Virtual_Sweing_Unit_Web_Based.Data;

namespace Virtual_Sweing_Unit_Web_Based.Services
{
    public interface IAuthService
    {
        Task<ClaimsPrincipal?> SignInAsync(string empId, string password);
    }

    public class AuthService : IAuthService
    {
        private readonly IAuthorizationRepository _repository;

        public AuthService(IAuthorizationRepository repository)
        {
            _repository = repository;
        }

        public async Task<ClaimsPrincipal?> SignInAsync(string empId, string password)
        {
            var user = await _repository.GetUserByEmpIdAsync(empId);

            if (user == null || user.ISACTIVE != "1" || string.IsNullOrWhiteSpace(user.PASSWORD_HASH))
                return null;

            bool passwordOk;
            try
            {
                passwordOk = BCrypt.Net.BCrypt.Verify(password, user.PASSWORD_HASH.Trim());
            }
            catch (BCrypt.Net.SaltParseException)
            {
                // Malformed hash stored in the database
                return null;
            }

            if (!passwordOk)
                return null;

            var roles = await _repository.GetUserRolesAsync(empId);
            var permissions = await _repository.GetUserPermissionsAsync(empId);

            var displayName = !string.IsNullOrWhiteSpace(user.EMPNAME)
                ? user.EMPNAME.Trim()
                : user.EMPID;

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.EMPID),
                new Claim(ClaimTypes.Name, displayName),
                new Claim("EmpId", user.EMPID)
            };

            foreach (var role in roles)
                claims.Add(new Claim(ClaimTypes.Role, role));

            foreach (var perm in permissions)
                claims.Add(new Claim("Permission", perm));

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            return new ClaimsPrincipal(identity);
        }
    }
}