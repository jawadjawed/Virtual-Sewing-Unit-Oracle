using System.Net;
using System.Net.Sockets;
using System.Security.Claims;

namespace Virtual_Sweing_Unit_Web_Based.Helpers
{
    public interface IClientInfoProvider
    {
        string GetIpAddress();
        string GetEmployeeId();
    }

    public sealed class ClientInfoProvider : IClientInfoProvider
    {
        private readonly IHttpContextAccessor _accessor;

        public ClientInfoProvider(IHttpContextAccessor accessor) => _accessor = accessor;

        public string GetIpAddress()
        {
            var ip = _accessor.HttpContext?.Connection.RemoteIpAddress;
            if (ip is null) return "UNKNOWN";

            if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();

            // Browser is on the server machine itself (::1 / 127.0.0.1): use its LAN address
            if (IPAddress.IsLoopback(ip))
            {
                var lanIp = Dns.GetHostAddresses(Dns.GetHostName())
                    .FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a));
                return (lanIp ?? ip).ToString();
            }

            return ip.ToString();
        }

        public string GetEmployeeId()
        {
            var user = _accessor.HttpContext?.User;

            // Adjust to whichever claim your login stores the EmpId in
            var empId = user?.FindFirst("EmpId")?.Value
                        ?? user?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                        ?? user?.Identity?.Name;

            return string.IsNullOrWhiteSpace(empId)
                ? throw new InvalidOperationException("Logged-in employee ID not found.")
                : empId;
        }
    }
}