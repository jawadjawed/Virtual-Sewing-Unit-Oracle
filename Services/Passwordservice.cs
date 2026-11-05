using Virtual_Sweing_Unit_Web_Based.Data;

namespace Virtual_Sweing_Unit_Web_Based.Services
{
    public interface IPasswordService
    {
        Task<(bool Success, string Message)> ChangePasswordAsync(
            string empId, string currentPassword, string newPassword);
    }

    public class PasswordService : IPasswordService
    {
        private readonly IAuthorizationRepository _repo;

        public PasswordService(IAuthorizationRepository repo)
        {
            _repo = repo;
        }

        public async Task<(bool Success, string Message)> ChangePasswordAsync(
            string empId, string currentPassword, string newPassword)
        {
            var user = await _repo.GetUserByEmpIdAsync(empId);
            if (user == null || string.IsNullOrWhiteSpace(user.PASSWORD_HASH))
                return (false, "User not found.");

            var storedHash = user.PASSWORD_HASH.Trim();

            // Verify the old password against the stored BCrypt hash
            bool valid;
            try
            {
                valid = BCrypt.Net.BCrypt.Verify(currentPassword, storedHash);
            }
            catch (BCrypt.Net.SaltParseException)
            {
                return (false, "Stored password hash is invalid. Contact the administrator.");
            }

            if (!valid)
                return (false, "Current password is incorrect.");

            if (BCrypt.Net.BCrypt.Verify(newPassword, storedHash))
                return (false, "New password must be different from the current password.");

            var newHash = BCrypt.Net.BCrypt.HashPassword(newPassword, workFactor: 11);
            var updated = await _repo.UpdatePasswordHashAsync(empId, newHash);

            return updated
                ? (true, "Password changed successfully.")
                : (false, "Could not update password. Please try again.");
        }
    }
}