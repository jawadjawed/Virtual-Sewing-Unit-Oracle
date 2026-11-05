using System.Security.Claims;

namespace Virtual_Sweing_Unit_Web_Based.Helpers
{
    public static class ClaimsPrincipalExtensions
    {
        public static bool HasPermission(this ClaimsPrincipal user, string module, string operation)
        {
            var required = $"{module}.{operation}";
            return user.Claims.Any(c => c.Type == "Permission" &&
                string.Equals(c.Value, required, StringComparison.OrdinalIgnoreCase));
        }
    }
}
